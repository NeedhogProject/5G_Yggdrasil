/*
 * TreeMaterialApplier.cs
 * 메뉴 Yggdrasil/마을 나무 재질 적용 (tree_V_M, tree2_V_M)
 * 아트 요청 사진 기준
 *  - 안쪽 밝은 연두 덤불 (tree, tree (2)~(5)) 은 b-s1 재질 (tree_V_M 과 같은 파일, 셰이더 b-s1-s)
 *  - 안쪽 진한 덤불 (tree2, tree2 (1)~(4)) 과 바깥쪽 큰 숲 (b) 은 tree2_V_M 재질 (셰이더 b-s1-s 1)
 *  - b-s1 재질이 다른 셰이더나 부모 재질로 바뀌어 있으면 원래대로 되돌린다
 * 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터와 재질 설정만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TreeMaterialApplier
{
    private const string LIGHT_MAT = "Assets/Art/ModelingRigging/Environment/Materials/b-s1.mat";
    private const string DARK_MAT = "Assets/Art/ModelingRigging/Environment/Materials/tree2_V_M.mat";
    private const string LIGHT_SHADER = "Assets/Art/ModelingRigging/Environment/Shaders/b-s1-s.shadergraph";
    private const string DARK_SHADER = "Assets/Art/ModelingRigging/Environment/Shaders/b-s1-s 1.shadergraph";

    [MenuItem("Yggdrasil/마을 나무 재질 적용 (tree_V_M, tree2_V_M)")]
    private static void Apply()
    {
        Material lightMat = AssetDatabase.LoadAssetAtPath<Material>(LIGHT_MAT);
        Material darkMat = AssetDatabase.LoadAssetAtPath<Material>(DARK_MAT);
        Shader lightShader = AssetDatabase.LoadAssetAtPath<Shader>(LIGHT_SHADER);
        Shader darkShader = AssetDatabase.LoadAssetAtPath<Shader>(DARK_SHADER);
        GameObject map = GameObject.Find("Map");
        if (lightMat == null || darkMat == null || lightShader == null || darkShader == null || map == null)
        {
            Debug.LogError("[나무재질] 재질, 셰이더 또는 Map 을 못 찾음 (Ctrl+R 후 Town 씬에서 실행)");
            return;
        }

        // 재질 자체 설정 복구
        FixMaterial(lightMat, lightShader);
        FixMaterial(darkMat, darkShader);

        int lightCount = 0;
        int darkCount = 0;
        string report = "";
        for (int i = 0; i < map.transform.childCount; i++)
        {
            Transform root = map.transform.GetChild(i);
            Material target = PickMaterial(root.name, lightMat, darkMat);
            if (target == null)
            {
                continue;
            }
            int n = SetAll(root, target);
            if (target == lightMat)
            {
                lightCount += n;
            }
            else
            {
                darkCount += n;
            }
            report += root.name + " 에서 " + target.name + " (" + n + "칸)\n";
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(map.scene);
        Debug.Log("[나무재질] 완료: 밝은 연두 " + lightCount + "칸, 진한 숲 " + darkCount + "칸. 확인 후 Ctrl+S\n" + report);
    }

    // 이름으로 재질 고르기 (해당 없으면 null)
    private static Material PickMaterial(string name, Material lightMat, Material darkMat)
    {
        if (name == "b")
        {
            return darkMat;
        }
        if (name == "tree2" || name.StartsWith("tree2 (") == true)
        {
            return darkMat;
        }
        if (name == "tree" || name.StartsWith("tree (") == true)
        {
            return lightMat;
        }
        return null;
    }

    // 셰이더와 부모 재질을 원래대로
    private static void FixMaterial(Material mat, Shader shader)
    {
        bool dirty = false;
        if (mat.parent != null)
        {
            Undo.RecordObject(mat, "나무 재질 복구");
            mat.parent = null;
            dirty = true;
        }
        if (mat.shader != shader)
        {
            Undo.RecordObject(mat, "나무 재질 복구");
            mat.shader = shader;
            dirty = true;
        }
        if (dirty == true)
        {
            EditorUtility.SetDirty(mat);
            Debug.Log("[나무재질] " + mat.name + " 재질을 " + shader.name + " 셰이더로 되돌림");
        }
    }

    // 나뭇잎 재질인지 (b-s1, tree2_V_M, tree_V_M)
    private static bool IsLeafMaterial(Material mat)
    {
        if (mat == null)
        {
            return false;
        }
        if (mat.name == "b-s1" || mat.name == "tree2_V_M" || mat.name == "tree_V_M")
        {
            return true;
        }
        return false;
    }

    // 자식 렌더러 칸을 같은 재질로
    private static int SetAll(Transform root, Material target)
    {
        int count = 0;
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
        for (int r = 0; r < rends.Length; r++)
        {
            if (rends[r] is ParticleSystemRenderer)
            {
                continue;
            }
            Material[] mats = rends[r].sharedMaterials;
            bool dirty = false;
            for (int m = 0; m < mats.Length; m++)
            {
                // 칸이 여러 개면 나뭇잎 재질 칸만 (줄기 재질 보호)
                if (mats.Length > 1 && IsLeafMaterial(mats[m]) == false)
                {
                    continue;
                }
                if (mats[m] != target)
                {
                    mats[m] = target;
                    dirty = true;
                }
                count++;
            }
            if (dirty == true)
            {
                Undo.RecordObject(rends[r], "나무 재질 적용");
                rends[r].sharedMaterials = mats;
            }
        }
        return count;
    }
}
