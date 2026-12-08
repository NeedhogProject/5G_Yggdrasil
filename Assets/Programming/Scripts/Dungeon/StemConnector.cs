using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 줄기 방향 (동서남북)
/// </summary>
public enum StemDirection
{
    North,  // 북
    South,  // 남
    East,   // 동
    West    // 서
}

/// <summary>
/// 줄기 이동 모드
/// </summary>
public enum StemMode
{
    DownOnly,       // 1층: 하강만 가능 (열쇠 필요)
    UpOrDown,       // 2층: 위/아래 선택 (위는 열쇠 불필요, 아래만 열쇠 필요)
    DownOnlyFixed,  // 사용 안 함 (4층 제거). 위험: 삭제하면 씬에 저장된 UpOnly 값이 밀림
    UpOnly          // 3층(최하층): 줄기 1개, 상승만 가능, 열쇠 불필요
}

/// <summary>
/// 개별 줄기 오브젝트
///
/// [기획 반영]
/// - 1층    : 열쇠 삽입 → 2층으로 하강만 가능
/// - 2층    : E키로 위/아래 선택 UI 표시, 아래 선택 시에만 열쇠 확인
/// - 3층    : 최하층, 줄기 1개 고정, 열쇠 없이 E키로 2층으로 상승만 (UpOnly)
/// - 시각적 구분 없음 (탐색 필요)
/// - 열쇠 삽입 시 구멍 연출 후 이동
/// </summary>
public class StemConnector : MonoBehaviour
{
    // ─────────────────────── 설정 ───────────────────────

    [Header("줄기 설정")]
    [SerializeField] private StemDirection direction = StemDirection.North;
    [SerializeField] private StemMode      stemMode  = StemMode.DownOnly;

    [Header("상호작용 범위")]
    [SerializeField] private float interactRange = 2f;

    [Header("구멍 연출")]
    [SerializeField] private GameObject holeVFX;
    [SerializeField] [Range(0f, 5f)] private float transitionDelay = 1.5f;

    [Header("방향 선택 UI (UpOrDown 모드 전용)")]
    [Tooltip("위/아래 선택 패널 (2~3층 전용)")]
    [SerializeField] private GameObject directionChoicePanel;

    // ─────────────────────── 상태 ───────────────────────

    private const string MESSAGE_GO_UP   = "위층으로 올라가시겠습니까?";
    private const string MESSAGE_GO_DOWN = "아래층으로 내려가시겠습니까?";
    private const string MESSAGE_GO_TOWN = "마을로 돌아가시겠습니까?";   // 3층 선택창 마을로 (김보민 12.08)

    public bool IsUnlocked { get; private set; } = false;
    private bool _playerInRange = false;
    private GameObject _playerObj;

    public StemDirection Direction => direction;
    public StemMode      Mode      => stemMode;

    // ─────────────────────── 상호작용 범위 (김보민 12.08) ───────────────────────

    // 줄기 앞에서 E 가 먹히는 최소 반경 (월드 m). 맵 크기를 줄인 층에서 트리거가 작아져 문구가 안 뜨던 문제
    private const float MIN_TRIGGER_RADIUS = 4.5f;

    private void Awake()
    {
        FitTriggerRange();
    }

