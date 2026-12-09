using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class EquipmentSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("슬롯 설정")]
    public EquipmentType slotType;

    [Tooltip("유물 슬롯일 때만 사용 — 유물 칸 번호 (0 또는 1). 유물 칸이 2개라서 구분용")]
    public int relicSlotIndex = 0;

    [Header("UI 참조")]
    public Image equipmentIcon;
    public Image highlightImage;
    public Image inscriptionIcon;
    public TMP_Text equipmentLevelText;

    // 장착 아이템 등급 색 배경 (런타임 생성, 아이콘 뒤에 깔림)
    [System.NonSerialized] private Image _rarityBg;

    [Header("빈 슬롯 표시")]
    [Tooltip("이 부위가 비었을 때 흐리게 표시할 실루엣 스프라이트 (부위별로 지정)")]
    public Sprite emptySlotIcon;
    [Tooltip("빈 슬롯 실루엣의 흐림 정도 (0=투명, 1=불투명)")]
    [Range(0f, 1f)]
    public float emptySlotAlpha = 0.3f;

    [Tooltip("장착된 칸의 칸 그림 진하기 (12.09)")]
    public float equippedFrameAlpha = 1f;

    [Tooltip("빈 칸의 칸 그림 진하기 (12.09)")]
    public float emptyFrameAlpha = 0.55f;

    [Tooltip("장착된 칸의 등급 색 진하기 (12.09)")]
    public float equippedRarityAlpha = 0.22f;

    [Header("슬롯 데이터")]
    public ItemData currentEquipment;
    public bool isEquipped = false;

    [SerializeField] private PlayerEquipment playerEquipment;

    private void Start()
    {
        EnsureEquipmentIcon();

        if (playerEquipment == null)
        {
            playerEquipment = FindFirstObjectByType<PlayerEquipment>();
        }
        UpdateSlotUI();
    }

    private void OnEnable()
    {
        EnsureEquipmentIcon();

        if (playerEquipment == null)
        {
            playerEquipment = FindFirstObjectByType<PlayerEquipment>();
        }
        if (playerEquipment != null)
        {
            // 장착/해제 시 이 슬롯을 자동 갱신
            playerEquipment.OnEquipmentChanged += RefreshFromEquipment;
            RefreshFromEquipment();
        }
    }

    // equipmentIcon 이 인스펙터에 연결 안 됐으면 런타임에 자동 생성한다
    // (무기 슬롯처럼 이미 연결된 슬롯은 그대로 두고, 빈 방어구/유물 슬롯만 아이콘 Image 생성)
    private void EnsureEquipmentIcon()
    {
        if (equipmentIcon != null)
        {
            return;
        }

        GameObject iconObj = new GameObject("EquipmentIcon(자동생성)", typeof(RectTransform));
        iconObj.transform.SetParent(transform, false);
        // 수량/하이라이트 등 다른 요소보다 뒤에 깔리도록 맨 앞 형제로
        iconObj.transform.SetAsFirstSibling();

        RectTransform rect = iconObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = new Vector2(6f, 6f);
        rect.offsetMax = new Vector2(-6f, -6f);

        Image image = iconObj.AddComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;

        equipmentIcon = image;
    }

    private void OnDisable()
    {
        if (playerEquipment != null)
        {
            playerEquipment.OnEquipmentChanged -= RefreshFromEquipment;
        }
    }

    // ItemData 베이스 타입으로 받아 WeaponData / ArmorData 모두 수용
    public void SetEquipment(ItemData equipment)
    {
        currentEquipment = equipment;
        isEquipped = equipment != null;
        UpdateSlotUI();
    }

    public void ClearSlot()
    {
        currentEquipment = null;
        isEquipped = false;
        UpdateSlotUI();
    }

    // PlayerEquipment 의 현재 장착 상태를 읽어 이 슬롯에 반영
    private void RefreshFromEquipment()
    {
        if (playerEquipment == null)
        {
            return;
        }

        ItemData equipped = GetEquippedDataForThisSlot();
        if (equipped != null)
        {
            SetEquipment(equipped);
        }
        else
        {
            ClearSlot();
        }
    }

    // 이 슬롯 부위에 장착된 아이템 데이터 반환 (없으면 null)
    private ItemData GetEquippedDataForThisSlot()
    {
        if (slotType == EquipmentType.Weapon)
        {
            WeaponInstance weapon = playerEquipment.EquippedWeapon;
            return weapon?.Data;
        }

        // 유물 슬롯: 유물 칸 번호로 조회
        if (slotType == EquipmentType.Relic)
        {
            ItemInstance relic = playerEquipment.GetRelic(relicSlotIndex);
            return relic?.Data;
        }

        ArmorSlot armorSlot = SlotTypeToArmorSlot(slotType);
        ArmorInstance armor = playerEquipment.GetArmor(armorSlot);
        return armor?.Data;
    }

    private void UpdateSlotUI()
    {
        if (equipmentIcon == null)
        {
            return;
        }

        if (isEquipped == false || currentEquipment == null)
        {
            // 빈 슬롯: 부위 실루엣을 흐리게 표시 (실루엣이 없으면 아이콘 숨김)
            if (emptySlotIcon != null)
            {
                equipmentIcon.gameObject.SetActive(true);
                equipmentIcon.sprite = emptySlotIcon;
                equipmentIcon.color = new Color(1f, 1f, 1f, emptySlotAlpha);
            }
            else
            {
                equipmentIcon.gameObject.SetActive(false);
            }

            if (equipmentLevelText != null)
            {
                equipmentLevelText.gameObject.SetActive(false);
            }
            if (inscriptionIcon != null)
            {
                inscriptionIcon.gameObject.SetActive(false);
            }
            if (highlightImage != null)
            {
                highlightImage.gameObject.SetActive(false);
            }

            // 빈 슬롯: 등급 배경 숨김, 칸 그림은 옅게 (12.09)
            ApplyRarityBg(false, ItemRarity.Common);
            ApplyFrameAlpha(emptyFrameAlpha);
            return;
        }

        // 장착됨: 풀컬러 아이템 아이콘
        equipmentIcon.gameObject.SetActive(true);
        equipmentIcon.sprite = currentEquipment.itemIcon;
        equipmentIcon.color = Color.white;
        // 인스펙터 설정과 무관하게 원본 비율 유지 (장비 아이콘이 늘어나지 않게)
        equipmentIcon.preserveAspect = true;

        // 장착 아이템 등급 색 배경 표시, 칸 그림은 진하게 (12.09)
        ApplyRarityBg(true, currentEquipment.rarity);
        ApplyFrameAlpha(equippedFrameAlpha);

        // 강화 단계: 무기(WeaponData)만 표시
        if (equipmentLevelText != null)
        {
            int level = GetEnhancementLevel(currentEquipment);
            bool showLevel = level > 0;
            equipmentLevelText.gameObject.SetActive(showLevel);
            if (showLevel == true)
            {
                equipmentLevelText.text = "+" + level.ToString();
            }
        }

        // 각인 아이콘: 방어구(ArmorData)만 표시
        if (inscriptionIcon != null)
        {
            RuneElement rune = GetFirstRune(currentEquipment);
            bool showRune = rune != RuneElement.None;
            inscriptionIcon.gameObject.SetActive(showRune);
            if (showRune == true)
            {
                inscriptionIcon.color = GetRuneColor(rune);
            }
        }

        if (highlightImage != null)
        {
            highlightImage.gameObject.SetActive(false);
        }
    }

    // 등급 색 배경 표시/숨김 (아이콘 뒤에 깔림)
    private void ApplyRarityBg(bool show, ItemRarity rarity)
    {
        EnsureRarityBg();
        if (_rarityBg == null)
        {
            return;
        }

        if (show == false)
        {
            _rarityBg.enabled = false;
            return;
        }

        Color col = UIItemTooltip.GetRarityColor(rarity);
        col.a = equippedRarityAlpha;
        _rarityBg.color = col;
        _rarityBg.enabled = true;

        // 인벤토리 칸처럼 오로라로 일렁이게 (12.09)
        RarityAuroraFX.Apply(_rarityBg, col, equippedRarityAlpha, equippedRarityAlpha + 0.16f);
    }

    // 칸 그림(이 오브젝트의 Image) 진하기 바꾸기 (12.09)
    private void ApplyFrameAlpha(float _fAlpha)
    {
        Image frame = GetComponent<Image>();
        if (frame == null || frame == equipmentIcon)
        {
            return;
        }
        Color col = frame.color;
        col.a = _fAlpha;
        frame.color = col;
    }

    // 등급 배경 Image 를 런타임 생성 (슬롯을 꽉 채우고 아이콘 뒤에 배치)
    private void EnsureRarityBg()
    {
        if (_rarityBg != null)
        {
            return;
        }

        GameObject bgObj = new GameObject("RarityBg", typeof(RectTransform));
        bgObj.transform.SetParent(transform, false);
        // 맨 뒤(아이콘보다 뒤)에 렌더
        bgObj.transform.SetAsFirstSibling();

        RectTransform rect = bgObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = bgObj.AddComponent<Image>();
        image.raycastTarget = false;
        image.enabled = false;

        _rarityBg = image;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (highlightImage != null)
        {
            highlightImage.gameObject.SetActive(true);
        }

        if (isEquipped == false || currentEquipment == null)
        {
            return;
        }

        if (UIItemTooltip.Instance != null)
        {
            // 강화 단계, 각인 같은 실제 값을 보여주려고 장착 중인 인스턴스를 우선 사용
            ItemInstance equippedInstance = FindEquippedInstance();
            if (equippedInstance != null)
            {
                UIItemTooltip.Instance.ShowTooltip(equippedInstance, transform.position);
            }
            else
            {
                UIItemTooltip.Instance.ShowTooltip(currentEquipment, transform.position);
            }
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (highlightImage != null)
        {
            highlightImage.gameObject.SetActive(false);
        }

        if (UIItemTooltip.Instance != null)
        {
            UIItemTooltip.Instance.HideTooltip();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isEquipped == false || currentEquipment == null || playerEquipment == null)
        {
            return;
        }

        bool isLeftClick = eventData.button == PointerEventData.InputButton.Left;
        bool isRightClick = eventData.button == PointerEventData.InputButton.Right;

        if (isLeftClick == true || isRightClick == true)
        {
            TryUnequip();
        }
    }

    private void TryUnequip()
    {
        ItemInstance unequipped = null;

        if (slotType == EquipmentType.Weapon)
        {
            unequipped = playerEquipment.UnequipWeapon();
        }
        else if (slotType == EquipmentType.Relic)
        {
            unequipped = playerEquipment.UnequipRelicSlot(relicSlotIndex);
        }
        else
        {
            ArmorSlot armorSlot = SlotTypeToArmorSlot(slotType);
            unequipped = playerEquipment.UnequipArmorSlot(armorSlot);
        }

        if (unequipped == null)
        {
            return;
        }

        // 해제한 장비를 인벤토리로 반환
        bool added = InventorySystem.Instance != null && InventorySystem.Instance.AddItem(unequipped);

        // 인벤토리가 가득 차면 재장착으로 롤백 (삭제 방지)
        if (added == false)
        {
            Debug.LogWarning("[EquipmentSlotUI] 인벤토리가 가득 차서 해제를 취소했습니다.");
            playerEquipment.EquipItem(unequipped);
            return;
        }

        // 장비를 벗어 인벤토리로 옮기는 찹찹 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.ItemPlace);

        ClearSlot();
    }

    // 강화 단계 조회: WeaponData면 EnhancementLevel, 그 외 0
    private static int GetEnhancementLevel(ItemData data)
    {
        if (data is WeaponData weaponData)
        {
            return weaponData.EnhancementLevel;
        }
        return 0;
    }

    // 각인 원소 조회: ArmorData면 RuneSlot1, 그 외 None
    private static RuneElement GetFirstRune(ItemData data)
    {
        if (data is ArmorData armorData)
        {
            return armorData.RuneSlot1;
        }
        return RuneElement.None;
    }

    private static ArmorSlot SlotTypeToArmorSlot(EquipmentType type)
    {
        if (type == EquipmentType.Helmet)
        {
            return ArmorSlot.Helmet;
        }
        if (type == EquipmentType.Chest)
        {
            return ArmorSlot.Chest;
        }
        if (type == EquipmentType.Legs)
        {
            return ArmorSlot.Legs;
        }
        if (type == EquipmentType.Boots)
        {
            return ArmorSlot.Boots;
        }
        return ArmorSlot.Helmet; // 도달하면 안 되는 분기: slotType 설정 오류 의심
    }

    private static Color GetRuneColor(RuneElement rune)
    {
        if (rune == RuneElement.Fire)
        {
            return new Color(1f, 0.3f, 0.3f);
        }
        if (rune == RuneElement.Water)
        {
            return new Color(0.3f, 0.5f, 1f);
        }
        if (rune == RuneElement.Wind)
        {
            return new Color(0.3f, 1f, 0.3f);
        }
        if (rune == RuneElement.Earth)
        {
            return new Color(0.6f, 0.4f, 0.2f);
        }
        if (rune == RuneElement.Darkness) // 정건희 enum 이름 확인 후 Dark / Darkness 통일
        {
            return new Color(0.4f, 0.2f, 0.6f);
        }
        return Color.white;
    }
    // 이 칸에 표시 중인 장비의 실제 인스턴스 (PlayerEquipment 에서 찾음, 없으면 null)
    private ItemInstance FindEquippedInstance()
    {
        if (playerEquipment == null)
        {
            return null;
        }

        WeaponData weaponData = currentEquipment as WeaponData;
        if (weaponData != null)
        {
            WeaponInstance weapon = playerEquipment.EquippedWeapon;
            if (weapon != null && weapon.Data == currentEquipment)
            {
                return weapon;
            }
            return null;
        }

        ArmorData armorData = currentEquipment as ArmorData;
        if (armorData != null)
        {
            ArmorInstance armor = playerEquipment.GetArmor(armorData.ArmorSlot);
            if (armor != null && armor.Data == currentEquipment)
            {
                return armor;
            }
        }
        return null;
    }
}