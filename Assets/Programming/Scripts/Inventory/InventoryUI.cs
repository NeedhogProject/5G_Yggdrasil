using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InventoryUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject inventoryPanel;
    public GameObject itemInventoryPanel;
    public GameObject resourceInventoryPanel;

    [Header("Buttons")]
    public Button closeButton;
    public Button dropButton;

    [Header("바깥 클릭 닫기")]
    [Tooltip("InventoryPanel 뒤에 배치할 전체화면 투명 버튼")]
    public Button outsideCloseButton;

    [Header("창고와 같이 열릴 때 인벤토리 위치")]
    [SerializeField] private Vector2 storageModePosition = new Vector2(-370f, 0f);

    [Header("상점과 같이 열릴 때 인벤토리 위치")]
    [SerializeField] private Vector2 shopModePosition = new Vector2(370f, 0f);

    // 다른 패널(창고/상점)과 같이 열린 상태인지
    private bool _openedBeside = false;

    private RectTransform _panelRect = null;
    private Vector2 _defaultPanelPosition = Vector2.zero;

    private bool isOpen = false;

    void Start()
    {
        inventoryPanel.SetActive(false);

        // 닫기 버튼은 단순 CloseInventory 가 아니라 분기 처리 메서드로 연결
        // (상점과 같이 열린 상태면 상점 전체를 닫아야 함)
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseButtonClicked);
        }

        if (dropButton != null)
        {
            dropButton.onClick.AddListener(OnDropButtonClicked);
        }

        if (outsideCloseButton != null)
        {
            outsideCloseButton.onClick.AddListener(OnCloseButtonClicked);
            outsideCloseButton.gameObject.SetActive(false);
        }

        _panelRect = inventoryPanel.GetComponent<RectTransform>();
        if (_panelRect != null)
        {
            _defaultPanelPosition = _panelRect.anchoredPosition;
        }
    }

    void Update()
    {
        // 설정창에서 바꾼 인벤토리 키를 따름 (예전엔 I 키로 고정돼 있어 바꿔도 적용 안 됨, 12.10)
        if (WasInventoryKeyPressed() == true)
        {
            // 설정창이 열려있으면 인벤토리 토글 막음
            if (PauseMenuManager.Instance != null && PauseMenuManager.Instance.IsSettingOpen == true)
            {
                // 아무것도 안 함
            }
            // 창고/상점과 같이 열린 상태면 I 로 닫지 않음
            else if (isOpen == true && _openedBeside == true)
            {
                // 아무것도 안 함
            }
            else
            {
                ToggleInventory();
            }
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame == true && isOpen == true)
        {
            // 상점과 같이 열린 상태면 ESC 는 ShopSystem 이 전담한다.
            // (여기서 닫으면 인벤만 닫히고 상점 패널이 남는 문제 발생)
            if (IsShopOpen() == true)
            {
                return;
            }

            // 학자 감정창과 같이 열린 상태면 ESC 는 ScholarSystem 이 전담 (대화창으로 돌아가기, 12.08)
            // 위험: 여기서 먼저 닫으면 감정창의 대화 복귀 연결이 지워져 대화창으로 안 돌아감
            if (ScholarSystem.Instance != null && ScholarSystem.Instance.IsOpen == true)
            {
                return;
            }

            CloseInventory();
        }

        // DropItem 키: 인벤토리가 단독으로 열린 상태 + 창고 근처가 아닐 때만 마우스로 가리키는 칸의 아이템을 바닥에 버림
        // 창고/상점과 같이 열렸거나, 창고 상호작용 범위 안이면 드랍을 막는다
        // (창고 키와 같은 키를 눌러도 창고만 열리고 아이템이 버려지지 않도록, 엉뚱한 칸 증발 방지)
        if (isOpen == true && _openedBeside == false && StorageInteractable.IsPlayerNearStorage == false && WasDropKeyPressed() == true)
        {
            InventorySystem.Instance?.DropHoveredItem();
        }

        // RotateItem 키: 마우스로 가리키는 칸의 아이템을 90도 회전 (인벤 열려 있으면 창고와 같이 열렸어도 허용)
        if (isOpen == true && WasRotateKeyPressed() == true)
        {
            InventorySystem.Instance?.RotateHoveredItem();
        }
    }

    // 아이템 회전 키 입력 확인 (RotateItem 액션, 없으면 기본 R 폴백)
    // 인벤토리 키 (키 설정의 Inventory 동작, 없으면 I)
    private bool WasInventoryKeyPressed()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (KeyBindingManager.Instance != null)
        {
            InputAction inventoryAction = KeyBindingManager.Instance.FindAction("Inventory");
            if (inventoryAction != null)
            {
                return inventoryAction.WasPressedThisFrame();
            }
        }

        return Keyboard.current.iKey.wasPressedThisFrame;
    }

    private bool WasRotateKeyPressed()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (KeyBindingManager.Instance != null)
        {
            InputAction rotateAction = KeyBindingManager.Instance.FindAction("RotateItem");
            if (rotateAction != null)
            {
                return rotateAction.WasPressedThisFrame();
            }
        }

        return Keyboard.current.rKey.wasPressedThisFrame;
    }

    // 아이템 버리기 키 입력 확인 (DropItem 액션, 없으면 기본 G 폴백)
    private bool WasDropKeyPressed()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        if (KeyBindingManager.Instance != null)
        {
            InputAction dropAction = KeyBindingManager.Instance.FindAction("DropItem");
            if (dropAction != null)
            {
                return dropAction.WasPressedThisFrame();
            }
        }

        return Keyboard.current.gKey.wasPressedThisFrame;
    }

    // 상점이 같이 열려있는지 확인
    private bool IsShopOpen()
    {
        if (_openedBeside == false)
        {
            return false;
        }
        if (ShopSystem.Instance == null)
        {
            return false;
        }
        return ShopSystem.Instance.IsOpen;
    }

    // 닫기 버튼(X / 바깥 클릭) 처리
    // 상점과 같이 열린 상태면 상점 전체를 닫고, 아니면 인벤토리만 닫는다.
    private void OnCloseButtonClicked()
    {
        if (IsShopOpen() == true)
        {
            // 상점 전체 닫기 (내부에서 인벤토리도 같이 닫음)
            ShopSystem.Instance.CloseShop();
            return;
        }

        CloseInventory();
    }

    public void ToggleInventory()
    {
        if (isOpen == true)
        {
            CloseInventory();
        }
        else
        {
            OpenInventory();
        }
    }

    public void OpenInventory()
    {
        _openedBeside = false;
        OpenInventoryAt(_defaultPanelPosition, true);
    }

    // 창고와 같이 열기 (왼쪽). showOutsideClose=true 면 단독과 동일
    public void OpenInventory(bool showOutsideClose)
    {
        if (showOutsideClose == true)
        {
            _openedBeside = false;
            OpenInventoryAt(_defaultPanelPosition, true);
        }
        else
        {
            _openedBeside = true;
            OpenInventoryAt(storageModePosition, false);
        }
    }

    // 상점과 같이 열기 (오른쪽)
    public void OpenInventoryForShop()
    {
        _openedBeside = true;
        OpenInventoryAt(shopModePosition, false);
    }

    // 실제 열기 처리 (위치 + 바깥닫기 버튼)
    private void OpenInventoryAt(Vector2 position, bool showOutsideClose)
    {
        inventoryPanel.SetActive(true);
        isOpen = true;

        if (_panelRect != null)
        {
            _panelRect.anchoredPosition = position;
        }

        if (outsideCloseButton != null)
        {
            outsideCloseButton.gameObject.SetActive(showOutsideClose);
        }

        // 장비 격자와 각인재료를 항상 같이 표시
        itemInventoryPanel.SetActive(true);
        resourceInventoryPanel.SetActive(true);

        // 패널이 방금 켜져 칸의 화면 좌표가 확정됐으니 멀티셀 아이콘 위치를 다시 잡는다.
        // 닫힌 상태에서 주운 아이템은 좌표가 어긋나 있어, 열 때마다 제자리로 보정한다.
        if (InventorySystem.Instance != null)
        {
            // 흩어진 같은 스택 아이템(물약 등)을 한 칸으로 합친 뒤 위치를 보정한다
            InventorySystem.Instance.ConsolidateStacks();
            InventorySystem.Instance.RefreshIconPositions();
        }

        Time.timeScale = 0f;
        AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);
    }

    public void CloseInventory()
    {
        // 감정창과 같이 열려 있었으면 감정창을 닫음 (감정창이 인벤토리도 같이 닫으므로 여기서 종료)
        if (ScholarSystem.Instance != null && ScholarSystem.Instance.IsOpen == true)
        {
            ScholarSystem.Instance.CloseScholar();
            return;
        }

        _openedBeside = false;
        inventoryPanel.SetActive(false);
        isOpen = false;

        if (outsideCloseButton != null)
        {
            outsideCloseButton.gameObject.SetActive(false);
        }

        if (InputReader.Instance != null)
        {
            InputReader.Instance.UIBlocking = false;
        }
        Time.timeScale = 1f;
        AudioManager.Instance?.PlaySFX(SFXClip.UIClose);
    }

    // 버리기 버튼 클릭 시 호출
    private void OnDropButtonClicked()
    {
        InventorySystem inventory = InventorySystem.Instance;

        if (inventory == null)
        {
            return;
        }

        Debug.Log("[InventoryUI] 버리기 버튼 클릭");
    }
}