using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 플레이어 전투 시스템
///
/// [기획 반영]
/// - 공격 버튼: 마우스 좌클릭
/// - 공격 시작 시 이동 정지, 경직(WeaponData.AttackLockTime) 이후 이동 입력이 들어오면 공격 모션 캔슬 후 이동
/// - 콤보 없음
/// - 공격 속도 (초당 공격 횟수) = WeaponInstance.FinalAttackSpeed (무기 에셋 값, 강화 배율 반영)
/// - 공격력 = WeaponInstance.FinalDamage * PlayerStats.MentalMultiplier
/// - 세트 공격력/공격속도/흡혈 보너스는 ArmorSetManager 가 설정
///
/// [컴포넌트 설정]
/// - PlayerInput → Actions 에 Attack(Button) 액션 등록
/// - HitboxSystem, PlayerStats 같은 오브젝트에 부착
/// </summary>
[RequireComponent(typeof(PlayerStats))]
public class PlayerCombat : MonoBehaviour
{
    // ─────────────────────── 참조 ───────────────────────

    private HitboxSystem _hitbox;
    private Animator _animator;
    private PlayerController _controller;
    private PlayerStats _stats;
    private SetEffectController _setEffect;

    // ─────────────────────── 장착 무기 ───────────────────────

    /// <summary>현재 장착 무기 — PlayerEquipment 에서 설정</summary>
    public WeaponInstance CurrentWeapon { get; private set; }

    // ─────────────────────── 세트 효과 보너스 ───────────────────────

    [Header("세트 효과 보너스 (런타임)")]
    [SerializeField] private float _attackSpeedBonus = 0f;   // 공격 속도 증가율
    [SerializeField] private float _attackDamageBonus = 0f;  // 공격력 증가율
    [SerializeField] private float _lifeStealPercent = 0f;   // 흡혈 비율 (입힌 데미지 비례 회복)

    /// <summary>공격 속도 보너스 설정 (ArmorSetManager 에서 호출)</summary>
    public void SetAttackSpeedBonus(float bonus) => _attackSpeedBonus = bonus;

    // 외부 공격 속도 배율 (1 = 정상)
    private float _fExternalAttackSpeedMultiplier = 1f;

    /// <summary>외부 공격 속도 배율 설정 (BossGroundField 에서 호출)</summary>
    public void SetExternalAttackSpeedMultiplier(float _fMult)
    {
        _fExternalAttackSpeedMultiplier = _fMult;
    }

    /// <summary>공격력 보너스 설정 (ArmorSetManager 에서 호출)</summary>
    public void SetAttackDamageBonus(float bonus) => _attackDamageBonus = bonus;

    /// <summary>흡혈 비율 설정 (ArmorSetManager 에서 호출. 0.03 = 데미지의 3% 회복)</summary>
    public void SetLifeStealPercent(float percent) => _lifeStealPercent = percent;

    // 공격 이펙트 (무기 종류별, 비우면 생성 안 함)

    [Header("휘두르기 이펙트 (클릭 순간 생성)")]
    [SerializeField] private GameObject prefabDaggerAttackVFX = null;
    [SerializeField] private GameObject prefabSwordAttackVFX = null;
    [SerializeField] private GameObject prefabSpearAttackVFX = null;
    [Tooltip("휘두르기 이펙트 생성 위치와 방향. 비우면 플레이어 위치와 정면")]
    [SerializeField] private Transform trAttackVFXPoint = null;

    [Header("타격 이펙트 (적 적중 지점에 생성)")]
    [SerializeField] private GameObject prefabDaggerHitVFX = null;
    [SerializeField] private GameObject prefabSwordHitVFX = null;
    [SerializeField] private GameObject prefabSpearHitVFX = null;

    [Header("단검 3연타 경직")]
    [Tooltip("3타(Attack3)가 이 비율까지 재생되면 경직 해제, 이후 이동으로 캔슬 가능")]
    [SerializeField][Range(0f, 1f)] private float fDaggerLockEndRatio = 0.6f;

