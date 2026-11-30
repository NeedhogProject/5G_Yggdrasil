// EnemyFacingFixer.cs
// 적 프리팹의 모델이 몸통(루트)의 앞쪽을 보고 있는지 확인하고, 아니면 90도 단위로 돌려 맞추는 에디터 도구.
// EnemyAI 는 공격할 때 루트를 플레이어 쪽으로 돌리는데, 모델이 옆이나 뒤를 보고 놓여 있으면 엉뚱한 곳을 보며 공격하게 된다.
// 머리 뼈(이름에 head, 없으면 jaw 가 들어간 뼈)가 모델 가운데에서 어느 쪽에 있는지로 모델의 앞쪽을 알아낸다.
// 머리로 알 수 없으면 꼬리 뼈(tail)의 반대쪽을 앞쪽으로 본다.
// 평소 모델과 공격 전용 모델(AttackModel)을 같이 돌린다. 머리 뼈를 못 찾으면 건드리지 않고 결과 창에 알려 준다.
// 메뉴: Yggdrasil > 몬스터 바라보는 방향 맞추기
// 담당: 김보민

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class EnemyFacingFixer
{
    private const string MENU_PATH = "Yggdrasil/몬스터 바라보는 방향 맞추기";
    private const string ENEMY_FOLDER = "Assets/Programming/Prefabs/Dungeon/Enemy";
    private const string ATTACK_MODEL_NAME = "AttackModel";

    [MenuItem(MENU_PATH)]
    private static void Run()
    {
        StringBuilder report = new StringBuilder();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new string[] { ENEMY_FOLDER });

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
            {
                continue;
            }

            report.AppendLine(name + ": " + FixPrefab(root, path));
            PrefabUtility.UnloadPrefabContents(root);
        }

        Debug.Log("[EnemyFacingFixer]\n" + report.ToString());
        EditorUtility.DisplayDialog("몬스터 바라보는 방향", report.ToString(), "확인");
    }

    // 프리팹 하나를 검사하고 필요하면 고친다. 결과 문구 반환
    private static string FixPrefab(GameObject _root, string _sPath)
    {
        Animator animator = _root.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            return "모델 없음, 건너뜀";
        }

        Transform model = animator.transform;

        Bounds bounds;
        if (TryGetBounds(model.gameObject, out bounds) == false)
        {
            return "모델 크기를 못 구함, 그대로 둠";
        }
        float size = Mathf.Max(bounds.size.x, bounds.size.z);

        // 1순위: 가운데에서 머리 쪽, 2순위: 꼬리에서 가운데 쪽
        Vector3 toHead = Vector3.zero;
        bool bFound = false;
        Transform head = FindBone(model, "head");
        if (head == null)
        {
            head = FindBone(model, "jaw");
        }
        if (head != null)
        {
            toHead = head.position - bounds.center;
            toHead.y = 0f;
            bFound = toHead.magnitude >= size * 0.1f;
        }
        if (bFound == false)
        {
            Transform tail = FindBone(model, "tail");
            if (tail != null)
            {
                toHead = bounds.center - tail.position;
                toHead.y = 0f;
                bFound = toHead.magnitude >= size * 0.1f;
            }
        }
        if (bFound == false)
        {
            return "머리/꼬리로 앞쪽을 알 수 없음, 그대로 둠 (게임에서 직접 확인)";
        }

        Vector3 forward = _root.transform.forward;
        forward.y = 0f;
        float angle = Vector3.SignedAngle(forward, toHead, Vector3.up);
        int snapped = Mathf.RoundToInt(angle / 90f) * 90;
        if (snapped == 360 || snapped == -360)
        {
            snapped = 0;
        }

        if (snapped == 0)
        {
            return "이미 앞을 보고 있음 (" + Mathf.RoundToInt(angle) + "도)";
        }

        // 평소 모델과 공격 모델을 루트 기준으로 같이 돌린다
        List<Transform> targets = new List<Transform>();
        targets.Add(model);
        Transform attack = FindChildDeep(_root.transform, ATTACK_MODEL_NAME);
        if (attack != null && attack != model)
        {
            targets.Add(attack);
        }

        for (int i = 0; i < targets.Count; i++)
        {
            targets[i].RotateAround(_root.transform.position, Vector3.up, -snapped);
        }

        PrefabUtility.SaveAsPrefabAsset(_root, _sPath);
        string sWith = attack != null ? " (공격 모델도 같이)" : "";
        return "모델을 " + (-snapped) + "도 돌려 앞을 보게 고침" + sWith;
    }

    // 이름에 단어가 들어간 첫 번째 뼈 (대소문자 무시)
    private static Transform FindBone(Transform _root, string _sWord)
    {
        Transform[] all = _root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == _root)
            {
                continue;
            }
            if (all[i].GetComponent<Renderer>() != null)
            {
                continue;
            }
            if (all[i].name.ToLower().Contains(_sWord) == true)
            {
                return all[i];
            }
        }
        return null;
    }

    private static bool TryGetBounds(GameObject _model, out Bounds _bounds)
    {
        _bounds = new Bounds();
        bool bHas = false;
        Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is SkinnedMeshRenderer == false && renderers[i] is MeshRenderer == false)
            {
                continue;
            }
            if (bHas == false)
            {
                _bounds = renderers[i].bounds;
                bHas = true;
            }
            else
            {
                _bounds.Encapsulate(renderers[i].bounds);
            }
        }
        return bHas;
    }

    private static Transform FindChildDeep(Transform _root, string _sName)
    {
        if (_root.name == _sName)
        {
            return _root;
        }
        foreach (Transform child in _root)
        {
            Transform found = FindChildDeep(child, _sName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
}
