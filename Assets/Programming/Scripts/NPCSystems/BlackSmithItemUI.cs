/*
 * BlacksmithItemUI.cs
 * 대장장이 무기 목록 카드 — 아이콘 + 무기 이름 + 강화 단계 표시, 좌클릭 선택, 우클릭 선택 해제
 * 카드 바탕에 무기/방어구 등급 색과 오로라 표시, 글자는 흰색 (12.14)
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class BlacksmithItemUI : MonoBehaviour, IPointerClickHandler
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text weaponNameText;
    [SerializeField] private TMP_Text enhanceLevelText;
    [SerializeField] private Image selectedHighlight; // 선택 시 강조 (없어도 됨)

    private BlacksmithSystem _blacksmith;
    private WeaponInstance _weapon;
    private GameObject _equipMark;   // 장착 표시 E
    private Image _cardImage;                       // 카드 바탕 그림
    private Color _cardOrigColor = Color.white;     // 카드 바탕 원래 색 (등급 색 섞기 전)
    private Color _cardBaseColor = Color.white;     // 등급 색이 섞인 카드 바탕 색
    private Image _rarityAura;                      // 오로라 효과 겹 (런타임 생성)
    private const float RARITY_AURA_MIN = 0.06f;    // 오로라 가장 옅을 때
    private const float RARITY_AURA_MAX = 0.18f;    // 오로라 가장 진할 때
    private const float SELECTED_ICON_GRAY = 0.4f;  // 고른 카드 아이콘 밝기 (판매창 담긴 아이템과 같은 값)
    private const float SELECTED_CARD_DARKEN = 0.55f;   // 고른 카드 바탕 밝기

    // 무기 카드 초기화
    public void Setup(WeaponInstance weapon, BlacksmithSystem blacksmith)
    {
        _weapon = weapon;
        _blacksmith = blacksmith;

        if (weapon == null || weapon.Data == null)
        {
            return;
        }

        if (itemIcon != null)
        {
            itemIcon.sprite = weapon.Data.itemIcon;
        }

        ApplyRarity(weapon.Data.rarity, weaponNameText);

        if (weaponNameText != null)
        {
            weaponNameText.text = weapon.Data.itemName;
        }

        if (enhanceLevelText != null)
        {
            enhanceLevelText.text = "+" + weapon.EnhancementLevel.ToString() + "강";
        }

        PlayerEquipment equipment = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<PlayerEquipment>() : null;
        SetEquipMark(equipment != null && equipment.EquippedWeapon == weapon);

        SetSelected(false);
    }

    // 장착 중이면 아이콘 우측 상단에 E 표시 (처음 필요할 때 한 번 만듦, 정건희 12.11)
    private void SetEquipMark(bool _bEquipped)
    {
        if (_equipMark == null)
        {
            if (_bEquipped == false || itemIcon == null)
            {
                return;
            }
            // 양피지 바탕에서도 보이도록 어두운 작은 바탕 위에 금색 E
            GameObject objMark = new GameObject("EquipMark", typeof(RectTransform));
            objMark.transform.SetParent(itemIcon.transform, false);
            Image imgBack = objMark.AddComponent<Image>();
            imgBack.color = new Color(0.07f, 0.06f, 0.05f, 0.9f);
            imgBack.raycastTarget = false;
            RectTransform trMark = imgBack.rectTransform;
            trMark.anchorMin = Vector2.one;
            trMark.anchorMax = Vector2.one;
            trMark.pivot = new Vector2(0.5f, 0.5f);
            trMark.anchoredPosition = Vector2.zero;
            trMark.sizeDelta = new Vector2(16f, 16f);

            GameObject objText = new GameObject("Text", typeof(RectTransform));
            objText.transform.SetParent(objMark.transform, false);
            TextMeshProUGUI text = objText.AddComponent<TextMeshProUGUI>();
            if (weaponNameText != null)
            {
                text.font = weaponNameText.font;
            }
            text.text = "E";
            text.fontSize = 13f;
            text.fontStyle = FontStyles.Bold;
            text.color = new Color(0.86f, 0.70f, 0.38f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            RectTransform trText = text.rectTransform;
            trText.anchorMin = Vector2.zero;
            trText.anchorMax = Vector2.one;
            trText.offsetMin = Vector2.zero;
            trText.offsetMax = Vector2.zero;
            _equipMark = objMark;
        }
        _equipMark.SetActive(_bEquipped);
    }

    // 카드 바탕(버튼 자체)을 등급 색으로 물들이고 오로라를 깔고, 글자는 흰색으로 (김보민 12.14)
    private void ApplyRarity(ItemRarity _rarity, TMP_Text _nameText)
    {
        Color col = UIItemTooltip.GetRarityColor(_rarity);

        if (_cardImage == null)
        {
            _cardImage = GetComponent<Image>();
            if (_cardImage != null)
            {
                _cardOrigColor = _cardImage.color;
            }
        }
        if (_cardImage != null)
        {
            Color tint = RarityAuroraFX.GetDarkTint(_cardOrigColor, col);
            _cardImage.color = tint;
            _cardBaseColor = tint;   // 선택 해제 때 돌아갈 색
        }

        // 인벤토리 칸처럼 오로라 일렁임 (카드 그림 모양에 맞춤)
        _rarityAura = RarityAuroraFX.ApplyShaped(_cardImage, _rarityAura, col, RARITY_AURA_MIN, RARITY_AURA_MAX);

        // 글자는 흰색으로 통일하고 얇은 테두리로 어느 등급 바탕에서도 읽히게 (오로라는 맨 뒤에 깔려 글자를 가리지 않음)
        RarityAuroraFX.SetWhiteText(_nameText);
        RarityAuroraFX.SetWhiteText(enhanceLevelText);
    }

    // 선택 강조 표시. 고른 카드는 판매창에 담긴 아이템처럼 어둡게 (12.14)
    public void SetSelected(bool selected)
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.gameObject.SetActive(selected);
        }

        if (itemIcon != null)
        {
            if (selected == true)
            {
                itemIcon.color = new Color(SELECTED_ICON_GRAY, SELECTED_ICON_GRAY, SELECTED_ICON_GRAY, 1f);
            }
            else
            {
                itemIcon.color = Color.white;
            }
        }

        if (_cardImage == null)
        {
            return;
        }
        if (selected == true)
        {
            Color dark = _cardBaseColor * SELECTED_CARD_DARKEN;
            dark.a = _cardBaseColor.a;
            _cardImage.color = dark;
        }
        else
        {
            _cardImage.color = _cardBaseColor;
        }
    }

    // 이 카드가 가진 무기 인스턴스 외부 읽기용
    public WeaponInstance Weapon
    {
        get { return _weapon; }
    }

    // 좌클릭 시 이 무기를 선택, 우클릭 시 선택 해제
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_blacksmith == null || _weapon == null)
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            _blacksmith.SelectWeaponFromList(this);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            _blacksmith.DeselectWeaponFromList(this);
        }
    }
}