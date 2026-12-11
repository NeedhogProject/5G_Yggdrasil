/*
 * BlacksmithItemUI.cs
 * 대장장이 무기 목록 카드 — 아이콘 + 무기 이름 + 강화 단계 표시, 좌클릭 선택, 우클릭 선택 해제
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
    private TMP_Text _equipMark;   // 장착 표시 E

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
            GameObject objMark = new GameObject("EquipMark", typeof(RectTransform));
            objMark.transform.SetParent(itemIcon.transform, false);
            TextMeshProUGUI text = objMark.AddComponent<TextMeshProUGUI>();
            if (weaponNameText != null)
            {
                text.font = weaponNameText.font;
            }
            text.text = "E";
            text.fontSize = 22f;
            text.fontStyle = FontStyles.Bold;
            text.color = new Color(0.86f, 0.70f, 0.38f, 1f);
            text.alignment = TextAlignmentOptions.TopRight;
            text.raycastTarget = false;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            RectTransform trMark = text.rectTransform;
            trMark.anchorMin = Vector2.one;
            trMark.anchorMax = Vector2.one;
            trMark.pivot = Vector2.one;
            trMark.anchoredPosition = new Vector2(-2f, -2f);
            trMark.sizeDelta = new Vector2(26f, 26f);
            _equipMark = text;
        }
        _equipMark.gameObject.SetActive(_bEquipped);
    }

    // 선택 강조 표시
    public void SetSelected(bool selected)
    {
        if (selectedHighlight == null)
        {
            return;
        }
        selectedHighlight.gameObject.SetActive(selected);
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