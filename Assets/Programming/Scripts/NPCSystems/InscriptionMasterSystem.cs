/*
 * InscriptionMasterSystem.cs
 * 각인술사 NPC 패널 — 각인하기 / 각인 초기화하기 두 화면.
 *   · 공통: 좌측 방어구 목록 + 하단 에르델 마르 대사바
 *   · 각인하기: 방어구 선택 + 우측 자원 목록 클릭으로 원소 선택 + 자원·골드 소모
 *     방어구를 여러 개 골라 같은 원소를 한 번에 각인할 수 있고, 자원과 골드는 합산해 소모 (정건희 12.11)
 *   · 초기화하기: 방어구 선택 + 초기화권으로 각인 제거 (확인 버튼)
 * 실제 자원/골드 소모와 각인 처리는 RuneInscriptionSystem 이 담당한다.
 * 각인 슬롯은 부위당 1개.
 * 담당: 김보민
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class InscriptionMasterSystem : MonoBehaviour
{
    public static InscriptionMasterSystem Instance { get; private set; }

    [Header("공통 UI 참조")]
    public GameObject inscriptionPanel;
    public GameObject inscribeView; // 각인하기 화면
    public GameObject resetView;    // 각인 초기화하기 화면
    public TMP_Text dialogueText;
    public TMP_Text npcNameText;
    public Button closeButton;

    [Header("방어구 목록 (공통)")]
    public Transform armorListContainer;
    public GameObject armorCardPrefab; // InscriptionItemCard 프리팹

    [Header("각인하기 화면 — 선택 정보")]
    public Image inscribeArmorIcon;
    private Image _inscribeRarityBack;                 // 각인 칸 아이콘 뒤 등급 색 칸 (런타임 생성, 12.14)
    private Image _resetRarityBack;                    // 초기화 칸 아이콘 뒤 등급 색 칸 (런타임 생성, 12.14)
    private const float PREVIEW_BACKDROP_PADDING = 4f; // 등급 칸이 아이콘보다 큰 정도
    public TMP_Text inscribeArmorNameText;
    public TMP_Text inscribeArmorSlotText;     // 슬롯 상태 (예: "0/1", "1/1")
    public Image selectedElementIcon;
    public TMP_Text selectedElementNameText;   // 예: "불의 각인"
    public TMP_Text elementResourceText;       // 보유/필요 (예: "12/5"), 부족 시 빨강

    [Header("각인하기 화면 — 비용 / 버튼")]
    public TMP_Text goldCostText;     // 각인 비용
    public TMP_Text goldBalanceText;  // 각인 후 잔액
    public Button inscribeButton;     // 장비 각인

    [Header("각인하기 화면 — 자원 목록 (불/물/바람/땅/어둠 5개)")]
    public ResourceRowUI[] resourceRows;

    [Header("원소 아이콘 (선택 원소 표시용 — 각 원소 이미지 연결)")]
    [Tooltip("불의 원소 아이콘")]
    public Sprite fireIcon;
    [Tooltip("물의 원소 아이콘")]
    public Sprite waterIcon;
    [Tooltip("바람의 원소 아이콘")]
    public Sprite windIcon;
    [Tooltip("땅의 원소 아이콘")]
    public Sprite earthIcon;
    [Tooltip("어둠의 원소 아이콘")]
    public Sprite darknessIcon;

    [Header("초기화하기 화면")]
    public Image resetArmorIcon;
    public TMP_Text resetArmorNameText;
    public TMP_Text resetArmorSlotText;
    public Image resetScrollIcon;
    public TMP_Text resetScrollCountText; // 예: "1/1"
    public Button confirmButton;          // 확인 (각인 제거)

    [Header("대화하기 대사")]
    [TextArea(2, 4)]
    public string[] talkLines = new string[]
    {
        "각인은 장비에 영혼을 새기는 일이라네. 신중히 고르게.",
        "같은 원소를 모아 입으면 그 힘이 깨어나지.",
        "어둠은 하나만으로도 깨어난다네. 다루기 까다롭지만.",
        "한 번 새긴 각인은 초기화권 없이는 지울 수 없으이."
    };

    [Header("대사 타이핑 효과")]
    // 글자 하나당 대기 시간(초). 작을수록 빠르게 타이핑된다.
    [SerializeField] private float dialogueTextSpeed = 0.03f;

    // 현재 진행 중인 타이핑 코루틴
    private Coroutine _typingCoroutine = null;

    // 화면 모드
    private enum ViewMode
    {
        Inscribe,
        Reset
    }

    private ViewMode _mode = ViewMode.Inscribe;

    private int _talkIndex = 0;

    // 현재 선택된 방어구와 카드
    private ArmorInstance _selectedArmor = null;
    private InscriptionItemUI _selectedCard = null;

    // 각인하기 화면에서 고른 카드들 (여러 개 선택, 마지막 카드가 _selectedCard)
    private readonly List<InscriptionItemUI> _listInscribeCard = new List<InscriptionItemUI>();

    // 현재 선택된 각인 원소 (기본값 불)
    private RuneElement _selectedElement = RuneElement.Fire;

    // 생성된 방어구 카드 목록 (갱신 시 정리용)
    private List<InscriptionItemUI> _spawnedCards = new List<InscriptionItemUI>();

    private bool _isOpen = false;

    // 각인술사 패널이 열려 있는지
    public bool IsOpen => _isOpen;

    // ESC 로 패널을 닫을 때 돌아갈 동작 (NPC 대화 메뉴 재오픈). NPCInteractable 가 설정한다.
    public System.Action onBackToMenu = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        if (inscriptionPanel != null)
        {
            inscriptionPanel.SetActive(false);
        }

        if (inscribeButton != null)
        {
            inscribeButton.onClick.AddListener(OnInscribeClicked);
        }
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(OnResetConfirmClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(GoBackToMenu);
        }
    }

    // ─────────────────────── 화면 열기 (외부/NPCDialogue 에서 호출) ───────────────────────

    // 각인하기 화면 열기
    public void OpenInscribeScreen()
    {
        _isOpen = true;
        _mode = ViewMode.Inscribe;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(SFXClip.UIOpen);
        }

        if (inscriptionPanel != null)
        {
            inscriptionPanel.SetActive(true);
        }
        if (inscribeView != null)
        {
            inscribeView.SetActive(true);
        }
        if (resetView != null)
        {
            resetView.SetActive(false);
        }

        // 보유 수량을 가장 먼저 채움 (뒤 단계에서 문제가 생겨도 예전 값이 남지 않게)
        _selectedElement = RuneElement.Fire;
        UpdateResourceRows();

        RefreshArmorList();

        _selectedArmor = null;
        _selectedCard = null;
        _listInscribeCard.Clear();
        _selectedElement = RuneElement.Fire;

        UpdateResourceRows();
        ClearInscribePreview();

        SetDialogue("각인할 방어구와 자원을 고르게.");
    }

    // 각인 초기화하기 화면 열기
    public void OpenResetScreen()
    {
        _isOpen = true;
        _mode = ViewMode.Reset;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(SFXClip.UIOpen);
        }

        if (inscriptionPanel != null)
        {
            inscriptionPanel.SetActive(true);
        }
        if (inscribeView != null)
        {
            inscribeView.SetActive(false);
        }
        if (resetView != null)
        {
            resetView.SetActive(true);
        }

        UpdateResourceRows();

        RefreshArmorList();

        _selectedArmor = null;
        _selectedCard = null;

        ClearResetPreview();

        SetDialogue("각인을 지울 장비를 고르게.");
    }

    // 구버전 호환 진입점 — NPCInteractable 등 기존 호출부가 사용한다.
    // 기본은 각인하기 화면을 연다. (초기화 화면은 OpenResetScreen 로 별도 진입)
    public void OpenInscriptionMaster()
    {
        OpenInscribeScreen();
    }

    public void CloseInscriptionMaster()
    {
        if (inscriptionPanel != null)
        {
            inscriptionPanel.SetActive(false);
        }

        _isOpen = false;
        _selectedArmor = null;
        _selectedCard = null;
        _listInscribeCard.Clear();
        onBackToMenu = null;

        ClearArmorList();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(SFXClip.UIClose);
        }
    }

    // ESC: 패널이 떠 있으면 닫는다.
    private void Update()
    {
        if (_isOpen == false)
        {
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

        // 같은 ESC 로 설정창이 열리지 않게 이번 프레임은 처리했다고 표시 (PauseMenuManager 가 확인)
        EscapeButtonClick.LastHandledFrame = Time.frameCount;

        GoBackToMenu();
    }

    // ESC: 패널을 닫고 이전 화면(NPC 대화 메뉴)으로 돌아간다.
    private void GoBackToMenu()
    {
        // 콜백을 먼저 보관 (CloseInscriptionMaster 에서 비우므로)
        System.Action back = onBackToMenu;

        CloseInscriptionMaster();

        if (back != null)
        {
            // 같은 프레임에 대화창이 ESC 로 다시 닫히는 것을 막기 위해 한 프레임 뒤에 연다.
            StartCoroutine(ReopenMenuNextFrame(back));
        }
    }

    // 한 프레임 뒤에 NPC 대화 메뉴를 다시 연다.
    private IEnumerator ReopenMenuNextFrame(System.Action back)
    {
        yield return null;

        if (back != null)
        {
            back();
        }
    }

    // ─────────────────────── 방어구 목록 ───────────────────────

    // 인벤토리에서 방어구들을 모아 좌측 목록에 표시
    // 정렬: 부위(투구 > 갑옷 > 각반 > 장화), 같은 부위는 등급 높은 순 > 각인된 것 먼저 > 이름 순
    private void RefreshArmorList()
    {
        ClearArmorList();

        if (InventorySystem.Instance == null)
        {
            return;
        }
        if (armorCardPrefab == null || armorListContainer == null)
        {
            return;
        }

        List<ArmorInstance> armors = new List<ArmorInstance>();
        List<ItemInstance> all = InventorySystem.Instance.GetAllInstances();

        for (int i = 0; i < all.Count; i++)
        {
            ArmorInstance armor = all[i] as ArmorInstance;
            if (armor != null)
            {
                armors.Add(armor);
            }
        }

        // 장착 중인 방어구도 각인과 초기화 대상에 포함 (인벤토리에 없으므로 따로 추가, 정건희 12.11)
        PlayerEquipment equipment = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerEquipment>() : null;
        if (equipment != null)
        {
            ArmorSlot[] arrSlot = { ArmorSlot.Helmet, ArmorSlot.Chest, ArmorSlot.Legs, ArmorSlot.Boots };
            for (int i = 0; i < arrSlot.Length; i++)
            {
                ArmorInstance equipped = equipment.GetArmor(arrSlot[i]);
                if (equipped != null && armors.Contains(equipped) == false)
                {
                    armors.Add(equipped);
                }
            }
        }

        armors.Sort(CompareArmor);

        for (int i = 0; i < armors.Count; i++)
        {
            GameObject cardObj = Instantiate(armorCardPrefab, armorListContainer);
            InscriptionItemUI card = cardObj.GetComponent<InscriptionItemUI>();
            if (card != null)
            {
                card.Setup(armors[i], this);
                _spawnedCards.Add(card);
            }
        }
    }

    // 방어구 정렬 비교
    // 1차: 부위(투구0 > 갑옷1 > 각반2 > 장화3) 오름차순
    // 2차: 등급 높은 순 (ItemRarity 값 클수록 높은 등급, 내림차순)
    // 3차: 각인된 것 먼저
    // 4차: 이름 순
    private int CompareArmor(ArmorInstance a, ArmorInstance b)
    {
        ArmorData dataA = a.ArmorData;
        ArmorData dataB = b.ArmorData;

        if (dataA == null || dataB == null)
        {
            return 0;
        }

        // 1차: 부위 순서 (투구 > 갑옷 > 각반 > 장화)
        int slotA = (int)dataA.ArmorSlot;
        int slotB = (int)dataB.ArmorSlot;
        if (slotA != slotB)
        {
            return slotA.CompareTo(slotB);
        }

        // 2차: 등급 높은 순 (내림차순이라 b 를 앞에 두고 비교)
        int rarityA = (int)dataA.Rarity;
        int rarityB = (int)dataB.Rarity;
        if (rarityA != rarityB)
        {
            return rarityB.CompareTo(rarityA);
        }

        // 3차: 각인된 것 먼저 (각인 있는 쪽을 앞으로)
        bool runeA = a.HasRune;
        bool runeB = b.HasRune;
        if (runeA != runeB)
        {
            return runeA == true ? -1 : 1;
        }

        // 4차: 이름 순
        return string.Compare(dataA.itemName, dataB.itemName);
    }

    private void ClearArmorList()
    {
        for (int i = 0; i < _spawnedCards.Count; i++)
        {
            if (_spawnedCards[i] != null)
            {
                Destroy(_spawnedCards[i].gameObject);
            }
        }
        _spawnedCards.Clear();
    }

    // ─────────────────────── 방어구 선택 ───────────────────────

    // 방어구 카드 클릭 시 InscriptionItemUI 가 호출
    public void SelectArmorFromList(InscriptionItemUI card)
    {
        if (card == null || card.Armor == null)
        {
            return;
        }

        // 각인하기 화면은 여러 개 선택 (다시 누르면 선택 해제)
        if (_mode == ViewMode.Inscribe)
        {
            if (_listInscribeCard.Contains(card) == true)
            {
                _listInscribeCard.Remove(card);
                card.SetSelected(false);
            }
            else
            {
                _listInscribeCard.Add(card);
                card.SetSelected(true);
            }
            _selectedCard = _listInscribeCard.Count > 0 ? _listInscribeCard[_listInscribeCard.Count - 1] : null;
            _selectedArmor = _selectedCard != null ? _selectedCard.Armor : null;
            UpdateInscribePreview();
            return;
        }

        if (_selectedCard != null)
        {
            _selectedCard.SetSelected(false);
        }

        _selectedCard = card;
        _selectedCard.SetSelected(true);
        _selectedArmor = card.Armor;

        if (_mode == ViewMode.Inscribe)
        {
            UpdateInscribePreview();
        }
        else
        {
            UpdateResetPreview();
        }
    }

    // ─────────────────────── 원소 선택 (자원 목록 클릭) ───────────────────────

    // ResourceRowUI 가 호출
    public void SelectElement(RuneElement element)
    {
        if (element == RuneElement.None)
        {
            return;
        }

        _selectedElement = element;
        UpdateResourceRows();
        UpdateInscribePreview();
    }

    // 자원 목록 줄이 화면에 나타날 때 ResourceRowUI 가 호출 (보유 수량 다시 채움)
    public void RefreshResourceCounts()
    {
        UpdateResourceRows();
    }

    // 자원 목록 줄들의 보유 수량 + 선택 강조 갱신
    private void UpdateResourceRows()
    {
        if (resourceRows == null)
        {
            return;
        }

        ResourceInventory inv = ResourceInventory.Instance;

        for (int i = 0; i < resourceRows.Length; i++)
        {
            if (resourceRows[i] == null)
            {
                continue;
            }

            int owned = 0;
            if (inv != null)
            {
                InscriptionType type = RuneInscriptionSystem.ToInscriptionType(resourceRows[i].Element);
                owned = inv.GetResourceCount(type);
            }

            resourceRows[i].SetCount(owned);
            resourceRows[i].SetSelected(resourceRows[i].Element == _selectedElement);
        }
    }

    // ─────────────────────── 각인하기 미리보기 ───────────────────────

    private void UpdateInscribePreview()
    {
        if (_selectedArmor == null)
        {
            ClearInscribePreview();
            return;
        }

        ArmorData data = _selectedArmor.ArmorData;
        if (data == null)
        {
            ClearInscribePreview();
            return;
        }

        // 선택 방어구
        if (inscribeArmorIcon != null)
        {
            inscribeArmorIcon.sprite = data.itemIcon;
            inscribeArmorIcon.enabled = true;
        }
        // 가운데 아이콘 뒤에 등급 색 칸 (12.14)
        _inscribeRarityBack = RarityAuroraFX.SetIconBackdrop(inscribeArmorIcon, _inscribeRarityBack, UIItemTooltip.GetRarityColor(data.rarity), true, PREVIEW_BACKDROP_PADDING);
        if (inscribeArmorNameText != null)
        {
            inscribeArmorNameText.text = _listInscribeCard.Count > 1
                ? data.itemName + " 외 " + (_listInscribeCard.Count - 1).ToString() + "개"
                : data.itemName;
        }
        if (inscribeArmorSlotText != null)
        {
            inscribeArmorSlotText.text = GetSlotStateText(_selectedArmor);
        }

        // 선택 원소 아이콘 — 원소별 이미지로 표시 (이미지 없으면 색상으로 대체)
        if (selectedElementIcon != null)
        {
            Sprite elementSprite = GetElementSprite(_selectedElement);
            if (elementSprite != null)
            {
                selectedElementIcon.sprite = elementSprite;
                selectedElementIcon.color = Color.white;
            }
            else
            {
                selectedElementIcon.color = RuneInscriptionSystem.GetElementColor(_selectedElement);
            }
            selectedElementIcon.enabled = true;
        }
        if (selectedElementNameText != null)
        {
            selectedElementNameText.text = RuneInscriptionSystem.GetElementName(_selectedElement) + "의 각인";
            selectedElementNameText.color = RuneInscriptionSystem.GetElementTextColor(_selectedElement, true);   // 어두운 바탕용 밝은 색 (12.14)
        }

        // 자원 보유/필요 (고른 방어구 전부 합산)
        int resourceCost = 0;
        int goldCost = 0;
        bool notInscribed = true;
        for (int i = 0; i < _listInscribeCard.Count; i++)
        {
            ArmorInstance armor = _listInscribeCard[i].Armor;
            if (armor == null || armor.ArmorData == null)
            {
                continue;
            }
            if (RuneInscriptionSystem.Instance != null)
            {
                resourceCost += RuneInscriptionSystem.Instance.GetResourceCost(armor.ArmorData.ArmorSlot);
                goldCost += RuneInscriptionSystem.Instance.GetGoldCost(armor.ArmorData.ArmorSlot);
            }
            if (armor.HasRune == true)
            {
                notInscribed = false;
            }
        }

        int ownedResource = 0;
        if (ResourceInventory.Instance != null)
        {
            InscriptionType type = RuneInscriptionSystem.ToInscriptionType(_selectedElement);
            ownedResource = ResourceInventory.Instance.GetResourceCount(type);
        }

        if (elementResourceText != null)
        {
            elementResourceText.text = ownedResource.ToString() + "/" + resourceCost.ToString();
            if (ownedResource < resourceCost)
            {
                elementResourceText.color = Color.red;
            }
            else
            {
                elementResourceText.color = Color.white;
            }
        }

        // 골드 비용 / 잔액
        int gold = 0;
        if (PlayerStats.Instance != null)
        {
            gold = PlayerStats.Instance.gold;
        }

        if (goldCostText != null)
        {
            goldCostText.text = goldCost.ToString();
        }
        if (goldBalanceText != null)
        {
            goldBalanceText.text = (gold - goldCost).ToString();
        }

        // 버튼 활성화: 모두 각인 안 됨 + 자원 충분 + 골드 충분
        bool enoughResource = ownedResource >= resourceCost;
        bool enoughGold = gold >= goldCost;

        if (inscribeButton != null)
        {
            inscribeButton.interactable = notInscribed == true && enoughResource == true && enoughGold == true;
        }
    }

    private void ClearInscribePreview()
    {
        if (inscribeArmorIcon != null)
        {
            inscribeArmorIcon.sprite = null;
            inscribeArmorIcon.enabled = false;
        }
        if (_inscribeRarityBack != null)
        {
            _inscribeRarityBack.gameObject.SetActive(false);
        }
        if (inscribeArmorNameText != null)
        {
            inscribeArmorNameText.text = "";
        }
        if (inscribeArmorSlotText != null)
        {
            // 장비를 아직 안 올렸으면 0/1
            inscribeArmorSlotText.text = GetSlotStateText(null);
        }
        if (selectedElementNameText != null)
        {
            selectedElementNameText.text = RuneInscriptionSystem.GetElementName(_selectedElement) + "의 각인";
            selectedElementNameText.color = RuneInscriptionSystem.GetElementTextColor(_selectedElement, true);   // 어두운 바탕용 밝은 색 (12.14)
        }
        if (selectedElementIcon != null)
        {
            Sprite elementSprite = GetElementSprite(_selectedElement);
            if (elementSprite != null)
            {
                selectedElementIcon.sprite = elementSprite;
                selectedElementIcon.color = Color.white;
            }
            else
            {
                selectedElementIcon.color = RuneInscriptionSystem.GetElementColor(_selectedElement);
            }
        }
        if (elementResourceText != null)
        {
            elementResourceText.text = "";
            elementResourceText.color = Color.white;
        }
        if (goldCostText != null)
        {
            goldCostText.text = "";
        }
        if (goldBalanceText != null)
        {
            goldBalanceText.text = "";
        }
        if (inscribeButton != null)
        {
            inscribeButton.interactable = false;
        }
    }

    // ─────────────────────── 초기화하기 미리보기 ───────────────────────

    private void UpdateResetPreview()
    {
        if (_selectedArmor == null)
        {
            ClearResetPreview();
            return;
        }

        ArmorData data = _selectedArmor.ArmorData;
        if (data == null)
        {
            ClearResetPreview();
            return;
        }

        if (resetArmorIcon != null)
        {
            resetArmorIcon.sprite = data.itemIcon;
            resetArmorIcon.enabled = true;
        }
        _resetRarityBack = RarityAuroraFX.SetIconBackdrop(resetArmorIcon, _resetRarityBack, UIItemTooltip.GetRarityColor(data.rarity), true, PREVIEW_BACKDROP_PADDING);
        if (resetArmorNameText != null)
        {
            resetArmorNameText.text = data.itemName;
        }
        if (resetArmorSlotText != null)
        {
            resetArmorSlotText.text = GetSlotStateText(_selectedArmor);
        }

        int scrolls = 0;
        if (RuneInscriptionSystem.Instance != null)
        {
            scrolls = RuneInscriptionSystem.Instance.GetResetScrollCount();
        }

        if (resetScrollCountText != null)
        {
            resetScrollCountText.text = scrolls.ToString() + "/1";
        }

        // 버튼 활성화: 각인 있음 + 초기화권 보유
        bool hasRune = _selectedArmor.HasRune == true;
        bool hasScroll = scrolls >= 1;

        if (confirmButton != null)
        {
            confirmButton.interactable = hasRune == true && hasScroll == true;
        }
    }

    private void ClearResetPreview()
    {
        if (resetArmorIcon != null)
        {
            resetArmorIcon.sprite = null;
            resetArmorIcon.enabled = false;
        }
        if (_resetRarityBack != null)
        {
            _resetRarityBack.gameObject.SetActive(false);
        }
        if (resetArmorNameText != null)
        {
            resetArmorNameText.text = "";
        }
        if (resetArmorSlotText != null)
        {
            // 장비를 아직 안 올렸으면 0/1
            resetArmorSlotText.text = GetSlotStateText(null);
        }

        int scrolls = 0;
        if (RuneInscriptionSystem.Instance != null)
        {
            scrolls = RuneInscriptionSystem.Instance.GetResetScrollCount();
        }
        if (resetScrollCountText != null)
        {
            resetScrollCountText.text = scrolls.ToString() + "/1";
        }

        if (confirmButton != null)
        {
            confirmButton.interactable = false;
        }
    }

    // ─────────────────────── 각인 부여 버튼 ───────────────────────

    private void OnInscribeClicked()
    {
        if (_selectedArmor == null)
        {
            SetDialogue("먼저 각인할 방어구를 선택해주게.");
            return;
        }

        if (RuneInscriptionSystem.Instance == null)
        {
            return;
        }

        if (_listInscribeCard.Count > 1)
        {
            InscribeSelected();
            return;
        }

        InscribeResult result = RuneInscriptionSystem.Instance.TryInscribe(_selectedArmor, _selectedElement);
        string elementName = RuneInscriptionSystem.GetElementName(_selectedElement);
        string armorName = _selectedArmor.ArmorData != null ? _selectedArmor.ArmorData.itemName : "방어구";

        switch (result)
        {
            case InscribeResult.Success:
                {
                    SetDialogue(armorName + "에 " + elementName + " 각인을 새겼네.");
                    PlaySFX(SFXClip.InscribeApply);
                    break;
                }
            case InscribeResult.AlreadyInscribed:
                {
                    SetDialogue("이미 각인된 방어구일세. 초기화가 필요하이.");
                    PlaySFX(SFXClip.UIError);
                    break;
                }
            case InscribeResult.NotEnoughResource:
                {
                    SetDialogue(elementName + " 자원이 부족하군!");
                    PlaySFX(SFXClip.UIError);
                    break;
                }
            case InscribeResult.NotEnoughGold:
                {
                    SetDialogue("골드가 부족하군!");
                    PlaySFX(SFXClip.UIError);
                    break;
                }
            case InscribeResult.NoArmor:
                {
                    SetDialogue("먼저 각인할 방어구를 선택해주게.");
                    break;
                }
            default:
                {
                    SetDialogue("지금은 각인할 수 없네.");
                    PlaySFX(SFXClip.UIError);
                    break;
                }
        }

        if (result == InscribeResult.Success)
        {
            if (_selectedCard != null)
            {
                _selectedCard.Setup(_selectedArmor, this);
                _selectedCard.SetSelected(true);
            }
            UpdateResourceRows();

            // 각인이 적용되었으니 즉시 저장
            SaveSystem.Save();
        }

        UpdateInscribePreview();
    }

    // 고른 방어구 여러 개에 같은 원소를 한 번에 각인 (합산 비용을 먼저 확인해 일부만 각인되는 일 방지)
    private void InscribeSelected()
    {
        string elementName = RuneInscriptionSystem.GetElementName(_selectedElement);
        int nResourceCost = 0;
        int nGoldCost = 0;
        for (int i = 0; i < _listInscribeCard.Count; i++)
        {
            ArmorInstance armor = _listInscribeCard[i].Armor;
            if (armor == null || armor.ArmorData == null)
            {
                continue;
            }
            if (armor.HasRune == true)
            {
                SetDialogue("이미 각인된 방어구가 섞여 있네. 초기화가 필요하이.");
                PlaySFX(SFXClip.UIError);
                return;
            }
            nResourceCost += RuneInscriptionSystem.Instance.GetResourceCost(armor.ArmorData.ArmorSlot);
            nGoldCost += RuneInscriptionSystem.Instance.GetGoldCost(armor.ArmorData.ArmorSlot);
        }

        InscriptionType type = RuneInscriptionSystem.ToInscriptionType(_selectedElement);
        int nOwned = ResourceInventory.Instance != null ? ResourceInventory.Instance.GetResourceCount(type) : 0;
        if (nOwned < nResourceCost)
        {
            SetDialogue(elementName + " 자원이 부족하군!");
            PlaySFX(SFXClip.UIError);
            return;
        }
        if (PlayerStats.Instance == null || PlayerStats.Instance.gold < nGoldCost)
        {
            SetDialogue("골드가 부족하군!");
            PlaySFX(SFXClip.UIError);
            return;
        }

        int nSuccess = 0;
        for (int i = 0; i < _listInscribeCard.Count; i++)
        {
            InscriptionItemUI card = _listInscribeCard[i];
            if (RuneInscriptionSystem.Instance.TryInscribe(card.Armor, _selectedElement) == InscribeResult.Success)
            {
                nSuccess++;
                card.Setup(card.Armor, this);
                card.SetSelected(true);
            }
        }

        SetDialogue("방어구 " + nSuccess.ToString() + "개에 " + elementName + " 각인을 새겼네.");
        PlaySFX(SFXClip.InscribeApply);
        UpdateResourceRows();

        // 각인이 적용되었으니 즉시 저장
        SaveSystem.Save();
        UpdateInscribePreview();
    }

    // ─────────────────────── 각인 초기화 확인 버튼 ───────────────────────

    private void OnResetConfirmClicked()
    {
        if (_selectedArmor == null)
        {
            SetDialogue("먼저 초기화할 방어구를 선택해주게.");
            return;
        }

        if (RuneInscriptionSystem.Instance == null)
        {
            return;
        }

        ResetResult result = RuneInscriptionSystem.Instance.TryReset(_selectedArmor);
        string armorName = _selectedArmor.ArmorData != null ? _selectedArmor.ArmorData.itemName : "방어구";

        switch (result)
        {
            case ResetResult.Success:
                {
                    SetDialogue(armorName + "의 각인을 지웠네.");
                    PlaySFX(SFXClip.InscribeReset);
                    break;
                }
            case ResetResult.NoRune:
                {
                    SetDialogue("각인되지 않은 방어구일세.");
                    break;
                }
            case ResetResult.NoScroll:
                {
                    SetDialogue("각인 초기화권이 필요하네!");
                    PlaySFX(SFXClip.UIError);
                    break;
                }
            case ResetResult.NoArmor:
                {
                    SetDialogue("먼저 초기화할 방어구를 선택해주게.");
                    break;
                }
        }

        if (result == ResetResult.Success)
        {
            if (_selectedCard != null)
            {
                _selectedCard.Setup(_selectedArmor, this);
                _selectedCard.SetSelected(true);
            }

            // 초기화 주문서로 각인을 지웠으니 즉시 저장
            SaveSystem.Save();
        }

        UpdateResetPreview();
    }

    // ─────────────────────── 대화하기 ───────────────────────

    // 외부(NPCDialogue 등)에서 호출 — 누를 때마다 대사가 바뀐다.
    public void TalkOnce()
    {
        if (talkLines == null || talkLines.Length == 0)
        {
            SetDialogue("각인술사: ...");
            return;
        }

        SetDialogue("각인술사: " + talkLines[_talkIndex]);

        _talkIndex = _talkIndex + 1;
        if (_talkIndex >= talkLines.Length)
        {
            _talkIndex = 0;
        }
    }

    // ─────────────────────── 유틸 ───────────────────────

    // 선택된 원소에 맞는 아이콘 스프라이트 반환 (연결 안 됐으면 null)
    private Sprite GetElementSprite(RuneElement element)
    {
        switch (element)
        {
            case RuneElement.Fire:
                return fireIcon;
            case RuneElement.Water:
                return waterIcon;
            case RuneElement.Wind:
                return windIcon;
            case RuneElement.Earth:
                return earthIcon;
            case RuneElement.Darkness:
                return darknessIcon;
            default:
                return null;
        }
    }

    // 장비 칸 수량 문자열 (올린 장비 수 / 필요 수). 장비를 고르면 1/1, 비어 있으면 0/1
    private string GetSlotStateText(ArmorInstance armor)
    {
        if (armor == null)
        {
            return "0/1";
        }
        return "1/1";
    }

    private void SetDialogue(string text)
    {
        if (dialogueText == null)
        {
            return;
        }

        // 이전 타이핑이 진행 중이면 멈추고 새로 시작
        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
            _typingCoroutine = null;
        }

        // 비활성 상태면 코루틴이 안 돌아가므로 즉시 표시
        if (isActiveAndEnabled == false || dialogueTextSpeed <= 0f)
        {
            dialogueText.text = text;
            return;
        }

        _typingCoroutine = StartCoroutine(TypeDialogue(text));
    }

    // 대사를 글자 하나씩 출력하는 타이핑 효과
    private IEnumerator TypeDialogue(string text)
    {
        dialogueText.text = "";

        if (text == null)
        {
            yield break;
        }

        int i = 0;
        while (i < text.Length)
        {
            dialogueText.text = dialogueText.text + text[i];
            i = i + 1;
            yield return new WaitForSeconds(dialogueTextSpeed);
        }

        _typingCoroutine = null;
    }

    private void PlaySFX(SFXClip clip)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip);
        }
    }
}