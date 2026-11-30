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

    private EnemyAI _ai = null;
    private Animator _animator = null;
    private bool _bHasParameter = false;
    private bool _bAttacking = false;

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

        bool bAttacking = _ai.CurrentState == EnemyAI.AIState.Attack;
        if (bAttacking == _bAttacking)
        {
            return;
        }

        _bAttacking = bAttacking;
        _animator.SetBool(attackParameterName, _bAttacking);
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
