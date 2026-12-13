using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// 적 AI — 기획 몬스터 FSM/BT V1.0 기준 상태머신
///
/// [상태]
/// - Spawn       : 생성 무적, 행동 없음
/// - Idle        : 대기 (배회 후 대기, 사거리 안 쿨타임 대기)
/// - Patrol      : 스폰 위치 기준 배회
/// - Chase       : 대상 추적
/// - AttackReady : 대상, 위치, 방향 고정 후 준비
/// - Attack      : 피해 판정 (일반 경직 면역), 이 순간 쿨타임 시작
/// - Recovery    : 후딜레이
/// - Hit         : 피격 경직 (플레이어 직접 공격만, 시간 연장 없음)
/// - Stun        : 기절 (시간 갱신 없음)
/// - Return      : 최대 추적 거리 초과 시 스폰 위치로 복귀 (복귀 중 공격당하면 바로 추적)
/// - Dead        : 사망
///
/// [우선순위] Death > Stun > Hit > 공격 유지(준비~후딜) > Return > AttackReady > Chase > Patrol > Idle
/// 상태가 끝나면 Reevaluate 로 다음 상태를 고른다.
///
/// [수치] Monster 테이블(Tables/Monster.xlsx), 행 Id 는 프리팹 이름 (복제본의 (Clone) 제외)
///
/// [컴포넌트 설정]
/// - NavMeshAgent 부착 필수
/// - EnemyBase 와 같은 오브젝트에 부착
/// - Rigidbody 는 실행 시 Kinematic 으로 전환 (이동은 NavMeshAgent 전담, 충돌로 플레이어를 밀지 않게)
/// - 멀티: 호스트에서만 동작 (NetworkEnemy 가 클라이언트에서 끄고, 호스트 상태 값만 ApplyNetworkState 로 반영)
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyBase))]
public class EnemyAI : MonoBehaviour
{
    // ─────────────────────── 상태 열거형 ───────────────────────

    // 위험: EnemyAttackAnimator, EnemyAttackModelSwap, EnemyFacePlayer 가 Chase, Attack, Dead 를 읽으므로 기존 값 유지, 새 상태는 뒤에 추가
    public enum AIState { Idle, Patrol, Chase, Attack, Dead, Spawn, AttackReady, Recovery, Hit, Stun, Return }

    // ─────────────────────── 공통 값 (테이블에 몬스터별 값 없음) ───────────────────────

    // 기절 종료 후 경직 면역 (초)
    private const float STUN_END_HIT_IMMUNE = 2f;
    private const float SNAP_RADIUS = 6f; // NavMesh 찾는 반경(m)
    // 몸 충돌체를 이 높이(m)의 세운 기둥으로 맞춤 (김보민 12.08)
    private const float BODY_WALL_HEIGHT = 2.6f;
    private bool _bOffMeshWarned = false; // NavMesh 밖 경고를 한 번만
    // 복귀 시작 후 플레이어 인식 불가 (초)
    private const float RETURN_IGNORE_TIME = 2f;
    // 추적 정지 거리 = 공격 사거리 x 비율 (몸이 닿기 전에 멈춤)
    private const float STOP_DISTANCE_RATIO = 0.8f;
    // 스폰 위치 도착 판정 거리
    private const float RETURN_ARRIVE_DISTANCE = 0.5f;
    // 공격 대상 갱신 주기 (가장 가까운 플레이어 재탐색)
    private const float TARGET_REFRESH_INTERVAL = 0.5f;
    // 이동 방향으로 도는 빠르기 (QA 12.08)
    private const float MOVE_TURN_SPEED = 10f;

    // ─────────────────────── 내부 참조 ───────────────────────

    private NavMeshAgent _agent;
    private EnemyBase    _base;
    private MonsterRow   _row;
    private Transform    _target;

    // ─────────────────────── 런타임 상태 ───────────────────────

    public AIState CurrentState { get; private set; } = AIState.Idle;

