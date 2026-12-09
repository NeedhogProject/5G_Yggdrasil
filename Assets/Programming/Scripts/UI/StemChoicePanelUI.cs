/*
 * StemChoicePanelUI.cs
 * 줄기 위/아래 선택 창 — 2층처럼 위아래로 갈 수 있는 줄기에서 E 를 누르면 뜨는 창
 * 창 하나를 여러 줄기가 같이 쓰므로, 버튼을 누르면 플레이어가 범위 안에 들어가 있는 줄기에 위/아래를 전달한다
 * (범위 안 줄기가 없을 때만 가장 가까운 줄기 사용)
 * ESC 나 닫기 버튼으로 닫으면 아무 데도 가지 않는다
 * 담당: 김보민
 */

using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class StemChoicePanelUI : MonoBehaviour
{
    [Header("버튼")]
    [SerializeField] private Button upButton;
    [SerializeField] private Button downButton;
    [SerializeField] private Button closeButton;

    [Header("줄기 찾기")]
    [Tooltip("플레이어에게서 이 거리 안의 줄기만 대상으로 한다")]
    [SerializeField] private float searchRange = 25f;

    // StemConnector 의 플레이어 범위 안 여부 (정건희 파일이라 읽기만 함)
    private static FieldInfo s_inRangeField = typeof(StemConnector).GetField("_playerInRange", BindingFlags.Instance | BindingFlags.NonPublic);

    // 3층(올라가기 전용 줄기) 버튼 글자 (12.08)
    private const string LABEL_UP_TOWN_MODE = "윗층으로";
    private const string LABEL_DOWN_TOWN_MODE = "마을로";

    // 원래 버튼 글자 (2층용, Awake 에서 기억)
    private string _sUpLabel = "";
    private string _sDownLabel = "";
    // 지금 창이 3층용(윗층으로/마을로)인지
    private bool _bTownMode = false;

    // 줄기 선택창이 열려 있는지 (같은 E 로 포탈 확인창이 겹쳐 뜨지 않게 ConfirmDialogUI 가 확인, 12.08)
    public static bool IsOpen { get; private set; }

    private void OnEnable()
    {
        IsOpen = true;
        RefreshLabels();
        // 같은 프레임에 다른 상호작용(포탈 등)이 확인창을 먼저 띄웠으면 줄기 선택창을 우선
        if (ConfirmDialogUI.Instance != null && ConfirmDialogUI.Instance.IsOpen == true)
        {
            ConfirmDialogUI.Instance.Cancel();
        }
    }

    private void OnDisable()
    {
        IsOpen = false;
    }

    private void Awake()
    {
        if (upButton != null)
        {
            upButton.onClick.AddListener(OnUpClicked);
        }
        if (downButton != null)
        {
            downButton.onClick.AddListener(OnDownClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }

        _sUpLabel = GetLabel(upButton);
        _sDownLabel = GetLabel(downButton);
    }

    // 범위 안 줄기가 올라가기 전용(3층)이면 윗층으로/마을로, 아니면 원래 글자
    private void RefreshLabels()
    {
        StemConnector stem = FindNearestStem();
        _bTownMode = stem != null && stem.Mode == StemMode.UpOnly;

        if (_bTownMode == true)
        {
            SetLabel(upButton, LABEL_UP_TOWN_MODE);
            SetLabel(downButton, LABEL_DOWN_TOWN_MODE);
        }
        else
        {
            SetLabel(upButton, _sUpLabel);
            SetLabel(downButton, _sDownLabel);
        }
    }

    // 버튼 안 글자 읽기
    private static string GetLabel(Button _button)
    {
        if (_button == null)
        {
            return "";
        }
        TMP_Text label = _button.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            return "";
        }
        return label.text;
    }

    // 버튼 안 글자 바꾸기 (빈 글자면 그대로 둠)
    private static void SetLabel(Button _button, string _sText)
    {
        if (_button == null || string.IsNullOrEmpty(_sText) == true)
        {
            return;
        }
        TMP_Text label = _button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = _sText;
        }
    }

    private void Update()
    {
        // 씬에 켜진 채로 저장됐거나 줄기에서 멀어졌으면 닫는다 (층 도착하자마자 뜨는 것 방지)
        if (IsAnyStemInRange() == false)
        {
            Close();
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }
        if (Keyboard.current.escapeKey.wasPressedThisFrame == false)
        {
            return;
        }

        // 같은 ESC 로 설정창이 열리지 않게 표시 (PauseMenuManager 가 확인)
        EscapeButtonClick.LastHandledFrame = Time.frameCount;
        Close();
    }

    private void OnUpClicked()
    {
        // 고르면 던전 입장 팝업 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.DungeonPopup);
        StemConnector stem = FindNearestStem();
        gameObject.SetActive(false);
        if (stem != null)
        {
            stem.OnChooseUp();
        }
    }

    private void OnDownClicked()
    {
        // 고르면 던전 입장 팝업 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.DungeonPopup);
        StemConnector stem = FindNearestStem();
        gameObject.SetActive(false);
        if (stem != null)
        {
            // 3층은 아래 버튼이 마을로
            if (_bTownMode == true)
            {
                stem.OnChooseTown();
            }
            else
            {
                stem.OnChooseDown();
            }
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }

    // 플레이어가 범위 안에 들어가 있는 줄기가 하나라도 있는지
    private bool IsAnyStemInRange()
    {
        if (s_inRangeField == null)
        {
            return true;
        }

        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            object inRange = s_inRangeField.GetValue(stems[i]);
            if (inRange is bool && (bool)inRange == true)
            {
                return true;
            }
        }
        return false;
    }

    // 플레이어가 범위 안에 있는 줄기 우선, 없으면 가장 가까운 줄기 (searchRange 안, 없으면 null)
    private StemConnector FindNearestStem()
    {
        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);

        // 1순위: E 를 눌러 창을 띄운 줄기 (플레이어가 트리거 안에 있음)
        if (s_inRangeField != null)
        {
            for (int i = 0; i < stems.Length; i++)
            {
                object inRange = s_inRangeField.GetValue(stems[i]);
                if (inRange is bool && (bool)inRange == true)
                {
                    return stems[i];
                }
            }
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[StemChoicePanelUI] Player 태그 오브젝트를 찾지 못함");
            return null;
        }

        StemConnector nearest = null;
        float nearestDist = searchRange;

        for (int i = 0; i < stems.Length; i++)
        {
            // 줄기 위치는 오브젝트 중심이 아니라 트리거 모양 기준으로 잰다 (높이는 뺌)
            Vector3 stemPoint = stems[i].transform.position;
            Collider col = stems[i].GetComponent<Collider>();
            if (col != null)
            {
                stemPoint = col.bounds.ClosestPoint(player.transform.position);
            }
            Vector3 offset = player.transform.position - stemPoint;
            offset.y = 0f;
            float dist = offset.magnitude;
            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = stems[i];
            }
        }

        if (nearest == null)
        {
            Debug.LogWarning("[StemChoicePanelUI] 가까운 줄기가 없음 (거리 " + searchRange.ToString() + " 안)");
        }
        return nearest;
    }
}
