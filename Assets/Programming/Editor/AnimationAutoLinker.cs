// AnimationAutoLinker.cs
// 지금 들어와 있는 모델과 애니메이션 중 빠진 연결을 메뉴 한 번으로 채우는 에디터 도구.
// 메뉴: Yggdrasil > 애니메이션 자동 연결
// 하는 일:
// 1. Player 프리팹에 PlayerHitDeathAnimator 추가 (맞음/죽음 모션)
//    Player.controller 의 맞는 모션(Attacked)이 끝나면 걷기 또는 대기로 돌아가게 전환 추가
//    맞는 순간 바로 맞는 모션이 나오도록 Any State 에서 Attacked 로 가는 전환의 기다리기(Exit Time)를 끔
// 2. 땅 몬스터: Ground 컨트롤러(대기/달리기/공격)를 만들고 Enemy_Earth 프리팹에 모델을 넣는다
// 3. 몬스터 컨트롤러마다 공격 상태와 IsAttacking 파라미터, 전환 추가 (버섯, 어둠. 땅은 2에서)
// 4. 적 프리팹마다 걷기(EnemyWalkAnimator), 공격(EnemyAttackAnimator), 플레이어 바라보기(EnemyFacePlayer) 컴포넌트 추가
// 5. 보스 컨트롤러(Boss.controller) 생성: Attack, Die 트리거 (BossHead 가 보내는 이름)
// 6. 불/물/바람: 공격 전용 모델(새 뼈대)을 프리팹에 넣고 EnemyAttackModelSwap 으로 공격할 때만 바꿔 보여준다
//    두 모델을 직접 겹쳐 보고 방향(90도 단위)과 위치를 자동으로 맞추며, 평소 모델과 같은 재질을 입힌다
// 대기/달리기/공격 클립은 반복 재생(Loop)으로 맞춘다.
// 이미 되어 있는 것은 다시 하지 않으므로 여러 번 눌러도 된다. 끝나면 결과를 창으로 보여준다.
// 담당: 김보민

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

public static class AnimationAutoLinker
{
    private const string MENU_PATH = "Yggdrasil/애니메이션 자동 연결";
    private const string PLAYER_PREFAB = "Assets/Programming/Prefabs/Player.prefab";
    private const string PLAYER_CONTROLLER = "Assets/Art/ModelingRigging/Animation/Player/Player.controller";
    private const string ENEMY_FOLDER = "Assets/Programming/Prefabs/Dungeon/Enemy";
    private const string MONSTER = "Assets/Art/ModelingRigging/Models/Monster/";
    private const string EARTH_PREFAB = "Assets/Programming/Prefabs/Dungeon/Enemy/Resource/Enemy_Earth.prefab";
    private const string GROUND_FOLDER = MONSTER + "Ground/";
    private const string GROUND_CONTROLLER = GROUND_FOLDER + "Ground.controller";
    private const string GROUND_IDLE = GROUND_FOLDER + "Ground_Idle_anim.fbx";
    private const string GROUND_RUN = GROUND_FOLDER + "Ground_Run_anim.fbx";
    private const string GROUND_ATTACK = GROUND_FOLDER + "Ground_Attack_anim.fbx";
    private const string BOSS_FOLDER = "Assets/Art/ModelingRigging/Models/Boss/";
    private const string BOSS_CONTROLLER = BOSS_FOLDER + "Boss.controller";
    private const string BOSS_ATTACK = BOSS_FOLDER + "boss_attack.fbx";
    private const string WALK_PARAM = "IsWalking";
    private const string ATTACK_PARAM = "IsAttacking";

    // 공격 모션을 붙일 컨트롤러, 공격 fbx, 클립 이름에 들어 있으면 우선 고를 단어, 결과 창 이름
    // 주의: 불/물/바람 공격 fbx 는 기존 모델과 뼈대가 달라(AutoRig) 기존 대기/달리기와 섞을 수 없어 뺐다.
    //       같은 뼈대로 다시 받으면 아래에 한 줄씩 추가하면 된다.
    private static readonly string[][] ATTACK_LINKS =
    {
        new string[] { MONSTER + "Museroom.controller", MONSTER + "MuseroomAttack.fbx", "", "버섯" },
        new string[] { MONSTER + "Resource/Shadow.controller", MONSTER + "Resource/Attack/Shadow_Attack.fbx", "Energy Ball", "어둠" }
    };

