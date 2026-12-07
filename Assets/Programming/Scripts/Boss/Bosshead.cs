// BossHead.cs
// 니드호그 보스의 머리 한 개 (왼쪽/오른쪽/가운데 공용)
// EnemyBase 를 상속해 체력/피격/HP바/방어력 공식을 그대로 재사용한다.
// 역할(HeadRole)에 따라 공격 패턴이 다르며, 가운데 머리는 좌우 머리가 모두 죽기 전까지 무적이다.
// 머리마다 담당 이동 구역(BossPlayerZone)에 플레이어가 들어오면 공격하고, 공격 수치는 BossNidhogg 에서 관리한다.
// 멀티: 공격 결정과 체력 계산은 호스트만 한다. 호스트가 보낸 공격을 각 PC 가 재생하고, 피해는 각 PC 가 자기 플레이어에게 적용한다.
// 담당: 김보민 (보스 패턴 구현: 정건)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossHead : EnemyBase
{
    // 머리 역할 구분
    public enum HeadRole
    {
        Left,    // 왼쪽 — 퇴로 차단 (투사체)
        Right,   // 오른쪽 — 공간 제한 (투사체 착탄 장판)
        Center   // 가운데 — 본체, 접근 차단 (부채꼴 휘두르기)
    }

    [Header("머리 역할")]
    public HeadRole role = HeadRole.Center;

    [Header("담당 이동 구역 (플레이어가 이 구역 안에 있으면 공격)")]
    [SerializeField] private BossPlayerZone playerZone;

    [Header("투사체 발사 위치 (왼쪽 머리, 비우면 머리 위치)")]
    [SerializeField] private Transform trMouth;

    [Header("연출")]
    [Tooltip("공격 시 Attack 트리거를 받을 애니메이터 (선택)")]
    [SerializeField] private Animator animator;

    private bool _bInvincible = false;
    private bool _bStopped = false;
    private bool _bAttacking = false;
    private bool _bRecovering = false;
    private float _fLastReadyTime = float.NegativeInfinity;
    private Transform _trPlayer;

    // 오른쪽 머리: 설치한 장판 (종류별 최대 개수 관리)
    private readonly List<GameObject> _moveFields = new List<GameObject>();
    private readonly List<GameObject> _attackFields = new List<GameObject>();
    // 오른쪽 머리: 날아가는 중인 장판 투사체 수 (개수 상한에 포함)
    private int _nMoveInFlight = 0;
    private int _nAttackInFlight = 0;

    // 발사 전 예고 존 (공격 취소 시 즉시 제거)
    private readonly List<GameObject> _listPreFireZone = new List<GameObject>();

    // 가운데 머리 호(띠) 예고 메시 (반경, 각도가 바뀌면 다시 생성)
    private Mesh _meshSector;
    private float _fSectorMeshInner = 0f;
    private float _fSectorMeshOuter = 0f;
    private float _fSectorMeshAngle = 0f;
    private bool _bArcWarned = false;

    public HeadRole Role => role;

    // 담당 이동 구역 (가운데 머리 구역 승계용)
    public BossPlayerZone Zone => playerZone;

    // 무적이거나 죽은 머리는 피해와 적중 효과를 받지 않음
    public override bool IsDamageable => base.IsDamageable == true && _bInvincible == false;

    // 현재 공격 중인지 (AttackReady 예고부터 공격 실행까지, 후딜레이 제외). 죽었으면 false
    public bool IsAttacking => _bAttacking == true && IsDead == false;

    private BossNidhogg Boss => BossNidhogg.Instance;

    protected override void Awake()
    {
        base.Awake();

        // 가운데 머리는 시작 시 무적 (좌우 머리가 모두 죽으면 해제)
        if (role == HeadRole.Center)
        {
            _bInvincible = true;
        }
    }

    private void Start()
    {
        GameObject objPlayer = GameObject.FindWithTag("Player");
        if (objPlayer != null)
        {
            _trPlayer = objPlayer.transform;
        }
    }

    protected override void Update()
    {
        base.Update();

        if (IsDead == true || _bStopped == true || _trPlayer == null || Boss == null)
        {
            return;
        }

        // 멀티 참가자는 공격을 결정하지 않음 (호스트가 보낸 공격만 재생)
        if (NetworkPlayerAvatar.IsSessionClient == true)
        {
            return;
        }

        // 공격 간격은 AttackReady 시작 기준, 후딜레이 중에는 다음 공격 금지
        if (_bAttacking == true || _bRecovering == true || Time.time - _fLastReadyTime < GetAttackInterval())
        {
            return;
        }
        if (role == HeadRole.Right && CanCastField() == false)
        {
            return;
        }
        if (Boss.CanHeadAttack(this) == true)
        {
            Transform trTarget = FindTargetInZone();
            if (trTarget == null)
            {
                return;
            }
            // 가운데: 호 바깥 반지름(a)보다 먼 대상은 공격 안 함
            if (role == HeadRole.Center && IsInArcReach(trTarget.position) == false)
            {
                return;
            }
            StartCoroutine(AttackRoutine(trTarget));
        }
    }

    // 공격력 설정 (BossNidhogg 가 Boss 테이블 적용 시 호출, 3층 배율 적용 전 값)
    public void SetAttackPower(float _fAttackPower)
    {
        attackPower = _fAttackPower;
    }

    // 체력 설정 (BossNidhogg 가 시작 시 호출)
    public void InitHealth(float _fHealth)
    {
        maxHealth = _fHealth;
        _currentHealth = _fHealth;
    }

    // 무적 상태 설정 (BossNidhogg 가 좌우 머리 사망 시 호출)
    public void SetVulnerable(bool _bVulnerable)
    {
        _bInvincible = _bVulnerable == false;
    }

    // 피격 — 무적이면 무시, 아니면 머리 추가 피해와 그로기 피해 증가 적용
    public override void TakeDamage(float rawDamage)
    {
        if (_bInvincible == true)
        {
            return;
        }

        // 멀티 참가자는 피해를 호스트로 보냄 (체력과 피해 배율 계산은 호스트만)
        if (NetworkPlayerAvatar.RouteBossDamage(role, rawDamage) == true)
        {
            return;
        }

        float fMult = Boss != null ? Boss.DamageMultiplier : 1f;
        base.TakeDamage(rawDamage * fMult);

        // 멀티 호스트는 바뀐 체력을 참가자에게 알림
        NetworkPlayerAvatar.SendBossHealth(role, _currentHealth);
    }

    // 보스 머리는 달란 없음 (Monster 테이블 대상 아님)
    protected override void GrantGold()
    {
    }

    // 사망 — 오브젝트를 없애지 않고 석화 후 디졸브 연출 (BossHeadDeathEffect)
    protected override void Die()
    {
        // 멀티 세션에서는 호스트가 모든 PC 에 사망을 알리고, 각 PC 가 ProcessDeath 로 처리
        if (NetworkPlayerAvatar.RouteBossDeath(role) == true)
        {
            return;
        }

        ProcessDeath(true);
    }

    /// <summary>사망 처리 (멀티에서는 NetworkPlayerAvatar 가 모든 PC 에서 호출). _bIsKiller: 내가 막타를 쳤는지</summary>
    public void ProcessDeath(bool _bIsKiller)
    {
        if (IsDead == true)
        {
            return;
        }

        DieLocal(_bIsKiller);

        // 위험: EnemyBase.Die 가 0.5초 뒤 오브젝트를 파괴하므로 취소 (죽은 머리를 남겨둠)
        CancelInvoke("DestroyEnemy");
        // 발사 전 공격만 취소 (이미 발사된 투사체와 설치된 장판은 지속 시간까지 유지)
        CancelAttack();

        if (animator != null)
        {
            animator.SetTrigger("Die");
        }

        // 세 머리 모두 석화 후 디졸브 (가운데는 BossHeadDeathEffect.startDelay 로 Die 애니메이션 대기)
        BossHeadDeathEffect deathEffect = GetComponent<BossHeadDeathEffect>();
        if (deathEffect != null)
        {
            deathEffect.Play();
        }
        else
        {
            Debug.LogWarning("[BossHead] " + name + " 에 BossHeadDeathEffect 가 없어 사망 연출을 생략합니다.");
        }
    }

    // 보스 사망 시 모든 공격 중단 (BossNidhogg 에서 호출, Die 애니메이션은 계속 재생)
    public void StopAll()
    {
        _bStopped = true;
        CancelAttack();
    }

    // 진행 중인 공격 취소 (사망, 그로기 진입 시). 발사 전 예고 존도 즉시 제거
    public void CancelAttack()
    {
        StopAllCoroutines();
        _bAttacking = false;
        _bRecovering = false;
        for (int i = 0; i < _listPreFireZone.Count; i++)
        {
            if (_listPreFireZone[i] != null)
            {
                Destroy(_listPreFireZone[i]);
            }
        }
        _listPreFireZone.Clear();
    }

    // 보스 사망 후에는 남은 투사체 착탄 효과 없음
    private bool IsBossDefeated()
    {
        return Boss == null || Boss.Phase == BossNidhogg.BossPhase.Dead || Boss.Phase == BossNidhogg.BossPhase.Ending;
    }

    // 머리별 공격 간격 (AttackReady 시작 간 최소 간격)
    private float GetAttackInterval()
    {
        if (role == HeadRole.Left)
        {
            return Boss.fLeftAttackInterval;
        }
        if (role == HeadRole.Right)
        {
            return Boss.fRightAttackInterval;
        }
        return Boss.CurrentAttackDelay;
    }

    // 오른쪽: 두 장판 모두 상한 미만인지 (날아가는 투사체 포함)
    private bool CanCastField()
    {
        _moveFields.RemoveAll(f => f == null);
        _attackFields.RemoveAll(f => f == null);
        bool bMoveOk = _moveFields.Count + _nMoveInFlight < Boss.nMaxMoveFieldCount;
        bool bAttackOk = _attackFields.Count + _nAttackInFlight < Boss.nMaxAttackFieldCount;
        return bMoveOk == true && bAttackOk == true;
    }

    // 담당 구역 안의 공격 대상 (살아 있는 내 캐릭터 우선, 없으면 구역 안의 상대 플레이어 분신). 없으면 null
    // 가운데 머리는 죽은 측면 머리의 구역까지 담당 (Phase 2 는 파괴된 측면 구역 추가, Phase 3 는 전 구역)
    private Transform FindTargetInZone()
    {
        List<BossPlayerZone> listZone = new List<BossPlayerZone>();
        if (playerZone != null)
        {
            listZone.Add(playerZone);
        }
        if (role == HeadRole.Center)
        {
            AddDeadSideZone(listZone, HeadRole.Left, Boss.IsLeftDead);
            AddDeadSideZone(listZone, HeadRole.Right, Boss.IsRightDead);
        }

        for (int i = 0; i < listZone.Count; i++)
        {
            if (listZone[i].IsPlayerInside == true && NetworkPlayerAvatar.IsLocalPlayerDead == false)
            {
                return _trPlayer;
            }
        }
        for (int i = 0; i < listZone.Count; i++)
        {
            Transform trRemote = NetworkPlayerAvatar.FindRemoteInZone(listZone[i]);
            if (trRemote != null)
            {
                return trRemote;
            }
        }
        return null;
    }

    private void AddDeadSideZone(List<BossPlayerZone> _listZone, HeadRole _role, bool _bDead)
    {
        if (_bDead == false)
        {
            return;
        }
        BossHead head = Boss.GetHead(_role);
        if (head != null && head.Zone != null)
        {
            _listZone.Add(head.Zone);
        }
    }

    // ─────────────────────── 공격 ───────────────────────

    // 공격 결정 (싱글 또는 멀티 호스트만 실행). AttackReady 시작 시 대상 위치를 고정하고 모든 PC 에서 재생시킨다
    private IEnumerator AttackRoutine(Transform _trTarget)
    {
        _bAttacking = true;
        _fLastReadyTime = Time.time;
        Vector3 vTargetPos = _trTarget.position;
        float fRecovery = 0f;

        if (role == HeadRole.Left)
        {
            yield return LeftAttack(_trTarget, vTargetPos);
            fRecovery = Boss.fLeftRecoveryTime;
        }
        else if (role == HeadRole.Right)
        {
            yield return RightAttack(vTargetPos);
            fRecovery = Boss.fRightRecoveryTime;
        }
        else
        {
            float fTelegraph = Boss.CurrentMeleeTelegraphTime;
            SendAttack(vTargetPos, Vector3.zero, fTelegraph);
            yield return new WaitForSeconds(fTelegraph);
            fRecovery = Boss.fCenterRecoveryTime;
        }

        // Recovery 후딜레이
        _bAttacking = false;
        _bRecovering = true;
        yield return new WaitForSeconds(fRecovery);
        _bRecovering = false;
    }

    // 정한 공격을 재생 (멀티 세션이면 모든 PC 에서, 아니면 바로)
    private void SendAttack(Vector3 _vA, Vector3 _vB, float _fTime)
    {
        if (NetworkPlayerAvatar.SendBossAttack(role, _vA, _vB, _fTime) == false)
        {
            ExecuteAttack(_vA, _vB, _fTime);
        }
    }

    /// <summary>
    /// 공격 재생 (멀티에서는 NetworkPlayerAvatar 가 모든 PC 에서 호출). 피해는 각 PC 가 자기 플레이어에게 적용
    /// 왼쪽: _fTime 초 예고 후 _vA 로 투사체 1발 / 오른쪽: _fTime 초 예고 후 _vA 에 이동 속도, _vB 에 공격 속도 장판 투사체 / 가운데: _vA 에 _fTime 초 예고 후 근접
    /// </summary>
    public void ExecuteAttack(Vector3 _vA, Vector3 _vB, float _fTime)
    {
        if (IsDead == true || _bStopped == true || Boss == null || _trPlayer == null)
        {
            return;
        }

        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }

        if (role == HeadRole.Left)
        {
            StartCoroutine(LeftShot(_vA, _fTime));
        }
        else if (role == HeadRole.Right)
        {
            StartCoroutine(RightShot(_vA, _vB, _fTime));
        }
        else
        {
            StartCoroutine(CenterAttack(_vA, _fTime));
        }
    }

    // 왼쪽: AttackReady 때 고정한 대상 위치로 1발, 첫 발 후 1회 판정으로 대상 주변에 예고 후 추가 발사
    // 투사체가 날아가는 동안 플레이어가 떠난 자리에 떨어져 퇴로를 막음 (플레이어를 따라가지 않음)
    private IEnumerator LeftAttack(Transform _trTarget, Vector3 _vTargetPos)
    {
        SendAttack(_vTargetPos, Vector3.zero, 0f);

        if (Random.Range(0f, 100f) >= Boss.extraShotChance)
        {
            yield break;
        }

        // 판정 시점의 대상 위치 주변에 착탄점 고정
        Vector3 vCenter = _trTarget != null ? _trTarget.position : _vTargetPos;
        Vector3 vSecond = GetPointAround(vCenter, Mathf.Min(Boss.projectileImpactRadius + 0.5f, Boss.extraShotSpread), Boss.extraShotSpread);
        SendAttack(vSecond, Vector3.zero, Boss.fExtraShotTelegraphTime);
        yield return new WaitForSeconds(Boss.fExtraShotTelegraphTime);
    }

    // 왼쪽 재생: _fTime 초 예고 후 발사 (0 이면 바로 발사)
    private IEnumerator LeftShot(Vector3 _vTarget, float _fTime)
    {
        if (_fTime > 0f)
        {
            yield return Telegraph(_vTarget, Boss.projectileImpactRadius, _fTime, true);
        }
        float fDamage = attackPower;
        FireProjectile(_vTarget, Boss.projectileImpactRadius, () => OnLeftImpact(_vTarget, fDamage));
    }

    // 대상 주변 랜덤 지점 (_fMin 보다 가깝게는 떨어지지 않음)
    private Vector3 GetPointAround(Vector3 _vCenter, float _fMin, float _fRange)
    {
        Vector2 vDir = Random.insideUnitCircle.normalized;
        float fDist = Random.Range(_fMin, _fRange);
        return _vCenter + new Vector3(vDir.x, 0f, vDir.y) * fDist;
    }

    // 투사체 비행 시간
    private float GetFlightTime(Vector3 _vTarget)
    {
        Vector3 vStart = trMouth != null ? trMouth.position : transform.position;
        return Vector3.Distance(vStart, _vTarget) / Mathf.Max(0.1f, Boss.projectileSpeed);
    }

    // 투사체 발사 (착탄 시 _onImpact 호출. 머리가 죽어도 착탄까지 유지)
    private void FireProjectile(Vector3 _vTarget, float _fRadius, System.Action _onImpact)
    {
        Vector3 vStart = trMouth != null ? trMouth.position : transform.position;

        // 착탄 지점 예고
        StartCoroutine(Telegraph(_vTarget, _fRadius, GetFlightTime(_vTarget), false));

        GameObject objProjectile = Boss.projectilePrefab != null ? Instantiate(Boss.projectilePrefab, vStart, Quaternion.identity) : new GameObject("BossProjectile");
        objProjectile.transform.position = vStart;
        BossProjectile projectile = objProjectile.GetComponent<BossProjectile>();
        if (projectile == null)
        {
            projectile = objProjectile.AddComponent<BossProjectile>();
        }

        projectile.Launch(_vTarget, Boss.projectileSpeed, _onImpact);
    }

    private void OnLeftImpact(Vector3 _vTarget, float _fDamage)
    {
        if (IsBossDefeated() == true)
        {
            return;
        }

        DamagePlayerInRadius(_vTarget, Boss.projectileImpactRadius, _fDamage);

        if (Boss.leaveHazardZone == true)
        {
            SpawnField(Boss.hazardZonePrefab, _vTarget, BossGroundField.FieldType.Damage, Boss.hazardDuration);
        }
    }

    // 오른쪽: 대상 주변(이동 속도)과 보스 주위(공격 속도) 착탄 지점을 고정하고 예고 후 투사체 2발 동시 발사
    private IEnumerator RightAttack(Vector3 _vTargetPos)
    {
        Vector3 vMovePos = GetPointAround(_vTargetPos, 0f, Boss.fieldDistance);

        Vector2 vRand = Random.insideUnitCircle * Boss.fieldDistance;
        Vector3 vAttackPos = Boss.BossCenterPosition + new Vector3(vRand.x, 0f, vRand.y);
        vAttackPos.y = _vTargetPos.y;

        SendAttack(vMovePos, vAttackPos, Boss.fRightTelegraphTime);
        yield return new WaitForSeconds(Boss.fRightTelegraphTime);
    }

    // 오른쪽 재생: 두 지점 예고 후 투사체 2발 발사, 착탄 시 장판 설치
    private IEnumerator RightShot(Vector3 _vMovePos, Vector3 _vAttackPos, float _fTime)
    {
        StartCoroutine(Telegraph(_vAttackPos, Boss.fieldRadius, _fTime, true));
        yield return Telegraph(_vMovePos, Boss.fieldRadius, _fTime, true);

        _nMoveInFlight++;
        _nAttackInFlight++;
        FireProjectile(_vMovePos, Boss.fieldRadius, () => OnRightImpact(_vMovePos, true));
        FireProjectile(_vAttackPos, Boss.fieldRadius, () => OnRightImpact(_vAttackPos, false));
    }

    // 오른쪽 착탄: 장판 설치, 직접 적중 판정이 켜져 있으면 피해
    private void OnRightImpact(Vector3 _vTarget, bool _bMoveSlow)
    {
        if (_bMoveSlow == true)
        {
            _nMoveInFlight = Mathf.Max(0, _nMoveInFlight - 1);
        }
        else
        {
            _nAttackInFlight = Mathf.Max(0, _nAttackInFlight - 1);
        }

        if (IsBossDefeated() == true)
        {
            return;
        }

        if (Boss.bRightProjectileHit == true)
        {
            DamagePlayerInRadius(_vTarget, Boss.fieldRadius, attackPower);
        }

        if (_bMoveSlow == true)
        {
            _moveFields.Add(SpawnField(Boss.moveSlowFieldPrefab, _vTarget, BossGroundField.FieldType.MoveSlow, Boss.fMoveFieldDuration));
        }
        else
        {
            _attackFields.Add(SpawnField(Boss.attackSlowFieldPrefab, _vTarget, BossGroundField.FieldType.AttackSlow, Boss.fAttackFieldDuration));
        }
    }

    private GameObject SpawnField(GameObject _prefab, Vector3 _vPos, BossGroundField.FieldType _type, float _fDuration)
    {
        GameObject objField = _prefab != null ? Instantiate(_prefab, _vPos, Quaternion.identity) : new GameObject("BossField_" + _type);
        objField.transform.position = _vPos;
        BossGroundField field = objField.GetComponent<BossGroundField>();
        if (field == null)
        {
            field = objField.AddComponent<BossGroundField>();
        }
        field.Init(_type, Boss.fieldRadius, _fDuration);
        return objField;
    }

    // 가운데: 머리에서 고정한 대상 방향으로 호(띠) 예고(노란색에서 빨간색) 후 머리를 휘둘러 공격
    // 호는 안쪽 반지름 b, 바깥 반지름 a 이고, 안쪽 호가 콜라이더 바깥면에 닿도록 원의 중심을 둠
    private IEnumerator CenterAttack(Vector3 _vTarget, float _fTelegraph)
    {
        Vector3 vDir = GetFlatDirection(GetSectorApex(), _vTarget);
        Vector3 vCenter = GetArcCenter(vDir);
        float fInner = Boss.fCenterArcExclude;
        float fOuter = Boss.fCenterSectorRadius;

        // 위험: 제외 범위가 공격 범위 이상이면 아무도 맞지 않음
        if (GetArcLength() <= 0f && _bArcWarned == false)
        {
            _bArcWarned = true;
            Debug.LogWarning("[BossHead] 제외 범위(" + Boss.fCenterArcExclude + ")가 공격 범위(" + Boss.fCenterSectorRadius + ") 이상이라 가운데 공격이 맞지 않습니다.");
        }

        yield return SectorTelegraph(vCenter, vDir, fInner, fOuter, _fTelegraph);
        DamagePlayerInSector(vCenter, vDir, fInner, fOuter, Boss.fCenterSectorAngle, attackPower);
    }

    // 정면 기준 맞는 길이 (공격 범위 a - 제외 범위 b)
    private float GetArcLength()
    {
        return Boss.fCenterSectorRadius - Boss.fCenterArcExclude;
    }

    // 호 원의 중심 (공격 방향의 콜라이더 바깥면에서 b 만큼 뒤)
    private Vector3 GetArcCenter(Vector3 _vDir)
    {
        Vector3 vApex = GetSectorApex();
        float fEdge = GetColliderEdge(vApex, _vDir);
        return vApex + _vDir * (fEdge - Boss.fCenterArcExclude);
    }

    // 대상이 호 바깥 반지름(a) 안인지
    private bool IsInArcReach(Vector3 _vTarget)
    {
        Vector3 vDir = GetFlatDirection(GetSectorApex(), _vTarget);
        Vector3 vCenter = GetArcCenter(vDir);
        return GetFlatDistance(vCenter, _vTarget) <= Boss.fCenterSectorRadius;
    }

    // 꼭짓점에서 대상으로의 수평 방향 (겹치면 머리 정면)
    private Vector3 GetFlatDirection(Vector3 _vApex, Vector3 _vTarget)
    {
        Vector3 vDir = _vTarget - _vApex;
        vDir.y = 0f;
        if (vDir.sqrMagnitude < 0.0001f)
        {
            vDir = transform.forward;
            vDir.y = 0f;
        }
        return vDir.normalized;
    }

    // 공격 방향으로 꼭짓점에서 자기 콜라이더 바깥면까지의 수평 거리 (콜라이더가 없으면 0)
    private float GetColliderEdge(Vector3 _vApex, Vector3 _vDir)
    {
        Collider colBody = GetComponent<Collider>();
        if (colBody == null)
        {
            return 0f;
        }

        Vector3 vOrigin = new Vector3(_vApex.x, colBody.bounds.center.y, _vApex.z);
        float fFar = colBody.bounds.extents.magnitude * 2f + 1f;
        Ray ray = new Ray(vOrigin + _vDir * fFar, -_vDir);
        RaycastHit hit;
        if (colBody.Raycast(ray, out hit, fFar * 2f) == false)
        {
            return 0f;
        }
        return GetFlatDistance(_vApex, hit.point);
    }

    // 부채꼴 꼭짓점 (머리 위치, 높이는 판정에 쓰지 않음)
    private Vector3 GetSectorApex()
    {
        return transform.position;
    }

    private float GetFlatDistance(Vector3 _vA, Vector3 _vB)
    {
        Vector3 vDiff = _vB - _vA;
        vDiff.y = 0f;
        return vDiff.magnitude;
    }

    // 호(띠) 예고 존 표시 (예고 프리팹 재질에 띠 메시를 씌움, 발사 전 예고로 등록)
    private IEnumerator SectorTelegraph(Vector3 _vApex, Vector3 _vDir, float _fInner, float _fOuter, float _fDuration)
    {
        if (Boss.telegraphZonePrefab == null)
        {
            yield return new WaitForSeconds(_fDuration);
            yield break;
        }

        Vector3 vGround = new Vector3(_vApex.x, _trPlayer.position.y + 0.05f, _vApex.z);
        GameObject objZone = Instantiate(Boss.telegraphZonePrefab, vGround, Quaternion.LookRotation(_vDir));
        Destroy(objZone, _fDuration);
        _listPreFireZone.RemoveAll(z => z == null);
        _listPreFireZone.Add(objZone);
        objZone.transform.localScale = Vector3.one;

        MeshFilter meshFilter = objZone.GetComponentInChildren<MeshFilter>();
        if (meshFilter != null)
        {
            // 메시가 자식에 있으면 자식 배치를 원점으로 맞춤
            if (meshFilter.transform != objZone.transform)
            {
                meshFilter.transform.localPosition = Vector3.zero;
                meshFilter.transform.localRotation = Quaternion.identity;
                meshFilter.transform.localScale = Vector3.one;
            }
            meshFilter.sharedMesh = GetSectorMesh(_fInner, _fOuter, Boss.fCenterSectorAngle);
        }

        Renderer rend = objZone.GetComponentInChildren<Renderer>();
        yield return BlinkZone(rend, _fDuration);
    }

    // 꼭짓점이 원점이고 +Z 방향으로 펼쳐진 바닥 호(띠) 메시 (안쪽 반경 0 이면 부채꼴)
    private Mesh GetSectorMesh(float _fInner, float _fOuter, float _fAngle)
    {
        if (_meshSector != null && Mathf.Approximately(_fSectorMeshInner, _fInner) == true && Mathf.Approximately(_fSectorMeshOuter, _fOuter) == true && Mathf.Approximately(_fSectorMeshAngle, _fAngle) == true)
        {
            return _meshSector;
        }

        const int SEGMENTS = 24;
        float fInner = Mathf.Max(0f, Mathf.Min(_fInner, _fOuter));
        Vector3[] arrVertex = new Vector3[(SEGMENTS + 1) * 2];
        int[] arrTriangle = new int[SEGMENTS * 6];
        for (int i = 0; i <= SEGMENTS; i++)
        {
            float fRad = Mathf.Deg2Rad * Mathf.Lerp(-_fAngle * 0.5f, _fAngle * 0.5f, (float)i / SEGMENTS);
            Vector3 vUnit = new Vector3(Mathf.Sin(fRad), 0f, Mathf.Cos(fRad));
            arrVertex[i * 2] = vUnit * fInner;
            arrVertex[i * 2 + 1] = vUnit * _fOuter;
        }
        for (int i = 0; i < SEGMENTS; i++)
        {
            int nIn = i * 2;
            int nOut = i * 2 + 1;
            int nInNext = i * 2 + 2;
            int nOutNext = i * 2 + 3;
            arrTriangle[i * 6] = nIn;
            arrTriangle[i * 6 + 1] = nOut;
            arrTriangle[i * 6 + 2] = nOutNext;
            arrTriangle[i * 6 + 3] = nIn;
            arrTriangle[i * 6 + 4] = nOutNext;
            arrTriangle[i * 6 + 5] = nInNext;
        }

        if (_meshSector == null)
        {
            _meshSector = new Mesh();
            _meshSector.name = "BossSector";
        }
        _meshSector.Clear();
        _meshSector.vertices = arrVertex;
        _meshSector.triangles = arrTriangle;
        _meshSector.RecalculateNormals();
        _meshSector.RecalculateBounds();
        _fSectorMeshInner = _fInner;
        _fSectorMeshOuter = _fOuter;
        _fSectorMeshAngle = _fAngle;
        return _meshSector;
    }

    // 호(띠) 판정: 안쪽 반경 이상, 바깥 반경 이하, 각도 안
    private void DamagePlayerInSector(Vector3 _vApex, Vector3 _vDir, float _fInner, float _fOuter, float _fAngle, float _fDamage)
    {
        if (_trPlayer == null || PlayerStats.Instance == null)
        {
            return;
        }

        Vector3 vDiff = _trPlayer.position - _vApex;
        vDiff.y = 0f;
        float fDist = vDiff.magnitude;
        if (fDist < _fInner || fDist > _fOuter)
        {
            return;
        }
        if (vDiff.sqrMagnitude > 0.0001f && Vector3.Angle(_vDir, vDiff) > _fAngle * 0.5f)
        {
            return;
        }
        PlayerStats.Instance.TakeDamage(_fDamage);
    }

    // 바닥 예고 존 표시 (노란색, 공격 직전 빨간색), 시간이 끝나면 제거. _bPreFire: 발사 전 예고 (공격 취소 시 제거)
    private IEnumerator Telegraph(Vector3 _vPos, float _fRadius, float _fDuration, bool _bPreFire)
    {
        if (Boss.telegraphZonePrefab == null)
        {
            yield return new WaitForSeconds(_fDuration);
            yield break;
        }

        Vector3 vGround = new Vector3(_vPos.x, _trPlayer.position.y + 0.05f, _vPos.z);
        GameObject objZone = Instantiate(Boss.telegraphZonePrefab, vGround, Quaternion.identity);
        // 위험: 머리가 죽거나 보스가 멈춰 코루틴이 중단되면 아래 Destroy 까지 오지 않으므로 미리 예약
        Destroy(objZone, _fDuration);
        if (_bPreFire == true)
        {
            _listPreFireZone.RemoveAll(z => z == null);
            _listPreFireZone.Add(objZone);
        }
        float fDiameter = _fRadius * 2f;
        objZone.transform.localScale = new Vector3(fDiameter, objZone.transform.localScale.y, fDiameter);

        Renderer rend = objZone.GetComponentInChildren<Renderer>();
        yield return BlinkZone(rend, _fDuration);
    }

    // 예고 존 색 변경 (노란색, 공격 직전 빨간색)
    private IEnumerator BlinkZone(Renderer _rend, float _fDuration)
    {
        SetZoneColor(_rend, Color.yellow);

        float fYellowTime = Mathf.Max(0f, _fDuration - Boss.redWarningTime);
        yield return new WaitForSeconds(fYellowTime);
        SetZoneColor(_rend, Color.red);
        yield return new WaitForSeconds(_fDuration - fYellowTime);
    }

    private void SetZoneColor(Renderer _rend, Color _color)
    {
        if (_rend == null)
        {
            return;
        }
        // 반투명 유지 (알파는 프리팹 머티리얼 값 사용), 머티리얼 복제 없이 색만 바꿈
        Color cur = _rend.sharedMaterial.GetColor("_BaseColor");
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", new Color(_color.r, _color.g, _color.b, cur.a));
        _rend.SetPropertyBlock(block);
    }

    private void DamagePlayerInRadius(Vector3 _vCenter, float _fRadius, float _fDamage)
    {
        if (_trPlayer == null || PlayerStats.Instance == null)
        {
            return;
        }

        Vector3 vDiff = _trPlayer.position - _vCenter;
        vDiff.y = 0f;
        if (vDiff.magnitude <= _fRadius)
        {
            PlayerStats.Instance.TakeDamage(_fDamage);
        }
    }
}
