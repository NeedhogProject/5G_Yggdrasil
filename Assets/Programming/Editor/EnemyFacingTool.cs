/*
 * EnemyFacingTool.cs
 * 메뉴 Yggdrasil/몬스터 방향 맞추기
 * 몬스터 모델의 머리가 몸통의 앞쪽(+Z, 이동 방향)을 보도록 눈으로 보면서 맞추는 창 (12.10)
 *  - 줄 세우기: 새 빈 장면에 몬스터 프리팹을 한 줄로 세우고, 각 몬스터 위에 앞쪽 화살표(파랑)를 그림
 *  - 모델마다 -90, +90, 180 버튼: 그 모델만 몸통 기준으로 돌리고 프리팹에 바로 저장 (줄 세운 장면에도 바로 반영)
 *  - 공격 모델 보기: 줄 세운 장면에서 걷기 모델 대신 공격 모델을 보여 줘 공격 방향도 맞출 수 있음
 *  - 가운데로: 모델 원점이 비껴 있으면 보이는 몸통을 몬스터 중심으로 옮김
 *  - 플레이어도 같이 세우고, 몬스터들이 게임처럼 플레이어 쪽으로 몸을 돌림. 장면에서 플레이어를 끌어 옮기면 따라 돎
 *  - 몬스터 이동 코드는 건드리지 않고 모델 각도만 바꾼다
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemyFacingTool : EditorWindow
{
    private const string ENEMY_FOLDER = "Assets/Programming/Prefabs/Dungeon/Enemy";
    private const string PLAYER_PREFAB = "Assets/Programming/Prefabs/Player.prefab";
    private const float LINE_GAP = 7f;          // 줄 세울 때 몬스터 사이 간격
    private const float ARROW_LENGTH = 3f;      // 앞쪽 화살표 길이

    private List<string> _prefabPaths = new List<string>();
    private List<GameObject> _lineup = new List<GameObject>();   // 줄 세운 장면의 몬스터들 (프리팹 순서와 같음)
    private bool _bShowAttack = false;
    private bool _bFacePlayer = true;            // 몬스터가 플레이어 쪽을 보게 할지
    private GameObject _player = null;           // 줄 세운 장면의 플레이어
    private Vector2 _vScroll = Vector2.zero;

    [MenuItem("Yggdrasil/몬스터 방향 맞추기")]
    private static void Open()
    {
        EnemyFacingTool window = GetWindow<EnemyFacingTool>("몬스터 방향");
        window.RefreshList();
    }

    private void OnEnable()
    {
        SceneView.duringSceneGui += DrawArrows;
        RefreshList();
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= DrawArrows;
    }

    // 몬스터 프리팹 목록 다시 찾기
    private void RefreshList()
    {
        _prefabPaths.Clear();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new string[] { ENEMY_FOLDER });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && prefab.GetComponent<EnemyBase>() != null)
            {
                _prefabPaths.Add(path);
            }
        }
        _prefabPaths.Sort();
    }

    private void OnGUI()
    {
        if (EditorApplication.isPlaying == true)
        {
            EditorGUILayout.HelpBox("플레이를 멈춘 뒤 사용하세요.", MessageType.Warning);
            return;
        }

        EditorGUILayout.HelpBox("1. 줄 세우기를 누르면 새 장면에 몬스터와 플레이어가 섭니다.\n2. 몬스터는 게임처럼 플레이어 쪽으로 몸을 돌립니다(파란 화살표). 머리가 플레이어를 보도록 아래 버튼으로 모델을 돌리세요.\n3. 장면에서 플레이어를 끌어 옮기면 몬스터들이 따라 돕니다.\n4. 버튼을 누르면 프리팹에 바로 저장되고 장면에도 바로 반영됩니다.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("줄 세우기 (새 장면)", GUILayout.Height(28f)) == true)
        {
            BuildLineup();
            GUIUtility.ExitGUI();    // 장면이 바뀌었으니 이번 그리기는 여기서 멈춤 (레이아웃 오류 방지)
        }
        bool bFace = GUILayout.Toggle(_bFacePlayer, "플레이어 쪽 보기", "Button", GUILayout.Height(28f));
        if (bFace != _bFacePlayer)
        {
            _bFacePlayer = bFace;
            ResetLineupRotation();
            SceneView.RepaintAll();
        }
        bool bAttack = GUILayout.Toggle(_bShowAttack, "공격 모델 보기", "Button", GUILayout.Height(28f));
        if (bAttack != _bShowAttack)
        {
            _bShowAttack = bAttack;
            ApplyAttackView();
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6f);
        _vScroll = EditorGUILayout.BeginScrollView(_vScroll);
        for (int i = 0; i < _prefabPaths.Count; i++)
        {
            DrawPrefabRow(i);
        }
        EditorGUILayout.EndScrollView();
    }

    // 프리팹 하나: 이름, 모델별 현재 각도와 돌리기 버튼
    private void DrawPrefabRow(int _nIndex)
    {
        string path = _prefabPaths[_nIndex];
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            return;
        }

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField((_nIndex + 1) + ". " + prefab.name, EditorStyles.boldLabel);
        if (GUILayout.Button("보기", GUILayout.Width(50f)) == true)
        {
            FocusLineup(_nIndex);
        }
        EditorGUILayout.EndHorizontal();

        List<Transform> models = FindModelRoots(prefab.transform);
        if (models.Count == 0)
        {
            EditorGUILayout.LabelField("   모델을 찾지 못함");
        }
        for (int m = 0; m < models.Count; m++)
        {
            Transform model = models[m];
            EditorGUILayout.BeginHorizontal();
            string kind = IsAttackModel(model) == true ? "공격" : "걷기";
            EditorGUILayout.LabelField("   [" + kind + "] " + model.name + "  Y " + Mathf.RoundToInt(model.localEulerAngles.y), GUILayout.MinWidth(220f));
            if (GUILayout.Button("-90", GUILayout.Width(44f)) == true)
            {
                RotateModel(path, model.name, -90f);
                GUIUtility.ExitGUI();    // 프리팹 저장 뒤 그리기 멈춤
            }
            if (GUILayout.Button("+90", GUILayout.Width(44f)) == true)
            {
                RotateModel(path, model.name, 90f);
                GUIUtility.ExitGUI();    // 프리팹 저장 뒤 그리기 멈춤
            }
            if (GUILayout.Button("180", GUILayout.Width(44f)) == true)
            {
                RotateModel(path, model.name, 180f);
                GUIUtility.ExitGUI();    // 프리팹 저장 뒤 그리기 멈춤
            }
            if (GUILayout.Button("가운데로", GUILayout.Width(64f)) == true)
            {
                CenterModel(path, model.name);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();
    }

    // 몸통 바로 아래 자식 중 그림(Renderer)이 있는 것 = 모델 (이펙트, 체력바는 뺌)
    private static List<Transform> FindModelRoots(Transform _root)
    {
        List<Transform> result = new List<Transform>();
        for (int i = 0; i < _root.childCount; i++)
        {
            Transform child = _root.GetChild(i);
            string lower = child.name.ToLower();
            if (lower.Contains("vfx") == true || lower.Contains("hp") == true || lower.Contains("canvas") == true || lower.Contains("hitbox") == true)
            {
                continue;
            }
            if (child.GetComponentInChildren<Renderer>(true) == null)
            {
                continue;
            }
            result.Add(child);
        }
        return result;
    }

    private static bool IsAttackModel(Transform _model)
    {
        return _model.name.ToLower().Contains("attack") == true;
    }

    // 프리팹을 열어 해당 모델만 몸통 기준으로 돌리고 저장
    // 모델 원점이 비껴 있을 때: 보이는 몸통 가운데가 몬스터 중심(바닥 기준)에 오도록 옮김
    private void CenterModel(string _sPath, string _sModelName)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(_sPath);
        if (root == null)
        {
            return;
        }

        List<Transform> models = FindModelRoots(root.transform);
        for (int i = 0; i < models.Count; i++)
        {
            if (models[i].name != _sModelName)
            {
                continue;
            }
            Renderer[] rends = models[i].GetComponentsInChildren<Renderer>(true);
            bool bHas = false;
            Bounds total = new Bounds();
            for (int r = 0; r < rends.Length; r++)
            {
                if (rends[r] is ParticleSystemRenderer)
                {
                    continue;
                }
                if (bHas == false)
                {
                    total = rends[r].bounds;
                    bHas = true;
                }
                else
                {
                    total.Encapsulate(rends[r].bounds);
                }
            }
            if (bHas == false)
            {
                continue;
            }
            Vector3 vCenter = root.transform.InverseTransformPoint(total.center);
            Vector3 vPos = models[i].localPosition;
            vPos.x -= vCenter.x;
            vPos.z -= vCenter.z;
            models[i].localPosition = vPos;
            Debug.Log("[몬스터방향] " + _sModelName + " 가운데로 옮김 (x " + (-vCenter.x).ToString("0.00") + ", z " + (-vCenter.z).ToString("0.00") + ")");
        }

        PrefabUtility.SaveAsPrefabAsset(root, _sPath);
        PrefabUtility.UnloadPrefabContents(root);
        SceneView.RepaintAll();
        Repaint();
    }

    private void RotateModel(string _sPath, string _sModelName, float _fAngle)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(_sPath);
        if (root == null)
        {
            return;
        }

        List<Transform> models = FindModelRoots(root.transform);
        for (int i = 0; i < models.Count; i++)
        {
            if (models[i].name != _sModelName)
            {
                continue;
            }
            Quaternion turn = Quaternion.Euler(0f, _fAngle, 0f);
            // 몸통 중심을 축으로 돌림 (모델이 옆으로 비껴 있어도 제자리에서 돎)
            models[i].localPosition = turn * models[i].localPosition;
            models[i].localRotation = turn * models[i].localRotation;
        }

        PrefabUtility.SaveAsPrefabAsset(root, _sPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("[몬스터방향] " + System.IO.Path.GetFileNameWithoutExtension(_sPath) + " / " + _sModelName + " 을 " + _fAngle + "도 돌려 저장");

        SceneView.RepaintAll();
        Repaint();
    }

    // 새 빈 장면에 몬스터를 한 줄로 세움
    private void BuildLineup()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        RefreshList();
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 바닥 (방향 보기 쉽게)
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(_prefabPaths.Count * LINE_GAP / 10f + 2f, 1f, 2f);
        floor.transform.position = new Vector3((_prefabPaths.Count - 1) * LINE_GAP * 0.5f, 0f, 0f);

        _lineup.Clear();
        for (int i = 0; i < _prefabPaths.Count; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_prefabPaths[i]);
            GameObject obj = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (obj == null)
            {
                _lineup.Add(null);
                continue;
            }
            obj.transform.position = new Vector3(i * LINE_GAP, 1f, 0f);
            obj.transform.rotation = Quaternion.identity;
            _lineup.Add(obj);
        }

        // 플레이어: 줄 가운데 앞쪽 (스크립트는 편집 중이라 돌지 않음)
        _player = null;
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER_PREFAB);
        if (playerPrefab != null)
        {
            _player = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
            if (_player != null)
            {
                _player.transform.position = new Vector3((_prefabPaths.Count - 1) * LINE_GAP * 0.5f, 0f, -12f);
                _player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                Camera[] cams = _player.GetComponentsInChildren<Camera>(true);
                for (int c = 0; c < cams.Length; c++)
                {
                    cams[c].gameObject.SetActive(false);
                }
            }
        }

        _bShowAttack = false;
        ApplyAttackView();

        // 게임 카메라와 같은 각도로 위에서 내려다봄
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.pivot = new Vector3((_prefabPaths.Count - 1) * LINE_GAP * 0.5f, 0f, 0f);
            view.rotation = Quaternion.Euler(50f, 0f, 0f);
            view.size = _prefabPaths.Count * LINE_GAP * 0.55f;
            view.Repaint();
        }
        Debug.Log("[몬스터방향] 몬스터 " + _lineup.Count + "마리 줄 세움 (이 장면은 저장하지 않아도 됨)");
    }

    // 줄 세운 장면에서 걷기 모델과 공격 모델 중 하나만 보이게 (장면에만 적용, 프리팹은 그대로)
    private void ApplyAttackView()
    {
        for (int i = 0; i < _lineup.Count; i++)
        {
            if (_lineup[i] == null)
            {
                continue;
            }
            List<Transform> models = FindModelRoots(_lineup[i].transform);
            bool bHasAttack = false;
            for (int m = 0; m < models.Count; m++)
            {
                if (IsAttackModel(models[m]) == true)
                {
                    bHasAttack = true;
                }
            }
            for (int m = 0; m < models.Count; m++)
            {
                bool bAttack = IsAttackModel(models[m]);
                bool bVisible = bAttack == _bShowAttack;
                if (bHasAttack == false)
                {
                    bVisible = true;
                }
                models[m].gameObject.SetActive(bVisible);
            }
        }
        SceneView.RepaintAll();
    }

    // 장면 화면을 해당 몬스터로 이동
    private void FocusLineup(int _nIndex)
    {
        if (_nIndex < 0 || _nIndex >= _lineup.Count || _lineup[_nIndex] == null)
        {
            Debug.LogWarning("[몬스터방향] 먼저 줄 세우기를 누르세요");
            return;
        }
        Selection.activeGameObject = _lineup[_nIndex];
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.pivot = _lineup[_nIndex].transform.position;
            view.size = LINE_GAP;
            view.Repaint();
        }
    }

    // 플레이어 쪽 보기를 끄면 몬스터 몸통을 원래 방향(+Z)으로
    private void ResetLineupRotation()
    {
        if (_bFacePlayer == true)
        {
            return;
        }
        for (int i = 0; i < _lineup.Count; i++)
        {
            if (_lineup[i] != null)
            {
                _lineup[i].transform.rotation = Quaternion.identity;
            }
        }
    }

    // 게임처럼 몬스터 몸통을 플레이어 쪽으로 돌림 (EnemyFacePlayer 와 같은 방식)
    private void FacePlayer(GameObject _obj)
    {
        if (_bFacePlayer == false || _player == null)
        {
            return;
        }
        Vector3 vDir = _player.transform.position - _obj.transform.position;
        vDir.y = 0f;
        if (vDir.sqrMagnitude < 0.01f)
        {
            return;
        }
        Quaternion look = Quaternion.LookRotation(vDir);
        if (Quaternion.Angle(_obj.transform.rotation, look) > 0.5f)
        {
            _obj.transform.rotation = look;
        }
    }

    // 각 몬스터 위에 앞쪽 화살표와 이름
    private void DrawArrows(SceneView _view)
    {
        for (int i = 0; i < _lineup.Count; i++)
        {
            GameObject obj = _lineup[i];
            if (obj == null)
            {
                continue;
            }
            FacePlayer(obj);
            Vector3 vStart = obj.transform.position + Vector3.up * 0.2f;
            Handles.color = new Color(0.2f, 0.55f, 1f, 1f);
            Handles.ArrowHandleCap(0, vStart, Quaternion.LookRotation(obj.transform.forward), ARROW_LENGTH, EventType.Repaint);
            Handles.Label(vStart + Vector3.up * 2.5f, (i + 1) + ". " + obj.name + "\n파란 화살표 쪽이 앞");
        }
    }
}