    // 공격할 때 바꿔 보여줄 모델: 적 프리팹, 공격 fbx, 결과 창 이름
    private static readonly string[][] SWAP_LINKS =
    {
        new string[] { ENEMY_FOLDER + "/Resource/Enemy_Fire.prefab", MONSTER + "Resource/Attack/Fire_Attack.fbx", "불" },
        new string[] { ENEMY_FOLDER + "/Resource/Enemy_Water.prefab", MONSTER + "Resource/Attack/Water_Attack.fbx", "물" },
        new string[] { ENEMY_FOLDER + "/Resource/Enemy_Wind.prefab", MONSTER + "Resource/Attack/Wind_Attack.fbx", "바람" }
    };

    private const string ATTACK_MODEL_NAME = "AttackModel";

    [MenuItem(MENU_PATH)]
    private static void Run()
    {
        StringBuilder report = new StringBuilder();

        LinkPlayer(report);
        FixPlayerHitReturn(report);
        BuildGroundController(report);
        BuildEarthModel(report);
        for (int i = 0; i < ATTACK_LINKS.Length; i++)
        {
            string[] link = ATTACK_LINKS[i];
            LinkAttackState(link[0], link[1], link[2], link[3], report);
        }
        for (int i = 0; i < SWAP_LINKS.Length; i++)
        {
            string[] swap = SWAP_LINKS[i];
            LinkAttackModelSwap(swap[0], swap[1], swap[2], report);
        }
        LinkEnemies(report);
        BuildBossController(report);

        AssetDatabase.SaveAssets();
        Debug.Log("[AnimationAutoLinker]\n" + report.ToString());
        EditorUtility.DisplayDialog("애니메이션 자동 연결", report.ToString(), "확인");
    }

