using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class EarthShieldResizeWindow : EditorWindow
{
    Mesh referenceMesh;
    float scale = 1.5f;
    readonly List<Mesh> layers = new List<Mesh>();

    [MenuItem("Tools/VFX/Resize Earth Shield")]
    static void Open() => GetWindow<EarthShieldResizeWindow>("Earth Shield Resize");

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Use the original three-shield BODY mesh as the reference. Add every matching triplet layer (outline, inlay, glow). All meshes must share the same local coordinate system. Originals are not modified.", MessageType.Info);
        referenceMesh = (Mesh)EditorGUILayout.ObjectField("Body reference", referenceMesh, typeof(Mesh), false);
        scale = EditorGUILayout.Slider("Size multiplier", scale, 0.5f, 2.5f);
        EditorGUILayout.LabelField("Other triplet meshes", EditorStyles.boldLabel);
        for (int i = 0; i < layers.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            layers[i] = (Mesh)EditorGUILayout.ObjectField(layers[i], typeof(Mesh), false);
            if (GUILayout.Button("-", GUILayout.Width(25))) { layers.RemoveAt(i); i--; }
            EditorGUILayout.EndHorizontal();
        }
        if (GUILayout.Button("Add mesh slot")) layers.Add(null);
        using (new EditorGUI.DisabledScope(referenceMesh == null || Mathf.Approximately(scale, 1f)))
            if (GUILayout.Button("Create resized mesh copies")) Generate();
    }

    static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
    static int Nearest(Vector3 p, Vector3[] c)
    {
        int best = 0;
        float d = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            float v = (XZ(p) - XZ(c[i])).sqrMagnitude;
            if (v < d) { d = v; best = i; }
        }
        return best;
    }

    static Vector3[] FindCenters(Mesh mesh)
    {
        var v = mesh.vertices;
        if (v.Length < 3) throw new Exception("Reference mesh has too few vertices.");
        var c = new Vector3[3];
        foreach (var p in v) if (XZ(p).sqrMagnitude > XZ(c[0]).sqrMagnitude) c[0] = p;
        for (int i = 1; i < 3; i++)
        {
            float best = -1;
            foreach (var p in v)
            {
                float d = float.PositiveInfinity;
                for (int j = 0; j < i; j++) d = Mathf.Min(d, (XZ(p) - XZ(c[j])).sqrMagnitude);
                if (d > best) { best = d; c[i] = p; }
            }
        }
        for (int it = 0; it < 30; it++)
        {
            var sums = new Vector3[3]; var counts = new int[3];
            foreach (var p in v) { int i = Nearest(p, c); sums[i] += p; counts[i]++; }
            for (int i = 0; i < 3; i++)
            {
                if (counts[i] == 0) throw new Exception("Could not find three separate shield groups.");
                c[i] = sums[i] / counts[i];
            }
        }
        // Use the midpoint of each reference shield's bounds, not the whole mesh pivot.
        var min = new Vector3[3]; var max = new Vector3[3];
        for (int i = 0; i < 3; i++) { min[i] = Vector3.one * float.PositiveInfinity; max[i] = Vector3.one * float.NegativeInfinity; }
        foreach (var p in v) { int i = Nearest(p, c); min[i] = Vector3.Min(min[i], p); max[i] = Vector3.Max(max[i], p); }
        var centers = new Vector3[3];
        for (int i = 0; i < 3; i++) centers[i] = (min[i] + max[i]) * 0.5f;
        return centers;
    }

    static int[] GroupsFor(Mesh mesh, Vector3[] centers)
    {
        var v = mesh.vertices; var ids = new int[v.Length]; var count = new int[3];
        for (int i = 0; i < v.Length; i++) { ids[i] = Nearest(v[i], centers); count[ids[i]]++; }
        for (int i = 0; i < 3; i++) if (count[i] == 0) throw new Exception(mesh.name + ": missing a shield group.");
        // Prevent splitting a triangle between differently scaled groups.
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            if (mesh.GetTopology(s) != MeshTopology.Triangles) throw new Exception(mesh.name + ": expected triangle mesh.");
            var t = mesh.GetTriangles(s);
            for (int i = 0; i < t.Length; i += 3)
                if (ids[t[i]] != ids[t[i+1]] || ids[t[i]] != ids[t[i+2]])
                    throw new Exception(mesh.name + ": a triangle crosses shield groups. No copies created.");
        }
        return ids;
    }

    void Generate()
    {
        var created = new List<Mesh>();
        try
        {
            var sources = new List<Mesh> { referenceMesh };
            foreach (var m in layers) if (m != null && !sources.Contains(m)) sources.Add(m);
            foreach (var m in sources) if (!m.isReadable) throw new Exception(m.name + ": Read/Write must be enabled.");
            var centers = FindCenters(referenceMesh);
            var assignments = new List<int[]>();
            foreach (var m in sources) assignments.Add(GroupsFor(m, centers));
            for (int n = 0; n < sources.Count; n++)
            {
                var original = sources[n]; var vertices = original.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var pivot = centers[assignments[n][i]];
                    vertices[i] = pivot + (vertices[i] - pivot) * scale;
                }
                var copy = Instantiate(original);
                copy.name = original.name + "_Size" + scale.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');
                copy.vertices = vertices;
                copy.RecalculateBounds();
                var path = AssetDatabase.GetAssetPath(original);
                var folder = string.IsNullOrEmpty(path) ? "Assets" : Path.GetDirectoryName(path).Replace('\\', '/');
                if (!folder.StartsWith("Assets")) folder = "Assets";
                AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + copy.name + ".asset"));
                created.Add(copy);
            }
            AssetDatabase.SaveAssets();
            Selection.objects = created.ToArray();
            EditorGUIUtility.PingObject(created[0]);
            Debug.Log("Earth Shield: created " + created.Count + " resized copies. Reference pivots: " + string.Join(", ", Array.ConvertAll(centers, p => p.ToString("F3"))));
            EditorUtility.DisplayDialog("Earth Shield", "Created " + created.Count + " mesh copies. Assign each copy to its corresponding Particle System Renderer > Meshes. Original assets are unchanged.", "OK");
        }
        catch (Exception ex) { Debug.LogError(ex); EditorUtility.DisplayDialog("Earth Shield", ex.Message, "OK"); }
    }
}
