/*
 * Floor1MapReplacer.cs
 * 메뉴 Yggdrasil/1층 맵 교체 (stage1)
 * Floor_1 씬의 Map 아래 배경을 아트 stage1 씬의 배경으로 바꾼다
 *  - 게임 오브젝트(스폰 포인트, 줄기, 포탈, 시작 위치, Canvas 등)는 그대로 둔다
 *  - Map 의 Terrain 오브젝트는 남기고(NavMeshSurface 유지) 지형 설정만 stage1 것으로 복사
 *  - 예전 배경(소품, 조명, Collider 묶음)은 지우고 stage1 의 소품, 조명, 파티클, Global Volume 을 Map 아래로 옮긴다
 *  - 같은 모델이면 예전에 붙어 있던 콜라이더, NavMeshModifier, 레이어를 그대로 복사
 *  - 처음 보는 바위, 나무, 울타리는 Ground 레이어 + 걷기 금지 NavMeshModifier + 박스 콜라이더를 붙인다
 *  - 스폰 포인트, 줄기, 포탈, 시작 위치 높이를 새 지형에 맞춘다
 * 실행 후 Terrain 의 NavMeshSurface 에서 Bake 를 눌러야 이동/몬스터 길찾기가 새 맵에 맞는다
 * 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Floor1MapReplacer
{
    private const string FLOOR_SCENE = "Assets/Scenes/Floor_1.unity";
    private const string STAGE_SCENE = "Assets/Art/ModelingRigging/Environment/SceneData/stage1/stage1.unity";
    private const string MAP_NAME = "Map";
    private const string TERRAIN_NAME = "Terrain";
    private const string GROUND_LAYER = "Ground";
    private const string UNDO_NAME = "1층 맵 교체";

    // stage1 에서 옮기지 않을 루트 (Floor_1 에 이미 있는 것)
    private static readonly string[] SKIP_ROOTS = { "Main Camera", "Directional Light" };

    // 걷기 금지로 만들 소품 이름 앞부분
    private static readonly string[] OBSTACLE_PREFIX = { "rock", "stone", "tree", "fence", "base-s1", "Cylinder" };

    // 높이를 지형에 맞출 루트 (자식까지)
    private static readonly string[] TRACK_ROOTS = { "SpawnPoints", "Stems", "Spawn_DungeonStart", "YggdrasilPortal" };

    private class Template
    {
        public GameObject source;   // 예전 Map 오브젝트
        public int score;           // 추가 컴포넌트 수 + Ground 레이어 수
    }

    [MenuItem("Yggdrasil/1층 맵 교체 (stage1)")]
    private static void Replace()
    {
        bool ok = EditorUtility.DisplayDialog("1층 맵 교체",
            "Floor_1 씬의 Map 배경을 stage1 로 바꿉니다.\n\n시작 전에 커밋해 두는 걸 추천합니다.\n진행할까요?",
            "진행", "취소");
        if (ok == false)
        {
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(STAGE_SCENE) == null)
        {
            Debug.LogError("[1층교체] stage1 씬이 없음: " + STAGE_SCENE + " (Ctrl+R 로 새로고침 했는지 확인)");
            return;
        }

        Scene floor = EditorSceneManager.OpenScene(FLOOR_SCENE, OpenSceneMode.Single);
        GameObject map = FindRoot(floor, MAP_NAME);
        if (map == null)
        {
            Debug.LogError("[1층교체] Floor_1 씬에 Map 오브젝트가 없음");
            return;
        }

        List<string> report = new List<string>();
        int groundLayer = LayerMask.NameToLayer(GROUND_LAYER);

        // 1. 예전 Map 자식 분류 (Terrain 은 남김)
        Terrain floorTerrain = null;
        List<GameObject> olds = new List<GameObject>();
        for (int i = 0; i < map.transform.childCount; i++)
        {
            GameObject child = map.transform.GetChild(i).gameObject;
            Terrain t = child.GetComponent<Terrain>();
            if (t != null && child.name == TERRAIN_NAME && floorTerrain == null)
            {
                floorTerrain = t;
                continue;
            }
            olds.Add(child);
        }
        if (floorTerrain == null)
        {
            Debug.LogError("[1층교체] Map 아래 Terrain 을 못 찾음");
            return;
        }

        // 2. 예전 모델별 템플릿, 걷기 금지 NavMeshModifier 템플릿
        Dictionary<string, Template> templates = new Dictionary<string, Template>();
        Component modifierTemplate = null;
        for (int i = 0; i < olds.Count; i++)
        {
            Component mod = FindBlockingModifier(olds[i]);
            if (modifierTemplate == null && mod != null)
            {
                modifierTemplate = mod;
            }
            string key = PrefabKey(olds[i]);
            if (string.IsNullOrEmpty(key) == true)
            {
                continue;
            }
            int score = CountAdded(olds[i]) + CountGroundLayers(olds[i], groundLayer);
            Template tp;
            if (templates.TryGetValue(key, out tp) == false || score > tp.score)
            {
                tp = new Template();
                tp.source = olds[i];
                tp.score = score;
                templates[key] = tp;
            }
        }
        if (modifierTemplate == null)
        {
            report.Add("경고: 예전 맵에서 걷기 금지 NavMeshModifier 를 못 찾음 (새 소품은 Ground 레이어와 콜라이더만 붙임)");
        }

        // 3. 높이 맞출 오브젝트의 예전 지형 위 높이 기록
        List<Transform> tracked = CollectTracked(floor);
        Dictionary<Transform, float> offsets = new Dictionary<Transform, float>();
        for (int i = 0; i < tracked.Count; i++)
        {
            if (IsOnTerrain(floorTerrain, tracked[i].position) == false)
            {
                continue;
            }
            float ground = floorTerrain.SampleHeight(tracked[i].position) + floorTerrain.transform.position.y;
            offsets[tracked[i]] = tracked[i].position.y - ground;
        }

        // 4. stage1 씬 열기
        Scene stage = EditorSceneManager.OpenScene(STAGE_SCENE, OpenSceneMode.Additive);
        GameObject[] roots = stage.GetRootGameObjects();
        Light stageSun = null;
        Terrain stageTerrain = null;
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == "Directional Light")
            {
                stageSun = roots[i].GetComponent<Light>();
            }
            Terrain t = roots[i].GetComponent<Terrain>();
            if (t != null && stageTerrain == null)
            {
                stageTerrain = t;
            }
        }
        if (stageTerrain == null)
        {
            EditorSceneManager.CloseScene(stage, true);
            Debug.LogError("[1층교체] stage1 씬에서 Terrain 을 못 찾음");
            return;
        }

        // 5. 지형 설정 복사 (Floor_1 Terrain 오브젝트는 그대로 두고 내용만)
        CopyTerrain(stageTerrain, floorTerrain);

        // stage1 Terrain 자식(Global Volume 등)은 Map 으로 꺼낸다
        List<GameObject> moved = new List<GameObject>();
        List<Transform> terrainKids = new List<Transform>();
        for (int i = 0; i < stageTerrain.transform.childCount; i++)
        {
            terrainKids.Add(stageTerrain.transform.GetChild(i));
        }
        for (int i = 0; i < terrainKids.Count; i++)
        {
            terrainKids[i].SetParent(null, true);
            SceneManager.MoveGameObjectToScene(terrainKids[i].gameObject, floor);
            Undo.RegisterCreatedObjectUndo(terrainKids[i].gameObject, UNDO_NAME);
            terrainKids[i].SetParent(map.transform, true);
            report.Add(terrainKids[i].name + " 을 Map 아래로 옮김");
        }

        // 6. 나머지 배경 옮기기
        int lightCount = 0;
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == stageTerrain.gameObject)
            {
                continue;
            }
            if (System.Array.IndexOf(SKIP_ROOTS, go.name) >= 0)
            {
                continue;
            }
            SceneManager.MoveGameObjectToScene(go, floor);
            Undo.RegisterCreatedObjectUndo(go, UNDO_NAME);
            go.transform.SetParent(map.transform, true);
            if (go.GetComponent<Light>() != null)
            {
                lightCount++;
                continue;
            }
            moved.Add(go);
        }

        // 7. 콜라이더, 걷기 금지, 레이어
        int copied = 0;
        int blocked = 0;
        List<string> bare = new List<string>();
        for (int i = 0; i < moved.Count; i++)
        {
            GameObject go = moved[i];
            string key = PrefabKey(go);
            Template tp;
            if (string.IsNullOrEmpty(key) == false && templates.TryGetValue(key, out tp) == true && tp.score > 0)
            {
                copied += CopyAddedComponents(tp.source, go);
                CopyLayers(tp.source, go);
                continue;
            }
            if (IsObstacle(go.name) == true)
            {
                MakeObstacle(go, modifierTemplate, groundLayer);
                blocked++;
                continue;
            }
            bare.Add(go.name);
        }

        // 8. 방향광
        CopySun(floor, stageSun, report);

        // 9. 예전 배경 지우기
        for (int i = 0; i < olds.Count; i++)
        {
            Undo.DestroyObjectImmediate(olds[i]);
        }

        // 10. 높이 맞추기
        foreach (KeyValuePair<Transform, float> pair in offsets)
        {
            Transform tr = pair.Key;
            if (tr == null)
            {
                continue;
            }
            float ground = floorTerrain.SampleHeight(tr.position) + floorTerrain.transform.position.y;
            Vector3 p = tr.position;
            float before = p.y;
            p.y = ground + pair.Value;
            if (Mathf.Abs(p.y - before) < 0.01f)
            {
                continue;
            }
            Undo.RecordObject(tr, UNDO_NAME);
            tr.position = p;
            report.Add(tr.name + " 높이 " + before.ToString("0.00") + " 에서 " + p.y.ToString("0.00") + " 로 맞춤");
        }

        // 11. stage1 씬 닫기 (저장 안 함)
        EditorSceneManager.CloseScene(stage, true);
        EditorSceneManager.MarkSceneDirty(floor);
        Selection.activeGameObject = floorTerrain.gameObject;
        EditorGUIUtility.PingObject(floorTerrain.gameObject);

        string msg = "[1층교체] 완료\n";
        msg += "옮긴 배경 " + moved.Count + "개, 조명 " + lightCount + "개, 지운 예전 배경 " + olds.Count + "개\n";
        msg += "예전 컴포넌트 복사 " + copied + "개, 새로 걷기 금지 처리한 소품 " + blocked + "개\n";
        msg += "그대로 넣은 것(풀, 이펙트 등): " + string.Join(", ", bare.ToArray());
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: 선택된 Terrain 의 NavMeshSurface 에서 Bake, 그다음 Yggdrasil/스폰 포인트 맵에 고르게 다시 깔기, Ctrl+S";
        Debug.Log(msg);
    }

    // 씬 루트에서 이름으로 찾기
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

    // 지형 컴포넌트와 위치를 통째로 복사
    private static void CopyTerrain(Terrain from, Terrain to)
    {
        Undo.RecordObject(to, UNDO_NAME);
        Undo.RecordObject(to.transform, UNDO_NAME);
        EditorUtility.CopySerialized(from, to);
        to.transform.position = from.transform.position;
        to.transform.rotation = from.transform.rotation;
        to.transform.localScale = from.transform.localScale;

        TerrainCollider fromCol = from.GetComponent<TerrainCollider>();
        TerrainCollider toCol = to.GetComponent<TerrainCollider>();
        if (toCol == null)
        {
            toCol = Undo.AddComponent<TerrainCollider>(to.gameObject);
        }
        Undo.RecordObject(toCol, UNDO_NAME);
        if (fromCol != null)
        {
            EditorUtility.CopySerialized(fromCol, toCol);
        }
        toCol.terrainData = to.terrainData;
    }

    // 이름으로 컴포넌트 찾기 (패키지 타입 직접 참조 안 하려고)
    private static Component FindComponentByName(GameObject go, string typeName)
    {
        Component[] all = go.GetComponentsInChildren<Component>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].GetType().Name == typeName)
            {
                return all[i];
            }
        }
        return null;
    }

    // 걷기 금지(영역 덮어쓰기)로 설정된 NavMeshModifier 찾기
    private static Component FindBlockingModifier(GameObject go)
    {
        Component[] all = go.GetComponentsInChildren<Component>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].GetType().Name != "NavMeshModifier")
            {
                continue;
            }
            SerializedObject so = new SerializedObject(all[i]);
            SerializedProperty ovr = so.FindProperty("m_OverrideArea");
            SerializedProperty area = so.FindProperty("m_Area");
            if (ovr != null && area != null && ovr.boolValue == true && area.intValue == 1)
            {
                return all[i];
            }
        }
        return null;
    }

    // 프리팹 원본 경로 (같은 모델 판별용)
    private static string PrefabKey(GameObject go)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(go) == false)
        {
            return null;
        }
        Object src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
        if (src == null)
        {
            return null;
        }
        return AssetDatabase.GetAssetPath(src);
    }

    // 씬에서 추가로 붙인 컴포넌트 수
    private static int CountAdded(GameObject go)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(go) == false)
        {
            return 0;
        }
        return PrefabUtility.GetAddedComponents(go).Count;
    }

    // Ground 레이어인 자식 수
    private static int CountGroundLayers(GameObject go, int groundLayer)
    {
        int count = 0;
        Transform[] all = go.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].gameObject.layer == groundLayer)
            {
                count++;
            }
        }
        return count;
    }

    // 루트 기준 상대 경로
    private static string RelativePath(Transform root, Transform t)
    {
        string path = "";
        Transform cur = t;
        while (cur != null && cur != root)
        {
            if (path.Length == 0)
            {
                path = cur.name;
            }
            else
            {
                path = cur.name + "/" + path;
            }
            cur = cur.parent;
        }
        return path;
    }

    private static Transform FindByPath(Transform root, string path)
    {
        if (path.Length == 0)
        {
            return root;
        }
        return root.Find(path);
    }

    // 예전 오브젝트에 추가로 붙어 있던 컴포넌트를 같은 위치에 복사
    private static int CopyAddedComponents(GameObject from, GameObject to)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(from) == false)
        {
            return 0;
        }
        int count = 0;
        List<AddedComponent> added = PrefabUtility.GetAddedComponents(from);
        for (int i = 0; i < added.Count; i++)
        {
            Component src = added[i].instanceComponent;
            if (src == null)
            {
                continue;
            }
            string path = RelativePath(from.transform, src.transform);
            Transform target = FindByPath(to.transform, path);
            if (target == null)
            {
                continue;
            }
            // 콜라이더는 같은 종류가 여러 개일 수 있어서 개수 비교 없이 복사, 그 외는 중복 방지
            if ((src is Collider) == false && target.GetComponent(src.GetType()) != null)
            {
                continue;
            }
            if (ComponentUtility.CopyComponent(src) == false)
            {
                continue;
            }
            if (ComponentUtility.PasteComponentAsNew(target.gameObject) == true)
            {
                count++;
            }
        }
        return count;
    }

    // 예전 오브젝트의 레이어를 같은 경로 자식에 복사
    private static void CopyLayers(GameObject from, GameObject to)
    {
        Transform[] all = from.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            string path = RelativePath(from.transform, all[i]);
            Transform target = FindByPath(to.transform, path);
            if (target == null)
            {
                continue;
            }
            if (target.gameObject.layer != all[i].gameObject.layer)
            {
                Undo.RecordObject(target.gameObject, UNDO_NAME);
                target.gameObject.layer = all[i].gameObject.layer;
            }
        }
    }

    private static bool IsObstacle(string name)
    {
        for (int i = 0; i < OBSTACLE_PREFIX.Length; i++)
        {
            if (name.StartsWith(OBSTACLE_PREFIX[i]) == true)
            {
                return true;
            }
        }
        return false;
    }

    // 새 소품: Ground 레이어 + 걷기 금지 + 모델에 맞춘 박스 콜라이더
    private static void MakeObstacle(GameObject go, Component modifierTemplate, int groundLayer)
    {
        if (go.GetComponentInChildren<Collider>(true) == null)
        {
            Bounds local;
            if (LocalMeshBounds(go.transform, out local) == true)
            {
                BoxCollider box = Undo.AddComponent<BoxCollider>(go);
                box.center = local.center;
                box.size = local.size;
            }
        }

        if (modifierTemplate != null && FindComponentByName(go, "NavMeshModifier") == null)
        {
            if (ComponentUtility.CopyComponent(modifierTemplate) == true)
            {
                ComponentUtility.PasteComponentAsNew(go);
            }
        }

        if (groundLayer >= 0)
        {
            Transform[] all = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Undo.RecordObject(all[i].gameObject, UNDO_NAME);
                all[i].gameObject.layer = groundLayer;
            }
        }
    }

    // 루트 로컬 좌표 기준 메쉬 범위
    private static bool LocalMeshBounds(Transform root, out Bounds result)
    {
        result = new Bounds();
        bool has = false;
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            Mesh mesh = filters[i].sharedMesh;
            if (mesh == null)
            {
                continue;
            }
            Bounds b = mesh.bounds;
            Vector3 min = b.min;
            Vector3 max = b.max;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3(
                    (c & 1) == 0 ? min.x : max.x,
                    (c & 2) == 0 ? min.y : max.y,
                    (c & 4) == 0 ? min.z : max.z);
                Vector3 world = filters[i].transform.TransformPoint(corner);
                Vector3 local = root.InverseTransformPoint(world);
                if (has == false)
                {
                    result = new Bounds(local, Vector3.zero);
                    has = true;
                }
                else
                {
                    result.Encapsulate(local);
                }
            }
        }
        return has;
    }

    // 높이를 지형에 맞출 오브젝트 (자식이 있으면 자식 단위)
    private static List<Transform> CollectTracked(Scene scene)
    {
        List<Transform> list = new List<Transform>();
        for (int i = 0; i < TRACK_ROOTS.Length; i++)
        {
            GameObject go = FindRoot(scene, TRACK_ROOTS[i]);
            if (go == null)
            {
                continue;
            }
            if (go.transform.childCount == 0 || TRACK_ROOTS[i] == "YggdrasilPortal")
            {
                list.Add(go.transform);
                continue;
            }
            for (int c = 0; c < go.transform.childCount; c++)
            {
                list.Add(go.transform.GetChild(c));
            }
        }
        return list;
    }

    // 지형 범위 안인지
    private static bool IsOnTerrain(Terrain terrain, Vector3 pos)
    {
        Vector3 origin = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        if (pos.x < origin.x || pos.x > origin.x + size.x)
        {
            return false;
        }
        if (pos.z < origin.z || pos.z > origin.z + size.z)
        {
            return false;
        }
        return true;
    }

    // 방향광 설정을 stage1 것으로
    private static void CopySun(Scene scene, Light stageSun, List<string> report)
    {
        GameObject sunGo = FindRoot(scene, "Directional Light");
        if (stageSun == null || sunGo == null)
        {
            report.Add("방향광은 그대로 둠");
            return;
        }
        Light sun = sunGo.GetComponent<Light>();
        if (sun == null)
        {
            return;
        }
        Undo.RecordObject(sun, UNDO_NAME);
        Undo.RecordObject(sunGo.transform, UNDO_NAME);
        sun.type = stageSun.type;
        sun.color = stageSun.color;
        sun.intensity = stageSun.intensity;
        sun.shadows = stageSun.shadows;
        sun.shadowStrength = stageSun.shadowStrength;
        sun.colorTemperature = stageSun.colorTemperature;
        sun.useColorTemperature = stageSun.useColorTemperature;
        sunGo.transform.rotation = stageSun.transform.rotation;
    }
}
