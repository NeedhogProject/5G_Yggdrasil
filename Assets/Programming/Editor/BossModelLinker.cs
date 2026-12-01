// BossModelLinker.cs
// 보스 가운데 머리에 새 모델(snake_rigging)과 애니메이션(대기, 공격)을 연결하는 에디터 도구.
// 메뉴: Yggdrasil > 보스 가운데 머리 모델 연결 (보스가 있는 씬을 연 상태, 플레이 중이 아닐 때)
// 하는 일:
//   1. Boss.controller 를 다시 만든다. 대기(snake_rigging 의 동작, 반복), 공격(boss_attack 의 ArcBite), 죽음 상태
//   2. 가운데 머리(HeadRole.Center)의 예전 모델은 끄고(지우지 않음), 그 자리에 snake_rigging 을 넣는다
//      위치와 회전은 예전 모델을 따르고, 크기는 예전 모델과 비슷하게 맞춘다
//   3. 새 모델의 Animator 에 Boss.controller 를 넣고, 가운데 머리 BossHead 의 animator 칸에 연결한다
// 다시 실행하면 새 모델을 지우고 다시 넣는다. 씬 저장(Ctrl+S)은 직접 한다. Ctrl+Z 로 되돌릴 수 있다.
// 담당: 김보민

using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BossModelLinker
{
    private const string MENU_PATH = "Yggdrasil/보스 가운데 머리 모델 연결";
    private const string BOSS_FOLDER = "Assets/Art/ModelingRigging/Models/Boss/";
    private const string MODEL_PATH = BOSS_FOLDER + "snake_rigging.fbx";
    private const string ATTACK_PATH = BOSS_FOLDER + "boss_attack.fbx";
    private const string CONTROLLER_PATH = BOSS_FOLDER + "Boss.controller";
    private const string NEW_MODEL_NAME = "BossSnakeModel";

    // BossHead 가 보내는 트리거 이름
    private const string TRIGGER_ATTACK = "Attack";
    private const string TRIGGER_DIE = "Die";

    [MenuItem(MENU_PATH)]
    private static void Link()
    {
        if (EditorApplication.isPlaying == true)
        {
            EditorUtility.DisplayDialog("보스 모델 연결", "플레이를 멈춘 뒤 실행해 주세요.", "확인");
            return;
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
        if (modelAsset == null)
        {
            EditorUtility.DisplayDialog("보스 모델 연결", "보스 모델을 찾지 못했어요.\n" + MODEL_PATH, "확인");
            return;
        }

        BossHead centerHead = FindCenterHead();
        if (centerHead == null)
        {
            EditorUtility.DisplayDialog("보스 모델 연결", "열린 씬에서 가운데 머리(BossHead, 역할 Center)를 찾지 못했어요.\n보스가 있는 씬(예: BossTest)을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        // 1. 반복 설정 후 컨트롤러 만들기
        SetLoop(MODEL_PATH, true);
        SetLoop(ATTACK_PATH, false);
        AnimatorController controller = BuildController();
        if (controller == null)
        {
            EditorUtility.DisplayDialog("보스 모델 연결", "애니메이션 클립을 찾지 못해 컨트롤러를 만들지 못했어요. Console 을 확인해 주세요.", "확인");
            return;
        }

        // 2. 모델 교체
        Transform headTr = centerHead.transform;
        Transform oldModel = FindOldModel(headTr);

        Transform existing = headTr.Find(NEW_MODEL_NAME);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject newModel = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, headTr);
        Undo.RegisterCreatedObjectUndo(newModel, "보스 모델 연결");
        newModel.name = NEW_MODEL_NAME;

        if (oldModel != null)
        {
            newModel.transform.localPosition = oldModel.localPosition;
            newModel.transform.localRotation = oldModel.localRotation;
            newModel.transform.localScale = Vector3.one;
            MatchSize(newModel.transform, oldModel);
            Undo.RecordObject(oldModel.gameObject, "보스 예전 모델 끄기");
            oldModel.gameObject.SetActive(false);
        }
        else
        {
            newModel.transform.localPosition = Vector3.zero;
            newModel.transform.localRotation = Quaternion.identity;
        }

        // 3. 애니메이터 연결
        Animator animator = newModel.GetComponent<Animator>();
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(newModel);
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        SerializedObject so = new SerializedObject(centerHead);
        SerializedProperty animatorProp = so.FindProperty("animator");
        if (animatorProp != null)
        {
            animatorProp.objectReferenceValue = animator;
            so.ApplyModifiedProperties();
        }

        EditorSceneManager.MarkSceneDirty(centerHead.gameObject.scene);
        Selection.activeGameObject = newModel;

        string oldName = "없음";
        if (oldModel != null)
        {
            oldName = oldModel.name;
        }
        string message = "가운데 머리에 새 모델을 넣었어요.\n예전 모델(" + oldName + ")은 꺼두었어요.\n위치/크기를 Scene 창에서 확인하고 Ctrl+S 로 저장해 주세요.";
        EditorUtility.DisplayDialog("보스 모델 연결", message, "확인");
        Debug.Log("[BossModelLinker] " + message);
    }

    // 열린 씬에서 역할이 Center 인 BossHead 찾기
    private static BossHead FindCenterHead()
    {
        BossHead[] heads = Object.FindObjectsByType<BossHead>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < heads.Length; i++)
        {
            if (heads[i].role == BossHead.HeadRole.Center)
            {
                return heads[i];
            }
        }
        return null;
    }

    // 머리 아래 예전 모델 (새 모델이 아니고 렌더러가 있는 첫 자식)
    private static Transform FindOldModel(Transform head)
    {
        for (int i = 0; i < head.childCount; i++)
        {
            Transform child = head.GetChild(i);
            if (child.name == NEW_MODEL_NAME)
            {
                continue;
            }
            if (child.GetComponentInChildren<Renderer>(true) != null)
            {
                return child;
            }
        }
        return null;
    }

    // 새 모델 크기를 예전 모델의 가장 긴 변과 같게 맞추고 중심도 맞춘다
    private static void MatchSize(Transform newModel, Transform oldModel)
    {
        bool oldActive = oldModel.gameObject.activeSelf;
        oldModel.gameObject.SetActive(true);
        Bounds oldBounds = GetWorldBounds(oldModel);
        oldModel.gameObject.SetActive(oldActive);

        Bounds newBounds = GetWorldBounds(newModel);
        float oldMax = Mathf.Max(oldBounds.size.x, Mathf.Max(oldBounds.size.y, oldBounds.size.z));
        float newMax = Mathf.Max(newBounds.size.x, Mathf.Max(newBounds.size.y, newBounds.size.z));
        if (oldMax <= 0.0001f || newMax <= 0.0001f)
        {
            return;
        }

        float factor = oldMax / newMax;
        newModel.localScale = newModel.localScale * factor;

        // 크기를 바꾼 뒤 중심 맞추기
        Bounds fitted = GetWorldBounds(newModel);
        newModel.position = newModel.position + (oldBounds.center - fitted.center);
    }

    private static Bounds GetWorldBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool bHas = false;
        Bounds result = new Bounds(root.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (bHas == false)
            {
                result = renderers[i].bounds;
                bHas = true;
            }
            else
            {
                result.Encapsulate(renderers[i].bounds);
            }
        }
        return result;
    }

    // fbx 안 애니메이션 클립의 반복 여부 설정
    private static void SetLoop(string fbxPath, bool loop)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        bool bChanged = false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (IsMainClipName(clips[i].name) == false)
            {
                continue;
            }
            if (clips[i].loopTime != loop)
            {
                clips[i].loopTime = loop;
                bChanged = true;
            }
        }

        if (bChanged == true || importer.clipAnimations.Length == 0)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    // 왕관 같은 부속 동작(Crown...Action)은 빼고 본 동작만
    private static bool IsMainClipName(string clipName)
    {
        if (clipName.Contains("Crown") == true)
        {
            return false;
        }
        return true;
    }

    // fbx 안의 본 동작 클립 (keyword 가 이름에 들어간 것 우선)
    private static AnimationClip FindClip(string fbxPath, string keyword)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        AnimationClip fallback = null;
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip clip = assets[i] as AnimationClip;
            if (clip == null)
            {
                continue;
            }
            if (clip.name.StartsWith("__preview__") == true)
            {
                continue;
            }
            if (IsMainClipName(clip.name) == false)
            {
                continue;
            }
            if (clip.name.Contains(keyword) == true)
            {
                return clip;
            }
            if (fallback == null)
            {
                fallback = clip;
            }
        }
        return fallback;
    }

    // Boss.controller 를 새로 만든다 (Idle 반복, Attack 후 Idle 복귀, 어디서든 Die)
    private static AnimatorController BuildController()
    {
        AnimationClip idleClip = FindClip(MODEL_PATH, "ArmatureAction");
        AnimationClip attackClip = FindClip(ATTACK_PATH, "ArcBite");
        if (attackClip == null)
        {
            Debug.LogWarning("[BossModelLinker] 공격 클립을 못 찾음: " + ATTACK_PATH);
            return null;
        }
        if (idleClip == null)
        {
            Debug.LogWarning("[BossModelLinker] 대기 클립을 못 찾음 (대기는 멈춘 자세로 둠): " + MODEL_PATH);
        }

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(CONTROLLER_PATH) != null)
        {
            AssetDatabase.DeleteAsset(CONTROLLER_PATH);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(CONTROLLER_PATH);
        controller.AddParameter(TRIGGER_ATTACK, AnimatorControllerParameterType.Trigger);
        controller.AddParameter(TRIGGER_DIE, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        idle.motion = idleClip;
        AnimatorState attack = sm.AddState("Attack");
        attack.motion = attackClip;
        AnimatorState die = sm.AddState("Die");
        sm.defaultState = idle;

        // 대기에서 공격, 공격이 끝나면 대기로
        AnimatorStateTransition toAttack = idle.AddTransition(attack);
        toAttack.hasExitTime = false;
        toAttack.duration = 0.1f;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, TRIGGER_ATTACK);

        AnimatorStateTransition back = attack.AddTransition(idle);
        back.hasExitTime = true;
        back.exitTime = 0.95f;
        back.duration = 0.2f;

        // 어느 상태에서든 Die 로 (죽음 동작이 없어 그 자리에서 멈춤)
        AnimatorStateTransition toDie = sm.AddAnyStateTransition(die);
        toDie.hasExitTime = false;
        toDie.duration = 0.1f;
        toDie.canTransitionToSelf = false;
        toDie.AddCondition(AnimatorConditionMode.If, 0f, TRIGGER_DIE);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }
}
