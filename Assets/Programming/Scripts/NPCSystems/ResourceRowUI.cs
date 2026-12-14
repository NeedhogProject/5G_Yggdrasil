/*
 * ResourceRowUI.cs
 * 각인술사 우측 자원 목록의 한 줄 — 아이콘 + 원소 이름 + 보유 수량, 클릭 시 그 원소를 각인 원소로 선택
 * 줄 바탕은 원소 색으로 물들이고 오로라를 깐다. 글자는 흰색 (12.14)
 * 각 줄에 원소(element)를 인스펙터에서 지정한다. (불/물/바람/땅/어둠)
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ResourceRowUI : MonoBehaviour, IPointerClickHandler
{
    [Header("이 줄이 나타내는 원소")]
    [SerializeField] private RuneElement element = RuneElement.Fire;

    [Header("옵션")]
    // 켜면 아이콘을 원소색으로 칠한다. 색이 있는 보석 스프라이트를 쓰면 꺼둔다(원본 색 유지).
    [SerializeField] private bool tintIconByElement = false;

    [Header("UI References")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Image selectedHighlight; // 선택 강조 (없어도 됨)

    private Image _elementAura;                       // 원소 색 오로라 겹 (런타임 생성, 12.14)
    private const float ELEMENT_AURA_MIN = 0.06f;     // 오로라 가장 옅을 때
    private const float ELEMENT_AURA_MAX = 0.18f;     // 오로라 가장 진할 때

    // 이 줄의 원소 외부 읽기용
    public RuneElement Element
    {
        get { return element; }
    }

    private void Start()
    {
        // 이름 자동 세팅 (인스펙터에서 비워둬도 됨)
        if (nameText != null)
        {
            nameText.text = RuneInscriptionSystem.GetElementName(element) + "의 자원";
        }

        ApplyElementLook();

        if (icon != null && tintIconByElement == true)
        {
            icon.color = RuneInscriptionSystem.GetElementColor(element);
        }

        SetSelected(false);
    }

    // 줄 바탕을 원소 색으로 물들이고 오로라를 깔고, 글자는 흰색으로 (김보민 12.14)
    private void ApplyElementLook()
    {
        Color col = RuneInscriptionSystem.GetElementColor(element);
        Image rowImage = GetComponent<Image>();
        if (rowImage != null)
        {
            rowImage.color = RarityAuroraFX.GetDarkTint(rowImage.color, col);
        }
        _elementAura = RarityAuroraFX.ApplyShaped(rowImage, _elementAura, col, ELEMENT_AURA_MIN, ELEMENT_AURA_MAX);

        // 글자는 흰색으로 통일 (자리는 그대로 두고 색만 바꿈. 오로라는 맨 뒤에 깔림)
        RarityAuroraFX.SetWhiteText(nameText);
        RarityAuroraFX.SetWhiteText(countText);
    }

    // 화면에 나타날 때마다 실제 보유 수량으로 다시 채움 (씬에 적힌 예시 숫자가 보이지 않게)
    private void OnEnable()
    {
        if (InscriptionMasterSystem.Instance != null)
        {
            InscriptionMasterSystem.Instance.RefreshResourceCounts();
        }
    }

    // 보유 수량 표시
    public void SetCount(int owned)
    {
        if (countText != null)
        {
            countText.text = "보유 : " + owned.ToString();
        }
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

    // 좌클릭 시 이 원소를 각인 원소로 선택
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (InscriptionMasterSystem.Instance != null)
        {
            InscriptionMasterSystem.Instance.SelectElement(element);
        }
    }
}