/*
 * FloorMapScaler.cs
 * 메뉴 Yggdrasil/층 맵 크기 조절 (창)
 * 2층 맵이 플레이어에 비해 너무 커서 맵 전체를 줄이는 도구 (다른 층에도 쓸 수 있음)
 *  - 기준점(던전 시작 위치 Spawn_DungeonStart)을 중심으로 Map 을 배율만큼 줄이거나 키운다
 *  - 줄기(Stem 아래 각 줄기), 스폰 포인트(SpawnPoint 아래 각 포인트), 포탈 등 게임 오브젝트 위치도 같은 비율로 옮긴다
 *    (오브젝트 자체 크기는 그대로, 자리만 옮김)
 *  - 플레이어, 매니저류, UI 는 건드리지 않는다
 *  - 지형(Terrain)은 Transform 크기로 안 줄어서 지형 데이터 크기를 직접 줄인다
 *    (다른 씬과 같이 쓰는 데이터라 처음 한 번은 "원래이름_씬이름" 복사본을 만들어 이 씬에만 연결)
 *  - Map 아래 점/스팟 조명 범위도 같은 비율로 줄인다
 * 실행 후 길찾기(NavMesh) 다시 굽기, 플레이로 확인, Ctrl+S. 되돌리려면 Ctrl+Z (여러 번 실행하면 배율이 곱해짐)
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FloorMapScaler : EditorWindow
{
    private const string UNDO_NAME = "층 맵 크기 조절";
    private float _fScale = 0.6f;

    // 옮기지 않을 루트 이름 (앞부분 일치)
    private static readonly string[] SKIP_ROOTS =
    {
        "Map", "Canvas", "Player", "GameCore", "DungeonCore", "StemManager", "InteractionHintManager",
        "NavMeshBaker", "EventSystem", "Directional Light", "Global Volume", "Main Camera"
    };

    // 자식 하나하나를 옮길 루트 (루트 크기가 들어 있어 자식 기준으로 옮김)
    // StemManager_Object 는 줄기 상호작용(StemConnector)들이 자식으로 들어 있음 (12.07 빠져 있던 것 추가)
    private static readonly string[] MOVE_CHILDREN_ROOTS = { "SpawnPoint", "Stem", "StemManager_Object" };

    [MenuItem("Yggdrasil/층 맵 크기 조절 (창)")]
    private static void Open()
    {
        FloorMapScaler win = GetWindow<FloorMapScaler>("층 맵 크기 조절");
        win.minSize = new Vector2(320f, 150f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("지금 씬: " + SceneManager.GetActiveScene().name);
        _fScale = EditorGUILayout.Slider("배율", _fScale, 0.2f, 2f);
        EditorGUILayout.HelpBox("1 보다 작으면 줄어들고, 크면 커집니다. 기준점은 Spawn_DungeonStart 입니다.\n다시 누르면 지금 크기에서 또 곱해집니다. 마음에 안 들면 Ctrl+Z.", MessageType.Info);
        if (GUILayout.Button("적용") == true)
        {
            Apply(_fScale);
        }
    }

    private static void Apply(float factor)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject map = FindRoot(scene, "Map");
        GameObject start = FindRoot(scene, "Spawn_DungeonStart");
        if (map == null)
        {
            Debug.LogError("[맵크기] Map 을 못 찾음");
            return;
        }
        Vector3 pivot = start != null ? start.transform.position : map.transform.position;

        List<string> report = new List<string>();

        // 1. Map 크기와 위치
        Undo.RecordObject(map.transform, UNDO_NAME);
        map.transform.position = pivot + (map.transform.position - pivot) * factor;
        map.transform.localScale = map.transform.localScale * factor;
        report.Add("Map x" + factor.ToString("0.00"));

        // 1-1. 지형 데이터 크기 (Transform 크기로는 지형이 안 줄어듦)
        Terrain[] terrains = map.GetComponentsInChildren<Terrain>(true);
        for (int i = 0; i < terrains.Length; i++)
        {
            ScaleTerrain(terrains[i], factor, scene.name, report);
        }

        // 1-2. 조명 범위
        Light[] lights = map.GetComponentsInChildren<Light>(true);
        int lightCount = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type != LightType.Point && lights[i].type != LightType.Spot)
            {
                continue;
            }
            Undo.RecordObject(lights[i], UNDO_NAME);
            lights[i].range = lights[i].range * factor;
            lightCount++;
        }
        report.Add("조명 범위 " + lightCount + "개 x" + factor.ToString("0.00"));

        // 2. 게임 오브젝트 자리 옮기기
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == map || go == start)
            {
                continue;
            }
            // 자식 단위 루트를 먼저 봄 (StemManager_Object 가 StemManager 이름 건너뛰기에 걸리지 않게)
            bool moveChildren = System.Array.IndexOf(MOVE_CHILDREN_ROOTS, go.name) >= 0;
            if (moveChildren == false && IsSkipped(go.name) == true)
            {
                continue;
            }
            if (moveChildren == true)
            {
                for (int c = 0; c < go.transform.childCount; c++)
                {
                    MoveAbout(go.transform.GetChild(c), pivot, factor);
                }
                report.Add(go.name + " 자식 " + go.transform.childCount + "개 옮김");
                continue;
            }
            MoveAbout(go.transform, pivot, factor);
            report.Add(go.name + " 옮김");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        string msg = "[맵크기] 완료 (기준점 " + pivot.ToString("F1") + ")";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: 길찾기(NavMesh) 다시 굽기, 플레이로 확인 후 Ctrl+S";
        Debug.Log(msg);
    }

    // 지형 데이터를 이 씬 전용 복사본으로 바꾸고 크기를 배율만큼
    private static void ScaleTerrain(Terrain terrain, float factor, string sceneName, List<string> report)
    {
        TerrainData data = terrain.terrainData;
        if (data == null)
        {
            return;
        }
        string suffix = "_" + sceneName;
        if (data.name.EndsWith(suffix) == false)
        {
            string path = AssetDatabase.GetAssetPath(data);
            if (string.IsNullOrEmpty(path) == true)
            {
                report.Add("경고: " + terrain.name + " 지형 데이터 경로를 못 찾아 크기를 못 바꿈");
                return;
            }
            string folder = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string newPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + data.name + suffix + ".asset");
            if (AssetDatabase.CopyAsset(path, newPath) == false)
            {
                report.Add("경고: 지형 데이터 복사 실패 " + newPath);
                return;
            }
            TerrainData copy = AssetDatabase.LoadAssetAtPath<TerrainData>(newPath);
            Undo.RecordObject(terrain, UNDO_NAME);
            terrain.terrainData = copy;
            TerrainCollider col = terrain.GetComponent<TerrainCollider>();
            if (col != null)
            {
                Undo.RecordObject(col, UNDO_NAME);
                col.terrainData = copy;
            }
            report.Add("지형 데이터 복사본 만듦: " + newPath + " (원본은 그대로)");
            data = copy;
        }

        Undo.RecordObject(data, UNDO_NAME);
        Vector3 before = data.size;
        data.size = before * factor;
        EditorUtility.SetDirty(data);
        report.Add(terrain.name + " 지형 크기 " + before.ToString("F0") + " 에서 " + data.size.ToString("F0") + " 로");
    }

    // 이미 줄인 층에서 줄기 상호작용(StemConnector)만 예전 자리에 남아 있을 때 맞춰 옮김
    // 배율은 Map 크기(원래 1), 기준점은 Spawn_DungeonStart. 줄기 모델에 더 가까워질 때만 옮겨서 두 번 눌러도 안전
    [MenuItem("Yggdrasil/줄기 상호작용 위치를 줄인 맵에 맞추기")]
    private static void FixStemConnectors()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject map = FindRootObject(scene, "Map");
        GameObject start = FindRootObject(scene, "Spawn_DungeonStart");
        if (map == null || start == null)
        {
            Debug.LogError("[줄기위치] Map 또는 Spawn_DungeonStart 를 못 찾음");
            return;
        }
        float factor = map.transform.localScale.x;
        Vector3 pivot = start.transform.position;
        StemConnector[] connectors = Object.FindObjectsByType<StemConnector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        string msg = "[줄기위치] 배율 " + factor.ToString("0.00");
        int moved = 0;
        for (int i = 0; i < connectors.Length; i++)
        {
            Transform t = connectors[i].transform;
            Vector3 candidate = pivot + (t.position - pivot) * factor;
            Transform model = NearestStemModel(scene, candidate);
            if (model == null)
            {
                msg += "\n- " + t.name + ": 줄기 모델(stem_) 못 찾음";
                continue;
            }
            float now = FlatDistance(t.position, model.position);
            float after = FlatDistance(candidate, model.position);
            if (after >= now)
            {
                msg += "\n- " + t.name + ": 이미 맞음 (모델까지 " + now.ToString("0.0") + "m)";
                continue;
            }
            Undo.RecordObject(t, UNDO_NAME);
            t.position = candidate;
            moved++;
            msg += "\n- " + t.name + ": 모델까지 " + now.ToString("0.0") + "m 에서 " + after.ToString("0.0") + "m 로 옮김";
        }
        if (moved > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
        Debug.Log(msg + "\n확인 후 Ctrl+S");
    }

    private static GameObject FindRootObject(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }
        return null;
    }

    // 이름이 stem_ 으로 시작하는 줄기 모델 중 가장 가까운 것
    private static Transform NearestStemModel(Scene scene, Vector3 pos)
    {
        GameObject stemRoot = FindRootObject(scene, "Stem");
        if (stemRoot == null)
        {
            return null;
        }
        Transform best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < stemRoot.transform.childCount; i++)
        {
            Transform c = stemRoot.transform.GetChild(i);
            if (c.name.StartsWith("stem_") == false)
            {
                continue;
            }
            float d = FlatDistance(pos, c.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = c;
            }
        }
        return best;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private static void MoveAbout(Transform t, Vector3 pivot, float factor)
    {
        Undo.RecordObject(t, UNDO_NAME);
        t.position = pivot + (t.position - pivot) * factor;
    }

    private static bool IsSkipped(string name)
    {
        for (int i = 0; i < SKIP_ROOTS.Length; i++)
        {
            if (name.StartsWith(SKIP_ROOTS[i]) == true)
            {
                return true;
            }
        }
        return false;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }
        return null;
    }
}