    // 1. 플레이어 맞음/죽음 모션
    private static void LinkPlayer(StringBuilder _report)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PLAYER_PREFAB);
        if (root == null)
        {
            _report.AppendLine("플레이어: Player 프리팹을 못 찾음");
            return;
        }

        if (root.GetComponent<PlayerHitDeathAnimator>() == null)
        {
            root.AddComponent<PlayerHitDeathAnimator>();
            PrefabUtility.SaveAsPrefabAsset(root, PLAYER_PREFAB);
            _report.AppendLine("플레이어: 맞음/죽음 모션 연결함");
        }
        else
        {
            _report.AppendLine("플레이어: 이미 연결됨");
        }

        PrefabUtility.UnloadPrefabContents(root);
    }

    // 1-2. 맞는 모션이 끝나면 움직이는 중이면 걷기, 아니면 대기로 (공격 모션과 같은 방식)
    private static void FixPlayerHitReturn(StringBuilder _report)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PLAYER_CONTROLLER);
        if (controller == null)
        {
            _report.AppendLine("플레이어 맞음 복귀: Player 컨트롤러를 못 찾음");
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState hit = FindState(sm, "Attacked");
        AnimatorState walk = FindState(sm, "Walk");
        AnimatorState idle = sm.defaultState;
        if (hit == null || walk == null || idle == null)
        {
            _report.AppendLine("플레이어 맞음 복귀: Attacked/Walk/기본 상태를 못 찾음");
            return;
        }

        // 맞는 순간 바로 재생 (지금 동작이 끝나길 기다리지 않음)
        AnimatorStateTransition[] anyTransitions = sm.anyStateTransitions;
        for (int i = 0; i < anyTransitions.Length; i++)
        {
            AnimatorStateTransition t = anyTransitions[i];
            if (t.destinationState != hit)
            {
                continue;
            }
            if (t.hasExitTime == true || t.duration > 0.1f)
            {
                t.hasExitTime = false;
                t.duration = 0.05f;
                EditorUtility.SetDirty(controller);
                _report.AppendLine("플레이어 맞음 반응: 맞는 순간 바로 나오게 고침");
            }
        }

        if (hit.transitions.Length > 0)
        {
            _report.AppendLine("플레이어 맞음 복귀: 이미 연결됨");
            return;
        }

        // 움직이는 중이면 맞는 모션이 거의 끝날 때 걷기로
        AnimatorStateTransition toWalk = hit.AddTransition(walk);
        toWalk.hasExitTime = true;
        toWalk.exitTime = 0.85f;
        toWalk.duration = 0.15f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        // 서 있으면 끝나고 대기로
        AnimatorStateTransition toIdle = hit.AddTransition(idle);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 0.9f;
        toIdle.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        _report.AppendLine("플레이어 맞음 복귀: 맞은 뒤 걷기/대기로 돌아가게 연결함");
    }

    // 2-1. 땅 몬스터 컨트롤러 (대기 기본, IsWalking 이면 달리기, IsAttacking 이면 공격)
    private static void BuildGroundController(StringBuilder _report)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(GROUND_CONTROLLER) != null)
        {
            _report.AppendLine("땅 컨트롤러: 이미 있음");
            return;
        }

        SetLoop(GROUND_IDLE);
        SetLoop(GROUND_RUN);
        SetLoop(GROUND_ATTACK);

        AnimationClip idle = FindClip(GROUND_IDLE, "");
        AnimationClip run = FindClip(GROUND_RUN, "");
        AnimationClip attack = FindClip(GROUND_ATTACK, "");
        if (idle == null || run == null || attack == null)
        {
            _report.AppendLine("땅 컨트롤러: Ground fbx 클립을 못 찾음 (Ground 폴더 확인)");
            return;
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GROUND_CONTROLLER);
        controller.AddParameter(WALK_PARAM, AnimatorControllerParameterType.Bool);
        controller.AddParameter(ATTACK_PARAM, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idle;
        AnimatorState runState = sm.AddState("Run");
        runState.motion = run;
        sm.defaultState = idleState;

        AddBoolTransition(idleState, runState, WALK_PARAM, true);
        AddBoolTransition(runState, idleState, WALK_PARAM, false);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        // 공격 상태는 다른 몬스터와 같은 방법으로 붙인다
        LinkAttackState(GROUND_CONTROLLER, GROUND_ATTACK, "", "땅", _report);
        _report.AppendLine("땅 컨트롤러: 새로 만듦 (대기/달리기/공격)");
    }

    // 2-2. 땅 몬스터 프리팹에 모델 넣기 (임시 캡슐 모양은 숨김)
    private static void BuildEarthModel(StringBuilder _report)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(EARTH_PREFAB);
        if (root == null)
        {
            _report.AppendLine("땅 몬스터: Enemy_Earth 프리팹을 못 찾음");
            return;
        }

        if (root.GetComponentInChildren<Animator>(true) != null)
        {
            _report.AppendLine("땅 몬스터: 모델이 이미 있음");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GROUND_IDLE);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(GROUND_CONTROLLER);
        if (modelAsset == null || controller == null)
        {
            _report.AppendLine("땅 몬스터: 모델 또는 컨트롤러가 없어 건너뜀");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
        model.name = "Model";
        // 캡슐(높이 2) 가운데가 기준이라 발이 바닥에 닿도록 1 내린다 (물 몬스터와 같은 값)
        model.transform.localPosition = new Vector3(0f, -1f, 0f);
        model.transform.localRotation = Quaternion.identity;

        Animator animator = model.GetComponent<Animator>();
        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        // 임시로 보이던 캡슐 모양 숨김
        MeshRenderer placeholder = root.GetComponent<MeshRenderer>();
        if (placeholder != null)
        {
            placeholder.enabled = false;
        }

        PrefabUtility.SaveAsPrefabAsset(root, EARTH_PREFAB);
        PrefabUtility.UnloadPrefabContents(root);
        _report.AppendLine("땅 몬스터: 모델 넣음 (크기/위치는 프리팹에서 조절)");
    }

    // 3. 컨트롤러에 공격 상태 추가 (기존 상태 어디서든 IsAttacking 이면 공격, 꺼지면 기본 상태로)
    private static void LinkAttackState(string _sController, string _sFbx, string _sPrefer, string _sLabel, StringBuilder _report)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(_sController);
        if (controller == null)
        {
            _report.AppendLine(_sLabel + " 공격: 컨트롤러를 못 찾음");
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        if (FindState(sm, "Attack") != null)
        {
            _report.AppendLine(_sLabel + " 공격: 이미 연결됨");
            return;
        }

        SetLoop(_sFbx);
        AnimationClip clip = FindClip(_sFbx, _sPrefer);
        if (clip == null)
        {
            _report.AppendLine(_sLabel + " 공격: 공격 클립을 못 찾음 (" + _sFbx + ")");
            return;
        }

        if (HasParameter(controller, ATTACK_PARAM) == false)
        {
            controller.AddParameter(ATTACK_PARAM, AnimatorControllerParameterType.Bool);
        }

        ChildAnimatorState[] before = sm.states;
        AnimatorState attack = sm.AddState("Attack");
        attack.motion = clip;

        for (int i = 0; i < before.Length; i++)
        {
            AddBoolTransition(before[i].state, attack, ATTACK_PARAM, true);
        }

        if (sm.defaultState != null && sm.defaultState != attack)
        {
            AddBoolTransition(attack, sm.defaultState, ATTACK_PARAM, false);
        }

        EditorUtility.SetDirty(controller);
        _report.AppendLine(_sLabel + " 공격: 연결함 (" + clip.name + ")");
    }

    // 4. 적 걷기/공격 구동 컴포넌트
    private static void LinkEnemies(StringBuilder _report)
    {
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

            Animator animator = root.GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                _report.AppendLine(name + ": 모델/애니메이터 없음");
                PrefabUtility.UnloadPrefabContents(root);
                continue;
            }

            List<string> added = new List<string>();

            if (root.GetComponent<EnemyWalkAnimator>() == null
                && root.GetComponent<NavMeshAgent>() != null
                && HasParameter(animator.runtimeAnimatorController, WALK_PARAM) == true)
            {
                root.AddComponent<EnemyWalkAnimator>();
                added.Add("걷기");
            }

            if (root.GetComponent<EnemyAttackAnimator>() == null && root.GetComponent<EnemyAI>() != null)
            {
                root.AddComponent<EnemyAttackAnimator>();
                added.Add("공격");
            }

            // 쫓아올 때 플레이어를 바라보게
            if (root.GetComponent<EnemyFacePlayer>() == null && root.GetComponent<EnemyAI>() != null)
            {
                root.AddComponent<EnemyFacePlayer>();
                added.Add("플레이어 바라보기");
            }

            if (added.Count > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                _report.AppendLine(name + ": " + string.Join(", ", added) + " 연결함");
            }
            else
            {
                _report.AppendLine(name + ": 이미 연결됨");
            }

            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // 5. 보스 컨트롤러 (BossHead 가 보내는 Attack, Die 트리거)
    private static void BuildBossController(StringBuilder _report)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(BOSS_CONTROLLER) != null)
        {
            _report.AppendLine("보스 컨트롤러: 이미 있음");
            return;
        }

        AnimationClip attackClip = FindClip(BOSS_ATTACK, "");
        if (attackClip == null)
        {
            _report.AppendLine("보스 컨트롤러: boss_attack 클립을 못 찾음");
            return;
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(BOSS_CONTROLLER);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        AnimatorState attack = sm.AddState("Attack");
        attack.motion = attackClip;
        AnimatorState die = sm.AddState("Die");
        sm.defaultState = idle;

        // 대기에서 공격, 공격이 끝나면 대기로
        AnimatorStateTransition toAttack = idle.AddTransition(attack);
        toAttack.hasExitTime = false;
        toAttack.duration = 0.1f;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition back = attack.AddTransition(idle);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0.15f;

        // 어느 상태에서든 Die 로
        AnimatorStateTransition toDie = sm.AddAnyStateTransition(die);
        toDie.hasExitTime = false;
        toDie.duration = 0.1f;
        toDie.canTransitionToSelf = false;
        toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");

        EditorUtility.SetDirty(controller);
        _report.AppendLine("보스 컨트롤러: 새로 만듦 (머리의 Animator 에 연결 필요)");
    }

    // 6. 공격 전용 모델을 프리팹에 넣고 공격할 때만 보이게 연결
    private static void LinkAttackModelSwap(string _sPrefab, string _sAttackFbx, string _sLabel, StringBuilder _report)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(_sPrefab);
        if (root == null)
        {
            _report.AppendLine(_sLabel + " 공격 모델: 프리팹을 못 찾음");
            return;
        }

        if (root.transform.Find(ATTACK_MODEL_NAME) != null || FindDeep(root.transform, ATTACK_MODEL_NAME) != null)
        {
            _report.AppendLine(_sLabel + " 공격 모델: 이미 연결됨");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        Animator normalAnimator = root.GetComponentInChildren<Animator>(true);
        GameObject attackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(_sAttackFbx);
        AnimatorController attackController = BuildAttackOnlyController(_sAttackFbx);
        if (normalAnimator == null || attackAsset == null || attackController == null)
        {
            _report.AppendLine(_sLabel + " 공격 모델: 기존 모델, 공격 fbx 또는 클립이 없어 건너뜀");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        Transform normal = normalAnimator.transform;
        GameObject attack = (GameObject)PrefabUtility.InstantiatePrefab(attackAsset, normal.parent);
        attack.name = ATTACK_MODEL_NAME;
        // 기존 모델보다 뒤에 둬야 다른 스크립트가 기존 모델의 애니메이터를 먼저 찾는다
        attack.transform.SetAsLastSibling();
        attack.transform.localScale = normal.localScale;

        Animator attackAnimator = attack.GetComponent<Animator>();
        if (attackAnimator == null)
        {
            attackAnimator = attack.AddComponent<Animator>();
        }
        attackAnimator.runtimeAnimatorController = attackController;
        attackAnimator.applyRootMotion = false;

        int angle = AlignModel(normal, attack.transform);
        CopyMaterials(normal.gameObject, attack);

        EnemyAttackModelSwap swap = root.GetComponent<EnemyAttackModelSwap>();
        if (swap == null)
        {
            swap = root.AddComponent<EnemyAttackModelSwap>();
        }
        SerializedObject so = new SerializedObject(swap);
        so.FindProperty("normalModel").objectReferenceValue = normal.gameObject;
        so.FindProperty("attackModel").objectReferenceValue = attack;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, _sPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        _report.AppendLine(_sLabel + " 공격 모델: 연결함 (방향 " + angle + "도 보정)");
    }

    // 공격 모션 하나만 반복하는 컨트롤러 (공격 fbx 옆에 만든다)
    private static AnimatorController BuildAttackOnlyController(string _sAttackFbx)
    {
        string path = System.IO.Path.ChangeExtension(_sAttackFbx, null) + "_Only.controller";
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null)
        {
            return existing;
        }

        SetLoop(_sAttackFbx);
        AnimationClip clip = FindClip(_sAttackFbx, "");
        if (clip == null)
        {
            return null;
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorState state = controller.layers[0].stateMachine.AddState("Attack");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // 공격 모델을 Y축으로 0/90/180/270도 돌려 보며 기존 모델과 가장 잘 겹치는 방향과 위치로 맞춘다 (맞춘 각도 반환)
    private static int AlignModel(Transform _normal, Transform _attack)
    {
        Vector3[] target = SampleWorldVertices(_normal.gameObject);
        int bestAngle = 0;
        float bestError = float.MaxValue;
        Vector3 bestOffset = Vector3.zero;

        for (int angle = 0; angle < 360; angle += 90)
        {
            _attack.localRotation = _normal.localRotation * Quaternion.Euler(0f, angle, 0f);
            _attack.localPosition = _normal.localPosition;

            Vector3[] moved = SampleWorldVertices(_attack.gameObject);
            if (target.Length == 0 || moved.Length == 0)
            {
                continue;
            }

            Vector3 offset = Center(target) - Center(moved);
            float error = 0f;
            for (int i = 0; i < moved.Length; i++)
            {
                error += NearestDistance(moved[i] + offset, target);
            }

            if (error < bestError)
            {
                bestError = error;
                bestAngle = angle;
                bestOffset = offset;
            }
        }

        _attack.localRotation = _normal.localRotation * Quaternion.Euler(0f, bestAngle, 0f);
        _attack.localPosition = _normal.localPosition;
        _attack.position = _attack.position + bestOffset;
        return bestAngle;
    }

    // 모델의 가장 큰 메시에서 꼭짓점을 최대 200개 골라 월드 좌표로 (기본 자세 기준)
    private static Vector3[] SampleWorldVertices(GameObject _model)
    {
        Mesh bestMesh = null;
        Transform bestTransform = null;
        Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Mesh mesh = null;
            SkinnedMeshRenderer skinned = renderers[i] as SkinnedMeshRenderer;
            if (skinned != null)
            {
                mesh = skinned.sharedMesh;
            }
            else
            {
                MeshFilter filter = renderers[i].GetComponent<MeshFilter>();
                if (filter != null)
                {
                    mesh = filter.sharedMesh;
                }
            }
            if (mesh == null)
            {
                continue;
            }
            if (bestMesh == null || mesh.vertexCount > bestMesh.vertexCount)
            {
                bestMesh = mesh;
                bestTransform = renderers[i].transform;
            }
        }

        if (bestMesh == null)
        {
            return new Vector3[0];
        }

        Vector3[] vertices = bestMesh.vertices;
        int step = Mathf.Max(1, vertices.Length / 200);
        List<Vector3> result = new List<Vector3>();
        for (int i = 0; i < vertices.Length; i += step)
        {
            result.Add(bestTransform.TransformPoint(vertices[i]));
        }
        return result.ToArray();
    }

    private static Vector3 Center(Vector3[] _points)
    {
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < _points.Length; i++)
        {
            sum += _points[i];
        }
        return sum / Mathf.Max(1, _points.Length);
    }

    private static float NearestDistance(Vector3 _point, Vector3[] _targets)
    {
        float best = float.MaxValue;
        for (int i = 0; i < _targets.Length; i++)
        {
            float d = (_targets[i] - _point).sqrMagnitude;
            if (d < best)
            {
                best = d;
            }
        }
        return Mathf.Sqrt(best);
    }

    // 평소 모델과 같은 재질을 공격 모델에 입힌다 (재질 칸 수가 다르면 첫 재질로 채움)
    private static void CopyMaterials(GameObject _from, GameObject _to)
    {
        Renderer source = LargestRenderer(_from);
        if (source == null)
        {
            return;
        }
        Material[] sourceMaterials = source.sharedMaterials;
        if (sourceMaterials.Length == 0)
        {
            return;
        }

        Renderer[] targets = _to.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < targets.Length; i++)
        {
            Material[] mats = targets[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                if (m < sourceMaterials.Length && mats.Length == sourceMaterials.Length)
                {
                    mats[m] = sourceMaterials[m];
                }
                else
                {
                    mats[m] = sourceMaterials[0];
                }
            }
            targets[i].sharedMaterials = mats;
        }
    }

    private static Renderer LargestRenderer(GameObject _model)
    {
        Renderer best = null;
        int bestCount = -1;
        Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            int count = 0;
            SkinnedMeshRenderer skinned = renderers[i] as SkinnedMeshRenderer;
            if (skinned != null && skinned.sharedMesh != null)
            {
                count = skinned.sharedMesh.vertexCount;
            }
            MeshFilter filter = renderers[i].GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                count = filter.sharedMesh.vertexCount;
            }
            if (count > bestCount)
            {
                bestCount = count;
                best = renderers[i];
            }
        }
        return best;
    }

    private static Transform FindDeep(Transform _root, string _sName)
    {
        if (_root.name == _sName)
        {
            return _root;
        }
        foreach (Transform child in _root)
        {
            Transform found = FindDeep(child, _sName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    // bool 파라미터 조건으로 바로 넘어가는 전환
    private static void AddBoolTransition(AnimatorState _from, AnimatorState _to, string _sParam, bool _bValue)
    {
        AnimatorStateTransition t = _from.AddTransition(_to);
        t.hasExitTime = false;
        t.duration = 0.1f;
        AnimatorConditionMode mode = AnimatorConditionMode.IfNot;
        if (_bValue == true)
        {
            mode = AnimatorConditionMode.If;
        }
        t.AddCondition(mode, 0f, _sParam);
    }

    // fbx 의 모든 클립을 반복 재생으로 (이미 반복이면 다시 불러오지 않음)
    private static void SetLoop(string _sFbxPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(_sFbxPath) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }
        if (clips == null || clips.Length == 0)
        {
            return;
        }

        bool bChanged = false;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].loopTime == false)
            {
                clips[i].loopTime = true;
                bChanged = true;
            }
        }

        if (bChanged == true)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    private static AnimatorState FindState(AnimatorStateMachine _sm, string _sName)
    {
        ChildAnimatorState[] states = _sm.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state.name == _sName)
            {
                return states[i].state;
            }
        }
        return null;
    }

    // fbx 안의 실제 애니메이션 클립 (미리보기 클립 제외). _sPrefer 가 이름에 들어 있는 클립을 먼저 고른다
    private static AnimationClip FindClip(string _sFbxPath, string _sPrefer)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(_sFbxPath);
        AnimationClip first = null;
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
            if (string.IsNullOrEmpty(_sPrefer) == false && clip.name.Contains(_sPrefer) == true)
            {
                return clip;
            }
            if (first == null)
            {
                first = clip;
            }
        }
        return first;
    }

    private static bool HasParameter(RuntimeAnimatorController _runtime, string _sName)
    {
        AnimatorController controller = _runtime as AnimatorController;
        if (controller == null)
        {
            AnimatorOverrideController overrideController = _runtime as AnimatorOverrideController;
            if (overrideController != null)
            {
                controller = overrideController.runtimeAnimatorController as AnimatorController;
            }
        }
        if (controller == null)
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = controller.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == _sName)
            {
                return true;
            }
        }
        return false;
    }
}
