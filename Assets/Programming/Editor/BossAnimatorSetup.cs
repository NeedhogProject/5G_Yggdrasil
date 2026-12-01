/*
 * BossAnimatorSetup.cs
 * 메뉴 Yggdrasil/보스 애니메이터 준비
 * 1. 보스 머리 컨트롤러 3개(Boss, LeftHead, RightHead)에 Attack, Die 트리거와 상태를 만든다
 *    - Attack: 아무 상태에서 Attack 트리거로 들어가고, 끝나면 대기(기본 상태)로 돌아감
 *    - Die: 아무 상태에서 Die 트리거로 들어가 그대로 멈춤 (Write Defaults 꺼서 마지막 자세 유지)
 *    - 애니메이션 파일이 아직 없어서 Motion 칸은 비워 둔다. 새 파일이 오면 상태의 Motion 칸에 끌어 넣으면 됨
 * 2. 지금 열린 씬의 BossHead 3개에 animator 칸이 비어 있으면 자식 모델의 Animator 를 연결한다
 * 여러 번 눌러도 이미 있는 것은 다시 만들지 않는다
 * 담당: 김보민 (보스 코드는 정건희, 씬 데이터만 연결)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BossAnimatorSetup
{
    private static readonly string[] CONTROLLER_PATHS =
    {
        "Assets/Art/ModelingRigging/Models/Monster/Boss/Boss.controller",
        "Assets/Art/ModelingRigging/Models/Monster/Boss/LeftHead.controller",
        "Assets/Art/ModelingRigging/Models/Monster/Boss/RightHead.controller"
    };

    private const string ATTACK = "Attack";
    private const string DIE = "Die";

    [MenuItem("Yggdrasil/보스 애니메이터 준비")]
    private static void Setup()
    {
        List<string> report = new List<string>();

        for (int i = 0; i < CONTROLLER_PATHS.Length; i++)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATHS[i]);
            if (controller == null)
            {
                report.Add("컨트롤러 없음: " + CONTROLLER_PATHS[i]);
                continue;
            }
            report.Add(SetupController(controller));
        }
        AssetDatabase.SaveAssets();

        int linked = LinkHeadAnimators(report);
        if (linked > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        string message = string.Join("\n", report);
        message = message + "\n\n씬을 바꿨으면 Ctrl+S 로 저장해줘";
        Debug.Log("[BossAnimatorSetup] " + message.Replace("\n", " / "));
        EditorUtility.DisplayDialog("보스 애니메이터 준비", message, "확인");
    }

    // 트리거 2개, 상태 2개, 전환 3개 추가 (없을 때만)
    private static string SetupController(AnimatorController controller)
    {
        EnsureTrigger(controller, ATTACK);
        EnsureTrigger(controller, DIE);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.defaultState;

        AnimatorState attack = FindState(sm, ATTACK);
        if (attack == null)
        {
            attack = sm.AddState(ATTACK, new Vector3(300f, 120f, 0f));
            attack.writeDefaultValues = false;

            AnimatorStateTransition toAttack = sm.AddAnyStateTransition(attack);
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, ATTACK);
            toAttack.canTransitionToSelf = false;
            toAttack.duration = 0.1f;
            toAttack.hasExitTime = false;

            if (idle != null)
            {
                AnimatorStateTransition backToIdle = attack.AddTransition(idle);
                backToIdle.hasExitTime = true;
                backToIdle.exitTime = 0.95f;
                backToIdle.duration = 0.15f;
            }
        }

        AnimatorState die = FindState(sm, DIE);
        if (die == null)
        {
            die = sm.AddState(DIE, new Vector3(300f, 220f, 0f));
            // 위험: 켜 두면 애니메이션이 없을 때 기본 자세로 튀므로 꺼서 마지막 자세를 유지
            die.writeDefaultValues = false;

            AnimatorStateTransition toDie = sm.AddAnyStateTransition(die);
            toDie.AddCondition(AnimatorConditionMode.If, 0f, DIE);
            toDie.canTransitionToSelf = false;
            toDie.duration = 0.1f;
            toDie.hasExitTime = false;
        }

        EditorUtility.SetDirty(controller);
        return controller.name + ": Attack, Die 준비됨";
    }

    private static void EnsureTrigger(AnimatorController controller, string name)
    {
        AnimatorControllerParameter[] parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == name)
            {
                return;
            }
        }
        controller.AddParameter(name, AnimatorControllerParameterType.Trigger);
    }

    private static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        ChildAnimatorState[] states = sm.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state.name == name)
            {
                return states[i].state;
            }
        }
        return null;
    }

    // 씬의 BossHead 에 자식 모델 Animator 연결 (비어 있을 때만)
    private static int LinkHeadAnimators(List<string> report)
    {
        BossHead[] heads = Object.FindObjectsByType<BossHead>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (heads.Length == 0)
        {
            report.Add("열린 씬에 BossHead 없음 (보스 씬을 열고 다시 누르면 animator 칸도 연결됨)");
            return 0;
        }

        int linked = 0;
        for (int i = 0; i < heads.Length; i++)
        {
            SerializedObject so = new SerializedObject(heads[i]);
            SerializedProperty propAnimator = so.FindProperty("animator");
            if (propAnimator == null)
            {
                continue;
            }
            if (propAnimator.objectReferenceValue != null)
            {
                report.Add(heads[i].name + ": animator 이미 연결됨");
                continue;
            }

            Animator childAnimator = heads[i].GetComponentInChildren<Animator>(true);
            if (childAnimator == null)
            {
                report.Add(heads[i].name + ": 자식에 Animator 없음");
                continue;
            }

            propAnimator.objectReferenceValue = childAnimator;
            so.ApplyModifiedProperties();
            linked = linked + 1;
            report.Add(heads[i].name + ": animator 연결 (" + childAnimator.name + ")");
        }
        return linked;
    }
}
