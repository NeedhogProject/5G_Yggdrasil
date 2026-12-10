/*
 * TreeModelSwapper.cs
 * 메뉴 Yggdrasil/나무 모델 교체 (창)
 * 지금 열린 씬의 옛 나무를 새 나무 모델로 바꾼다
 *  - 옛 나무: 이름이 tree 로 시작하고 그림(Renderer)이 있는 오브젝트 (새 나무, 게임 오브젝트는 제외)
 *  - 옛 나무의 그림만 끄고 콜라이더, 길찾기 설정은 그대로 둔다 (길찾기 다시 굽기 필요 없음)
 *  - 새 나무를 옛 나무 자리에 놓고 높이를 옛 나무와 같게 맞춘다. 새 나무의 콜라이더는 끈다
 *  - 새 나무 프리팹이 여러 그루 묶음이면 그 안의 한 그루를 본으로 쓴다
 *  - 층마다 기본 새 나무: 1층 Tree_s1, 2층 Tree_s2_q, 마을 Tree_v (창에서 바꿀 수 있음)
 *  - 되돌리기 버튼: 새 나무를 지우고 옛 나무 그림을 다시 켬
 * 실행 후 Ctrl+S, 바로 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TreeModelSwapper : EditorWindow
{
    private const string TREE_DIR = "Assets/Prefab/Tree/";
    private const string NEW_ROOT_NAME = "NewTrees";     // 새 나무를 모아 둘 부모
    private const string UNDO_NAME = "나무 모델 교체";

    private GameObject _newTree = null;
    private bool _bMatchHeight = true;
    private float _fExtraScale = 1f;
    private List<GameObject> _oldTrees = new List<GameObject>();
    private Vector2 _vScroll = Vector2.zero;

    [MenuItem("Yggdrasil/나무 모델 교체 (창)")]
    private static void Open()
    {
        TreeModelSwapper win = GetWindow<TreeModelSwapper>("나무 모델 교체");
        win.minSize = new Vector2(380f, 360f);
        win.PickDefault();
        win.FindOldTrees();
    }

    private void OnFocus()
    {
        if (_newTree == null)
        {
            PickDefault();
        }
    }

    // 씬 이름으로 기본 새 나무 고르기
    private void PickDefault()
    {
        string sScene = SceneManager.GetActiveScene().name;
        string sFile = "";
        if (sScene == "Floor_1")
        {
            sFile = "Tree_s1.prefab";
        }
        else if (sScene == "Floor_2")
        {
            sFile = "Tree_s2_q.prefab";
        }
        else if (sScene == "Town")
        {
            sFile = "Tree_v.prefab";
        }
        if (sFile != "")
        {
            _newTree = AssetDatabase.LoadAssetAtPath<GameObject>(TREE_DIR + sFile);
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("지금 씬: " + SceneManager.GetActiveScene().name, EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("옛 나무의 그림만 끄고 그 자리에 새 나무를 놓습니다.\n콜라이더와 길찾기는 옛 나무 것을 그대로 써서 다시 굽지 않아도 됩니다.\n다 되면 Ctrl+S 로 저장하세요.", MessageType.Info);

        _newTree = (GameObject)EditorGUILayout.ObjectField("새 나무 프리팹", _newTree, typeof(GameObject), false);
        _bMatchHeight = EditorGUILayout.Toggle("옛 나무 높이에 맞추기", _bMatchHeight);
        _fExtraScale = EditorGUILayout.Slider("크기 더 곱하기", _fExtraScale, 0.3f, 3f);

        EditorGUILayout.Space(4f);
        if (GUILayout.Button("옛 나무 다시 찾기", GUILayout.Height(24f)) == true)
        {
            FindOldTrees();
        }
        EditorGUILayout.LabelField("찾은 옛 나무: " + _oldTrees.Count + "그루");

        _vScroll = EditorGUILayout.BeginScrollView(_vScroll, GUILayout.Height(120f));
        for (int i = 0; i < _oldTrees.Count; i++)
        {
            if (_oldTrees[i] != null)
            {
                EditorGUILayout.ObjectField(_oldTrees[i], typeof(GameObject), true);
            }
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(4f);
        GUI.enabled = (_newTree != null && _oldTrees.Count > 0);
        if (GUILayout.Button("새 나무로 교체", GUILayout.Height(30f)) == true)
        {
            Swap();
            GUIUtility.ExitGUI();
        }
        GUI.enabled = true;
        if (GUILayout.Button("되돌리기 (새 나무 지우고 옛 나무 켜기)", GUILayout.Height(24f)) == true)
        {
            Revert();
            GUIUtility.ExitGUI();
        }
    }

    // 이름이 tree 로 시작하고 그림이 있는 가장 바깥 오브젝트들
    private void FindOldTrees()
    {
        _oldTrees.Clear();
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == NEW_ROOT_NAME)
            {
                continue;
            }
            CollectTrees(roots[i].transform);
        }
        Repaint();
    }

    private void CollectTrees(Transform _t)
    {
        string sName = _t.name.ToLower();
        // Trees 같은 묶음 부모는 안으로 들어감
        if (sName.StartsWith("trees") == false && sName.StartsWith("tree") == true && _t.GetComponentInChildren<Renderer>(true) != null)
        {
            _oldTrees.Add(_t.gameObject);
            return;     // 안쪽은 같은 나무의 부품
        }
        for (int i = 0; i < _t.childCount; i++)
        {
            CollectTrees(_t.GetChild(i));
        }
    }

    // 그림 범위 (파티클 제외)
    private static bool GetBounds(GameObject _obj, bool _bOnlyEnabled, out Bounds _bounds)
    {
        _bounds = new Bounds();
        bool bHas = false;
        Renderer[] rends = _obj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] is ParticleSystemRenderer)
            {
                continue;
            }
            if (_bOnlyEnabled == true && rends[i].enabled == false)
            {
                continue;
            }
            if (bHas == false)
            {
                _bounds = rends[i].bounds;
                bHas = true;
            }
            else
            {
                _bounds.Encapsulate(rends[i].bounds);
            }
        }
        return bHas;
    }

    // 묶음이면 안의 한 그루를 본으로 쓸 오브젝트를 만듦 (호출한 쪽에서 지움)
    private GameObject MakeTemplate()
    {
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(_newTree);
        int nTreeChildren = 0;
        Transform first = null;
        for (int i = 0; i < inst.transform.childCount; i++)
        {
            Transform c = inst.transform.GetChild(i);
            if (c.name.ToLower().StartsWith("tree") == true && c.GetComponentInChildren<Renderer>(true) != null)
            {
                nTreeChildren++;
                if (first == null)
                {
                    first = c;
                }
            }
        }
        if (nTreeChildren < 3)
        {
            return inst;
        }

        // 여러 그루 묶음: 첫 그루만 떼어 냄
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        first.SetParent(null, true);
        Object.DestroyImmediate(inst);
        first.name = _newTree.name + "_one";
        return first.gameObject;
    }

    private void Swap()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject template = MakeTemplate();
        template.transform.position = Vector3.zero;
        template.transform.rotation = Quaternion.identity;
        Bounds tb;
        if (GetBounds(template, false, out tb) == false)
        {
            Object.DestroyImmediate(template);
            EditorUtility.DisplayDialog("나무 모델 교체", "새 나무에 그림이 없습니다.", "확인");
            return;
        }
        Vector3 vTemplateScale = template.transform.localScale;
        // 새 나무 기준점에서 그림 바닥 가운데까지
        Vector3 vBottomOffset = new Vector3(tb.center.x, tb.min.y, tb.center.z);
        float fTemplateHeight = Mathf.Max(0.01f, tb.size.y);

        GameObject root = GameObject.Find(NEW_ROOT_NAME);
        if (root == null)
        {
            root = new GameObject(NEW_ROOT_NAME);
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, UNDO_NAME);
        }

        int nDone = 0;
        for (int i = 0; i < _oldTrees.Count; i++)
        {
            GameObject old = _oldTrees[i];
            if (old == null)
            {
                continue;
            }
            Bounds ob;
            if (GetBounds(old, true, out ob) == false)
            {
                continue;   // 이미 그림이 꺼진 나무 (교체됨)
            }

            float fScale = _fExtraScale;
            // 위험: 모델 파일이 빠져 그림 크기가 0 인 나무는 높이를 맞추지 않음 (크기 0 방지)
            if (_bMatchHeight == true && ob.size.y > 0.1f)
            {
                fScale *= ob.size.y / fTemplateHeight;
            }

            GameObject tree;
            if (PrefabUtility.IsPartOfPrefabAsset(_newTree) == true && template.name != _newTree.name + "_one")
            {
                tree = (GameObject)PrefabUtility.InstantiatePrefab(_newTree, scene);
            }
            else
            {
                tree = Object.Instantiate(template);
            }
            tree.name = _newTree.name + " (" + old.name + ")";
            tree.transform.SetParent(root.transform, true);
            // 옛 나무 방향(Y축)만 따라감
            float fYaw = old.transform.eulerAngles.y;
            tree.transform.rotation = Quaternion.Euler(0f, fYaw, 0f);
            tree.transform.localScale = vTemplateScale * fScale;
            Vector3 vOffset = Quaternion.Euler(0f, fYaw, 0f) * (vBottomOffset * fScale);
            tree.transform.position = new Vector3(ob.center.x, ob.min.y, ob.center.z) - vOffset;
            RemoveColliders(tree);
            Undo.RegisterCreatedObjectUndo(tree, UNDO_NAME);

            // 옛 나무는 그림만 끔
            Renderer[] rends = old.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rends.Length; r++)
            {
                Undo.RecordObject(rends[r], UNDO_NAME);
                rends[r].enabled = false;
            }
            nDone++;
        }

        Object.DestroyImmediate(template);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[나무교체] " + scene.name + " 에서 " + nDone + "그루를 " + _newTree.name + " 로 교체. Ctrl+S 로 저장");
    }

    private static void RemoveColliders(GameObject _obj)
    {
        // 프리팹 안 부품은 지울 수 없어 끄기만 함
        Collider[] cols = _obj.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].enabled = false;
        }
    }

    private void Revert()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject root = GameObject.Find(NEW_ROOT_NAME);
        if (root != null)
        {
            Undo.DestroyObjectImmediate(root);
        }
        for (int i = 0; i < _oldTrees.Count; i++)
        {
            if (_oldTrees[i] == null)
            {
                continue;
            }
            Renderer[] rends = _oldTrees[i].GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rends.Length; r++)
            {
                Undo.RecordObject(rends[r], UNDO_NAME);
                rends[r].enabled = true;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[나무교체] 되돌림");
    }
}
