/*
 * TreeNavBlocker.cs
 * 메뉴 Yggdrasil/새 나무 막기 + 길찾기 다시 굽기 (지금 씬)
 * 새 나무 묶음(Tree_s1, Tree_s2_q, Tree_v)을 플레이어와 몬스터가 지나가지 못하게 막는다 (12.10)
 *  - 원인: 새 나무의 콜라이더와 걷기 금지 설정은 잎(높은 곳)에만 있어, 바닥은 그대로 걸을 수 있는 길로 구워졌음
 *    플레이어는 길찾기 경로를 따라 움직이므로 나무 아래를 그대로 통과함
 *  - 나무 그림 중 바닥에 닿는 것(줄기, 낮은 잎)에 나무 모양 그대로 메쉬 콜라이더를 넣음 (이미 콜라이더가 있으면 그대로)
 *  - 나무 묶음에 걷기 금지(자식까지) 가 없으면 붙임
 *  - 예전에 만든 상자 묶음(TreeBlockers) 은 지움
 *  - Map 에 걷기 금지(자식까지) 가 걸려 있어, 바닥에 깔린 납작한 그림(길, 판석 등) 자리가 구멍이 되던 것을 걸을 수 있게 표시
 *  - 끝나면 씬의 NavMeshSurface 를 모두 다시 굽기 시작함 (옛 나무를 지운 자리의 빈 구멍도 같이 사라짐)
 *  - 보이지 않는데 걷기 금지인 오브젝트(빈 구멍 원인 후보)를 Console 에 적음
 * 마을, 1층, 2층 씬마다 열고 실행, 굽기가 끝나면 Ctrl+S. 되돌리려면 TreeBlockers 를 지우고 다시 굽기
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TreeNavBlocker
{
    private const string ROOT_NAME = "TreeBlockers";
    private const int NOT_WALKABLE = 1;              // 길찾기 영역 번호 (Not Walkable)
    private const float TOUCH_GROUND = 2.0f;         // 바닥에서 이 높이 안에 닿는 그림만 막음
    private const float FOOTPRINT_RATIO = 0.7f;      // 그림 가로세로 중 막을 비율 (잎 끝은 지나가게)
    private const float MIN_SIZE = 0.6f;             // 상자 최소 가로세로
    private const float BLOCK_HEIGHT = 3f;           // (예전 상자 높이, 안 씀)
    private const float FLAT_THICKNESS = 0.6f;       // 이보다 얇고 바닥에 붙은 그림은 걸을 수 있는 바닥으로 봄

    private static readonly string[] NEW_TREE_PREFABS =
    {
        "Assets/Prefab/Tree/Tree_s1.prefab",
        "Assets/Prefab/Tree/Tree_s2_q.prefab",
        "Assets/Prefab/Tree/Tree_v.prefab"
    };

    [MenuItem("Yggdrasil/새 나무 막기 + 길찾기 다시 굽기 (지금 씬)")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        System.Type volumeType = System.Type.GetType("Unity.AI.Navigation.NavMeshModifierVolume, Unity.AI.Navigation");
        if (volumeType == null)
        {
            EditorUtility.DisplayDialog("새 나무 막기", "AI Navigation 패키지의 NavMeshModifierVolume 을 찾지 못했어요.", "확인");
            return;
        }

        // 예전 방식의 상자 묶음 지우기 (상자 대신 나무 모양 그대로 막음)
        GameObject oldRoot = GameObject.Find(ROOT_NAME);
        if (oldRoot != null)
        {
            Undo.DestroyObjectImmediate(oldRoot);
        }

        List<GameObject> newPrefabs = new List<GameObject>();
        for (int i = 0; i < NEW_TREE_PREFABS.Length; i++)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(NEW_TREE_PREFABS[i]);
            if (p != null)
            {
                newPrefabs.Add(p);
            }
        }

        // 씬의 새 나무 묶음 찾기
        List<GameObject> trees = new List<GameObject>();
        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(all[i]) == false)
            {
                continue;
            }
            GameObject src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(all[i]);
            if (src != null && newPrefabs.Contains(src) == true)
            {
                trees.Add(all[i]);
            }
        }
        if (trees.Count == 0)
        {
            EditorUtility.DisplayDialog("새 나무 막기", scene.name + " 씬에 새 나무 묶음(Tree_s1, Tree_s2_q, Tree_v)이 없어요.", "확인");
            return;
        }

        Terrain terrain = Terrain.activeTerrain;

        int nColliders = 0;
        for (int t = 0; t < trees.Count; t++)
        {
            EnsureNotWalkable(trees[t]);
            Renderer[] rends = trees[t].GetComponentsInChildren<Renderer>(false);
            for (int r = 0; r < rends.Length; r++)
            {
                MeshRenderer mr = rends[r] as MeshRenderer;
                if (mr == null || mr.enabled == false)
                {
                    continue;
                }
                Bounds b = mr.bounds;
                float fGround = GroundHeight(terrain, b.center, b.min.y);
                // 공중에 떠 있는 잎은 막지 않음 (아래로 지나갈 수 있게)
                if (b.min.y > fGround + TOUCH_GROUND)
                {
                    continue;
                }
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mr.GetComponent<Collider>() != null)
                {
                    continue;
                }
                MeshCollider mc = Undo.AddComponent<MeshCollider>(mr.gameObject);
                mc.sharedMesh = mf.sharedMesh;
                nColliders++;
            }
        }

        int nGround = FixFlatGround(terrain, newPrefabs);
        ReportInvisibleBlockers();
        EditorSceneManager.MarkSceneDirty(scene);

        bool bBaking = StartBake();
        string msg = scene.name + "\n새 나무 묶음 " + trees.Count + "개, 바닥에 닿는 나무 그림에 메쉬 콜라이더 " + nColliders + "개를 넣었어요.\n바닥에 깔린 납작한 그림 " + nGround + "개를 걸을 수 있게 했어요.\n";
        msg += bBaking == true ? "길찾기 굽기를 시작했어요. 아래 진행 막대가 끝나면 Ctrl+S 로 저장하세요." : "길찾기 굽기를 자동으로 못 했어요. NavMeshSurface 를 골라 Bake 를 누른 뒤 Ctrl+S 하세요.";
        Debug.Log("[나무 막기] " + msg.Replace("\n", " "));
        EditorUtility.DisplayDialog("새 나무 막기", msg, "확인");
    }

    // 나무 묶음에 걷기 금지(자식까지) 가 없으면 붙임
    private static void EnsureNotWalkable(GameObject _tree)
    {
        System.Type modType = System.Type.GetType("Unity.AI.Navigation.NavMeshModifier, Unity.AI.Navigation");
        if (modType == null || _tree.GetComponent(modType) != null)
        {
            return;
        }
        Component mod = Undo.AddComponent(_tree, modType);
        SetProp(mod, "overrideArea", true);
        SetProp(mod, "area", NOT_WALKABLE);
        SetProp(mod, "applyToChildren", true);
    }

    // Map 에 걷기 금지(자식까지) 가 걸려 있어 바닥에 깔린 납작한 그림(길, 판석, 풀밭 조각) 자리가 구멍이 됨
    // 지형 높이에 붙어 있고 두께가 얇은 그림은 걸을 수 있게 표시 (2층 빈 구멍 원인)
    private static int FixFlatGround(Terrain _terrain, List<GameObject> _newPrefabs)
    {
        System.Type modType = System.Type.GetType("Unity.AI.Navigation.NavMeshModifier, Unity.AI.Navigation");
        GameObject map = GameObject.Find("Map");
        if (modType == null || map == null)
        {
            return 0;
        }
        int nCount = 0;
        MeshRenderer[] rends = map.GetComponentsInChildren<MeshRenderer>(false);
        for (int i = 0; i < rends.Length; i++)
        {
            MeshRenderer mr = rends[i];
            if (mr.enabled == false || IsUnderNewTree(mr.transform, _newPrefabs) == true)
            {
                continue;
            }
            Bounds b = mr.bounds;
            float fGround = GroundHeight(_terrain, b.center, b.min.y);
            bool bFlat = b.size.y < FLAT_THICKNESS && b.max.y < fGround + FLAT_THICKNESS;
            if (bFlat == false || mr.GetComponent(modType) != null)
            {
                continue;
            }
            Component mod = Undo.AddComponent(mr.gameObject, modType);
            SetProp(mod, "overrideArea", true);
            SetProp(mod, "area", 0);
            SetProp(mod, "applyToChildren", true);
            nCount++;
        }
        return nCount;
    }

    private static bool IsUnderNewTree(Transform _t, List<GameObject> _newPrefabs)
    {
        Transform cur = _t;
        while (cur != null)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(cur.gameObject) == true)
            {
                GameObject src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(cur.gameObject);
                if (src != null && _newPrefabs.Contains(src) == true)
                {
                    return true;
                }
            }
            cur = cur.parent;
        }
        return false;
    }

    // 바닥 높이 (지형이 있으면 지형, 없으면 아래로 쏴서 찾고, 그것도 없으면 그림 바닥)
    private static float GroundHeight(Terrain _terrain, Vector3 _vPos, float _fFallback)
    {
        if (_terrain != null)
        {
            Vector3 tp = _terrain.transform.position;
            Vector3 ts = _terrain.terrainData.size;
            bool bInside = _vPos.x >= tp.x && _vPos.x <= tp.x + ts.x && _vPos.z >= tp.z && _vPos.z <= tp.z + ts.z;
            if (bInside == true)
            {
                return _terrain.SampleHeight(_vPos) + tp.y;
            }
        }
        RaycastHit hit;
        if (Physics.Raycast(new Vector3(_vPos.x, _vPos.y + 50f, _vPos.z), Vector3.down, out hit, 200f) == true)
        {
            return Mathf.Min(hit.point.y, _fFallback + TOUCH_GROUND);
        }
        return _fFallback;
    }

    private static void SetProp(Component _comp, string _sName, object _value)
    {
        PropertyInfo prop = _comp.GetType().GetProperty(_sName);
        if (prop != null && prop.CanWrite == true)
        {
            prop.SetValue(_comp, _value);
        }
    }

    // 씬의 NavMeshSurface 를 모두 굽기 시작 (에디터 굽기 관리자 사용, 굽힌 결과는 에셋으로 저장됨)
    private static bool StartBake()
    {
        System.Type surfaceType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
        System.Type managerType = System.Type.GetType("Unity.AI.Navigation.Editor.NavMeshAssetManager, Unity.AI.Navigation.Editor");
        if (surfaceType == null || managerType == null)
        {
            return false;
        }
        Object[] surfaces = Object.FindObjectsByType(surfaceType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (surfaces.Length == 0)
        {
            return false;
        }
        // instance 는 부모(ScriptableSingleton) 쪽에 있어서 FlattenHierarchy 로 찾음
        PropertyInfo instProp = managerType.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
        if (instProp == null && managerType.BaseType != null)
        {
            instProp = managerType.BaseType.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }
        object manager = instProp != null ? instProp.GetValue(null) : null;
        MethodInfo bake = managerType.GetMethod("StartBakingSurfaces", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (manager == null || bake == null)
        {
            return false;
        }
        bake.Invoke(manager, new object[] { surfaces });
        return true;
    }

    // 그림은 없는데 걷기 금지인 오브젝트 (빈 구멍 원인 후보) 를 Console 에 적음
    private static void ReportInvisibleBlockers()
    {
        System.Type modType = System.Type.GetType("Unity.AI.Navigation.NavMeshModifier, Unity.AI.Navigation");
        if (modType == null)
        {
            return;
        }
        Object[] mods = Object.FindObjectsByType(modType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int nCount = 0;
        string sList = "";
        for (int i = 0; i < mods.Length; i++)
        {
            Component c = mods[i] as Component;
            if (c == null)
            {
                continue;
            }
            object area = GetProp(c, "area");
            object over = GetProp(c, "overrideArea");
            object ignore = GetProp(c, "ignoreFromBuild");
            bool bNotWalk = over is bool && (bool)over == true && area is int && (int)area == NOT_WALKABLE;
            bool bIgnore = ignore is bool && (bool)ignore == true;
            if (bNotWalk == false || bIgnore == true)
            {
                continue;
            }
            bool bVisible = false;
            Renderer[] rends = c.GetComponentsInChildren<Renderer>(false);
            for (int r = 0; r < rends.Length; r++)
            {
                if (rends[r].enabled == true)
                {
                    bVisible = true;
                    break;
                }
            }
            if (bVisible == false)
            {
                nCount++;
                sList += c.name + " " + c.transform.position + ", ";
            }
        }
        if (nCount > 0)
        {
            Debug.LogWarning("[나무 막기] 그림 없이 걷기 금지인 오브젝트 " + nCount + "개 (빈 구멍이 남으면 이것들 확인): " + sList);
        }
    }

    private static object GetProp(Component _comp, string _sName)
    {
        PropertyInfo prop = _comp.GetType().GetProperty(_sName);
        return prop != null ? prop.GetValue(_comp) : null;
    }
}
