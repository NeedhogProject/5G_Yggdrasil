/*
 * VillageMapReplacer.cs
 * 메뉴 Yggdrasil/마을 맵 교체 (village_background)
 * Town 씬의 Map 아래 배경을 village_background 씬의 배경으로 바꾼다
 * 기존 마을 형식 유지
 *  - 게임 오브젝트(NPC, 스폰, 포탈, 집 문, HUD 등)는 그대로 둔다
 *  - 집 문이 달린 집(HOUSE_player, house-p (1))은 지우지 않는다
 *  - 예전 Map 오브젝트에 붙어 있던 콜라이더, NavMeshModifier, 레이어(Ground)를 같은 모델의 새 오브젝트에 그대로 복사
 *  - 새 집 모델은 박스 콜라이더 + 걷기 금지 NavMeshModifier + Ground 레이어를 붙인다
 *  - 지형은 새 지형 데이터(Village Terrain)로 바꾸고, NPC/스폰/포탈 높이를 지형에 맞춘다
 *  - 조명(방향광, 점/스팟 조명)과 Global Volume 프로필도 새 마을 것으로 맞춘다
 * 실행 후 Terrain (1) 의 NavMeshSurface 에서 Bake 를 눌러야 몬스터/이동 길찾기가 새 지형에 맞는다
 * 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class VillageMapReplacer
{
    private const string TOWN_SCENE = "Assets/Scenes/Town.unity";
    private const string VILLAGE_SCENE = "Assets/Art/ModelingRigging/Environment/SceneData/village_background/village_background.unity";
    private const string VILLAGE_TERRAIN = "Assets/Art/ModelingRigging/Environment/Village/Village Terrain.asset";
    private const string MAP_NAME = "Map";
    private const string LIGHTS_NAME = "VillageLights";
    private const string GROUND_LAYER = "Ground";

    // 새 마을 씬에서 옮기지 않을 루트 이름 (Town 에 이미 있는 것)
    private static readonly string[] SKIP_ROOTS = { "Main Camera", "Directional Light", "Global Volume" };

    // 상인 모델은 NPC_Merchant 쪽이라 옮기지 않음
    private const string MERCHANT_MODEL = "상인";

    // 오브젝트 하나의 추가 컴포넌트와 레이어 정보
    private class Template
    {
        public GameObject source;   // 예전 Map 오브젝트
        public int score;           // 추가 컴포넌트 수 + 레이어 수
    }

    [MenuItem("Yggdrasil/마을 맵 교체 (village_background)")]
    private static void Replace()
    {
        bool ok = EditorUtility.DisplayDialog("마을 맵 교체",
            "Town 씬의 Map 배경을 village_background 로 바꿉니다.\n\n시작 전에 커밋해 두는 걸 추천합니다.\n진행할까요?",
            "진행", "취소");
        if (ok == false)
        {
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        TerrainData newTerrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(VILLAGE_TERRAIN);
        if (newTerrainData == null)
        {
            Debug.LogError("[마을교체] 새 지형 데이터가 없음: " + VILLAGE_TERRAIN + " (Ctrl+R 로 새로고침 했는지 확인)");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(VILLAGE_SCENE) == null)
        {
            Debug.LogError("[마을교체] 새 마을 씬이 없음: " + VILLAGE_SCENE);
            return;
        }

        Scene town = EditorSceneManager.OpenScene(TOWN_SCENE, OpenSceneMode.Single);
        GameObject map = FindRoot(town, MAP_NAME);
        if (map == null)
        {
            Debug.LogError("[마을교체] Town 씬에 Map 오브젝트가 없음");
            return;
        }

        List<string> report = new List<string>();
        int groundLayer = LayerMask.NameToLayer(GROUND_LAYER);

        // 1. 예전 Map 자식 분류 (남길 집 / 지울 것)
        List<GameObject> keepers = new List<GameObject>();
        List<GameObject> olds = new List<GameObject>();
        Terrain oldTerrain = null;
        for (int i = 0; i < map.transform.childCount; i++)
        {
            GameObject child = map.transform.GetChild(i).gameObject;
            if (IsKeeper(child) == true)
            {
                keepers.Add(child);
                continue;
            }
            olds.Add(child);
            Terrain t = child.GetComponentInChildren<Terrain>(true);
            if (t != null && oldTerrain == null)
            {
                oldTerrain = t;
            }
        }

        // 2. 모델(프리팹)별 템플릿 모으기
        Dictionary<string, Template> templates = new Dictionary<string, Template>();
        Component houseModifierTemplate = null;
        for (int i = 0; i < olds.Count; i++)
        {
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
            if (houseModifierTemplate == null && olds[i].name.StartsWith("HOUSE_") == true)
            {
                houseModifierTemplate = FindComponentByName(olds[i], "NavMeshModifier");
            }
        }

        // 3. 높이 맞출 오브젝트의 지형 위 높이 기록
        List<Transform> tracked = CollectTracked(town, keepers);
        Dictionary<Transform, float> offsets = new Dictionary<Transform, float>();
        if (oldTerrain != null)
        {
            for (int i = 0; i < tracked.Count; i++)
            {
                if (IsOnTerrain(oldTerrain, tracked[i].position) == false)
                {
                    continue;
                }
                float ground = oldTerrain.SampleHeight(tracked[i].position) + oldTerrain.transform.position.y;
                offsets[tracked[i]] = tracked[i].position.y - ground;
            }
        }

        // 4. 새 마을 씬 열고 배경 옮기기
        Scene village = EditorSceneManager.OpenScene(VILLAGE_SCENE, OpenSceneMode.Additive);
        GameObject[] roots = village.GetRootGameObjects();
        Light villageSun = null;
        Volume villageVolume = null;

        Transform lightsParent = map.transform.Find(LIGHTS_NAME);
        if (lightsParent == null)
        {
            GameObject lightsGo = new GameObject(LIGHTS_NAME);
            Undo.RegisterCreatedObjectUndo(lightsGo, "마을 맵 교체");
            lightsGo.transform.SetParent(map.transform, false);
            lightsParent = lightsGo.transform;
        }

        List<GameObject> moved = new List<GameObject>();
        Terrain newTerrain = null;
        int lightCount = 0;
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (System.Array.IndexOf(SKIP_ROOTS, go.name) >= 0)
            {
                if (go.name == "Directional Light")
                {
                    villageSun = go.GetComponent<Light>();
                }
                if (go.name == "Global Volume")
                {
                    villageVolume = go.GetComponent<Volume>();
                }
                continue;
            }
            if (go.name == MERCHANT_MODEL)
            {
                report.Add("상인 모델은 NPC_Merchant 와 겹쳐서 넣지 않음");
                continue;
            }

            SceneManager.MoveGameObjectToScene(go, town);
            Undo.RegisterCreatedObjectUndo(go, "마을 맵 교체");
            bool isLight = go.GetComponent<Light>() != null && PrefabUtility.IsPartOfPrefabInstance(go) == false;
            if (isLight == true)
            {
                go.transform.SetParent(lightsParent, true);
                lightCount++;
                continue;
            }
            go.transform.SetParent(map.transform, true);
            moved.Add(go);

            Terrain t = go.GetComponentInChildren<Terrain>(true);
            if (t != null && newTerrain == null)
            {
                newTerrain = t;
            }
        }

        // 5. 같은 모델이면 예전 컴포넌트/레이어 복사, 새 집이면 콜라이더 추가
        int copied = 0;
        int newHouses = 0;
        List<string> bare = new List<string>();
        for (int i = 0; i < moved.Count; i++)
        {
            GameObject go = moved[i];
            string key = PrefabKey(go);
            Template tp;
            if (string.IsNullOrEmpty(key) == false && templates.TryGetValue(key, out tp) == true)
            {
                copied += CopyAddedComponents(tp.source, go);
                CopyLayers(tp.source, go);
                continue;
            }
            if (IsHouseName(go.name) == true)
            {
                AddHouseCollider(go, houseModifierTemplate, groundLayer);
                newHouses++;
                continue;
            }
            bare.Add(go.name);
        }

        // 6. 지형 데이터 교체
        if (newTerrain != null)
        {
            Undo.RecordObject(newTerrain, "마을 맵 교체");
            newTerrain.terrainData = newTerrainData;
            TerrainCollider tc = newTerrain.GetComponent<TerrainCollider>();
            if (tc != null)
            {
                Undo.RecordObject(tc, "마을 맵 교체");
                tc.terrainData = newTerrainData;
            }
        }
        else
        {
            report.Add("경고: 새 마을 씬에서 지형을 못 찾음");
        }

        // 7. 조명 / 볼륨
        CopySun(town, villageSun, report);
        CopyVolume(town, villageVolume, report);

        // 8. 예전 배경 지우기
        for (int i = 0; i < olds.Count; i++)
        {
            Undo.DestroyObjectImmediate(olds[i]);
        }

        // 9. 높이 맞추기
        if (newTerrain != null)
        {
            foreach (KeyValuePair<Transform, float> pair in offsets)
            {
                Transform tr = pair.Key;
                if (tr == null)
                {
                    continue;
                }
                float ground = newTerrain.SampleHeight(tr.position) + newTerrain.transform.position.y;
                Vector3 p = tr.position;
                float before = p.y;
                p.y = ground + pair.Value;
                if (Mathf.Abs(p.y - before) < 0.01f)
                {
                    continue;
                }
                Undo.RecordObject(tr, "마을 맵 교체");
                tr.position = p;
                report.Add(tr.name + " 높이 " + before.ToString("0.00") + " 에서 " + p.y.ToString("0.00") + " 로 맞춤");
            }
        }

        // 10. 새 마을 씬 닫기 (저장 안 함)
        EditorSceneManager.CloseScene(village, true);
        EditorSceneManager.MarkSceneDirty(town);

        if (newTerrain != null)
        {
            Selection.activeGameObject = newTerrain.gameObject;
            EditorGUIUtility.PingObject(newTerrain.gameObject);
        }

        string msg = "[마을교체] 완료\n";
        msg += "옮긴 배경 " + moved.Count + "개, 조명 " + lightCount + "개\n";
        msg += "예전 컴포넌트 복사 " + copied + "개, 새 집 콜라이더 " + newHouses + "개\n";
        msg += "남긴 집: ";
        for (int i = 0; i < keepers.Count; i++)
        {
            msg += keepers[i].name + " ";
        }
        msg += "\n콜라이더 없이 넣은 것: " + string.Join(", ", bare.ToArray());
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: 선택된 Terrain (1) 의 NavMeshSurface 에서 Bake 누르고 Ctrl+S";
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

    // 집 문이나 창고가 달린 집은 남긴다
    private static bool IsKeeper(GameObject go)
    {
        MonoBehaviour[] all = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null)
            {
                continue;
            }
            string n = all[i].GetType().Name;
            if (n == "HouseDoorInteractable" || n == "StorageInteractable")
            {
                return true;
            }
        }
        return false;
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
        List<UnityEditor.SceneManagement.AddedComponent> added = PrefabUtility.GetAddedComponents(from);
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
            if (target.GetComponent(src.GetType()) != null)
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
                Undo.RecordObject(target.gameObject, "마을 맵 교체");
                target.gameObject.layer = all[i].gameObject.layer;
            }
        }
    }

    private static bool IsHouseName(string name)
    {
        if (name.StartsWith("HOUSE_") == true)
        {
            return true;
        }
        if (name.StartsWith("P_HOUSE") == true)
        {
            return true;
        }
        if (name.StartsWith("village_") == true)
        {
            return true;
        }
        return false;
    }

    // 새 집: 모델 크기에 맞춘 박스 콜라이더 + 걷기 금지 + Ground 레이어
    private static void AddHouseCollider(GameObject go, Component modifierTemplate, int groundLayer)
    {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0 && go.GetComponent<Collider>() == null)
        {
            Bounds world = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                world.Encapsulate(rends[i].bounds);
            }
            BoxCollider box = Undo.AddComponent<BoxCollider>(go);
            Vector3 lossy = go.transform.lossyScale;
            Vector3 centerLocal = go.transform.InverseTransformPoint(world.center);
            Vector3 size = world.size;
            // 회전이 있으면 월드 크기를 로컬 축으로 돌려서 근사
            Vector3 localSize = go.transform.InverseTransformVector(size);
            localSize.x = Mathf.Abs(localSize.x);
            localSize.y = Mathf.Abs(localSize.y);
            localSize.z = Mathf.Abs(localSize.z);
            if (lossy.x == 0f || lossy.y == 0f || lossy.z == 0f)
            {
                localSize = size;
            }
            box.center = centerLocal;
            box.size = localSize;
        }

        if (modifierTemplate != null && FindComponentByName(go, modifierTemplate.GetType().Name) == null)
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
                Undo.RecordObject(all[i].gameObject, "마을 맵 교체");
                all[i].gameObject.layer = groundLayer;
            }
        }
    }

    // 높이를 지형에 맞출 오브젝트 (NPC, 마을 스폰, 포탈, 남긴 집)
    private static List<Transform> CollectTracked(Scene town, List<GameObject> keepers)
    {
        List<Transform> list = new List<Transform>();
        GameObject npc = FindRoot(town, "NPC");
        if (npc != null)
        {
            for (int i = 0; i < npc.transform.childCount; i++)
            {
                list.Add(npc.transform.GetChild(i));
            }
        }
        string[] names = { "Spawn_TownCenter", "YggdrasilPortal" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = FindRoot(town, names[i]);
            if (go != null)
            {
                list.Add(go.transform);
            }
        }
        for (int i = 0; i < keepers.Count; i++)
        {
            list.Add(keepers[i].transform);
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

    // 방향광 설정을 새 마을 것으로 (예전 방향광 아래 스팟 조명은 끔)
    private static void CopySun(Scene town, Light villageSun, List<string> report)
    {
        GameObject sunGo = FindRoot(town, "Directional Light");
        if (villageSun == null || sunGo == null)
        {
            report.Add("방향광은 그대로 둠");
            return;
        }
        Light sun = sunGo.GetComponent<Light>();
        if (sun == null)
        {
            return;
        }
        Undo.RecordObject(sun, "마을 맵 교체");
        Undo.RecordObject(sunGo.transform, "마을 맵 교체");
        sun.type = villageSun.type;
        sun.color = villageSun.color;
        sun.intensity = villageSun.intensity;
        sun.shadows = villageSun.shadows;
        sun.shadowStrength = villageSun.shadowStrength;
        sun.colorTemperature = villageSun.colorTemperature;
        sun.useColorTemperature = villageSun.useColorTemperature;
        sunGo.transform.rotation = villageSun.transform.rotation;

        for (int i = 0; i < sunGo.transform.childCount; i++)
        {
            GameObject child = sunGo.transform.GetChild(i).gameObject;
            if (child.activeSelf == true)
            {
                Undo.RecordObject(child, "마을 맵 교체");
                child.SetActive(false);
                report.Add("예전 조명 " + child.name + " 끔 (새 마을 조명과 겹쳐서)");
            }
        }
    }

    // Global Volume 프로필을 새 마을 것으로
    private static void CopyVolume(Scene town, Volume villageVolume, List<string> report)
    {
        GameObject volGo = FindRoot(town, "Global Volume");
        if (villageVolume == null || volGo == null)
        {
            report.Add("Global Volume 은 그대로 둠");
            return;
        }
        Volume vol = volGo.GetComponent<Volume>();
        if (vol == null)
        {
            return;
        }
        Undo.RecordObject(vol, "마을 맵 교체");
        vol.sharedProfile = villageVolume.sharedProfile;
        report.Add("Global Volume 프로필을 " + villageVolume.sharedProfile.name + " 로 바꿈");
    }
}
