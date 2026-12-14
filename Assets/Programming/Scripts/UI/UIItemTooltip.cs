/*
 * UIItemTooltip.cs
 * 아이템 호버 시 툴팁 패널 표시 (마우스 추적 / 화면 밖 클램프)
 * 배치: 맨 위 이름과 구분선, 그 아래 왼쪽 등급색 아이콘 칸과 오른쪽 수치, 아래 가운데 설명 (세로로 긴 카드)
 * 씬에 아이콘/수치 칸이 없으면 실행 중에 만들어 쓴다
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class UIItemTooltip : MonoBehaviour
{
    public static UIItemTooltip Instance { get; private set; }

    [Header("UI References")]
    public GameObject tooltipPanel;
    public TMP_Text itemNameText;
    public TMP_Text itemTypeText;
    public TMP_Text itemDescriptionText;
    public TMP_Text itemStatsText;
    public TMP_Text itemPriceText;
    public Image itemIconImage;
    public Image rarityBorder;

    [Header("Tooltip Settings")]
    public Vector2 offset = new Vector2(15, -15);

    [Header("배치 (세로로 긴 카드)")]
    [SerializeField] private float cardWidth = 300f;        // 툴팁 가로 크기
    [SerializeField] private float cardMinHeight = 400f;    // 최소 세로 크기 (내용이 짧아도 이만큼은 유지)
    [SerializeField] private float cardPadding = 18f;       // 바깥 여백
    [Tooltip("배경 그림(InventoryPanel) 윗띠가 카드 세로에서 차지하는 비율. 구분선을 이 띠 아래 경계에 긋는다")]
    [SerializeField] private float headerBandRatio = 0.0816f;
    [SerializeField] private float cardIconSize = 96f;      // 아이콘 칸 크기
    [SerializeField] private float cardIconBorder = 4f;     // 아이콘 칸 테두리 두께
    [SerializeField] private float statsGap = 14f;          // 아이콘과 수치 사이
    [SerializeField] private float sectionGap = 24f;        // 아이콘 줄과 설명 사이
    [SerializeField] private Color dividerColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("글자")]
    [SerializeField] private float titleFontSize = 16f;       // 이름 (굵게)
    [SerializeField] private float descFontSize = 15f;        // 설명
    [SerializeField] private float descLineSpacing = 45.4f;   // 설명 줄 간격
    [SerializeField] private float statsFontSize = 13f;       // 수치
    [SerializeField] private float statsLineSpacing = 160.47f; // 수치 줄 간격
    [SerializeField] private float statsOffsetY = 4.6f;       // 수치를 아이콘 윗선보다 이만큼 아래에서 시작

    [Header("바탕")]
    [Tooltip("아래 바탕(RarityBorderBack) 색. 배경 그림(InventoryPanel)을 이 색으로 칠함")]
    [SerializeField] private Color backColor = new Color(1f, 1f, 1f, 0.77f);
    [Tooltip("위 덮개(RarityBorder) 색. 그림 없이 이 색으로 덮음")]
    [SerializeField] private Color cardOverlayColor = new Color(0f, 0f, 0f, 0.5f);

    [Tooltip("아이콘 칸 안쪽 등급 색 진하기 (인벤토리 칸은 0.13)")]
    [SerializeField] [Range(0f, 1f)] private float iconRarityAlpha = 0.3f;

    [Tooltip("툴팁 바탕에 등급 색이 섞이는 정도 (0 이면 기본 바탕색 그대로)")]
    [SerializeField] [Range(0f, 1f)] private float cardRarityTint = 0.75f;

    [Tooltip("위 어두운 덮개에도 등급 색이 섞이는 정도 (12.09, 0 이면 검정 그대로)")]
    [SerializeField] [Range(0f, 1f)] private float coverRarityTint = 0.45f;

    // 씬마다 저장된 값이 옅어도 등급 색이 툴팁 전체에 보이도록 쓰는 최소값 (12.14)
    private const float MIN_BACK_RARITY_TINT = 1f;      // 12.14 더 진하게 (0.85에서)
    private const float MIN_COVER_RARITY_TINT = 1f;     // 12.14 더 진하게 (0.9에서)
    private const float COVER_RARITY_BRIGHTNESS = 0.7f;    // 덮개 등급 색 밝기 (흰 글자가 읽히는 정도, 12.14 0.55에서)
    private const float MIN_COVER_ALPHA = 0.65f;           // 덮개 최소 진하기 (12.14 등급 색이 더 진하게 보이게)

    // 아이콘 칸 안쪽 등급 색 바탕
    private Image _iconRarityBg;
    // 툴팁 아래 바탕 (배경 그림)
    private Image _backImage;
    private Image _coverImage;   // 위 어두운 덮개 (등급 색 섞기용, 12.09)

    // 아이콘 칸 그림 (인벤토리 칸과 같은 어두운 칸)
    private const string ICON_FRAME_PATH = "UI/TooltipIconFrame";

    // 아이콘 칸 배경 (등급 색)
    private Image _iconFrame;
    // 이름 아래 구분선
    private Image _divider;

    private RectTransform _tooltipRect;
    private ItemData _currentItem;

    // 툴팁 바탕 정렬 순서 (NPC 창 버튼 50 보다 위)
    private const int TOOLTIP_BACK_ORDER = 80;

    // 미감정 유물 효과 대신 표시할 문구
    private const string UNIDENTIFIED_TEXT = "미확인 유물\n감정이 필요합니다.";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        _tooltipRect = tooltipPanel.GetComponent<RectTransform>();

        // 툴팁을 커서 우측 하단에 띄우기 위해 피벗을 좌상단으로 고정 (ClampToScreen 도 이 피벗 기준)
        _tooltipRect.pivot = new Vector2(0f, 1f);

        // 툴팁이 커서 위에서 레이캐스트를 가로채면 슬롯 Enter/Exit 가 반복돼 깜빡임 발생
        // CanvasGroup 으로 패널과 모든 자식(텍스트/아이콘 포함)의 레이캐스트를 한 번에 차단 해제
        CanvasGroup raycastBlocker = tooltipPanel.GetComponent<CanvasGroup>();
        if (raycastBlocker == null)
        {
            raycastBlocker = tooltipPanel.AddComponent<CanvasGroup>();
        }
        raycastBlocker.blocksRaycasts = false;
        raycastBlocker.interactable = false;

        // 툴팁 바탕이 NPC 창 버튼(나가기 등)보다 위에 그려지게 정렬 순서를 올림 (테두리 90, 글자 111 보다는 아래)
        Canvas panelCanvas = tooltipPanel.GetComponent<Canvas>();
        if (panelCanvas == null)
        {
            panelCanvas = tooltipPanel.AddComponent<Canvas>();
        }
        panelCanvas.overrideSorting = true;
        panelCanvas.sortingOrder = TOOLTIP_BACK_ORDER;

        EnsureLayoutParts();

        tooltipPanel.SetActive(false);
    }

    private void Update()
    {
        if (tooltipPanel.activeSelf == false)
        {
            return;
        }

        // 마우스 위치 즉시 추적 (Lerp 없이 깜빡임 방지)
        Vector2 mousePos = Mouse.current.position.ReadValue();
        _tooltipRect.position = ClampToScreen(mousePos + offset);
    }

    // ─────────────────────── 공개 메서드 ───────────────────────

    /// <summary>
    /// ItemData 기반 툴팁 표시 (상점, 드롭 아이템 등 인스턴스 없는 경우)
    /// </summary>
    public void ShowTooltip(ItemData item, Vector3 position)
    {
        if (item == null)
        {
            return;
        }

        _currentItem = item;

        RefreshCommonFields(item);

        if (itemStatsText != null)
        {
            if (item is EquipmentData eq)
            {
                // ItemData 기반이므로 런타임 강화/각인 정보 없음
                itemStatsText.text = GetEquipmentStatsFromData(eq);
            }
            else if (item is RelicData rel)
            {
                // 데이터만 넘어오는 곳은 장착 칸(감정된 유물만 장착 가능)이라 효과 표시
                itemStatsText.text = rel.relicEffect;
            }
            else
            {
                itemStatsText.text = "";
            }
        }

        ShowPanel();
    }

    /// <summary>
    /// ItemInstance 기반 툴팁 표시 (인벤토리, 장비 슬롯 등 런타임 아이템)
    /// 강화 단계(WeaponInstance)와 각인 슬롯(ArmorInstance)을 실제 값으로 표시
    /// </summary>
    public void ShowTooltip(ItemInstance instance, Vector3 position)
    {
        if (instance == null || instance.Data == null)
        {
            return;
        }

        _currentItem = instance.Data;

        RefreshCommonFields(instance.Data);

        if (instance is RelicInstance hiddenRelic && hiddenRelic.IsIdentified == false)
        {
            HideRelicDetails();
        }

        if (itemStatsText != null)
        {
            WeaponInstance weaponInstance = instance as WeaponInstance;
            ArmorInstance armorInstance = instance as ArmorInstance;

            if (weaponInstance != null)
            {
                itemStatsText.text = GetWeaponStatsFromInstance(weaponInstance);
            }
            else if (armorInstance != null)
            {
                itemStatsText.text = GetArmorStatsFromInstance(armorInstance);
            }
            else if (instance is RelicInstance relic)
            {
                itemStatsText.text = relic.IsIdentified == true ? relic.RelicData.relicEffect : UNIDENTIFIED_TEXT;
            }
            else
            {
                itemStatsText.text = "";
            }
        }

        ShowPanel();
    }

    public void HideTooltip()
    {
        _currentItem = null;
        tooltipPanel.SetActive(false);
    }

    // ─────────────────────── 내부 공통 처리 ───────────────────────

    /// <summary>이름/타입/설명/가격/아이콘/등급 테두리 갱신 (두 ShowTooltip 공통)</summary>
    private void RefreshCommonFields(ItemData item)
    {
        if (itemNameText != null)
        {
            itemNameText.text = item.itemName;
        }
        if (itemTypeText != null)
        {
            itemTypeText.text = GetItemTypeName(item.itemType);
        }
        if (itemDescriptionText != null)
        {
            bool hasDescription = string.IsNullOrEmpty(item.itemDescription) == false;
            itemDescriptionText.text = hasDescription == true ? item.itemDescription : "";
        }
        if (itemPriceText != null)
        {
            itemPriceText.text = item.basePrice.ToString() + " G";
        }
        if (itemIconImage != null)
        {
            itemIconImage.sprite = item.itemIcon;
            itemIconImage.enabled = item.itemIcon != null;
        }
        ApplyRarityColor(item.rarity);
    }

    /// <summary>위치 설정 후 패널 활성화 (활성화 순서 바꾸면 한 프레임 깜빡임 발생)</summary>
    private void ShowPanel()
    {
        ApplyLayout();
        Vector2 mousePosForPanel = Mouse.current.position.ReadValue();
        _tooltipRect.position = ClampToScreen(mousePosForPanel + offset);
        tooltipPanel.SetActive(true);
    }

    // ─────────────────────── 스탯 텍스트 생성 ───────────────────────

    /// <summary>
    /// ItemData 기반 장비 스탯 (강화/각인 정보 없음)
    /// 상점 아이템처럼 인스턴스가 없는 경우에 사용
    /// </summary>
    private string GetEquipmentStatsFromData(EquipmentData e)
    {
        string result = "";

        if (e.attack > 0)
        {
            result += "공격력 + " + e.attack.ToString() + "\n";
        }
        if (e.defense > 0)
        {
            result += "방어력 + " + e.defense.ToString() + "\n";
        }

        result += "내구도: " + e.durability.ToString("F0") + "/" + e.maxDurability.ToString("F0");
        return result;
    }

    /// <summary>
    /// WeaponInstance 기반 무기 스탯
    /// 강화 단계 실제 값 표시 (EnhancementLevel)
    /// </summary>
    private string GetWeaponStatsFromInstance(WeaponInstance weapon)
    {
        string result = "";

        // 현재 강화 단계 (0강부터 5강까지)
        result += "강화: " + weapon.EnhancementLevel.ToString() + "강";
        if (weapon.EnhancementLevel >= 5)
        {
            result += " (최대)";
        }
        result += "\n";

        // 기본 공격력과 강화로 늘어난 공격력
        float baseDamage = 0f;
        if (weapon.WeaponData != null)
        {
            baseDamage = weapon.WeaponData.BaseDamage;
        }
        float addedDamage = weapon.FinalDamage - baseDamage;
        result += "기본 공격력: " + baseDamage.ToString("F0") + "\n";
        result += "추가 공격력: + " + addedDamage.ToString("F0");

        return result;
    }

    /// <summary>
    /// ArmorInstance 기반 방어구 스탯
    /// 각인 실제 값 표시 (부위당 최대 1개)
    /// </summary>
    private string GetArmorStatsFromInstance(ArmorInstance armor)
    {
        string result = "";

        if (armor.ArmorData != null && armor.DefenseBonus > 0)
        {
            result += "방어력 + " + armor.DefenseBonus.ToString() + "\n";
        }

        // 각인 (부위당 최대 1개)
        if (armor.RuneSlot1 != RuneElement.None)
        {
            result += "각인: " + GetRuneElementName(armor.RuneSlot1) + "\n";
        }
        else
        {
            result += "각인: 없음\n";
        }

        // 세트 발동 여부 안내
        if (armor.HasRune == true)
        {
            result += "[ 세트 효과 진행 중 ]";
        }

        return result;
    }

    // 등급 색: 아이콘 칸 테두리와 이름 글자
    private void ApplyRarityColor(ItemRarity rarity)
    {
        Color rarityColor = GetRarityColor(rarity);
        if (_iconFrame != null)
        {
            _iconFrame.color = rarityColor;
        }
        if (itemNameText != null)
        {
            itemNameText.color = rarityColor;
        }
        if (_iconRarityBg != null)
        {
            Color bgColor = rarityColor;
            bgColor.a = iconRarityAlpha;
            _iconRarityBg.color = bgColor;
        }

        // 툴팁 바탕 그림도 등급 색으로 물들임 (12.14 바탕 전체가 등급 색으로 보이게 최소 진하기를 올림)
        if (_backImage != null)
        {
            float fBackTint = Mathf.Max(cardRarityTint, MIN_BACK_RARITY_TINT);
            Color cardColor = Color.Lerp(backColor, rarityColor, fBackTint);
            cardColor.a = backColor.a;
            _backImage.color = cardColor;
        }

        // 위 덮개도 등급 색으로 물들여 바탕 색 차이가 잘 보이게 (12.09)
        // 12.14: 검정에 가깝던 덮개를 어두운 등급 색으로 바꿔 툴팁 전체가 등급 색으로 보이게. 흰 글자가 읽히도록 어두운 정도는 유지
        if (_coverImage != null)
        {
            float fCoverTint = Mathf.Max(coverRarityTint, MIN_COVER_RARITY_TINT);
            Color darkRarity = rarityColor * COVER_RARITY_BRIGHTNESS;
            Color coverColor = Color.Lerp(cardOverlayColor, darkRarity, fCoverTint);
            coverColor.a = Mathf.Max(cardOverlayColor.a, MIN_COVER_ALPHA);
            _coverImage.color = coverColor;
            // 인벤토리 칸처럼 오로라 일렁임 (12.14)
            RarityAuroraFX.Apply(_coverImage, coverColor, coverColor.a - 0.05f, coverColor.a + 0.15f);
        }
    }

    // 미감정 유물은 희귀도 색과 설명(옵션이 드러남)을 숨김
    private void HideRelicDetails()
    {
        ApplyRarityColor(ItemRarity.Common);
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = "";
        }
    }

    // ─────────────────────── 배치 ───────────────────────

    // 씬에 없는 아이콘 칸과 수치 글자를 만든다 (글꼴은 설명 글자를 복사해 맞춤)
    private void EnsureLayoutParts()
    {
        // 테두리 그림은 고정 크기라 패널 크기에 맞춰 늘어나게 한다
        StretchBorder(tooltipPanel.transform.Find("RarityBorderBack"), 2.5f);
        StretchBorder(tooltipPanel.transform.Find("RarityBorder"), 0f);
        if (rarityBorder != null)
        {
            StretchBorder(rarityBorder.transform, 0f);
        }
        ApplyBackground();

        if (itemIconImage == null)
        {
            GameObject objFrame = new GameObject("IconFrame");
            objFrame.transform.SetParent(tooltipPanel.transform, false);
            _iconFrame = objFrame.AddComponent<Image>();
            _iconFrame.raycastTarget = false;
            _iconFrame.color = Color.white;
            Sprite[] frameSprites = Resources.LoadAll<Sprite>(ICON_FRAME_PATH);
            if (frameSprites != null && frameSprites.Length > 0)
            {
                _iconFrame.sprite = frameSprites[0];
            }
            MatchTextSorting(objFrame);

            // 칸 안쪽 등급 색 바탕 (아이콘 뒤)
            GameObject objRarityBg = new GameObject("IconRarityBg");
            objRarityBg.transform.SetParent(objFrame.transform, false);
            _iconRarityBg = objRarityBg.AddComponent<Image>();
            _iconRarityBg.raycastTarget = false;
            RectTransform trRarityBg = _iconRarityBg.rectTransform;
            trRarityBg.anchorMin = Vector2.zero;
            trRarityBg.anchorMax = Vector2.one;
            trRarityBg.offsetMin = new Vector2(cardIconBorder, cardIconBorder);
            trRarityBg.offsetMax = new Vector2(-cardIconBorder, -cardIconBorder);

            GameObject objIcon = new GameObject("Icon");
            objIcon.transform.SetParent(objFrame.transform, false);
            itemIconImage = objIcon.AddComponent<Image>();
            itemIconImage.preserveAspect = true;
            itemIconImage.raycastTarget = false;

            RectTransform trIcon = itemIconImage.rectTransform;
            trIcon.anchorMin = Vector2.zero;
            trIcon.anchorMax = Vector2.one;
            trIcon.offsetMin = new Vector2(cardIconBorder, cardIconBorder);
            trIcon.offsetMax = new Vector2(-cardIconBorder, -cardIconBorder);
        }
        else
        {
            // 씬에 아이콘이 이미 있으면 그 부모를 칸으로 쓰지 않고 아이콘만 배치
            _iconFrame = null;
        }

        // 이름 아래 구분선
        GameObject objDivider = new GameObject("Divider");
        objDivider.transform.SetParent(tooltipPanel.transform, false);
        _divider = objDivider.AddComponent<Image>();
        _divider.color = dividerColor;
        _divider.raycastTarget = false;
        MatchTextSorting(objDivider);

        if (itemStatsText == null && itemDescriptionText != null)
        {
            GameObject objStats = Instantiate(itemDescriptionText.gameObject, tooltipPanel.transform);
            objStats.name = "StatsText";
            itemStatsText = objStats.GetComponent<TMP_Text>();
            itemStatsText.text = "";
        }

        if (itemStatsText != null)
        {
            itemStatsText.alignment = TextAlignmentOptions.TopLeft;
            itemStatsText.textWrappingMode = TextWrappingModes.Normal;
        }

        // 글자 크기, 굵기, 줄 간격
        if (itemNameText != null)
        {
            itemNameText.fontSize = titleFontSize;
            itemNameText.fontStyle = FontStyles.Bold;
        }
        if (itemStatsText != null)
        {
            itemStatsText.fontSize = statsFontSize;
            itemStatsText.lineSpacing = statsLineSpacing;
        }
        if (itemDescriptionText != null)
        {
            itemDescriptionText.fontSize = descFontSize;
            itemDescriptionText.lineSpacing = descLineSpacing;
            itemDescriptionText.alignment = TextAlignmentOptions.TopLeft;
        }

        // 글자 안쪽 여백은 배치 간격과 겹치므로 없앤다 (이름 아래 큰 빈칸 원인)
        ClearMargin(itemNameText);
        ClearMargin(itemTypeText);
        ClearMargin(itemStatsText);
        ClearMargin(itemDescriptionText);
        ClearMargin(itemPriceText);
    }

    // 바탕 두 장: 아래는 배경 그림, 위는 그림 없이 어두운 덮개
    private void ApplyBackground()
    {
        Transform trBack = tooltipPanel.transform.Find("RarityBorderBack");
        Image back = null;
        if (trBack != null)
        {
            back = trBack.GetComponent<Image>();
        }
        Image cover = rarityBorder;
        if (cover == null)
        {
            Transform trCover = tooltipPanel.transform.Find("RarityBorder");
            if (trCover != null)
            {
                cover = trCover.GetComponent<Image>();
            }
        }

        if (back != null && cover != null && back.sprite == null && cover.sprite != null)
        {
            // 배경 그림을 아래 장으로 옮김
            back.sprite = cover.sprite;
        }
        if (back != null)
        {
            back.color = backColor;
        }
        _backImage = back;
        _coverImage = cover;
        if (cover != null)
        {
            cover.sprite = null;
            cover.color = cardOverlayColor;
        }
    }

    // 글자들은 자체 Canvas 로 테두리 위에 그려지므로 새로 만든 그림도 같은 순서로 맞춘다 (안 하면 테두리에 가려짐)
    private void MatchTextSorting(GameObject target)
    {
        if (itemNameText == null)
        {
            return;
        }
        Canvas textCanvas = itemNameText.GetComponent<Canvas>();
        if (textCanvas == null)
        {
            return;
        }
        Canvas targetCanvas = target.AddComponent<Canvas>();
        targetCanvas.overrideSorting = textCanvas.overrideSorting;
        targetCanvas.sortingLayerID = textCanvas.sortingLayerID;
        targetCanvas.sortingOrder = textCanvas.sortingOrder;
    }

    private void ClearMargin(TMP_Text text)
    {
        if (text == null)
        {
            return;
        }
        text.margin = Vector4.zero;
    }

    // 테두리를 패널 전체로 늘림 (outset 만큼 바깥으로 더 나감)
    private void StretchBorder(Transform border, float outset)
    {
        if (border == null)
        {
            return;
        }
        RectTransform rt = border as RectTransform;
        if (rt == null)
        {
            return;
        }
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(-outset, -outset);
        rt.offsetMax = new Vector2(outset, outset);
    }

    // 이름, 구분선, 아이콘과 수치, 설명 순서로 위에서부터 쌓고 패널 높이를 맞춘다
    private void ApplyLayout()
    {
        // 배경 윗띠는 카드 세로에 비례해 늘어나므로, 카드 높이를 정한 뒤 띠 높이를 다시 맞추는 것을 몇 번 반복
        float headerHeight = cardMinHeight * headerBandRatio;
        float height = cardMinHeight;
        for (int i = 0; i < 3; i++)
        {
            height = LayoutBody(headerHeight);
            float bandHeight = height * headerBandRatio;
            float nameNeed = GetNameHeight() + 8f;
            headerHeight = bandHeight > nameNeed ? bandHeight : nameNeed;
        }

        // 이름은 윗띠 가운데
        if (itemNameText != null)
        {
            float nameHeight = GetNameHeight();
            PlaceText(itemNameText, cardPadding, (headerHeight - nameHeight) * 0.5f, cardWidth - cardPadding * 2f);
        }

        // 구분선은 윗띠 아래 경계
        if (_divider != null)
        {
            SetTopLeft(_divider.rectTransform, 0f, headerHeight - 1f, cardWidth, 2f);
        }

        _tooltipRect.sizeDelta = new Vector2(cardWidth, height);
    }

    private float GetNameHeight()
    {
        if (itemNameText == null)
        {
            return 0f;
        }
        itemNameText.alignment = TextAlignmentOptions.Center;
        Vector2 preferred = itemNameText.GetPreferredValues(itemNameText.text, cardWidth - cardPadding * 2f, 0f);
        return Mathf.Ceil(preferred.y);
    }

    // 윗띠 아래부터 아이콘 줄, 설명, 가격을 놓고 카드 높이를 돌려준다
    private float LayoutBody(float headerHeight)
    {
        float innerWidth = cardWidth - cardPadding * 2f;
        float y = headerHeight + cardPadding;

        // 종류 (구분선 아래, 있을 때만)
        if (itemTypeText != null && string.IsNullOrEmpty(itemTypeText.text) == false)
        {
            itemTypeText.alignment = TextAlignmentOptions.Center;
            float typeHeight = PlaceText(itemTypeText, cardPadding, y, innerWidth);
            y = y + typeHeight + 8f;
        }

        // 아이콘 칸 (왼쪽) 과 수치 (오른쪽 위)
        float rowHeight = cardIconSize;
        RectTransform trIconBox = null;
        if (_iconFrame != null)
        {
            trIconBox = _iconFrame.rectTransform;
        }
        else if (itemIconImage != null)
        {
            trIconBox = itemIconImage.rectTransform;
        }
        if (trIconBox != null)
        {
            SetTopLeft(trIconBox, cardPadding, y, cardIconSize, cardIconSize);
        }

        if (itemStatsText != null)
        {
            bool hasStats = string.IsNullOrEmpty(itemStatsText.text) == false;
            itemStatsText.gameObject.SetActive(hasStats);
            if (hasStats == true)
            {
                float statsX = cardPadding + cardIconSize + statsGap;
                float statsWidth = cardWidth - statsX - cardPadding;
                // 줄 간격이 넓어 글자 높이는 아이콘 칸 높이를 기준으로 둔다 (설명 위치 고정)
                PlaceText(itemStatsText, statsX, y + statsOffsetY, statsWidth);
            }
        }
        y = y + rowHeight + sectionGap;

        // 설명 (가운데 정렬)
        if (itemDescriptionText != null)
        {
            bool hasDesc = string.IsNullOrEmpty(itemDescriptionText.text) == false;
            itemDescriptionText.gameObject.SetActive(hasDesc);
            if (hasDesc == true)
            {
                float descHeight = PlaceText(itemDescriptionText, cardPadding, y, innerWidth);
                y = y + descHeight + sectionGap;
            }
        }

        // 가격 (있을 때만, 오른쪽 아래)
        if (itemPriceText != null)
        {
            itemPriceText.alignment = TextAlignmentOptions.Right;
            float priceHeight = PlaceText(itemPriceText, cardPadding, y, innerWidth);
            y = y + priceHeight + sectionGap;
        }

        // 마지막 간격 대신 바깥 여백, 세로로 긴 카드 모양 유지
        float height = y - sectionGap + cardPadding;
        if (height < cardMinHeight)
        {
            height = cardMinHeight;
        }
        return height;
    }

    // 글자를 패널 왼쪽 위 기준 (x, y) 에 너비 width 로 놓고 높이를 돌려준다
    private float PlaceText(TMP_Text text, float x, float y, float width)
    {
        Vector2 preferred = text.GetPreferredValues(text.text, width, 0f);
        float height = Mathf.Ceil(preferred.y);
        SetTopLeft(text.rectTransform, x, y, width, height);
        return height;
    }

    // 패널 왼쪽 위 기준으로 위치와 크기 지정
    private void SetTopLeft(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }

    // ─────────────────────── 이름 변환 유틸 ───────────────────────

    private static string GetItemTypeName(ItemType type)
    {
        if (type == ItemType.Equipment)
        {
            return "장비";
        }
        if (type == ItemType.Consumable)
        {
            return "소비 아이템";
        }
        if (type == ItemType.Relic)
        {
            return "유물";
        }
        if (type == ItemType.Resource)
        {
            return "자원";
        }
        if (type == ItemType.QuestItem)
        {
            return "퀘스트 아이템";
        }
        return "기타";
    }

    /// <summary>RuneElement 열거형을 한글로 변환</summary>
    private static string GetRuneElementName(RuneElement element)
    {
        if (element == RuneElement.Fire)
        {
            return "불";
        }
        if (element == RuneElement.Water)
        {
            return "물";
        }
        if (element == RuneElement.Wind)
        {
            return "바람";
        }
        if (element == RuneElement.Earth)
        {
            return "땅";
        }
        if (element == RuneElement.Darkness)
        {
            return "어둠";
        }
        return "없음";
    }

    /// <summary>
    /// InscriptionType 열거형을 한글로 변환
    /// ItemData 기반 경로에서만 사용 (현재 미사용, 추후 호환용으로 보존)
    /// </summary>
    private static string GetInscriptionName(InscriptionType type)
    {
        if (type == InscriptionType.Fire)
        {
            return "불";
        }
        if (type == InscriptionType.Water)
        {
            return "물";
        }
        if (type == InscriptionType.Wind)
        {
            return "바람";
        }
        if (type == InscriptionType.Earth)
        {
            return "땅";
        }
        if (type == InscriptionType.Darkness)
        {
            return "어둠";
        }
        return "없음";
    }

    public static Color GetRarityColor(ItemRarity rarity)
    {
        if (rarity == ItemRarity.Common)
        {
            return new Color(0.8f, 0.8f, 0.8f);
        }
        if (rarity == ItemRarity.Rare)
        {
            return new Color(0.3f, 0.5f, 1f);
        }
        if (rarity == ItemRarity.Epic)
        {
            return new Color(0.8f, 0.3f, 1f);
        }
        if (rarity == ItemRarity.Legendary)
        {
            return new Color(1f, 0.6f, 0f);
        }
        return Color.white;
    }

    private Vector2 ClampToScreen(Vector2 pos)
    {
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        Vector2 tipSize = _tooltipRect.sizeDelta;
        // 좌상단 피벗 기준: 패널은 pos 에서 오른쪽/아래쪽으로 차지하므로 그에 맞게 클램프
        pos.x = Mathf.Clamp(pos.x, 0f, screen.x - tipSize.x);
        pos.y = Mathf.Clamp(pos.y, tipSize.y, screen.y);
        return pos;
    }
}
