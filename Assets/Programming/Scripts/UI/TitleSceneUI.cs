// TitleSceneUI.cs
// 타이틀 씬 버튼 컨트롤러
// 싱글 플레이, 멀티 플레이, 종료 버튼과 방 코드 입력 창을 처리
// 설정 버튼은 인스펙터 OnClick으로 KeySettingPanel을 직접 SetActive하므로 여기서 처리하지 않음
// 싱글은 Host 로 방을 만들고 저장이 있으면 이어하기, 없으면 새 캐릭터로 시작 (Host 실패 시 오프라인)
// 멀티는 방 코드를 입력해 Client 로 참가 (저장이 없으면 새 캐릭터, 마을에 저장된 캐릭터만 참가 가능)
// 데이터 초기화는 확인창에서 "예"를 누르면 저장 파일만 지운다 (키, 소리 설정은 유지, 12.11)

using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TitleSceneUI : MonoBehaviour
{
    private const string RESET_CONFIRM_TEXT = "모든 플레이 데이터를 삭제합니다. (되돌릴 수 없음)\n초기화하시겠습니까?";

    [Header("타이틀 버튼")]
    [SerializeField] private Button singlePlayButton;
    [SerializeField] private Button multiPlayButton;
    [SerializeField] private Button resetDataButton;   // 데이터 초기화 (저장 파일 삭제)
    [SerializeField] private Button quitButton;

    [Header("방 코드 입력 창")]
    [SerializeField] private GameObject joinPanel;
    [SerializeField] private TMP_InputField roomCodeInput;
    [SerializeField] private Button joinConfirmButton;
    [SerializeField] private Button joinCancelButton;
    [SerializeField] private TMP_Text joinMessageText;   // 접속 중, 실패 안내

    private const float DISABLED_TEXT_ALPHA = 0.35f;   // 비활성 버튼 글자 투명도
    private TMP_Text _resetDataText;
    private Color _resetDataTextColor = Color.white;   // 활성일 때 원래 글자 색

    private void Start()
    {
        // 버튼 콜백 등록
        if (singlePlayButton != null)
        {
            singlePlayButton.onClick.AddListener(OnSinglePlayClicked);
        }
        if (multiPlayButton != null)
        {
            multiPlayButton.onClick.AddListener(OnMultiPlayClicked);
        }
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitClicked);
        }
        if (resetDataButton != null)
        {
            resetDataButton.onClick.AddListener(OnResetDataClicked);
            _resetDataText = resetDataButton.GetComponentInChildren<TMP_Text>(true);
            if (_resetDataText != null)
            {
                _resetDataTextColor = _resetDataText.color;
            }
            SetResetDataInteractable(SaveSystem.HasSave);
        }
        if (joinConfirmButton != null)
        {
            joinConfirmButton.onClick.AddListener(OnJoinConfirmClicked);
        }
        if (joinCancelButton != null)
        {
            joinCancelButton.onClick.AddListener(OnJoinCancelClicked);
        }
        if (joinPanel != null)
        {
            joinPanel.SetActive(false);
        }

        // 방 코드는 영문과 숫자만 받는다
        // 위험: 한글 입력 상태로 지우면 유니티 입력창 버그로 오류가 나서, 입력창을 누르는 동안 한글 입력을 끈다
        if (roomCodeInput != null)
        {
            roomCodeInput.contentType = TMP_InputField.ContentType.Alphanumeric;
            roomCodeInput.onSelect.AddListener(OnRoomCodeSelected);
            roomCodeInput.onDeselect.AddListener(OnRoomCodeDeselected);
        }

        // 타이틀 버튼을 누르면 던전 입장 팝업 소리 (12.09)
        AddClickSound();
    }

    // 방 코드 입력창 선택 시 한글 입력 끄기
    private void OnRoomCodeSelected(string _sText)
    {
        if (Keyboard.current != null)
        {
            Keyboard.current.SetIMEEnabled(false);
        }
    }

    // 방 코드 입력창에서 나가면 한글 입력 다시 켜기
    private void OnRoomCodeDeselected(string _sText)
    {
        if (Keyboard.current != null)
        {
            Keyboard.current.SetIMEEnabled(true);
        }
    }

    // 싱글 플레이, Host 접속 후 이어하기 또는 새 캐릭터 (실패해도 오프라인으로 시작)
    private void OnSinglePlayClicked()
    {
        if (NetworkLauncher.Instance == null)
        {
            Debug.LogWarning("[TitleSceneUI] NetworkLauncher 가 없어 오프라인으로 시작합니다. GameCore 를 확인하세요.");
            StartSingleGame();
            return;
        }
        if (NetworkLauncher.Instance.IsStarting == true)
        {
            return;
        }

        SetButtonsInteractable(false);
        NetworkLauncher.Instance.StartHost(OnHostStarted);
    }

    private void OnHostStarted(bool _bOnline)
    {
        StartSingleGame();
    }

    private void StartSingleGame()
    {
        if (GameManager.Instance == null)
        {
            return;
        }
        if (SaveSystem.HasSave == true)
        {
            GameManager.Instance.ContinueGame();
        }
        else
        {
            GameManager.Instance.StartNewGame();
        }
    }

    // 멀티 플레이, 방 코드 입력 창 열기
    private void OnMultiPlayClicked()
    {
        if (joinPanel == null)
        {
            return;
        }
        joinPanel.SetActive(true);
        SetJoinMessage("");
        if (roomCodeInput != null)
        {
            roomCodeInput.text = "";
            roomCodeInput.ActivateInputField();
            OnRoomCodeSelected(""); // 바로 입력 상태가 되므로 한글 입력도 바로 끈다
        }
    }

    private void OnJoinConfirmClicked()
    {
        if (NetworkLauncher.Instance == null || NetworkLauncher.Instance.IsStarting == true)
        {
            return;
        }

        // 저장된 캐릭터가 던전에 있으면 참가 불가
        if (SaveSystem.HasSave == true)
        {
            SaveSystem.SaveData data = SaveSystem.Load();
            if (data != null && data.floor != 0)
            {
                SetJoinMessage("마을에 저장된 캐릭터만 참가할 수 있습니다");
                return;
            }
        }

        SetButtonsInteractable(false);
        SetJoinMessage("접속 중...");
        string sCode = roomCodeInput != null ? roomCodeInput.text : "";
        NetworkLauncher.Instance.JoinRoom(sCode, OnJoinFinished);
    }

    private void OnJoinFinished(string _sError)
    {
        if (_sError != null)
        {
            SetJoinMessage(_sError);
            SetButtonsInteractable(true);
            return;
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartAsJoiner();
        }
    }

    private void OnJoinCancelClicked()
    {
        if (NetworkLauncher.Instance != null && NetworkLauncher.Instance.IsStarting == true)
        {
            return;
        }
        if (joinPanel != null)
        {
            joinPanel.SetActive(false);
        }
    }

    // 접속 중에는 버튼 잠금
    // 싱글 플레이, 멀티 플레이 버튼에만 누를 때 던전 입장 소리 붙이기 (12.09)
    private void AddClickSound()
    {
        if (singlePlayButton != null)
        {
            singlePlayButton.onClick.AddListener(PlayClickSound);
            singlePlayButton.gameObject.AddComponent<SkipClickSound>();
        }
        if (multiPlayButton != null)
        {
            multiPlayButton.onClick.AddListener(PlayClickSound);
            multiPlayButton.gameObject.AddComponent<SkipClickSound>();
        }
    }

    // 타이틀 버튼 소리
    private void PlayClickSound()
    {
        AudioManager.Instance?.PlaySFX(SFXClip.DungeonPopup);
    }

    private void SetButtonsInteractable(bool _bInteractable)
    {
        Button[] buttons = { singlePlayButton, multiPlayButton, quitButton, joinConfirmButton, joinCancelButton };
        foreach (Button button in buttons)
        {
            if (button != null)
            {
                button.interactable = _bInteractable;
            }
        }
        // 데이터 초기화는 저장이 있을 때만
        SetResetDataInteractable(_bInteractable == true && SaveSystem.HasSave == true);
    }

    // 데이터 초기화 버튼 활성 여부, 비활성이면 글자를 흐리게 (12.11)
    private void SetResetDataInteractable(bool _bInteractable)
    {
        if (resetDataButton == null)
        {
            return;
        }
        resetDataButton.interactable = _bInteractable;
        // 마우스를 올릴 때 글자 색을 바꾸는 효과가 흐린 색을 덮어쓰므로 비활성이면 끔
        HoverFadeImage hover = resetDataButton.GetComponent<HoverFadeImage>();
        if (hover != null)
        {
            hover.enabled = _bInteractable;
        }
        if (_resetDataText != null)
        {
            Color color = _resetDataTextColor;
            if (_bInteractable == false)
            {
                color.a = _resetDataTextColor.a * DISABLED_TEXT_ALPHA;
            }
            _resetDataText.color = color;
        }
    }

    // 데이터 초기화 버튼, 되돌릴 수 없으므로 확인창을 거침
    private void OnResetDataClicked()
    {
        if (SaveSystem.HasSave == false)
        {
            return;
        }
        if (ConfirmDialogUI.Instance == null)
        {
            Debug.LogWarning("[TitleSceneUI] Title 씬에 ConfirmDialog 가 없어 데이터 초기화를 할 수 없습니다.");
            return;
        }
        ConfirmDialogUI.Instance.Show(RESET_CONFIRM_TEXT, OnResetDataConfirmed, null);
    }

    // 확인창에서 "예": 저장 파일만 삭제
    private void OnResetDataConfirmed()
    {
        SaveSystem.DeleteSave();
        SetResetDataInteractable(SaveSystem.HasSave);
        NetworkPlayerAvatar.ShowNotice("플레이 데이터를 초기화했습니다", 2f);
    }

    private void SetJoinMessage(string _sMessage)
    {
        if (joinMessageText != null)
        {
            joinMessageText.text = _sMessage;
        }
    }

    // 게임 종료
    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