    // 공격 준비와 공격 시간의 합 (공격 모션 배속 계산용, 정건희 12.10)
    // 위험: 멀티 참가자는 AI 가 꺼져 Start 에서 _row 를 못 읽으므로 테이블에서 바로 찾음
    public float AttackMotionTime
    {
        get
        {
            MonsterRow row = _row;
            if (row == null)
            {
                row = GameTables.GetMonster(GameTables.ToMonsterId(gameObject.name));
            }
            if (row == null)
            {
                return 0f;
            }
            return row.fAttackReady + row.fAttackTime;
        }
    }

    private Vector3 _vSpawnPosition;
    private Vector3 _vAttackDir = Vector3.forward;   // 공격 준비 때 고정한 방향
    private float   _fStateTimer = 0f;
    private float   _fCooldownTimer = 0f;
    private float   _fHitImmuneTimer = 0f;
    private float   _fStunImmuneTimer = 0f;
    private float   _fIgnoreTimer = 0f;              // 복귀 직후 인식 불가
    private float   _fTargetRefreshTimer = 0f;
    private bool    _bAware = false;                 // 플레이어 인식 중
    private bool    _bNeedReturn = false;            // 최대 추적 거리 초과로 복귀 필요

    private readonly List<Transform> _players = new List<Transform>();

    // 공격 준비부터 후딜레이까지 (대상 고정, 일반 행동 판정 안 함)
    private bool IsAttackSequence => CurrentState == AIState.AttackReady
                                  || CurrentState == AIState.Attack
                                  || CurrentState == AIState.Recovery;

    // ─────────────────────── 초기화 ───────────────────────

    private void Awake()
    {
        _agent          = GetComponent<NavMeshAgent>();
        _base           = GetComponent<EnemyBase>();

        // 물리 Rigidbody 와 NavMeshAgent 가 동시에 위치를 움직이면 서로 밀어내므로 Kinematic 으로 고정
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
        }

        // 몸 돌리기는 FaceMoveDirection 에서 직접 처리 (QA 12.08)
        // 위험: 길찾기 회전(초당 120도)이 느려 반대편 플레이어를 쫓을 때 뒷걸음질로 다가옴
        _agent.updateRotation = false;

        _base.OnDied += _ => TransitionTo(AIState.Dead);
        _base.OnDamaged += OnDamaged;

