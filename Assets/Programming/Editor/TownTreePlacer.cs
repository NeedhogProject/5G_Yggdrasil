/*
 * TownTreePlacer.cs
 * 메뉴 Yggdrasil/마을에 새 나무 넣기 (Tree_v)
 * 모델러가 만든 마을 숲 묶음(Tree_v)을 마을 씬에 그대로 놓는다
 *  - Tree_v 는 마을 원점 기준으로 만들어진 묶음이라 프리팹에 저장된 자리, 방향, 크기 그대로 놓는다
 *  - 이미 놓여 있으면 새로 만들지 않고 선택만 한다
 *  - 옛 나무, 덤불은 건드리지 않는다
 *  - 놓은 뒤 Scene 화면을 숲 쪽으로 맞추고, 숲 범위를 Console 에 적는다
 * Town 씬을 열고 실행한 뒤 Ctrl+S. 되돌리려면 Ctrl+Z
 * 메뉴 Yggdrasil/1층 2층에 새 나무 넣기 (Tree_s1, Tree_s2_q): 1층에 Tree_s1, 2층에 Tree_s2_q 를 Map 아래에 저장된 값 그대로 넣고 저장 (12.10)
 * 메뉴 Yggdrasil/옛 나무 지우기 (마을, 1층, 2층): tree 로 시작하는 옛 나무(새 나무 묶음 제외), 마을 큰 숲 b, NewTrees 를 지우고 저장 (12.10)
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TownTreePlacer
{
    private const string TREE_PREFAB = "Assets/Prefab/Tree/Tree_v.prefab";
    private const string UNDO_NAME = "마을에 새 나무 넣기";

    [MenuItem("Yggdrasil/마을에 새 나무 넣기 (Tree_v)")]
    private static void Place()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Town")
        {
            EditorUtility.DisplayDialog("마을에 새 나무 넣기", "마을(Town) 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TREE_PREFAB);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("마을에 새 나무 넣기", TREE_PREFAB + " 를 찾지 못했습니다.", "확인");
            return;
        }

        // 이미 있으면 다시 만들지 않음
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(roots[i]) == prefab)
            {
                Selection.activeGameObject = roots[i];
                SceneView.FrameLastActiveSceneView();
                EditorUtility.DisplayDialog("마을에 새 나무 넣기", "이미 마을에 있습니다. 선택해 두었어요.", "확인");
                return;
            }
        }

        GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        // 프리팹에 저장된 자리, 방향, 크기 그대로
        tree.transform.localPosition = prefab.transform.localPosition;
        tree.transform.localRotation = prefab.transform.localRotation;
        tree.transform.localScale = prefab.transform.localScale;
        Undo.RegisterCreatedObjectUndo(tree, UNDO_NAME);
        EditorSceneManager.MarkSceneDirty(scene);

        Bounds b = new Bounds(tree.transform.position, Vector3.zero);
        Renderer[] rends = tree.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (i == 0)
            {
                b = rends[i].bounds;
            }
            else
            {
                b.Encapsulate(rends[i].bounds);
            }
        }
        Debug.Log("[마을 나무] Tree_v 를 놓음. 그림 범위 가운데 " + b.center + ", 크기 " + b.size + ". 위치나 크기가 마을과 안 맞으면 Tree_v 를 골라 직접 옮기세요. Ctrl+S 로 저장");

        Selection.activeGameObject = tree;
        SceneView.FrameLastActiveSceneView();
    }

    // 1층, 2층 씬을 차례로 열어 새 나무 묶음을 넣고 저장 (12.10)
    [MenuItem("Yggdrasil/1층 2층에 새 나무 넣기 (Tree_s1, Tree_s2_q)")]
    private static void PlaceFloors()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        string sResult = "";
        sResult += PlaceInScene("Assets/Scenes/Floor_1.unity", "Assets/Prefab/Tree/Tree_s1.prefab") + "\n";
        sResult += PlaceInScene("Assets/Scenes/Floor_2.unity", "Assets/Prefab/Tree/Tree_s2_q.prefab") + "\n";
        EditorUtility.DisplayDialog("1층 2층에 새 나무 넣기", sResult + "\n자세한 범위는 Console 에 있습니다.\n위치나 크기가 맵과 안 맞으면 알려 주세요.", "확인");
    }

    // 씬을 열고 Map 아래에 프리팹을 저장된 자리, 방향, 크기 그대로 넣음
    // 위험: 2층은 맵 전체를 줄이고 옮겨 두었으므로(FloorMapScaler) 맵 아래에 넣어야 같은 비율로 맞음
    private static string PlaceInScene(string _sScene, string _sPrefab)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_sPrefab);
        if (prefab == null)
        {
            return System.IO.Path.GetFileNameWithoutExtension(_sPrefab) + " 프리팹 없음";
        }
        Scene scene = EditorSceneManager.OpenScene(_sScene, OpenSceneMode.Single);
        GameObject map = GameObject.Find("Map");

        // 이미 넣었으면 건너뜀
        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(all[i]) == true && PrefabUtility.GetCorrespondingObjectFromSource(all[i]) == prefab)
            {
                return scene.name + ": 이미 있음";
            }
        }

        GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        if (map != null)
        {
            tree.transform.SetParent(map.transform, false);
        }
        tree.transform.localPosition = prefab.transform.localPosition;
        tree.transform.localRotation = prefab.transform.localRotation;
        tree.transform.localScale = prefab.transform.localScale;

        Bounds b = new Bounds(tree.transform.position, Vector3.zero);
        Renderer[] rends = tree.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (i == 0)
            {
                b = rends[i].bounds;
            }
            else
            {
                b.Encapsulate(rends[i].bounds);
            }
        }
        Debug.Log("[층 나무] " + scene.name + " 에 " + prefab.name + " 놓음 (부모 " + (map != null ? "Map" : "없음") + "). 그림 범위 가운데 " + b.center + ", 크기 " + b.size);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.name + ": " + prefab.name + " 넣고 저장";
    }

    // 새 나무 묶음 (지우지 않을 것)
    private static readonly string[] NEW_TREE_PREFABS =
    {
        "Assets/Prefab/Tree/Tree_s1.prefab",
        "Assets/Prefab/Tree/Tree_s2_q.prefab",
        "Assets/Prefab/Tree/Tree_v.prefab"
    };
    private static readonly string[] OLD_TREE_SCENES =
    {
        "Assets/Scenes/Town.unity",
        "Assets/Scenes/Floor_1.unity",
        "Assets/Scenes/Floor_2.unity"
    };

    // 마을, 1층, 2층의 옛 나무를 지우고 저장 (12.10)
    // 옛 나무: 이름이 tree 로 시작하는 오브젝트(새 나무 묶음과 그 안은 제외), 마을 바깥 큰 숲 b, 나무 모델 교체 창이 만든 NewTrees
    [MenuItem("Yggdrasil/옛 나무 지우기 (마을, 1층, 2층)")]
    private static void DeleteOldTrees()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        if (EditorUtility.DisplayDialog("옛 나무 지우기", "마을, 1층, 2층 씬의 옛 나무를 지우고 저장합니다.\n새 나무(Tree_s1, Tree_s2_q, Tree_v)는 남깁니다.\n되돌리려면 GitHub Desktop 에서 씬 파일을 되돌리세요.\n계속할까요?", "지우기", "취소") == false)
        {
            return;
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

        string sResult = "";
        for (int s = 0; s < OLD_TREE_SCENES.Length; s++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OLD_TREE_SCENES[s]) == null)
            {
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(OLD_TREE_SCENES[s], OpenSceneMode.Single);
            List<GameObject> targets = new List<GameObject>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                CollectOldTrees(roots[i].transform, newPrefabs, scene.name == "Town", targets);
            }
            string sNames = "";
            int nHidden = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] == null)
                {
                    continue;
                }
                sNames += targets[i].name + ", ";
                // 위험: 다른 프리팹 안에 들어 있는 오브젝트는 지울 수 없어 끄기만 함
                bool bInsideOther = PrefabUtility.IsPartOfPrefabInstance(targets[i]) == true && PrefabUtility.IsOutermostPrefabInstanceRoot(targets[i]) == false;
                if (bInsideOther == true)
                {
                    targets[i].SetActive(false);
                    nHidden++;
                }
                else
                {
                    Object.DestroyImmediate(targets[i]);
                }
            }
            if (nHidden > 0)
            {
                sNames += "(이 중 " + nHidden + "개는 다른 프리팹 안이라 끄기만 함)";
            }
            Debug.Log("[옛 나무 지우기] " + scene.name + " " + targets.Count + "개: " + sNames);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            sResult += scene.name + ": " + targets.Count + "개 지움\n";
        }
        EditorUtility.DisplayDialog("옛 나무 지우기", sResult + "\n지운 이름은 Console 에 있습니다.\n나무가 길을 막던 자리가 열렸으니 각 층 길찾기(NavMesh)를 다시 구워 주세요.", "확인");
    }

    private static void CollectOldTrees(Transform _t, List<GameObject> _newPrefabs, bool _bTown, List<GameObject> _out)
    {
        // 새 나무 묶음과 그 안은 통째로 건너뜀
        GameObject src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(_t.gameObject);
        if (PrefabUtility.IsAnyPrefabInstanceRoot(_t.gameObject) == true && src != null && _newPrefabs.Contains(src) == true)
        {
            return;
        }
        string sName = _t.name.ToLower();
        // Trees 같은 묶음 부모는 안으로 들어가서 하나씩 봄
        bool bGroup = sName.StartsWith("trees") == true;
        bool bOld = bGroup == false && (sName.StartsWith("tree") == true || sName == "newtrees" || (_bTown == true && sName == "b"));
        if (bOld == true)
        {
            _out.Add(_t.gameObject);
            return;
        }
        for (int i = 0; i < _t.childCount; i++)
        {
            CollectOldTrees(_t.GetChild(i), _newPrefabs, _bTown, _out);
        }
    }
}
