using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 중앙 위그드라실 포탈
///
/// [기획 반영]
/// - 마을과 1층을 이어주는 중앙 줄기
/// - 열쇠 불필요
/// - 마을에서 E키 → 1층 입장
/// - 1층에서 E키 → 마을 복귀
/// - 각 씬(마을/1층)에 1개씩 배치
///
/// [변경] E키 입력 시 바로 입장하지 않고 ConfirmDialogUI 로 예/아니오 확인 후 입장
/// </summary>
public class YggdrasilPortal : MonoBehaviour
{
    [Header("설정")]
    [Tooltip("현재 이 포탈이 마을 쪽인지 1층 쪽인지")]
    [SerializeField] private bool isTownSide = true;

    [Header("상호작용 범위")]
    [SerializeField] private float interactRange = 2.5f;

    [Header("연출")]
    [Tooltip("씬에 배치한 PF_StageAltar의 VFX_Origin/Altar_Activation 자식")]
    [SerializeField] private GameObject enterVFX;
    [SerializeField] private float transitionDelay = 0.5f;

    private bool _playerInRange = false;
    private const float ARRIVAL_EXIT_MARGIN = 0.5f;   // 도착 자리에서 이만큼 더 벗어나야 포탈이 다시 켜짐

    // 층에 도착하자마자 포탈 범위 안에 서 있으면 'E - 마을로' 가 바로 뜨던 문제 (김보민 12.09)
    // 시작할 때 포탈 트리거와 안내를 꺼 두고, 플레이어가 한 번 범위 밖으로 나가면 다시 켠다
    private IEnumerator Start()
    {
        Collider[] triggers = GetComponents<Collider>();
        InteractableHighlight highlight = GetComponent<InteractableHighlight>();

        float fRadius = 0f;
        for (int i = 0; i < triggers.Length; i++)
        {
            if (triggers[i].isTrigger == true)
            {
                float fExtent = Mathf.Max(triggers[i].bounds.extents.x, triggers[i].bounds.extents.z);
                fRadius = Mathf.Max(fRadius, fExtent);
            }
        }
        if (fRadius <= 0f)
        {
            yield break;
        }

        SetPortalActive(triggers, highlight, false);

        // 도착 위치 이동이 끝날 때까지 한 프레임 대기
        yield return null;

        while (true)
        {
            if (PlayerController.Instance == null)
            {
                break;
            }
            Vector3 vGap = PlayerController.Instance.transform.position - transform.position;
            vGap.y = 0f;
            if (vGap.magnitude > fRadius + ARRIVAL_EXIT_MARGIN)
            {
                break;
            }
            yield return null;
        }

        SetPortalActive(triggers, highlight, true);
    }

    // 포탈 트리거와 E 안내 켜기/끄기
    private void SetPortalActive(Collider[] triggers, InteractableHighlight highlight, bool bActive)
    {
        for (int i = 0; i < triggers.Length; i++)
        {
            if (triggers[i] != null && triggers[i].isTrigger == true)
            {
                triggers[i].enabled = bActive;
            }
        }
        if (highlight != null)
        {
            highlight.enabled = bActive;
        }
        if (bActive == false)
        {
            _playerInRange = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") == false) return;
        _playerInRange = true;
        string hint = isTownSide ? "E - 위그드라실로 입장" : "E - 마을로 복귀";
        Debug.Log($"[YggdrasilPortal] {hint}");
        // TODO: HUD 힌트 표시
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") == false) return;
        _playerInRange = false;
        // TODO: HUD 힌트 숨김
    }

    private void Update()
    {
        if (_playerInRange == false) return;
        if (Keyboard.current.eKey.wasPressedThisFrame == false) return;

        // 주울 수 있는 아이템이 가까이 있으면 줍기를 우선
        if (DroppedItem.AnyInRange == true)
        {
            return;
        }

        Interact();
    }

    private void Interact()
    {
        // 던전 입장 전 확인창 표시 (예 선택 시에만 입장)
        string msg = isTownSide ? "던전에 입장하시겠습니까?" : "마을로 돌아가시겠습니까?";
        // 2층, 3층 포탈은 마을 대신 한 층 위로 (김보민 12.09)
        if (IsUpperFloorPortal() == true)
        {
            msg = "윗층으로 올라가시겠습니까?";
        }

        // 확인창 소리는 ConfirmDialogUI.Show 에서 냄 (김보민 12.09)
        if (ConfirmDialogUI.Instance != null)
            ConfirmDialogUI.Instance.Show(msg, OnConfirmEnter, null);
        else
            OnConfirmEnter();
    }

    // 확인창에서 "예" 선택 시 실제 입장 처리
    private void OnConfirmEnter()
    {
        if (enterVFX != null && enterVFX.scene.IsValid() && enterVFX.scene.isLoaded)
            enterVFX.SetActive(true);

        Invoke(nameof(DoTransition), transitionDelay);
    }

    private void DoTransition()
    {
        if (isTownSide)
        {
            // 마을 → 1층
            FloorManager.Instance?.LoadFloor(1);
            Debug.Log("[YggdrasilPortal] 마을 → 1층");
        }
        else if (IsUpperFloorPortal() == true)
        {
            // 2층, 3층에서 한 층 위로 (김보민 12.09)
            FloorManager.Instance?.GoUpOneFloor();
            Debug.Log("[YggdrasilPortal] " + gameObject.scene.name + " 포탈에서 윗층으로");
        }
        else
        {
            // 1층 → 마을
            // 멀티 세션 중이면 파티 전원이 마을로 이동
            if (NetworkPlayerAvatar.RequestPartyMove(0) == false)
            {
                GameManager.Instance?.ReturnToTown();
            }
            Debug.Log("[YggdrasilPortal] 1층 → 마을");
        }
    }

    // 2층, 3층에 놓인 던전 쪽 포탈인지 (김보민 12.09)
    private bool IsUpperFloorPortal()
    {
        if (isTownSide == true)
        {
            return false;
        }
        if (gameObject.scene.name == "Floor_1")
        {
            return false;
        }
        if (GameManager.Instance != null && GameManager.Instance.CurrentFloor >= 2)
        {
            return true;
        }
        return gameObject.scene.name == "Floor_2" || gameObject.scene.name == "Floor_3";
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isTownSide
            ? new Color(0f, 1f, 0.5f, 0.4f)
            : new Color(0.5f, 0f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
#endif
}