    private const string DAGGER_COMBO_PARAM = "DaggerCombo"; // Player.controller 의 단검 3연타 Bool
    private const float VFX_MIN_LIFETIME = 0.5f; // 파티클 없는 이펙트 삭제 시간
    private const float VFX_MAX_LIFETIME = 10f;  // 반복 재생 이펙트 삭제 시간

    // ─────────────────────── 런타임 디버그 ───────────────────────

    [Header("런타임 디버그 (읽기 전용)")]
    [SerializeField] private float _currentAttackInterval;  // 현재 공격 간격

    /// <summary>현재 무기의 공격 간격 (초) = 1 / 공격속도</summary>
    private float AttackInterval
    {
        get
        {
            if (CurrentWeapon?.WeaponData == null) return 1f;

            // 무기 에셋 공격속도 (강화 배율 반영)
            float speed = CurrentWeapon.FinalAttackSpeed;

            // 바람 세트 공격속도 보너스 반영
            speed *= (1f + _attackSpeedBonus);

            // 외부 감속 (보스 공격 속도 감소 장판 등)
            speed *= _fExternalAttackSpeedMultiplier;

            return speed > 0f ? 1f / speed : float.MaxValue;
        }
    }

    // ─────────────────────── 런타임 상태 ───────────────────────

    private float _attackCooldownTimer = 0f;
    private bool _isAttacking = false;

    // 경직 남은 시간
    private float _fAttackLockTimer = 0f;
    // 이동으로 공격 모션이 캔슬됐는지 (모션 종료 시 해제)
    private bool _bAttackCanceled = false;

    /// <summary>공격 모션 진행 중 여부, 캔슬되면 false (PlayerController 이동 정지/회전 판정용)</summary>
    public bool IsAttacking => _isAttacking == true && _bAttackCanceled == false;

    /// <summary>경직 중이라 이동 캔슬 불가한지</summary>
    public bool IsAttackLocked => IsAttacking == true && (_fAttackLockTimer > 0f || IsDaggerComboLocked == true);

    // 단검은 3타가 fDaggerLockEndRatio 까지 재생될 때까지 경직 (이동으로 콤보가 끊기지 않게, 정건희 12.09)
    private bool IsDaggerComboLocked
    {
        get
        {
            if (CurrentWeapon == null || CurrentWeapon.ResolvedWeaponType != WeaponType.Dagger) return false;
            if (_animator == null) return false;

            // 공격이 아닌 상태로 넘어가는 중이면 해제 (Idle 로 섞이는 시간은 경직에서 제외)
            if (_animator.IsInTransition(0) == true && _animator.GetNextAnimatorStateInfo(0).IsTag("Attack") == false) return false;

            AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
            if (info.IsName("Attack3") == true && info.normalizedTime >= fDaggerLockEndRatio) return false;

            return true;
        }
    }

    /// <summary>경직 이후 이동 입력으로 공격 모션 캔슬 (PlayerController 에서 호출)</summary>
    public void CancelAttack()
    {
        if (IsAttacking == false || IsAttackLocked == true)
        {
            return;
        }
        _bAttackCanceled = true;
    }

    /// <summary>공격 가능 여부 (쿨다운 + 무기 장착 확인)</summary>
    public bool CanAttack => _attackCooldownTimer <= 0f
                          && !_isAttacking
                          && CurrentWeapon != null;

    // ─────────────────────── 초기화 ───────────────────────

    private void Awake()
    {
        _hitbox = GetComponentInChildren<HitboxSystem>();
        _stats = GetComponent<PlayerStats>();
        _animator = GetComponentInChildren<Animator>();
        _controller = GetComponent<PlayerController>();
        _setEffect = GetComponent<SetEffectController>();
    }

    // ─────────────────────── 업데이트 ───────────────────────

