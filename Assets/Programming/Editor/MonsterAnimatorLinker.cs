/*
 * MonsterAnimatorLinker.cs
 * 메뉴 Yggdrasil/몬스터 애니메이터 연결
 * 애니메이션 컨트롤러가 비어 있는 몬스터 프리팹에 맞는 컨트롤러를 넣는다
 *  - Enemy_Normal(1_1) (1층 버섯): Museroom.controller (대기/걷기/공격, IsWalking/IsAttacking)
 *  - 프리팹 안 모델의 Animator 를 찾아 컨트롤러만 넣는다 (아바타는 모델 것을 그대로 사용)
 *  - 이미 컨트롤러가 들어 있으면 건드리지 않는다
 * 연결할 몬스터가 늘면 아래 PAIRS 에 한 줄씩 추가
 * 담당: 김보민
 */

using UnityEditor;
using UnityEngine;

public static class MonsterAnimatorLinker
{
    // 프리팹 경로, 컨트롤러 경로
    private static readonly string[,] PAIRS =
    {
        { "Assets/Programming/Prefabs/Dungeon/Enemy/Floor_1/Enemy_Normal(1_1).prefab", "Assets/Art/ModelingRigging/Models/Monster/Museroom.controller" },
    };

    [MenuItem("Yggdrasil/몬스터 애니메이터 연결")]
    private static void Link()
    {
        string msg = "[몬스터애니]";
        for (int i = 0; i < PAIRS.GetLength(0); i++)
        {
            string prefabPath = PAIRS[i, 0];
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PAIRS[i, 1]);
            if (ctrl == null)
            {
                msg += "\n- 컨트롤러 없음: " + PAIRS[i, 1];
                continue;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                msg += "\n- 프리팹 없음: " + prefabPath;
                continue;
            }
            Animator anim = root.GetComponentInChildren<Animator>(true);
            if (anim == null)
            {
                msg += "\n- Animator 없음: " + prefabPath;
                PrefabUtility.UnloadPrefabContents(root);
                continue;
            }
            if (anim.runtimeAnimatorController != null)
            {
                msg += "\n- 이미 연결됨: " + root.name + " (" + anim.runtimeAnimatorController.name + ")";
                PrefabUtility.UnloadPrefabContents(root);
                continue;
            }
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            msg += "\n- 연결: " + System.IO.Path.GetFileNameWithoutExtension(prefabPath) + " 에 " + ctrl.name;
        }
        AssetDatabase.SaveAssets();
        Debug.Log(msg);
    }
}