    // 트리거가 너무 작으면 같은 자리에 반경 MIN_TRIGGER_RADIUS 의 구 트리거로 바꿈 (김보민 12.08)
    // 위험: 트리거를 두 개 두면 하나에서 나갈 때 범위 밖으로 처리되므로 기존 트리거는 끄고 하나만 남김
    private void FitTriggerRange()
    {
        Collider[] colliders = GetComponents<Collider>();
        float fBiggest = 0f;
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].isTrigger == false || colliders[i].enabled == false)
            {
                continue;
            }
            Vector3 vExtents = colliders[i].bounds.extents;
            float fHalf = Mathf.Min(vExtents.x, vExtents.z);
            if (fHalf > fBiggest)
            {
                fBiggest = fHalf;
            }
        }
        if (fBiggest >= MIN_TRIGGER_RADIUS)
        {
            return;
        }

        Vector3 vCenterWorld = transform.position;
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].isTrigger == true && colliders[i].enabled == true)
            {
                vCenterWorld = colliders[i].bounds.center;
                colliders[i].enabled = false;
            }
        }

        float fScale = Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        if (fScale <= 0.0001f)
        {
            fScale = 1f;
        }
        SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.center = transform.InverseTransformPoint(vCenterWorld);
        sphere.radius = MIN_TRIGGER_RADIUS / fScale;
    }

    // ─────────────────────── 트리거 감지 ───────────────────────

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") == false) return;
        _playerInRange = true;
        _playerObj     = other.gameObject;
        Debug.Log($"[StemConnector] {direction} 줄기 범위 진입");
        // TODO: HUD 힌트 표시 ("E - 열쇠 삽입")
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") == false) return;
        _playerInRange = false;
        _playerObj     = null;
        HideDirectionChoice();
    }

    // ─────────────────────── E키 상호작용 ───────────────────────

    private void Update()
    {
        if (_playerInRange == false) return;
        if (IsUnlocked) return;
        if (InputReader.Instance == null || InputReader.Instance.InteractPressed == false) return;

        // 주울 수 있는 아이템이 가까이 있으면 줍기를 우선
        if (DroppedItem.AnyInRange == true)
        {
            return;
        }

        // 확인창이 떠 있는 동안에는 다시 열지 않음
        if (ConfirmDialogUI.Instance != null && ConfirmDialogUI.Instance.IsOpen == true)
        {
            return;
        }

        // 올라가기 전용 줄기는 위층에서 이미 연 줄기로 돌아가는 것이라 열쇠 없이 확인 후 이동
        if (stemMode == StemMode.UpOnly)
        {
            // 선택창이 연결돼 있으면 윗층으로/마을로 선택창부터 (김보민 12.08)
            if (directionChoicePanel != null)
            {
                ShowDirectionChoice();
                return;
            }
            ConfirmMove(MESSAGE_GO_UP, OnKeyInserted);
            return;
        }

        // 위/아래 선택 줄기는 열쇠 없이 선택창부터 (아래 선택 시에만 열쇠 확인)
        if (stemMode == StemMode.UpOrDown)
        {
            ShowDirectionChoice();
            return;
        }

        ConfirmMove(MESSAGE_GO_DOWN, InsertKey);
    }

    // 이동 전 확인창 표시 (예 선택 시에만 진행, 혼자 플레이도 동일)
    private void ConfirmMove(string _sMessage, System.Action _onYes)
    {
        if (ConfirmDialogUI.Instance != null)
        {
            ConfirmDialogUI.Instance.Show(_sMessage, _onYes, null);
        }
        else
        {
            _onYes();
        }
    }

    // 열쇠 확인 요청 (통과 시 StemManager 가 OnKeyInserted 호출)
    private void InsertKey()
    {
        StemManager.Instance?.TryInsertKey(_playerObj, this);
    }

    // ─────────────────────── 열쇠 삽입 성공 ───────────────────────

    /// <summary>StemManager 에서 열쇠 확인 후 호출</summary>
    public void OnKeyInserted()
    {
        IsUnlocked = true;

        switch (stemMode)
        {
            case StemMode.DownOnly:
            case StemMode.DownOnlyFixed:
            case StemMode.UpOrDown:
                // 바로 하강 연출 시작 (UpOrDown 은 아래 선택 후 열쇠 확인을 통과한 경우)
                PlayHoleVFX();
                Invoke(nameof(GoDown), transitionDelay);
                break;

            case StemMode.UpOnly:
                // 최하층 — 상승만 가능
                PlayHoleVFX();
                Invoke(nameof(GoUp), transitionDelay);
                break;
        }
    }

    // ─────────────────────── 방향 선택 UI (2~3층) ───────────────────────

    private void ShowDirectionChoice()
    {
        if (directionChoicePanel != null)
        {
            directionChoicePanel.SetActive(true);
            Debug.Log("[StemConnector] 방향 선택 UI 표시 (위/아래)");
        }
        else
        {
            // UI 미설정 시 임시: 하강 선택으로 처리 (열쇠 확인 거침)
            Debug.Log("[StemConnector] 방향 선택 — UI 미설정. 기본 하강 처리");
            OnChooseDown();
        }
    }

    private void HideDirectionChoice()
    {
        if (directionChoicePanel != null)
            directionChoicePanel.SetActive(false);
    }

    /// <summary>위로 이동 버튼 — UI 버튼 OnClick 에 연결</summary>
    public void OnChooseUp()
    {
        if (IsUnlocked == true) return;

        // 올라가기는 열쇠 불필요, 확인 후 이동
        HideDirectionChoice();
        ConfirmMove(MESSAGE_GO_UP, StartGoUp);
    }

    // 위로 이동 연출 시작
    private void StartGoUp()
    {
        if (IsUnlocked == true) return;

        IsUnlocked = true;
        PlayHoleVFX();
        Invoke(nameof(GoUp), transitionDelay);
    }

    /// <summary>아래로 이동 버튼 — UI 버튼 OnClick 에 연결</summary>
    public void OnChooseDown()
    {
        if (IsUnlocked == true) return;

        // 내려가기는 열쇠 필요: 확인창에서 예 선택 후 열쇠 확인을 통과하면 OnKeyInserted 에서 하강 연출
        HideDirectionChoice();
        ConfirmMove(MESSAGE_GO_DOWN, InsertKey);
    }

    /// <summary>마을로 버튼 (3층 선택창, 김보민 12.08)</summary>
    public void OnChooseTown()
    {
        if (IsUnlocked == true) return;

        HideDirectionChoice();
        ConfirmMove(MESSAGE_GO_TOWN, StartGoTown);
    }

    // 마을로 이동 연출 시작 (김보민 12.08)
    private void StartGoTown()
    {
        if (IsUnlocked == true) return;

        IsUnlocked = true;
        PlayHoleVFX();
        Invoke(nameof(GoTown), transitionDelay);
    }

    // ─────────────────────── 실제 이동 ───────────────────────

    // 마을로 (멀티 세션이면 파티 전원 이동, 김보민 12.08)
    private void GoTown()
    {
        Debug.Log($"[StemConnector] {direction} 줄기 → 마을로");
        if (NetworkPlayerAvatar.RequestPartyMove(0) == false)
        {
            GameManager.Instance?.ReturnToTown();
        }
    }

    private void GoDown()
    {
        Debug.Log($"[StemConnector] {direction} 줄기 → 아래층으로");
        FloorManager.Instance?.GoDownOneFloor();
    }

    private void GoUp()
    {
        Debug.Log($"[StemConnector] {direction} 줄기 → 위층으로");
        FloorManager.Instance?.GoUpOneFloor();
    }

    // ─────────────────────── 구멍 연출 ───────────────────────

    private void PlayHoleVFX()
    {
        if (holeVFX != null)
            Instantiate(holeVFX, transform.position, Quaternion.identity);
        Debug.Log($"[StemConnector] {direction} 줄기 — 구멍 연출 시작");
    }

    // ─────────────────────── 에디터 기즈모 ───────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = IsUnlocked
            ? new Color(0f, 1f, 0f, 0.4f)
            : new Color(1f, 0.3f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, interactRange);

        // 방향 표시
        Gizmos.color = Color.yellow;
        Vector3 dir = direction switch
        {
            StemDirection.North => Vector3.forward,
            StemDirection.South => Vector3.back,
            StemDirection.East  => Vector3.right,
            StemDirection.West  => Vector3.left,
            _                   => Vector3.forward
        };
        Gizmos.DrawRay(transform.position, dir * 2f);
    }
#endif
}