    private void Update()
    {
        if (_attackCooldownTimer > 0f)
            _attackCooldownTimer -= Time.deltaTime;

        if (_fAttackLockTimer > 0f)
        {
            _fAttackLockTimer -= Time.deltaTime;
        }

        // Attack 스테이트 재생 여부로 공격 중 상태 갱신 (캔슬되어 이동을 시작하면 애니메이터가 Walk 로 전환)
        _isAttacking = IsAttackStatePlaying();

        // 모션이 끝나면 캔슬 상태 해제
        if (_isAttacking == false)
        {
            _bAttackCanceled = false;
        }

        bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null &&
                             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        // 공격 입력 — InputReader 에서 받음 (리바인딩 호환)
        if (InputReader.Instance != null && InputReader.Instance.AttackPressed)
        {
            if (pointerOverUI == false)
                TryAttackChecked();
        }

#if UNITY_EDITOR
        _currentAttackInterval = AttackInterval;
#endif
    }

    // 공격 스테이트(Attack 태그, 단검 2, 3타 포함)를 재생 중인지 (또는 그쪽으로 전환 중인지) 판정
    private bool IsAttackStatePlaying()
    {
        if (_animator == null) return false;

        if (_animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack") == true)
        {
            return true;
        }

        // Any State 에서 Attack 으로 전환되는 구간도 공격 중으로 판정
        if (_animator.IsInTransition(0) == true
            && _animator.GetNextAnimatorStateInfo(0).IsTag("Attack") == true)
        {
            return true;
        }

        return false;
    }

    private int _nLastHitSoundFrame = -1;   // 같은 순간 여러 마리를 맞혀도 타격음은 한 번만
    private int _nLastHitSoundIndex = -1;

    // 무기 종류에 맞는 타격음 (김보민 12.09)
    private void PlayHitSound(int hitIndex)
    {
        if (AudioManager.Instance == null || CurrentWeapon == null)
        {
            return;
        }
        if (_nLastHitSoundFrame == Time.frameCount && _nLastHitSoundIndex == hitIndex)
        {
            return;
        }
        _nLastHitSoundFrame = Time.frameCount;
        _nLastHitSoundIndex = hitIndex;

        SFXClip clip = SFXClip.HitSword;
        if (CurrentWeapon.ResolvedWeaponType == WeaponType.Dagger)
        {
            clip = SFXClip.HitDagger;
        }
        else if (CurrentWeapon.ResolvedWeaponType == WeaponType.Spear)
        {
            clip = SFXClip.HitSpear;
        }
        AudioManager.Instance.PlaySFX(clip);
    }

    // 무기 종류에 맞는 휘두르는 소리 (김보민 12.09)
    private void PlayAttackSound()
    {
        if (AudioManager.Instance == null || CurrentWeapon == null)
        {
            return;
        }
        SFXClip clip = SFXClip.AttackSword;
        if (CurrentWeapon.ResolvedWeaponType == WeaponType.Dagger)
        {
            clip = SFXClip.AttackDagger;
        }
        else if (CurrentWeapon.ResolvedWeaponType == WeaponType.Spear)
        {
            clip = SFXClip.AttackSpear;
        }
        AudioManager.Instance.PlaySFX(clip);
    }

    private void TryAttackChecked()
    {
        if (CanAttack == false)
        {
#if UNITY_EDITOR
            if (CurrentWeapon == null)
                Debug.LogWarning("[PlayerCombat] 무기가 장착되지 않음");
            else if (_attackCooldownTimer > 0f)
                Debug.Log($"[PlayerCombat] 쿨다운 중: {_attackCooldownTimer:F2}초 남음");
            else if (_isAttacking)
                Debug.Log("[PlayerCombat] 공격 중");
#endif
            return;
        }

        TryAttack();
    }

    // ─────────────────────── 공격 처리 ───────────────────────

    private void TryAttack()
    {
        if (CurrentWeapon?.WeaponData == null) return;

        // 클릭 프레임에 즉시 이동 정지되도록 선반영 (다음 프레임부터는 Update 가 애니메이터 상태로 갱신)
        _isAttacking = true;
        _bAttackCanceled = false;
        _fAttackLockTimer = GetAttackLockTime();

        // 같은 프레임에 forward 기준 판정이 나가므로 커서 방향으로 즉시 회전
        if (_controller != null)
        {
            _controller.SnapRotationToCursor();
        }

        _attackCooldownTimer = AttackInterval;

        // 무기별 휘두르는 소리 (김보민 12.09)
        PlayAttackSound();

        // 공격 애니메이션 트리거 (무기별 모션은 PlayerWeaponAnimator 가 컨트롤러를 교체해 적용)
        if (_animator != null)
        {
            // 단검은 R, L, R 3연타로 이어짐 (부활 시 애니메이터 초기화로 값이 지워져도 매 공격마다 다시 설정)
            _animator.SetBool(DAGGER_COMBO_PARAM, CurrentWeapon.ResolvedWeaponType == WeaponType.Dagger);
            _animator.SetTrigger("Attack");
        }

        // 공격 — 보호막 재충전 타이머 리셋 (비전투 판정)
        _stats?.NotifyCombatAction();

        // 세트 특수 효과 공격 알림 (장검/창은 판정이 즉시 나가므로 판정보다 먼저 호출)
        if (_setEffect != null)
        {
            _setEffect.OnBasicAttack();
        }

        // 휘두르기 이펙트 (회전을 커서 방향으로 맞춘 뒤 생성)
        SpawnAttackVFX();

        // 판정 실행 — onHit 콜백으로 피격 처리
        _hitbox.PerformAttack(CurrentWeapon, OnHit);
    }

    // 장착 무기 종류의 휘두르기 이펙트 생성
    private void SpawnAttackVFX()
    {
        GameObject prefab = GetVFXPrefab(prefabDaggerAttackVFX, prefabSwordAttackVFX, prefabSpearAttackVFX);
        if (prefab == null)
        {
            return;
        }

        Transform trPoint = trAttackVFXPoint != null ? trAttackVFXPoint : transform;
        SpawnVFX(prefab, trPoint.position, trPoint.rotation);
    }

    // 적 적중 지점(플레이어 쪽 표면)에 타격 이펙트 생성
    private void SpawnHitVFX(GameObject _target)
    {
        GameObject prefab = GetVFXPrefab(prefabDaggerHitVFX, prefabSwordHitVFX, prefabSpearHitVFX);
        if (prefab == null)
        {
            return;
        }

        Vector3 vHit = _target.transform.position;
        Collider colTarget = _target.GetComponent<Collider>();
        if (colTarget != null)
        {
            Vector3 vFrom = new Vector3(transform.position.x, colTarget.bounds.center.y, transform.position.z);
            vHit = colTarget.ClosestPoint(vFrom);
        }

        // 적에서 플레이어 쪽을 바라보게
        Vector3 vDir = transform.position - vHit;
        vDir.y = 0f;
        Quaternion qRot = vDir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(vDir) : transform.rotation;
        Camera hitCamera = Camera.main;
        if (hitCamera != null && colTarget != null)
        {
            Vector3 screenHit = hitCamera.WorldToScreenPoint(vHit);
            if (screenHit.z > hitCamera.nearClipPlane)
            {
                Ray viewRay = hitCamera.ScreenPointToRay(screenHit);
                float hitDistance = Vector3.Dot(vHit - viewRay.origin, viewRay.direction);
                const float surfaceOffset = 0.06f;

                // Keep the impact at the same screen position, just outside the struck collider.
                if (hitDistance > 0f && colTarget.Raycast(viewRay, out RaycastHit visibleSurface, hitDistance + surfaceOffset))
                    vHit = viewRay.GetPoint(Mathf.Max(0f, visibleSurface.distance - surfaceOffset));
            }
        }

        SpawnVFX(prefab, vHit, qRot);
    }

    // 장착 무기 종류에 맞는 프리팹 선택
    private GameObject GetVFXPrefab(GameObject _prefabDagger, GameObject _prefabSword, GameObject _prefabSpear)
    {
        if (CurrentWeapon == null)
        {
            return null;
        }

        switch (CurrentWeapon.ResolvedWeaponType)
        {
            case WeaponType.Dagger:
                return _prefabDagger;
            case WeaponType.Sword:
                return _prefabSword;
            case WeaponType.Spear:
                return _prefabSpear;
        }
        return null;
    }

    // 이펙트 생성 후 파티클 재생이 끝나면 삭제
    private void SpawnVFX(GameObject _prefab, Vector3 _vPos, Quaternion _qRot)
    {
        GameObject objVFX = Instantiate(_prefab, _vPos, _qRot);

        float fLifetime = VFX_MIN_LIFETIME;
        ParticleSystem[] arrPs = objVFX.GetComponentsInChildren<ParticleSystem>();
        for (int i = 0; i < arrPs.Length; i++)
        {
            ParticleSystem.MainModule main = arrPs[i].main;
            // 위험: 반복 재생 파티클은 끝나지 않으므로 최대 시간에 삭제
            if (main.loop == true)
            {
                fLifetime = VFX_MAX_LIFETIME;
                break;
            }
            float fEnd = main.startDelay.constantMax + main.duration + main.startLifetime.constantMax;
            fLifetime = Mathf.Max(fLifetime, fEnd);
        }
        Destroy(objVFX, Mathf.Min(fLifetime, VFX_MAX_LIFETIME));
    }

    // 장착 무기의 경직 시간 (단검은 다단히트가 끝나기 전에 캔슬되지 않도록 최소 보장)
    private float GetAttackLockTime()
    {
        float fLockTime = CurrentWeapon.WeaponData.AttackLockTime;

        if (CurrentWeapon.ResolvedWeaponType == WeaponType.Dagger && _hitbox != null)
        {
            fLockTime = Mathf.Max(fLockTime, _hitbox.DaggerAttackDuration);
        }
        return fLockTime;
    }

    /// <summary>
    /// 피격 콜백 — HitboxSystem 에서 적 감지 시 호출
    /// hitIndex: 단검 다단히트 회차 (장검/창은 항상 0)
    /// </summary>
    private void OnHit(GameObject target, int hitIndex)
    {
        if (target == null) return;

        // 적 피격
        if (target.TryGetComponent<EnemyBase>(out EnemyBase enemy))
        {
            // 죽어서 남아 있는 적이나 무적인 보스 머리는 피해와 적중 효과(세트 효과, 흡혈) 제외
            if (enemy.IsDamageable == false)
            {
                return;
            }

            float damage = CalculateDamage(hitIndex);
            // 직접 공격 (일반 몬스터 경직 대상)
            enemy.TakeDirectHit(damage);

            // 몬스터를 맞혔을 때만 철퍽 타격음 (김보민 12.09)
            PlayHitSound(hitIndex);

            // 타격 이펙트 (단검은 히트마다)
            SpawnHitVFX(target);

            // 세트 특수 효과 (점화/둔화/회복/영혼 등)
            if (_setEffect != null)
            {
                _setEffect.OnEnemyHit(enemy, damage, hitIndex);
            }

            // 세트 흡혈 수치 보너스 — 입힌 데미지 비례 회복
            if (_lifeStealPercent > 0f && _stats != null)
            {
                _stats.ModifyHealth(damage * _lifeStealPercent);
            }
            return;
        }

        // 자원 노드 채집
        if (target.TryGetComponent<ResourceNode>(out ResourceNode resourceNode))
        {
            resourceNode.OnHit();
            return;
        }

#if UNITY_EDITOR
        Debug.LogWarning($"[PlayerCombat] {target.name} 피격 — 처리되지 않은 대상");
#endif
    }

    // ─────────────────────── 데미지 계산 ───────────────────────

    /// <summary>
    /// 최종 데미지 계산
    /// = 무기 공격력(강화 반영) × 정신력 배율 × 히트 배율(단검) × 세트 공격력 보너스
    /// </summary>
    private float CalculateDamage(int hitIndex)
    {
        if (CurrentWeapon == null) return 0f;

        // 단검 다단히트 배율
        float hitMult = CurrentWeapon.WeaponData.WeaponType == WeaponType.Dagger
            ? _hitbox.GetDaggerHitMultiplier(hitIndex)
            : 1f;

        return AttackPower * hitMult;
    }

    /// <summary>플레이어 공격력 = 무기 공격력 x 정신력 배율 x 세트 공격력 보너스 (세트 특수 효과 피해 기준)</summary>
    public float AttackPower
    {
        get
        {
            if (CurrentWeapon == null) return 0f;

            // 유물 공격력은 무기 공격력에 고정값으로 더함
            float baseDamage = CurrentWeapon.FinalDamage + (_stats != null ? _stats.RelicAttackBonus : 0f);

            // 정신력 배율 (정신력 낮을수록 공격력 감소, 강도는 PlayerStats 인스펙터)
            float mentalMult = _stats != null ? _stats.MentalAttackMultiplier : 1f;

            // 세트 공격력 보너스 (고정 수치 + 조건부 특수 효과)
            float setBonus = 1f + _attackDamageBonus + (_setEffect != null ? _setEffect.DynamicAttackBonus : 0f);

            return baseDamage * mentalMult * setBonus;
        }
    }

    // ─────────────────────── 무기 장착/해제 ───────────────────────

    /// <summary>무기 장착 (PlayerEquipment 에서 호출)</summary>
    public void EquipWeapon(WeaponInstance weapon)
    {
        CurrentWeapon = weapon;
        _attackCooldownTimer = 0f;

#if UNITY_EDITOR
        Debug.Log($"[PlayerCombat] 무기 장착: {weapon?.WeaponData?.ItemName ?? "없음"}");
#endif
    }

    /// <summary>무기 해제 (PlayerEquipment 에서 호출)</summary>
    public void UnequipWeapon()
    {
        CurrentWeapon = null;

#if UNITY_EDITOR
        Debug.Log("[PlayerCombat] 무기 해제");
#endif
    }

    // ─────────────────────── 공개 프로퍼티 ───────────────────────

    /// <summary>현재 공격 쿨다운 남은 시간 (UI 표시용)</summary>
    public float AttackCooldownRemaining => Mathf.Max(0f, _attackCooldownTimer);

    /// <summary>현재 공격 쿨다운 진행률 0~1 (UI 게이지용)</summary>
    public float AttackCooldownProgress =>
        AttackInterval > 0f ? 1f - (_attackCooldownTimer / AttackInterval) : 1f;

    // ─────────────────────── 에디터 디버그 ───────────────────────

#if UNITY_EDITOR
    [ContextMenu("테스트: 강제 공격")]
    private void TestForceAttack()
    {
        if (CurrentWeapon == null)
        {
            Debug.LogWarning("[PlayerCombat] 무기가 장착되지 않음");
            return;
        }
        TryAttack();
    }

    [ContextMenu("테스트: 공격 속도 +50%")]
    private void TestAttackSpeedBonus()
    {
        SetAttackSpeedBonus(0.5f);
        Debug.Log($"[PlayerCombat] 공격 속도 보너스 적용: +50% (간격: {AttackInterval:F2}초)");
    }

    [ContextMenu("테스트: 공격력 +30%")]
    private void TestAttackDamageBonus()
    {
        SetAttackDamageBonus(0.3f);
        Debug.Log("[PlayerCombat] 공격력 보너스 적용: +30%");
    }

    [ContextMenu("테스트: 보너스 초기화")]
    private void TestResetBonus()
    {
        SetAttackSpeedBonus(0f);
        SetAttackDamageBonus(0f);
        SetLifeStealPercent(0f);
        Debug.Log("[PlayerCombat] 모든 보너스 초기화");
    }
#endif
}
