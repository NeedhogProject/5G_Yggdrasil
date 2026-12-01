// KeySettingUI.cs
// 키 설정 팝업 UI (New Input System 리바인딩 사용)
// 각 줄의 변경 버튼을 누른 뒤 다음에 누르는 키로 해당 바인딩을 다시 설정한다.

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class KeySettingUI : MonoBehaviour
{
    // 한 줄(액션 하나)을 구성하는 UI 묶음
    [System.Serializable]
    public class KeySlot
    {
        [Tooltip("InputActionAsset 에 등록된 액션 이름")]
        public string actionName;

        [Tooltip("바인딩 번호. 일반 키는 0, 2D Vector 조합(Move)은 1=Up, 2=Down, 3=Left, 4=Right")]
        public int bindingIndex;

        public TMP_Text keyText;
        public Button changeButton;
    }


    [Header("탭 구분 (공용 초기화 버튼이 어느 탭을 초기화할지 판단)")]
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private SettingUI audioSettingUI;
    [SerializeField] private GameObject keyPanel;
    [SerializeField] private KeySlot[] keySlots;
    [SerializeField] private Button applyButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private GameObject popupRoot;  // 설정창 전체, 비면 자기 자신을 끈다


    // 진행 중인 리바인딩 작업
    private InputActionRebindingExtensions.RebindingOperation currentRebind;

    // 지금 다시 설정 중인 줄
    private KeySlot rebindingSlot;
    // 이번에 열린 동안 적용 버튼을 눌렀는지
    private bool _changesApplied = false;

    private void Start()
    {
        if (keySlots != null)
        {
            foreach (KeySlot slot in keySlots)
            {
                if (slot.changeButton == null)
                {
                    continue;
                }
                KeySlot captured = slot;
                slot.changeButton.onClick.AddListener(() => StartRebind(captured));
            }
        }

        if (applyButton != null)
        {
            applyButton.onClick.AddListener(Apply);
        }
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetCurrent);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }

        RefreshUI();
    }

    // 선택한 줄의 키 다시 설정 시작
    private void StartRebind(KeySlot slot)
    {
        if (KeyBindingManager.Instance == null)
        {
            return;
        }

        // 이미 다른 리바인딩이 진행 중이면 취소
        if (currentRebind != null)
        {
            currentRebind.Cancel();
            currentRebind.Dispose();
            currentRebind = null;
        }

        rebindingSlot = slot;
        if (slot.keyText != null)
        {
            slot.keyText.text = "Press Key...";
        }

        currentRebind = KeyBindingManager.Instance.StartRebind(
            slot.actionName,
            slot.bindingIndex,
            onComplete: OnRebindFinished,
            onCancel: OnRebindFinished);
    }

    // 리바인딩 끝(완료 또는 취소) 후 처리
    private void OnRebindFinished()
    {
        currentRebind = null;
        rebindingSlot = null;
        RefreshUI();
    }

    // 변경 사항 저장 (적용 버튼)
    private void Apply()
    {
        if (KeyBindingManager.Instance != null)
        {
            KeyBindingManager.Instance.SaveBindings();
        }

        // 소리 탭 값도 함께 저장
        if (audioSettingUI != null)
        {
            audioSettingUI.ApplyAudio();
        }

        _changesApplied = true;
    }

    // 키를 기본값으로 되돌림 (다른 스크립트에서도 호출)
    public void ResetKeys()
    {
        if (KeyBindingManager.Instance != null)
        {
            KeyBindingManager.Instance.ResetBindings();
        }
        RefreshUI();
    }

    // 지금 열린 탭에 따라 소리 또는 키를 초기화 (공용 초기화 버튼)
    private void ResetCurrent()
    {
        if (audioPanel != null && audioPanel.activeSelf == true)
        {
            if (audioSettingUI != null)
            {
                audioSettingUI.ResetAudio();
            }
            return;
        }

        if (keyPanel != null && keyPanel.activeSelf == true)
        {
            ResetKeys();
        }
    }

    // 팝업 닫기 (닫기 버튼)
    private void Close()
    {
        CancelPendingRebind();

        // 적용 안 하고 닫으면 열 때 상태로 되돌림
        if (_changesApplied == false)
        {
            if (KeyBindingManager.Instance != null)
            {
                KeyBindingManager.Instance.RestoreSnapshot();
                RefreshUI();
            }

            if (audioSettingUI != null)
            {
                audioSettingUI.RestoreAudioSnapshot();
            }
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }

        // 설정창은 일시정지 상태로 열리므로 닫을 때 게임 재개 (ESC 로 닫을 때와 동일)
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Paused)
        {
            GameManager.Instance.Resume();
        }
    }

    // 진행 중인 리바인딩이 있으면 취소
    private void CancelPendingRebind()
    {
        if (currentRebind == null)
        {
            return;
        }
        currentRebind.Cancel();
        currentRebind.Dispose();
        currentRebind = null;
        rebindingSlot = null;
    }

    // 모든 줄의 키 표시 갱신
    private void RefreshUI()
    {
        if (keySlots == null)
        {
            return;
        }
        if (KeyBindingManager.Instance == null)
        {
            return;
        }

        foreach (KeySlot slot in keySlots)
        {
            if (slot.keyText == null)
            {
                continue;
            }

            if (rebindingSlot == slot)
            {
                slot.keyText.text = "Press Key...";
            }
            else
            {
                slot.keyText.text = KeyBindingManager.Instance.GetBindingDisplay(
                    slot.actionName, slot.bindingIndex);
            }
        }
    }

    // 열릴 때 현재 값 기억 (적용 안 하고 닫으면 되돌리기용)
    private void OnEnable()
    {
        _changesApplied = false;

        if (KeyBindingManager.Instance != null)
        {
            KeyBindingManager.Instance.TakeSnapshot();
        }

        if (audioSettingUI != null)
        {
            audioSettingUI.TakeAudioSnapshot();
        }
    }
}
