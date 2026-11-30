// EnemyFacePlayer.cs
// 적이 플레이어를 쫓아올 때(Chase)와 공격할 때(Attack) 몸을 플레이어 쪽으로 돌린다.
// 원래는 길찾기(NavMeshAgent)가 길 방향으로 몸을 돌려서, 장애물을 돌아올 때 옆이나 엉뚱한 곳을 보고 달려왔다.
// 쫓아오는 동안만 길찾기의 몸 돌리기를 끄고 직접 돌리며, 순찰 등 다른 상태에서는 원래대로 되돌린다.
// EnemyAI 코드는 건드리지 않고 상태만 읽는다. 대상은 EnemyAI 와 같은 방식(가장 가까운 플레이어)으로 찾는다.
// 사용법: 적 프리팹 루트에 붙인다 (Yggdrasil > 애니메이션 자동 연결 메뉴가 대신 붙여 줌).
// 담당: 김보민

using UnityEngine;
using UnityEngine.AI;

public class EnemyFacePlayer : MonoBehaviour
{
    [Tooltip("플레이어 쪽으로 도는 빠르기 (클수록 빨리 돈다)")]
    [SerializeField] private float turnSpeed = 10f;

    [Tooltip("공격할 때도 이 컴포넌트가 돌릴지 (EnemyAI 도 공격 때 돌리므로 보통은 켜 둬도 같다)")]
    [SerializeField] private bool faceWhileAttacking = true;

    private EnemyAI _ai = null;
    private NavMeshAgent _agent = null;
    private bool _bFacing = false;

    private void Awake()
    {
        _ai = GetComponent<EnemyAI>();
        _agent = GetComponent<NavMeshAgent>();
    }

    private void OnDisable()
    {
        SetFacing(false);
    }

    private void Update()
    {
        if (_ai == null)
        {
            return;
        }

        bool bWant = _ai.CurrentState == EnemyAI.AIState.Chase;
        if (faceWhileAttacking == true && _ai.CurrentState == EnemyAI.AIState.Attack)
        {
            bWant = true;
        }

        SetFacing(bWant);
    }

    // 길찾기가 몸을 돌린 뒤에 덮어쓰도록 LateUpdate 에서 돌린다
    private void LateUpdate()
    {
        if (_bFacing == false)
        {
            return;
        }

        Transform target = NetworkPlayerAvatar.FindNearestPlayer(transform.position);
        if (target == null)
        {
            return;
        }

        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    // 쫓아오는 동안만 길찾기의 몸 돌리기를 끈다
    private void SetFacing(bool _bOn)
    {
        if (_bFacing == _bOn)
        {
            return;
        }
        _bFacing = _bOn;

        if (_agent != null && _agent.enabled == true)
        {
            _agent.updateRotation = (_bOn == false);
        }
    }
}
