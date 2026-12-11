/*
 * InscriptionItemUI.cs
 * 각인술사 방어구 목록 카드 — 아이콘 + 방어구 이름 + 현재 각인 상태 표시, 클릭 시 선택
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class InscriptionItemUI : MonoBehaviour, IPointerClickHandler
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text armorNameText;
    [SerializeField] private TMP_Text runeStateText;   // 현재 각인 상태 (예: "불", "각인 없음")
    [SerializeField] private Image selectedHighlight;  // 선택 시 강조 (없어도 됨)

    private InscriptionMasterSystem _master;
    private ArmorInstance _armor;
    private GameObject _equipMark;   // 장착 표시 E

    // 방어구 카드 초기화
    public void Setup(ArmorInstance armor, InscriptionMasterSystem master)
    {
        _armor = armor;
        _master = master;

        if (armor == null || armor.Data == null)
        {
            return;
        }

        if (itemIcon != null)
        {
            itemIcon.sprite = armor.Data.itemIcon;
        }

        if (armorNameText != null)
        {
            armorNameText.text = armor.Data.itemName;
        }

        if (runeStateText != null)
        {
            runeStateText.text = BuildRuneStateText(armor);
        }

        SetEquipMark(armor.IsEquipped);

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
            if (armorNameText != null)
            {
                text.font = armorNameText.font;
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

    // 현재 각인 상태를 문자열로 만든다. (부위당 1개)
    private string BuildRuneStateText(ArmorInstance armor)
    {
        if (armor.HasRune == false)
        {
            return "각인 없음";
        }

        return RuneInscriptionSystem.GetElementName(armor.RuneSlot1);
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

    // 이 카드가 가진 방어구 인스턴스 외부 읽기용
    public ArmorInstance Armor
    {
        get { return _armor; }
    }

    // 좌클릭 시 이 방어구를 선택
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (_master != null && _armor != null)
        {
            _master.SelectArmorFromList(this);
        }
    }
}