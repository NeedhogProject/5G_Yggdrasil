// EnemyAttackAnimator.cs
// 적이 공격 상태(EnemyAI.CurrentState == Attack)인 동안 Animator 의 bool 파라미터(기본 IsAttacking)를 켠다.
// EnemyAI 코드는 건드리지 않고 상태만 읽는다. 컨트롤러에 그 파라미터가 없으면 아무것도 하지 않으므로
// 공격 모션이 없는 적에게 붙어 있어도 문제없다.
// 사용법: 적 프리팹 루트에 붙인다 (Yggdrasil > 애니메이션 자동 연결 메뉴가 대신 붙여 줌).
// 담당: 김보민

using UnityEngine;

public class EnemyAttackAnimator : MonoBehaviour
{
    [Tooltip("공격 중 여부를 전달할 Animator bool 파라미터 이름")]
    [SerializeField] private string attackParameterName = "IsAttacking";

    [Tooltip("공격 모션 상태 이름 (배속 계산에 쓸 클립을 찾을 때 사용)")]
    [SerializeField] private string attackStateName = "Attack";

    private EnemyAI _ai = null;
    private Animator _animator = null;
    private bool _bHasParameter = false;
    private bool _bAttacking = false;
    private bool _bSpeedSet = false;

    private void Awake()
    {
        _ai = GetComponent<EnemyAI>();
        _animator = GetComponentInChildren<Animator>();
        _bHasParameter = CheckParameter();
    }

    private void Update()
    {
        if (_ai == null || _animator == null || _bHasParameter == false)
        {
            return;
        }

        // 공격 준비부터 공격 모션 시작 (준비 동작이 준비 시간과 겹치게, 정건희 12.10)
        bool bAttacking = _ai.CurrentState == EnemyAI.AIState.AttackReady || _ai.CurrentState == EnemyAI.AIState.Attack;
        if (bAttacking != _bAttacking)
        {
            _bAttacking = bAttacking;
            _animator.SetBool(attackParameterName, _bAttacking);
            _bSpeedSet = false;
            if (_bAttacking == false)
            {
                _animator.speed = 1f;
            }
        }

        if (_bAttacking == true && _bSpeedSet == false)
        {
            FitAttackSpeed();
        }
    }

    // 공격 클립 길이를 공격 준비와 공격 시간 합에 맞춰 배속 (정건희 12.10)
    // 위험: 상태 전환 중에는 다음 상태의 클립을 봐야 하므로, 공격 상태 클립이 잡힐 때까지 매 프레임 다시 시도
    private void FitAttackSpeed()
    {
        AnimatorClipInfo[] clips = null;
        if (_animator.IsInTransition(0) == true && _animator.GetNextAnimatorStateInfo(0).IsName(attackStateName) == true)
        {
            clips = _animator.GetNextAnimatorClipInfo(0);
        }
        else if (_animator.GetCurrentAnimatorStateInfo(0).IsName(attackStateName) == true)
        {
            clips = _animator.GetCurrentAnimatorClipInfo(0);
        }
        if (clips == null || clips.Length == 0 || clips[0].clip == null)
        {
            return;
        }

        float fWindow = _ai.AttackMotionTime;
        float fLength = clips[0].clip.length;
        if (fWindow > 0f && fLength > 0f)
        {
            _animator.speed = fLength / fWindow;
        }
        _bSpeedSet = true;
    }

    // 컨트롤러에 공격 파라미터가 있는지 (없으면 이 컴포넌트는 쉰다)
    private bool CheckParameter()
    {
        if (_animator == null || _animator.runtimeAnimatorController == null)
        {
            return false;
        }

        AnimatorControllerParameter[] parameters = _animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].name == attackParameterName && parameters[i].type == AnimatorControllerParameterType.Bool)
            {
                return true;
            }
        }
        return false;
    }
}