        GroundToVisual();
        FitBodyCollider();
    }

    // 모델 발밑과 몸 기준점 사이 높이 (기준점보다 아래면 음수, 월드 단위)
    private float _fVisualBottom = 0f;

    // 모델 발이 바닥에 닿도록 길찾기 높이(baseOffset)를 맞춤 (김보민 12.08)
    // 위험: 프리팹 baseOffset 이 모두 1 이라, 발밑이 기준점에 있는 모델(크기 줄인 몬스터 포함)은 땅에서 떠 보임
    private void GroundToVisual()
    {
        float fScaleY = transform.lossyScale.y;
        if (_agent == null || fScaleY <= 0.0001f)
        {
            return;
        }

        // 기본 자세(바인드)가 아닌 Idle 첫 자세로 발밑을 재도록 애니메이터를 한 번 적용 (정건희 12.10)
        // 위험: 생성 직후엔 아직 자세가 적용되기 전이라, 버섯처럼 Idle 이 기본 자세보다 높은 모델은 몸 기둥과 0.7m 정도 어긋남
        Animator[] animators = GetComponentsInChildren<Animator>();
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i].runtimeAnimatorController != null && animators[i].isActiveAndEnabled == true)
            {
                animators[i].Update(0f);
            }
        }

        bool bFound = false;
        float fMinY = 0f;
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            // 모델만 봄 (체력바, 이펙트, 파티클 제외)
            if (r is SkinnedMeshRenderer == false && r is MeshRenderer == false)
            {
                continue;
            }
            if (r.gameObject == gameObject || r.GetComponentInParent<Canvas>(true) != null)
            {
                continue;
            }
            if (r.gameObject.name.StartsWith("VFX") == true)
            {
                continue;
            }
            float fBottom = GetRendererBottom(r);
            if (bFound == false || fBottom < fMinY)
            {
                fMinY = fBottom;
                bFound = true;
            }
        }
        if (bFound == false)
        {
            return;
        }

        _fVisualBottom = fMinY - transform.position.y;
        // 기준점이 바닥에서 이만큼 떠야 발이 바닥에 닿음
        float fOffset = -_fVisualBottom / fScaleY;
        _agent.baseOffset = Mathf.Max(0f, fOffset);
    }

    // 모델의 실제 발밑 높이 (김보민 12.10)
    // 위험: 뼈대 모델(SkinnedMeshRenderer)의 bounds 는 실제 몸보다 훨씬 크게 잡혀 있어, 그대로 쓰면 몬스터가 공중에 떠 보임
    private static Mesh _bakeMesh = null;
    private static float GetRendererBottom(Renderer _r)
    {
        SkinnedMeshRenderer skin = _r as SkinnedMeshRenderer;
        if (skin == null || skin.sharedMesh == null)
        {
            return _r.bounds.min.y;
        }

        if (_bakeMesh == null)
        {
            _bakeMesh = new Mesh();
        }
        // 지금 자세 그대로 점을 구워서 가장 낮은 점을 찾음 (크기 반영)
        skin.BakeMesh(_bakeMesh, true);
        Vector3[] verts = _bakeMesh.vertices;
        if (verts.Length == 0)
        {
            return _r.bounds.min.y;
        }

        Transform t = skin.transform;
        float fMin = float.MaxValue;
        for (int i = 0; i < verts.Length; i++)
        {
            float fY = t.position.y + (t.rotation * verts[i]).y;
            if (fY < fMin)
            {
                fMin = fY;
            }
        }
        return fMin;
    }

    // 몸 충돌체를 땅에서부터 세운 높은 기둥으로 맞춤 (김보민 12.08)
    // 위험: 크기를 줄인 몬스터는 캡슐이 낮고 절반이 땅에 묻혀, 둥근 윗면을 플레이어가 타고 올라가 떠 있거나 끼어서 못 움직임
    private void FitBodyCollider()
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null || capsule.isTrigger == true || capsule.direction != 1)
        {
            return;
        }

        float fScaleY = transform.lossyScale.y;
        if (fScaleY <= 0.0001f)
        {
            return;
        }

        float fHeight = BODY_WALL_HEIGHT / fScaleY;
        // 캡슐 높이는 지름보다 작을 수 없음
        if (fHeight < capsule.radius * 2f)
        {
            fHeight = capsule.radius * 2f;
        }
        capsule.height = fHeight;
        // 기둥 아래끝을 모델 발밑에 맞춤
        float fBottomLocal = Mathf.Min(0f, _fVisualBottom / fScaleY);
        capsule.center = new Vector3(capsule.center.x, fBottomLocal + fHeight * 0.5f, capsule.center.z);

        // 길찾기 회피 반지름을 몸 캡슐 반지름과 같게 맞춤 (정건희 12.10)
        // 위험: Kinematic 몬스터끼리는 물리로 밀어내지 않아, 회피 반지름이 몸보다 작으면 몸끼리 겹침 (1_1 몸 0.85, 회피 0.5)
        if (_agent != null)
        {
            _agent.radius = capsule.radius;
        }
    }

    // 몸이 봐야 할 방향 (김보민 12.10)
    // 위험: 타이틀에서 시작하면 네트워크 세션이라 NetworkTransform 이 매 틱 몸 방향을 지난 값으로 되돌림.
    // transform.rotation 을 기준으로 조금씩 돌리면 계속 되돌려져 스폰 때 방향에 멈춤. 그래서 방향을 따로 기억하고 매 틱 다시 넣음
    private Quaternion _qFacing = Quaternion.identity;
    private bool _bFacingInit = false;
    public Quaternion DesiredRotation
    {
        get
        {
            return _bFacingInit == true ? _qFacing : transform.rotation;
        }
    }

    // 쫓을 대상이 있는지 (F10 방향 확인용) 김보민 12.13 디버그 키 F8 에서 F10 으로 변경
    public bool HasTarget
    {
        get
        {
            return _target != null;
        }
    }

    private void SetFacing(Quaternion _qRot)
    {
        _qFacing = _qRot;
        _bFacingInit = true;
        transform.rotation = _qRot;
    }

    private void LateUpdate()
    {
        if (_bFacingInit == true && CurrentState != AIState.Dead)
        {
            transform.rotation = _qFacing;
        }
    }

    private void Start()
    {
        SetFacing(transform.rotation);
        // 배회 중심을 여기서 다시 기록 (김보민 12.01)
        // 위험: 네트워크 생성은 원점에서 만들어진 뒤 자리로 옮겨져서 Awake 에서 잰 위치는 (0,0,0), 그대로 두면 모든 몬스터가 1층 포탈 주변에 몰림
        _vSpawnPosition = transform.position;

        _row = GameTables.GetMonster(GameTables.ToMonsterId(gameObject.name));
        if (_row == null)
        {
            Debug.LogError("[EnemyAI] " + gameObject.name + " 의 Monster 테이블 행이 없어 AI 를 끕니다. Tables/Monster.xlsx 의 Id 를 프리팹 이름과 맞추세요.");
            enabled = false;
            return;
        }

        _agent.speed = _base.MoveSpeed;
        // 플레이어 중심까지 파고들지 않도록 공격 사거리 안쪽에서 정지
        _agent.stoppingDistance = _row.fAttackRange * STOP_DISTANCE_RATIO;

        // 스폰 자리가 NavMesh 에서 살짝 떠 있거나 묻혀 있으면 가장 가까운 NavMesh 로 옮김 (김보민 12.07)
        SnapToNavMesh();

        TransitionTo(AIState.Spawn);
    }

    private void OnDestroy()
    {
        if (_base != null)
        {
            _base.OnDamaged -= OnDamaged;
        }
    }

    // ─────────────────────── 업데이트 ───────────────────────

    private void Update()
    {
        if (CurrentState == AIState.Dead)
        {
            return;
        }

        // 층 이동 중(확인창, 로딩)에는 공격과 추적을 멈추고 제자리 대기 (김보민 12.07)
        if (IsFloorMoving() == true)
        {
            HoldForFloorMove();
            return;
        }

        // NavMesh 밖이면 길찾기 명령이 전부 오류라서, 다시 올려 보고 안 되면 이번 프레임은 쉼 (김보민 12.07)
        if (_agent.enabled == true && _agent.isOnNavMesh == false)
        {
            SnapToNavMesh();
            if (_agent.isOnNavMesh == false)
            {
                return;
            }
        }

        float fDt = Time.deltaTime;
        _fStateTimer      -= fDt;
        _fCooldownTimer   -= fDt;
        _fHitImmuneTimer  -= fDt;
        _fStunImmuneTimer -= fDt;
        _fIgnoreTimer     -= fDt;

        // 공격 준비부터 후딜레이까지는 대상을 바꾸지 않음
        _fTargetRefreshTimer -= fDt;
        if (_fTargetRefreshTimer <= 0f && IsAttackSequence == false)
        {
            _fTargetRefreshTimer = TARGET_REFRESH_INTERVAL;
            // 살아 있는 플레이어가 없으면 null
            _target = NetworkPlayerAvatar.FindNearestPlayer(transform.position);
        }

        switch (CurrentState)
        {
            case AIState.Spawn:
                UpdateSpawn();
                break;
            case AIState.Idle:
                UpdateIdle();
                break;
            case AIState.Patrol:
                UpdatePatrol();
                break;
            case AIState.Chase:
                UpdateChase();
                break;
            case AIState.AttackReady:
                UpdateAttackReady();
                break;
            case AIState.Attack:
                UpdateAttack();
                break;
            case AIState.Recovery:
                UpdateRecovery();
                break;
            case AIState.Hit:
                UpdateHit();
                break;
            case AIState.Stun:
                UpdateStun();
                break;
            case AIState.Return:
                UpdateReturn();
                break;
        }

        if (CurrentState == AIState.Chase || CurrentState == AIState.Patrol || CurrentState == AIState.Return)
        {
            FaceMoveDirection();
        }

        // 쫓다가 멈춰 섰거나 공격 후딜레이 중이면 플레이어 쪽을 봄 (김보민 12.10)
        // 위험: 이동 방향만 보면 사거리 안에서 멈춘 몬스터가 마지막으로 걷던 쪽(옆이나 뒤)을 계속 봄
        if (CurrentState == AIState.Recovery || (CurrentState == AIState.Chase && IsAlmostStopped() == true))
        {
            LookAtTarget();
        }
    }

    // 길찾기 속도가 거의 0 인지
    private bool IsAlmostStopped()
    {
        if (_agent.enabled == false)
        {
            return true;
        }
        Vector3 vVel = _agent.velocity;
        vVel.y = 0f;
        return vVel.sqrMagnitude < 0.04f;
    }

    // ─────────────────────── 상태별 업데이트 ───────────────────────

    private void UpdateSpawn()
    {
        if (_fStateTimer > 0f)
        {
            return;
        }
        _base.SetSpawnInvincible(false);
        Reevaluate();
    }

    private void UpdateIdle()
    {
        // 사거리 안에서 쿨타임 대기 중이면 대상 바라보기
        if (_bAware == true)
        {
            LookAtTarget();
        }
        Reevaluate();
    }

    private void UpdatePatrol()
    {
        // 배회 완료 시 대기 (대기 타이머는 Idle 진입 때 초기화)
        if (_agent.pathPending == false && _agent.remainingDistance <= _agent.stoppingDistance)
        {
            TransitionTo(AIState.Idle);
            return;
        }
        Reevaluate();
    }

    private void UpdateChase()
    {
        // 최대 추적 거리 초과 시 복귀 필요
        if (DistanceFromSpawn() > _row.fMaxChaseDistance)
        {
            _bNeedReturn = true;
        }

        Reevaluate();
        if (CurrentState == AIState.Chase && _target != null)
        {
            _agent.SetDestination(_target.position);
        }
    }

    private void UpdateAttackReady()
    {
        if (_fStateTimer <= 0f)
        {
            TransitionTo(AIState.Attack);
        }
    }

    private void UpdateAttack()
    {
        if (_fStateTimer <= 0f)
        {
            TransitionTo(AIState.Recovery);
        }
    }

    private void UpdateHit()
    {
        if (_fStateTimer > 0f)
        {
            return;
        }
        _fHitImmuneTimer = _row.fHitImmune;
        Reevaluate();
    }

    private void UpdateStun()
    {
        if (_fStateTimer > 0f)
        {
            return;
        }
        _fStunImmuneTimer = _row.fStunImmune;
        _fHitImmuneTimer = Mathf.Max(_fHitImmuneTimer, STUN_END_HIT_IMMUNE);
        Reevaluate();
    }

    private void UpdateReturn()
    {
        if (_agent.pathPending == true)
        {
            return;
        }
        if (_agent.remainingDistance <= RETURN_ARRIVE_DISTANCE)
        {
            _bNeedReturn = false;
            Reevaluate();
        }
    }

    // 후딜레이가 끝나면 재판정
    private void UpdateRecovery()
    {
        if (_fStateTimer <= 0f)
        {
            Reevaluate();
        }
    }

    // ─────────────────────── 상태 재판정 ───────────────────────

    // 우선순위대로 다음 상태를 골라 바뀌었을 때만 전환
    private void Reevaluate()
    {
        AIState next = Decide();
        if (next != CurrentState)
        {
            TransitionTo(next);
        }
    }

    private AIState Decide()
    {
        if (_bNeedReturn == true)
        {
            return AIState.Return;
        }

        UpdateAwareness();

        if (_bAware == true)
        {
            if (IsTargetInRange(_row.fAttackRange) == false)
            {
                return AIState.Chase;
            }
            return _fCooldownTimer <= 0f ? AIState.AttackReady : AIState.Idle;
        }

        // 미인식: 배회 중이면 유지, 대기 중이면 대기 시간이 끝난 뒤 배회
        if (CurrentState == AIState.Patrol)
        {
            return AIState.Patrol;
        }
        if (CurrentState == AIState.Idle && _fStateTimer > 0f)
        {
            return AIState.Idle;
        }
        return CurrentState == AIState.Idle ? AIState.Patrol : AIState.Idle;
    }

    // 인식 범위 안에 들어오면 인식, 인식 상실 거리 밖이면 상실
    private void UpdateAwareness()
    {
        if (_target == null)
        {
            _bAware = false;
            return;
        }

        float fDist = FlatDistance(_target.position);
        if (_bAware == false && _fIgnoreTimer <= 0f && fDist <= _row.fDetectRange)
        {
            _bAware = true;
        }
        else if (_bAware == true && fDist > _row.fLoseRange)
        {
            _bAware = false;
        }
    }

    // ─────────────────────── 피격, 기절 ───────────────────────

    // 피해를 받았을 때 (호스트/싱글, 사망하지 않은 경우만 EnemyBase 가 호출)
    private void OnDamaged(bool _bDirectHit)
    {
        if (CurrentState == AIState.Dead || CurrentState == AIState.Spawn || _row == null)
        {
            return;
        }

        // 인식 못 한 상태(복귀 중 포함)에서 공격당하면 바로 추적
        if (_bAware == false)
        {
            _target = NetworkPlayerAvatar.FindNearestPlayer(transform.position);
            if (_target != null)
            {
                _bAware = true;
                _bNeedReturn = false;
                _fIgnoreTimer = 0f;
                if (IsAttackSequence == false && CurrentState != AIState.Hit && CurrentState != AIState.Stun)
                {
                    TransitionTo(AIState.Chase);
                }
            }
        }

        // 플레이어 직접 공격만 경직 (공격 중 슈퍼아머, 경직/기절 중 연장 없음, 면역 시간)
        if (_bDirectHit == true
            && CurrentState != AIState.Attack
            && CurrentState != AIState.Hit
            && CurrentState != AIState.Stun
            && _fHitImmuneTimer <= 0f)
        {
            TransitionTo(AIState.Hit);
        }
    }

    /// <summary>기절 적용 (EnemyStatusEffect 가 호출). 기절 중이거나 면역이면 false (시간 갱신 없음)</summary>
    public bool TryStun(float _fDuration)
    {
        if (_row == null || enabled == false)
        {
            return false;
        }
        if (CurrentState == AIState.Dead || CurrentState == AIState.Spawn || CurrentState == AIState.Stun)
        {
            return false;
        }
        if (_fStunImmuneTimer > 0f)
        {
            return false;
        }

        TransitionTo(AIState.Stun);
        _fStateTimer = _fDuration;
        return true;
    }

    /// <summary>멀티 참가자: 호스트가 보낸 상태만 반영 (AI 가 꺼져 있어 진입 처리는 하지 않음, NetworkEnemy 에서 호출)</summary>
    public void ApplyNetworkState(AIState _eState)
    {
        // 위험: 사망 알림이 상태보다 먼저 오면 이전 상태로 되돌아가지 않게 사망은 유지
        if (CurrentState == AIState.Dead)
        {
            return;
        }
        CurrentState = _eState;
    }

    // ─────────────────────── 상태 전환 ───────────────────────

    private void TransitionTo(AIState _newState)
    {
        CurrentState = _newState;
        OnEnterState(_newState);
    }

    private void OnEnterState(AIState _state)
    {
        switch (_state)
        {
            case AIState.Spawn:
                StopAgent();
                _base.SetSpawnInvincible(true);
                _fStateTimer = _row.fSpawnInvincible;
                break;

            case AIState.Idle:
                StopAgent();
                _fStateTimer = _row.fPatrolWait;
                break;

            case AIState.Patrol:
                _agent.isStopped = false;
                SetRandomPatrolDestination();
                break;

            case AIState.Chase:
                _agent.isStopped = false;
                break;

            case AIState.AttackReady:
                StopAgent();
                LockAttackDirection();
                _fStateTimer = _row.fAttackReady;
                break;

            case AIState.Attack:
                // 쿨타임은 실제 공격 시작 때부터
                _fCooldownTimer = _row.fAttackCooldown;
                _fStateTimer = _row.fAttackTime;
                ApplyAttackDamage();
                break;

            case AIState.Recovery:
                _fStateTimer = _row.fRecovery;
                break;

            case AIState.Hit:
                StopAgent();
                _fStateTimer = _row.fHitTime;
                break;

            case AIState.Stun:
                StopAgent();
                break;

            case AIState.Return:
                _bAware = false;
                _fIgnoreTimer = RETURN_IGNORE_TIME;
                _agent.isStopped = false;
                _agent.SetDestination(_vSpawnPosition);
                break;

            case AIState.Dead:
                // 멀티 클라이언트에서는 에이전트가 이미 꺼져 있음 (꺼진 에이전트에 isStopped 설정 시 오류)
                if (_agent.enabled == true)
                {
                    _agent.isStopped = true;
                    _agent.enabled   = false;
                }
                enabled = false;
                break;
        }
    }

    // 제자리 정지 (위험: isStopped 만으로는 가속도로 미끄러지며 플레이어를 밀어냄)
    // NavMesh 위에 없으면 반경 안 가장 가까운 NavMesh 지점으로 옮김
    private void SnapToNavMesh()
    {
        if (_agent == null || _agent.enabled == false || _agent.isOnNavMesh == true)
        {
            return;
        }
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, SNAP_RADIUS, NavMesh.AllAreas) == true)
        {
            _agent.Warp(hit.position);
            _vSpawnPosition = hit.position;
        }
        else if (_bOffMeshWarned == false)
        {
            _bOffMeshWarned = true;
            Debug.LogWarning("[EnemyAI] " + gameObject.name + " 근처 " + SNAP_RADIUS + "m 안에 NavMesh 가 없음 (위치 " + transform.position + "). 스폰 포인트 위치나 NavMesh Bake 확인");
        }
    }

    private void StopAgent()
    {
        if (_agent.enabled == false)
        {
            return;
        }
        // NavMesh 위에 없으면 멈춤 명령이 오류가 나서 건너뜀 (김보민 12.07)
        if (_agent.isOnNavMesh == false)
        {
            return;
        }
        _agent.isStopped = true;
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;
    }

    // ─────────────────────── 공격 ───────────────────────

    // 공격 준비 때 대상 쪽 방향을 고정하고 그쪽을 바로 봄
    private void LockAttackDirection()
    {
        if (_target != null)
        {
            Vector3 vDir = _target.position - transform.position;
            vDir.y = 0f;
            if (vDir.sqrMagnitude > 0.01f)
            {
                _vAttackDir = vDir.normalized;
                SetFacing(Quaternion.LookRotation(_vAttackDir));
                return;
            }
        }
        _vAttackDir = DesiredRotation * Vector3.forward;
    }

    // 고정한 방향 기준 범위 안의 플레이어 모두에게 피해 (멀티는 상대 PC 에서 적용)
    private void ApplyAttackDamage()
    {
        NetworkPlayerAvatar.GetAlivePlayers(_players);
        for (int i = 0; i < _players.Count; i++)
        {
            if (IsInAttackShape(_players[i].position) == false)
            {
                continue;
            }

            if (PlayerController.Instance != null && _players[i] == PlayerController.Instance.transform)
            {
                if (PlayerStats.Instance != null)
                {
                    PlayerStats.Instance.TakeDamage(_base.AttackPower);
                }
                continue;
            }

            NetworkPlayerAvatar avatar = _players[i].GetComponent<NetworkPlayerAvatar>();
            if (avatar != null)
            {
                avatar.RPC_TakeDamage(_base.AttackPower);
            }
        }
    }

    // 판정 모양 (부채꼴, 원형, 직선형) 안인지
    private bool IsInAttackShape(Vector3 _vPos)
    {
        Vector3 vLocal = _vPos - transform.position;
        vLocal.y = 0f;

        if (_row.AttackShape == MonsterAttackShape.Circle)
        {
            return vLocal.magnitude <= _row.fHitRadius;
        }

        if (_row.AttackShape == MonsterAttackShape.Line)
        {
            float fForward = Vector3.Dot(vLocal, _vAttackDir);
            float fSide = Vector3.Cross(_vAttackDir, vLocal).magnitude;
            return fForward >= 0f && fForward <= _row.fHitRadius && fSide <= _row.fLineWidth * 0.5f;
        }

        if (vLocal.magnitude > _row.fHitRadius)
        {
            return false;
        }
        return Vector3.Angle(_vAttackDir, vLocal) <= _row.fAttackAngle * 0.5f;
    }

    // ─────────────────────── 유틸 ───────────────────────

    // 씬 로딩 중이거나 층 이동 확인창이 열려 있는지 (김보민 12.07)
    private bool IsFloorMoving()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsSceneLoading == true)
        {
            return true;
        }
        if (ConfirmDialogUI.Instance != null && ConfirmDialogUI.Instance.IsOpen == true)
        {
            return true;
        }
        return false;
    }

    // 공격 흐름을 끊고 대기로 돌림, 이동 취소 후에는 대기에서 다시 판정 (김보민 12.07)
    private void HoldForFloorMove()
    {
        // 생성 중은 원래 공격하지 않으므로 그대로 둠
        if (CurrentState == AIState.Spawn || CurrentState == AIState.Idle)
        {
            return;
        }
        if (_agent.enabled == true && _agent.isOnNavMesh == true)
        {
            TransitionTo(AIState.Idle);
        }
        else
        {
            CurrentState = AIState.Idle;
        }
    }

    private bool IsTargetInRange(float _fRange)
    {
        if (_target == null)
        {
            return false;
        }
        return FlatDistance(_target.position) <= _fRange;
    }

    // 높이를 뺀 바닥 거리 (위험: 에이전트 Base Offset 만큼 몬스터 기준점이 떠 있어 3D 거리는 실제보다 멀게 나옴)
    private float FlatDistance(Vector3 _vPos)
    {
        Vector3 vDiff = _vPos - transform.position;
        vDiff.y = 0f;
        return vDiff.magnitude;
    }

    private float DistanceFromSpawn()
    {
        Vector3 vDiff = transform.position - _vSpawnPosition;
        vDiff.y = 0f;
        return vDiff.magnitude;
    }

    private void LookAtTarget()
    {
        if (_target == null)
        {
            return;
        }
        Vector3 vDir = _target.position - transform.position;
        vDir.y = 0f;
        if (vDir.sqrMagnitude > 0.01f)
        {
            SetFacing(Quaternion.Slerp(DesiredRotation, Quaternion.LookRotation(vDir), 10f * Time.deltaTime));
        }
    }

    // 실제로 움직이는 방향을 바라봄 (QA 12.08)
    private void FaceMoveDirection()
    {
        if (_agent.enabled == false || _agent.isOnNavMesh == false)
        {
            return;
        }
        Vector3 vDir = _agent.velocity;
        vDir.y = 0f;
        if (vDir.sqrMagnitude < 0.01f)
        {
            return;
        }
        SetFacing(Quaternion.Slerp(DesiredRotation, Quaternion.LookRotation(vDir), MOVE_TURN_SPEED * Time.deltaTime));
    }

    private void SetRandomPatrolDestination()
    {
        // 스폰 지점 기준 랜덤 배회 위치
        Vector3 vRandom = Random.insideUnitSphere * _row.fPatrolRadius;
        vRandom.y = 0f;
        Vector3 vTarget = _vSpawnPosition + vRandom;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(vTarget, out hit, _row.fPatrolRadius, NavMesh.AllAreas) == true)
        {
            _agent.SetDestination(hit.position);
        }
    }

    // ─────────────────────── 에디터 기즈모 ───────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (_row == null)
        {
            return;
        }

        // 인식 범위
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, _row.fDetectRange);

        // 인식 상실 거리
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.15f);
        Gizmos.DrawWireSphere(transform.position, _row.fLoseRange);

        // 배회 반경과 최대 추적 거리 (스폰 위치 기준)
        Gizmos.color = new Color(0f, 1f, 1f, 0.15f);
        Gizmos.DrawWireSphere(_vSpawnPosition, _row.fPatrolRadius);
        Gizmos.color = new Color(1f, 0f, 1f, 0.1f);
        Gizmos.DrawWireSphere(_vSpawnPosition, _row.fMaxChaseDistance);
    }
#endif
}
