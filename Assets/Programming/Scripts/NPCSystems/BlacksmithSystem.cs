/*
 * BlacksmithSystem.cs
 * 대장장이 NPC 패널 — 좌측 무기 목록에서 선택 후 CoinFlipUI 로 코인 플립 강화 진행
 * 담당: 김보민
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class BlacksmithSystem : MonoBehaviour
{
    public static BlacksmithSystem Instance { get; private set; }

    [Header("UI 참조")]
    public GameObject blacksmithPanel;
    public TMP_Text dialogueText;
    public Button enhanceButton;
    public Button closeButton;

    [Header("무기 목록")]
    public Transform weaponListContainer; // 좌측 무기 카드들이 담길 곳
    public GameObject weaponCardPrefab;    // BlacksmithItemCard 프리팹

    [Header("강화 미리보기 UI")]
    public TMP_Text weaponNameText;
    public TMP_Text currentLevelText;   // 현재 강 (예: 1강)
    public TMP_Text nextLevelText;      // 다음 강 (예: 2강)
    public TMP_Text currentStatsText;   // 현재 스탯
    public TMP_Text nextStatsText;      // 다음 스탯
    public TMP_Text successRateText;
    public TMP_Text costText;           // 강화 비용
    public TMP_Text balanceAfterText;   // 강화 후 잔액

    [Tooltip("선택한 무기 아이콘을 띄울 칸 (틀 이미지). 비워두면 강화 패널 안의 WeaponIcon 을 찾아 쓴다")]
    public Image weaponIconFrame;
    [SerializeField] private float weaponIconPadding = 6f; // 틀 안쪽 여백
    private Image _previewRarityBack;                      // 가운데 아이콘 뒤 등급 색 칸 (런타임 생성, 12.14)
    private const float PREVIEW_BACKDROP_PADDING = 4f;     // 등급 칸이 아이콘보다 큰 정도

    [Header("재료 칸 (최대 3종)")]
    // 강화 단계별 필요 재료를 아이콘과 보유/필요 개수로 보여준다. 안 쓰는 칸은 숨긴다.
    public Image[] materialIcons;       // 재료 아이콘 3개
    public TMP_Text[] materialCountTexts; // 보유/필요 텍스트 3개 (예: 12/50)

    [Header("재료 부족 표시 색")]
    [SerializeField] private Color materialEnoughColor = Color.white;
    [SerializeField] private Color materialLackColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Header("시스템 연동")]
    [SerializeField] private EnhancementSystem enhancementSystem;

    [Header("강화 비용")]
    public int baseCost = 100;

    [Header("시작 메뉴")]
    public GameObject menuPanel;
    public Button menuEnhanceButton;
    public Button menuTalkButton;

    // X(닫기)/ESC 로 강화창을 닫을 때 다시 띄울 NPC 대화 메뉴 콜백 (NPCInteractable 가 설정)
    public System.Action onBackToMenu = null;

    [Header("대사 타이핑 효과")]
    // 글자 하나당 대기 시간(초). 0 이면 즉시 표시.
    [SerializeField] private float dialogueTextSpeed = 0.03f;

    [Header("대화하기 대사")]
    [TextArea(2, 4)]
    public string[] talkLines = new string[]
    {
        "쇠는 거짓말을 안 하지. 두드린 만큼 강해지는 법이야.",
        "강화는 동전 한 닢에 운을 거는 일일세. 각오는 됐나?",
        "위로 올라갈수록 쇠도 단단해지더군. 좋은 재료를 가져오게.",
        "무리한 강화는 무기를 잃게 만들지. 욕심은 금물이야."
    };

    // 무기 강화 배율은 GameTables.AttackMultipliers / GameTables.SpeedMultipliers 를 사용한다

    // ─────────────────────── 강화 재료 표 ───────────────────────
    // 기획서(판매 및 재료 아이템) 3-1 강화 단계별 필요 재료. 무기 종류와 관계없이 같다.
    // 재료는 에셋 GUID 로 ItemDataRegistry 에서 찾는다 (에셋 이름이 바뀌어도 유지됨)
    private const string MAT_JELLY = "cd248aaf0a2bce64e862bef0d222330c"; // 슬라임 젤리 (EH_Norm_Jelly-01)
    private const string MAT_SCARF = "bea588e8ff4251c47b41bc45f216e313"; // 머슈룸의 목도리 (EH_Norm_Scarf-01)
    private const string MAT_FANG = "2722ca1185d55ea458ff8db81f2dba9c";  // 날카로운 독니 (EH_Norm_Fang-01)
    private const string MAT_SHELL = "1d758dffce48332489bf3ad9de0fd5ec"; // 단단한 등껍질 (EH_Norm_Shell-01)

    // [현재 강화 단계][칸] 재료 GUID (0 에서 1 강화가 [0])
    private static readonly string[][] MATERIAL_IDS = new string[][]
    {
        new string[] { MAT_JELLY },
        new string[] { MAT_JELLY, MAT_SCARF },
        new string[] { MAT_JELLY, MAT_SCARF, MAT_FANG },
        new string[] { MAT_SCARF, MAT_FANG, MAT_SHELL },
        new string[] { MAT_FANG, MAT_SHELL }
    };

    // [현재 강화 단계][칸] 필요 개수 (MATERIAL_IDS 와 같은 자리)
    private static readonly int[][] MATERIAL_COUNTS = new int[][]
    {
        new int[] { 4 },
        new int[] { 5, 3 },
        new int[] { 6, 4, 1 },
        new int[] { 8, 4, 1 },
        new int[] { 8, 7 }
    };

    private int _talkIndex = 0;

    // 현재 선택된 무기와 카드
    private WeaponInstance _selectedWeapon = null;
    private BlacksmithItemUI _selectedCard = null;

    // 생성된 무기 카드 목록 (갱신 시 정리용)
    private List<BlacksmithItemUI> _spawnedCards = new List<BlacksmithItemUI>();

    private bool _isOpen = false;
    private bool _isEnhancing = false;

    // 현재 진행 중인 타이핑 코루틴
    private Coroutine _typingCoroutine = null;

    // 틀 안에 만들어 쓰는 무기 아이콘 (틀 그림은 그대로 둔다)
    private Image _weaponIconImage = null;
    private const string WEAPON_ICON_FRAME_NAME = "WeaponIcon";
    private const string WEAPON_ICON_CHILD_NAME = "WeaponIconImage";

    // 대장간이 열려 있는지
    public bool IsOpen => _isOpen;

    // 무기 선택 화면(강화 패널)이 떠 있는지
    public bool IsWeaponSelectMode => _isOpen == true && blacksmithPanel != null && blacksmithPanel.activeSelf == true;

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
        blacksmithPanel.SetActive(false);

        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        if (enhanceButton != null)
        {
            enhanceButton.onClick.AddListener(OnEnhanceClicked);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(GoBackToMenu);
        }

        if (menuEnhanceButton != null)
        {
            menuEnhanceButton.onClick.AddListener(OnMenuEnhanceClicked);
        }
        if (menuTalkButton != null)
        {
            menuTalkButton.onClick.AddListener(OnMenuTalkClicked);
        }
    }

    // ─────────────────────── 열기 / 닫기 ───────────────────────

    public void OpenBlacksmith()
    {
        if (_isOpen == true)
        {
            return;
        }

        _isOpen = true;

        AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);

        // NPCDialogue 가 메뉴(맡기기/대화하기)를 담당하므로
        // 여기서는 바로 무기 목록 강화 화면을 띄운다.
        ShowEnhanceView();
    }

    // 무기 목록 강화 화면 표시
    private void ShowEnhanceView()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        blacksmithPanel.SetActive(true);

        // 인벤토리의 무기들을 목록으로 채움
        RefreshWeaponList();

        // 선택 초기화
        _selectedWeapon = null;
        _selectedCard = null;
        ClearPreview();

        SetDialogue("강화할 무기를 골라보게.");
    }

    public void CloseBlacksmith()
    {
        blacksmithPanel.SetActive(false);

        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        _isOpen = false;
        _selectedWeapon = null;
        _selectedCard = null;
        onBackToMenu = null;

        ClearWeaponList();

        AudioManager.Instance?.PlaySFX(SFXClip.UIClose);
    }

    // ─────────────────────── 시작 메뉴 ───────────────────────

    // 시작 메뉴 보여주기 (강화/대화 선택 화면)
    private void ShowMenu()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
        }

        blacksmithPanel.SetActive(false);

        SetDialogue("어서오게! 무기를 벼릴 준비가 됐나?");
    }

    // 강화하기 선택
    private void OnMenuEnhanceClicked()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        blacksmithPanel.SetActive(true);

        // 인벤토리의 무기들을 목록으로 채움
        RefreshWeaponList();

        // 선택 초기화
        _selectedWeapon = null;
        _selectedCard = null;
        ClearPreview();

        SetDialogue("강화할 무기를 골라보게.");
    }

    // 대화하기 선택 (누를 때마다 대사가 바뀜)
    private void OnMenuTalkClicked()
    {
        if (talkLines == null || talkLines.Length == 0)
        {
            SetDialogue("대장장이: ...");
            return;
        }

        SetDialogue("대장장이: " + talkLines[_talkIndex]);

        _talkIndex = _talkIndex + 1;
        if (_talkIndex >= talkLines.Length)
        {
            _talkIndex = 0;
        }
    }

    // ESC: 강화 화면이면 메뉴로 복귀, 메뉴 화면이면 완전히 닫기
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

        // X 버튼과 동일하게 — 강화창을 닫고 NPC 대화 선택 메뉴로 복귀
        GoBackToMenu();
    }

    // X(닫기)/ESC 처리 — 강화창을 닫고 NPC 대화 선택 메뉴로 돌아간다
    // onBackToMenu 가 없으면(단독 실행 등) 그냥 완전히 닫는다
    private void GoBackToMenu()
    {
        // 콜백을 먼저 보관 (CloseBlacksmith 에서 비우므로)
        System.Action back = onBackToMenu;

        CloseBlacksmith();

        if (back != null)
        {
            // 같은 프레임에 대화창이 ESC 로 다시 닫히는 것을 막기 위해 한 프레임 뒤에 연다
            StartCoroutine(ReopenMenuNextFrame(back));
        }
    }

    // 한 프레임 뒤에 NPC 대화 메뉴를 다시 연다
    private IEnumerator ReopenMenuNextFrame(System.Action back)
    {
        yield return null;

        if (back != null)
        {
            back();
        }
    }

    // ─────────────────────── 무기 목록 ───────────────────────

    // 인벤토리에서 무기들을 모아 좌측 목록에 표시
    // 정렬: 무기 종류(단검 > 장검 > 창) → 같은 종류는 강화 단계 높은 순
    private void RefreshWeaponList()
    {
        ClearWeaponList();

        if (InventorySystem.Instance == null)
        {
            return;
        }
        if (weaponCardPrefab == null || weaponListContainer == null)
        {
            return;
        }

        // 인벤토리의 모든 인스턴스에서 무기만 추림
        List<WeaponInstance> weapons = new List<WeaponInstance>();
        List<ItemInstance> all = InventorySystem.Instance.GetAllInstances();

        for (int i = 0; i < all.Count; i++)
        {
            WeaponInstance weapon = all[i] as WeaponInstance;
            if (weapon != null)
            {
                weapons.Add(weapon);
            }
        }

        // 장착 중인 무기도 강화 대상에 포함 (인벤토리에 없으므로 따로 추가, 정건희 12.11)
        PlayerEquipment equipment = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerEquipment>() : null;
        if (equipment != null && equipment.EquippedWeapon != null && weapons.Contains(equipment.EquippedWeapon) == false)
        {
            weapons.Add(equipment.EquippedWeapon);
        }

        // 정렬: 종류 우선, 같은 종류는 강화 단계 내림차순
        weapons.Sort(CompareWeapon);

        // 카드 생성
        for (int i = 0; i < weapons.Count; i++)
        {
            GameObject cardObj = Instantiate(weaponCardPrefab, weaponListContainer);
            BlacksmithItemUI card = cardObj.GetComponent<BlacksmithItemUI>();
            if (card != null)
            {
                card.Setup(weapons[i], this);
                _spawnedCards.Add(card);
            }
        }
    }

    // 무기 정렬 비교: 종류(단검0 > 장검1 > 창2) 오름차순, 같은 종류는 강화 단계 내림차순
    private int CompareWeapon(WeaponInstance a, WeaponInstance b)
    {
        WeaponData dataA = a.Data as WeaponData;
        WeaponData dataB = b.Data as WeaponData;

        if (dataA == null || dataB == null)
        {
            return 0;
        }

        int typeA = (int)dataA.WeaponType;
        int typeB = (int)dataB.WeaponType;

        if (typeA != typeB)
        {
            return typeA.CompareTo(typeB);
        }

        // 같은 종류면 강화 단계 높은 순 (내림차순)
        return b.EnhancementLevel.CompareTo(a.EnhancementLevel);
    }

    // 생성된 카드 모두 제거
    private void ClearWeaponList()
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

    // ─────────────────────── 무기 선택 ───────────────────────

    // 무기 카드 클릭 시 BlacksmithItemUI 가 호출
    public void SelectWeaponFromList(BlacksmithItemUI card)
    {
        if (card == null || card.Weapon == null)
        {
            return;
        }

        // 이전 선택 카드 강조 해제
        if (_selectedCard != null)
        {
            _selectedCard.SetSelected(false);
        }

        _selectedCard = card;
        _selectedCard.SetSelected(true);
        _selectedWeapon = card.Weapon;

        UpdatePreview();
    }

    // 무기 카드 우클릭 시 BlacksmithItemUI 가 호출: 선택된 카드면 선택을 푼다
    public void DeselectWeaponFromList(BlacksmithItemUI card)
    {
        if (_isEnhancing == true)
        {
            return;
        }
        if (card == null || card != _selectedCard)
        {
            return;
        }

        _selectedCard.SetSelected(false);
        _selectedCard = null;
        _selectedWeapon = null;

        ClearPreview();
        SetDialogue("강화할 무기를 골라보게.");
    }

    // (구) 인벤토리 우클릭 선택 호환용 — 외부에서 WeaponInstance 직접 넘기는 경우
    public void SelectWeapon(WeaponInstance weapon)
    {
        if (weapon == null)
        {
            SetDialogue("무기를 선택해주게.");
            return;
        }

        _selectedWeapon = weapon;
        UpdatePreview();
    }

    // ─────────────────────── 미리보기 갱신 ───────────────────────

    // 선택된 무기의 현재강 > 다음강 스탯, 비용, 잔액 표시
    private void UpdatePreview()
    {
        if (_selectedWeapon == null)
        {
            ClearPreview();
            return;
        }

        WeaponData data = _selectedWeapon.Data as WeaponData;
        if (data == null)
        {
            ClearPreview();
            return;
        }

        int level = _selectedWeapon.EnhancementLevel;

        if (weaponNameText != null)
        {
            weaponNameText.text = _selectedWeapon.Data.itemName;
        }

        SetWeaponIcon(_selectedWeapon.Data.itemIcon);
        // 가운데 아이콘 뒤에 등급 색 칸 (12.14)
        _previewRarityBack = RarityAuroraFX.SetIconBackdrop(GetWeaponIconImage(), _previewRarityBack, UIItemTooltip.GetRarityColor(_selectedWeapon.Data.rarity), true, PREVIEW_BACKDROP_PADDING);

        if (currentLevelText != null)
        {
            currentLevelText.text = level.ToString() + "강";
        }

        // 현재 스탯 (공격력 / 공격속도) — 자체 배율 배열로 계산
        float currentDamage = data.BaseDamage * GetMultiplier(GameTables.AttackMultipliers, level);
        float currentSpeed = data.AttackSpeed * GetMultiplier(GameTables.SpeedMultipliers, level);
        if (currentStatsText != null)
        {
            currentStatsText.text = "공격력 " + currentDamage.ToString("F0")
                + "\n속도 " + currentSpeed.ToString("F1");
        }

        if (level < 5)
        {
            if (nextLevelText != null)
            {
                nextLevelText.text = (level + 1).ToString() + "강";
            }

            // 다음 강 스탯 미리보기 — 자체 배율 배열로 계산 (WeaponData 원본 변경 없이)
            float nextDamage = data.BaseDamage * GetMultiplier(GameTables.AttackMultipliers, level + 1);
            float nextSpeed = data.AttackSpeed * GetMultiplier(GameTables.SpeedMultipliers, level + 1);

            if (nextStatsText != null)
            {
                nextStatsText.text = "공격력 " + nextDamage.ToString("F0")
                    + "\n속도 " + nextSpeed.ToString("F1");
            }

            if (successRateText != null)
            {
                successRateText.text = "성공 확률 " + _selectedWeapon.CurrentSuccessRate.ToString("F0") + "%";
            }
        }
        else
        {
            if (nextLevelText != null)
            {
                nextLevelText.text = "MAX";
            }
            if (nextStatsText != null)
            {
                nextStatsText.text = "최대 강화";
            }
            if (successRateText != null)
            {
                successRateText.text = "";
            }
        }

        // 비용 / 잔액
        int cost = CalculateEnhancementCost(level);
        int balanceAfter = 0;
        if (PlayerStats.Instance != null)
        {
            balanceAfter = PlayerStats.Instance.gold - cost;
        }

        if (costText != null)
        {
            costText.text = cost.ToString();
        }
        if (balanceAfterText != null)
        {
            balanceAfterText.text = balanceAfter.ToString();
        }

        // 재료 칸 갱신 (아이콘, 보유/필요, 부족하면 빨간색)
        UpdateMaterialSlots(level);

        // 버튼 활성화 (골드 충분 + 재료 충분 + 최대강 미만)
        bool canAfford = PlayerStats.Instance != null && PlayerStats.Instance.gold >= cost;
        bool hasMaterials = HasEnoughMaterials(level);
        if (enhanceButton != null)
        {
            enhanceButton.interactable = canAfford == true && hasMaterials == true && level < 5;
        }
    }

    // 재료 칸 갱신: 현재 단계에 필요한 재료만 보여주고 나머지 칸은 숨긴다
    private void UpdateMaterialSlots(int level)
    {
        int slotCount = 0;
        if (materialCountTexts != null)
        {
            slotCount = materialCountTexts.Length;
        }
        if (materialIcons != null && materialIcons.Length > slotCount)
        {
            slotCount = materialIcons.Length;
        }

        int needCount = GetMaterialKindCount(level);

        for (int i = 0; i < slotCount; i++)
        {
            Image icon = null;
            if (materialIcons != null && i < materialIcons.Length)
            {
                icon = materialIcons[i];
            }

            TMP_Text countText = null;
            if (materialCountTexts != null && i < materialCountTexts.Length)
            {
                countText = materialCountTexts[i];
            }

            // 이 단계에서 안 쓰는 칸은 비운다
            if (i >= needCount)
            {
                if (icon != null)
                {
                    icon.enabled = false;
                }
                if (countText != null)
                {
                    countText.text = "";
                }
                continue;
            }

            ItemData material = GetMaterialData(level, i);
            int need = GetMaterialNeed(level, i);
            int owned = GetOwnedCount(material);

            if (icon != null)
            {
                if (material != null && material.itemIcon != null)
                {
                    icon.sprite = material.itemIcon;
                    icon.preserveAspect = true;
                    icon.enabled = true;
                }
                else
                {
                    icon.enabled = false;
                }
            }

            if (countText != null)
            {
                countText.text = owned.ToString() + "/" + need.ToString();
                if (owned >= need)
                {
                    countText.color = materialEnoughColor;
                }
                else
                {
                    countText.color = materialLackColor;
                }
            }
        }
    }

    // 재료 칸 전부 비우기 (무기 선택 전)
    private void ClearMaterialSlots()
    {
        UpdateMaterialSlots(-1);
    }

    // ─────────────────────── 강화 재료 ───────────────────────

    // 현재 강화 단계에서 쓰는 재료 종류 수 (최대 강화거나 범위 밖이면 0)
    private int GetMaterialKindCount(int level)
    {
        if (level < 0 || level >= MATERIAL_IDS.Length)
        {
            return 0;
        }
        return MATERIAL_IDS[level].Length;
    }

    // 현재 강화 단계 index 번째 재료 데이터 (못 찾으면 null)
    private ItemData GetMaterialData(int level, int index)
    {
        if (index < 0 || index >= GetMaterialKindCount(level))
        {
            return null;
        }
        if (ItemDataRegistry.Instance == null)
        {
            return null;
        }
        return ItemDataRegistry.Instance.FindById(MATERIAL_IDS[level][index]);
    }

    // 현재 강화 단계 index 번째 재료 필요 개수
    private int GetMaterialNeed(int level, int index)
    {
        if (index < 0 || index >= GetMaterialKindCount(level))
        {
            return 0;
        }
        return MATERIAL_COUNTS[level][index];
    }

    // 인벤토리에 있는 재료 개수 (여러 묶음 합산)
    private int GetOwnedCount(ItemData material)
    {
        if (material == null || InventorySystem.Instance == null)
        {
            return 0;
        }
        return InventorySystem.Instance.GetItemCount(material);
    }

    // 현재 강화 단계에 필요한 재료가 전부 있는지
    private bool HasEnoughMaterials(int level)
    {
        int kinds = GetMaterialKindCount(level);
        for (int i = 0; i < kinds; i++)
        {
            ItemData material = GetMaterialData(level, i);
            if (material == null)
            {
                // 위험: 재료 데이터를 못 찾으면 강화 불가 처리 (ItemDataRegistry 수집 확인 필요)
                return false;
            }
            if (GetOwnedCount(material) < GetMaterialNeed(level, i))
            {
                return false;
            }
        }
        return true;
    }

    // 현재 강화 단계 재료 차감 (HasEnoughMaterials 확인 후 호출)
    private void ConsumeMaterials(int level)
    {
        if (InventorySystem.Instance == null)
        {
            return;
        }

        int kinds = GetMaterialKindCount(level);
        for (int i = 0; i < kinds; i++)
        {
            ItemData material = GetMaterialData(level, i);
            int need = GetMaterialNeed(level, i);
            if (material != null && need > 0)
            {
                InventorySystem.Instance.RemoveItemCount(material, need);
            }
        }
    }

    // 강화를 시작하지 못했을 때 차감한 재료 돌려주기
    private void RefundMaterials(int level)
    {
        if (InventorySystem.Instance == null)
        {
            return;
        }

        int kinds = GetMaterialKindCount(level);
        for (int i = 0; i < kinds; i++)
        {
            ItemData material = GetMaterialData(level, i);
            int need = GetMaterialNeed(level, i);
            if (material != null && need > 0)
            {
                InventorySystem.Instance.AddItemStack(material, need);
            }
        }
    }

    // 배율 배열에서 안전하게 값 가져오기
    private float GetMultiplier(float[] multipliers, int index)
    {
        if (multipliers == null || multipliers.Length == 0)
        {
            return 1f;
        }
        int clamped = Mathf.Clamp(index, 0, multipliers.Length - 1);
        return multipliers[clamped];
    }

    // 미리보기 비우기
    private void ClearPreview()
    {
        if (weaponNameText != null)
        {
            weaponNameText.text = "";
        }
        if (currentLevelText != null)
        {
            currentLevelText.text = "";
        }
        if (nextLevelText != null)
        {
            nextLevelText.text = "";
        }
        if (currentStatsText != null)
        {
            currentStatsText.text = "";
        }
        if (nextStatsText != null)
        {
            nextStatsText.text = "";
        }
        if (successRateText != null)
        {
            successRateText.text = "";
        }
        if (costText != null)
        {
            costText.text = "";
        }
        if (balanceAfterText != null)
        {
            balanceAfterText.text = "";
        }
        if (enhanceButton != null)
        {
            enhanceButton.interactable = false;
        }
        ClearMaterialSlots();
        SetWeaponIcon(null);
        if (_previewRarityBack != null)
        {
            _previewRarityBack.gameObject.SetActive(false);
        }
    }

    // 무기 아이콘 표시 (null 이면 숨김)
    private void SetWeaponIcon(Sprite icon)
    {
        Image image = GetWeaponIconImage();
        if (image == null)
        {
            return;
        }

        if (icon == null)
        {
            image.enabled = false;
            return;
        }

        image.sprite = icon;
        image.enabled = true;
    }

    // 틀 안의 아이콘 Image 가져오기 (없으면 틀 안쪽에 새로 만든다)
    private Image GetWeaponIconImage()
    {
        if (_weaponIconImage != null)
        {
            return _weaponIconImage;
        }

        if (weaponIconFrame == null && blacksmithPanel != null)
        {
            weaponIconFrame = FindImageByName(blacksmithPanel.transform, WEAPON_ICON_FRAME_NAME);
        }
        if (weaponIconFrame == null)
        {
            return null;
        }

        Transform existing = weaponIconFrame.transform.Find(WEAPON_ICON_CHILD_NAME);
        if (existing != null)
        {
            _weaponIconImage = existing.GetComponent<Image>();
            if (_weaponIconImage != null)
            {
                return _weaponIconImage;
            }
        }

        GameObject iconObj = new GameObject(WEAPON_ICON_CHILD_NAME, typeof(RectTransform), typeof(Image));
        RectTransform rect = iconObj.GetComponent<RectTransform>();
        rect.SetParent(weaponIconFrame.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(weaponIconPadding, weaponIconPadding);
        rect.offsetMax = new Vector2(-weaponIconPadding, -weaponIconPadding);

        _weaponIconImage = iconObj.GetComponent<Image>();
        _weaponIconImage.preserveAspect = true;
        _weaponIconImage.raycastTarget = false;
        _weaponIconImage.enabled = false;
        return _weaponIconImage;
    }

    // 자식 중 이름이 같은 Image 찾기 (꺼진 것 포함)
    private Image FindImageByName(Transform root, string objName)
    {
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject.name == objName)
            {
                return images[i];
            }
        }
        return null;
    }

    // ─────────────────────── 강화 버튼 ───────────────────────

    private void OnEnhanceClicked()
    {
        if (_selectedWeapon == null)
        {
            SetDialogue("먼저 강화할 무기를 선택해주게.");
            return;
        }

        if (_selectedWeapon.EnhancementLevel >= 5)
        {
            SetDialogue("이미 최대 강화 단계일세.");
            return;
        }

        if (_isEnhancing == true)
        {
            return;
        }

        int cost = CalculateEnhancementCost(_selectedWeapon.EnhancementLevel);

        // 골드 확인
        if (PlayerStats.Instance == null || PlayerStats.Instance.gold < cost)
        {
            SetDialogue("골드가 부족하군!");
            AudioManager.Instance?.PlaySFX(SFXClip.UIError);
            return;
        }

        // 재료 확인
        if (HasEnoughMaterials(_selectedWeapon.EnhancementLevel) == false)
        {
            SetDialogue("재료가 모자라네. 몬스터한테서 더 구해오게.");
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(SFXClip.UIError);
            }
            return;
        }

        if (CoinFlipUI.Instance == null)
        {
            Debug.LogWarning("[BlacksmithSystem] CoinFlipUI 참조가 없습니다.");
            return;
        }

        // 골드, 재료 차감 (성공/실패와 관계없이 소모)
        PlayerStats.Instance.gold = PlayerStats.Instance.gold - cost;
        ConsumeMaterials(_selectedWeapon.EnhancementLevel);

        StartCoinFlip();
    }

    // 코인 플립 연출 시작
    private void StartCoinFlip()
    {
        _isEnhancing = true;

        if (enhanceButton != null)
        {
            enhanceButton.interactable = false;
        }

        SetDialogue("코인을 던지는 중...");

        float rateNormalized = _selectedWeapon.CurrentSuccessRate / 100f;

        // 코인 애니메이션 시작 — 완료 후 OnCoinFlipComplete 콜백 호출
        bool started = CoinFlipUI.Instance.PlayCoinFlip(rateNormalized, OnCoinFlipComplete);

        if (started == false)
        {
            // 코인이 이미 돌고 있으면 골드, 재료 환불 후 취소
            int cost = CalculateEnhancementCost(_selectedWeapon.EnhancementLevel);
            PlayerStats.Instance.gold = PlayerStats.Instance.gold + cost;
            RefundMaterials(_selectedWeapon.EnhancementLevel);

            SetDialogue("잠시 후 다시 시도해주게.");

            _isEnhancing = false;
            if (enhanceButton != null)
            {
                enhanceButton.interactable = true;
            }
        }
    }

    // 코인 애니메이션 완료 후 호출되는 콜백
    // result: true = 앞면(성공), false = 뒷면(실패)
    private void OnCoinFlipComplete(bool result)
    {
        if (_selectedWeapon == null)
        {
            _isEnhancing = false;
            return;
        }

        EnhanceResult enhanceResult = _selectedWeapon.TryEnhance(result);

        switch (enhanceResult)
        {
            case EnhanceResult.Success:
                SetDialogue(_selectedWeapon.Data.itemName + "이(가) +" + _selectedWeapon.EnhancementLevel.ToString() + "강이 되었네!");
                break;

            case EnhanceResult.MaxReached:
                SetDialogue(_selectedWeapon.Data.itemName + "이(가) +5 최대 강화 달성!");
                break;

            case EnhanceResult.Downgrade:
                SetDialogue(_selectedWeapon.Data.itemName + "이(가) +" + _selectedWeapon.EnhancementLevel.ToString() + "강으로 낮아졌네.");
                break;

            case EnhanceResult.ResetToBase:
                SetDialogue(_selectedWeapon.Data.itemName + "의 강화가 초기화되었네...");
                break;

            case EnhanceResult.Fail:
                SetDialogue("아쉽군. 이번엔 실패했네.");
                break;

            case EnhanceResult.AlreadyMax:
                SetDialogue("이미 최대 강화 단계일세.");
                break;
        }

        // 강화 결과 자동 저장
        SaveSystem.Save();

        _isEnhancing = false;

        // 선택된 카드의 강화 단계 표시 갱신
        if (_selectedCard != null)
        {
            _selectedCard.Setup(_selectedWeapon, this);
            _selectedCard.SetSelected(true);
        }

        // 미리보기 갱신
        UpdatePreview();
    }

    // ─────────────────────── 대사 타이핑 ───────────────────────

    // 대사를 타이핑 효과로 출력 (대장장이 대사 공통 경로)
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

        // 비활성 상태이거나 속도 0 이면 즉시 표시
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

    // ─────────────────────── 유틸 ───────────────────────

    private int CalculateEnhancementCost(int currentLevel)
    {
        return baseCost * (currentLevel + 1);
    }
}