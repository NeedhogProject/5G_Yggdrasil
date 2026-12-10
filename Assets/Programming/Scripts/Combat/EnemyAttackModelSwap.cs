// EnemyAttackModelSwap.cs
// 평소에는 기존 모델(대기/달리기)을 보여주고, 적이 공격 상태일 때만 공격 전용 모델로 바꿔 공격 모션을 보여준다.
// 불/물/바람 몬스터처럼 공격 모션만 다른 뼈대(AutoRig)로 만들어져 기존 모델에 붙일 수 없을 때 쓴다.
// 두 모델은 항상 켜져 있고 렌더러(보이는 것)만 껐다 켠다. 그래서 각자의 애니메이터는 계속 돌아간다.
// 공격 모델은 보일 때마다 공격 모션을 처음부터 재생한다.
// EnemyAI 코드는 건드리지 않고 상태만 읽는다.
// 사용법: Yggdrasil > 애니메이션 자동 연결 메뉴가 프리팹에 공격 모델을 넣고 이 컴포넌트를 붙여 준다.
// 담당: 김보민

using UnityEngine;

public class EnemyAttackModelSwap : MonoBehaviour
{
    [Header("모델")]
    [Tooltip("평소에 보이는 모델 (대기/달리기)")]
    [SerializeField] private GameObject normalModel;

    [Tooltip("공격할 때만 보이는 모델 (공격 모션)")]
    [SerializeField] private GameObject attackModel;

    [Header("연출")]
    [Tooltip("공격 모델이 최소한 보이는 시간(초). 공격 상태가 잠깐 끊겨도 깜빡이지 않게")]
    [SerializeField] private float minShowTime = 0.6f;

    [Tooltip("공격 모델 애니메이터에서 재생할 상태 이름")]
    [SerializeField] private string attackStateName = "Attack";

    private EnemyAI _ai = null;
    private Renderer[] _normalRenderers = null;
    private Renderer[] _attackRenderers = null;
    private Animator _attackAnimator = null;
    private bool _bShowingAttack = false;
    private float _shownAt = -100f;

    private void Awake()
    {
        _ai = GetComponent<EnemyAI>();

        if (normalModel != null)
        {
            _normalRenderers = normalModel.GetComponentsInChildren<Renderer>(true);
        }
        if (attackModel != null)
        {
            _attackRenderers = attackModel.GetComponentsInChildren<Renderer>(true);
            _attackAnimator = attackModel.GetComponentInChildren<Animator>(true);
        }

        ShowAttack(false);
    }

    private void Update()
    {
        if (_ai == null || attackModel == null || normalModel == null)
        {
            return;
        }

        // 공격 준비부터 공격 모델 표시 (준비 동작이 준비 시간과 겹치게, 정건희 12.10)
        bool bWant = _ai.CurrentState == EnemyAI.AIState.AttackReady || _ai.CurrentState == EnemyAI.AIState.Attack;

        // 방금 보여준 공격 모델은 최소 시간 동안 유지 (죽었을 때는 바로 원래 모델로)
        if (_bShowingAttack == true && bWant == false)
        {
            bool bDead = _ai.CurrentState == EnemyAI.AIState.Dead;
            if (bDead == false && Time.time - _shownAt < minShowTime)
            {
                return;
            }
        }

        if (bWant != _bShowingAttack)
        {
            ShowAttack(bWant);
        }
    }

    // 공격 모델과 평소 모델 중 하나만 보이게 한다
    private void ShowAttack(bool _bShow)
    {
        _bShowingAttack = _bShow;
        SetRenderers(_attackRenderers, _bShow);
        SetRenderers(_normalRenderers, _bShow == false);

        if (_bShow == true)
        {
            _shownAt = Time.time;
            // 보일 때마다 공격 모션을 처음부터
            if (_attackAnimator != null && _attackAnimator.runtimeAnimatorController != null)
            {
                _attackAnimator.Play(attackStateName, 0, 0f);
                FitAttackSpeed();
            }
        }
        else if (_attackAnimator != null)
        {
            _attackAnimator.speed = 1f;
        }
    }

    // 공격 클립 길이를 공격 준비와 공격 시간 합에 맞춰 배속 (공격 전용 컨트롤러는 클립 1개, 정건희 12.10)
    private void FitAttackSpeed()
    {
        AnimationClip[] clips = _attackAnimator.runtimeAnimatorController.animationClips;
        float fWindow = _ai != null ? _ai.AttackMotionTime : 0f;
        if (clips.Length == 0 || clips[0] == null || fWindow <= 0f || clips[0].length <= 0f)
        {
            return;
        }
        _attackAnimator.speed = clips[0].length / fWindow;
    }

    private void SetRenderers(Renderer[] _renderers, bool _bVisible)
    {
        if (_renderers == null)
        {
            return;
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
            {
                _renderers[i].enabled = _bVisible;
            }
        }
    }
}
