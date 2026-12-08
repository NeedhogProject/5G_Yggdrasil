// PlayerHitDeathAnimator.cs
// 플레이어가 맞았을 때와 죽었을 때 애니메이션을 재생한다 (Player.controller 의 Attacked, Death 트리거).
// PlayerStats 의 체력 변경 이벤트를 듣기만 하므로 PlayerStats, PlayerDeath 코드는 건드리지 않는다.
// 체력이 줄면 Attacked, 0 이 되면 Death 를 한 번 보내고, 부활해서 체력이 다시 생기면 애니메이터를 처음 상태로 되돌린다.
// 공격 모션 중에는 맞아도 맞는 모션을 내지 않는다 (공격이 끊기지 않게). 죽음은 공격 중에도 바로 재생한다.
// 사용법: Player 프리팹 루트에 붙인다 (Yggdrasil > 애니메이션 자동 연결 메뉴가 대신 붙여 줌).
// 담당: 김보민

using UnityEngine;

public class PlayerHitDeathAnimator : MonoBehaviour
{
    [Header("애니메이터 트리거 이름")]
    [SerializeField] private string hitTrigger = "Attacked";
    [SerializeField] private string deathTrigger = "Death";

    [Tooltip("이 이름의 상태(공격)를 재생하는 동안은 맞는 모션을 내지 않는다")]
    [SerializeField] private string attackStateName = "Attack";

    [Tooltip("이보다 적게 줄어든 체력은 맞은 것으로 치지 않는다 (지속 피해로 계속 움찔거리는 것 방지)")]
    [SerializeField] private float minHitDamage = 1f;

    [Tooltip("맞는 모션 최소 간격(초)")]
    [SerializeField] private float hitCooldown = 0.4f;

    private PlayerStats _stats = null;
    private Animator _animator = null;
    private float _lastHealth = -1f;
    private bool _bDeadPlayed = false;
    private float _lastHitTime = -100f;

    private void Awake()
    {
        _stats = GetComponentInParent<PlayerStats>();
        if (_stats == null)
        {
            _stats = GetComponentInChildren<PlayerStats>();
        }
        _animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        if (_stats == null)
        {
            return;
        }
        _lastHealth = _stats.Health;
        _stats.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDisable()
    {
        if (_stats != null)
        {
            _stats.OnHealthChanged -= HandleHealthChanged;
        }
    }

    // 체력이 바뀔 때마다 이전 값과 비교해 맞음, 죽음, 부활을 판단
    private void HandleHealthChanged(float _fHealth)
    {
        float before = _lastHealth;
        _lastHealth = _fHealth;

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null)
            {
                return;
            }
        }

        // 부활: 죽은 뒤 체력이 다시 생기면 기본 상태로 되돌림
        if (_bDeadPlayed == true && _fHealth > 0f)
        {
            _bDeadPlayed = false;
            _animator.Rebind();
            _animator.Update(0f);
            return;
        }

        // 죽음: 한 번만 재생
        if (_fHealth <= 0f)
        {
            if (_bDeadPlayed == false)
            {
                _bDeadPlayed = true;
                ResetTriggerSafe(hitTrigger);
                SetTriggerSafe(deathTrigger);
            }
            return;
        }

        // 맞음: 체력이 일정 이상 줄었고 간격이 지났을 때
        if (before < 0f)
        {
            return;
        }
        if (before - _fHealth < minHitDamage)
        {
            return;
        }
        if (Time.time - _lastHitTime < hitCooldown)
        {
            return;
        }
        // 공격 중이면 맞는 모션으로 공격을 끊지 않는다
        if (IsAttacking() == true)
        {
            return;
        }

        _lastHitTime = Time.time;
        SetTriggerSafe(hitTrigger);
    }

    // 지금 공격 상태이거나 공격 상태로 넘어가는 중인지 (첫 번째 레이어 기준)
    private bool IsAttacking()
    {
        if (_animator == null)
        {
            return false;
        }

        // 단검 2, 3타(Attack2, Attack3)는 같은 이름의 태그로 판정 (정건희 12.08)
        if (_animator.GetCurrentAnimatorStateInfo(0).IsName(attackStateName) == true || _animator.GetCurrentAnimatorStateInfo(0).IsTag(attackStateName) == true)
        {
            return true;
        }
        if (_animator.IsInTransition(0) == true && (_animator.GetNextAnimatorStateInfo(0).IsName(attackStateName) == true || _animator.GetNextAnimatorStateInfo(0).IsTag(attackStateName) == true))
        {
            return true;
        }
        return false;
    }

    // 컨트롤러에 그 이름의 파라미터가 있을 때만 보낸다 (없는 이름이면 경고가 쌓이지 않게)
    private void SetTriggerSafe(string _sName)
    {
        if (HasParameter(_sName) == true)
        {
            _animator.SetTrigger(_sName);
        }
    }

    private void ResetTriggerSafe(string _sName)
    {
        if (HasParameter(_sName) == true)
        {
            _animator.ResetTrigger(_sName);
        }
    }

    private bool HasParameter(string _sName)
    {
        if (_animator == null || _animator.runtimeAnimatorController == null)
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = _animator.parameters;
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
