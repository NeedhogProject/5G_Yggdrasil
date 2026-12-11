using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// 학자 NPC 패널.
/// 미감정 유물을 달란을 소모해 감정한 뒤 능력치를 공개한다.
/// 인벤토리를 같이 열고, 인벤토리의 유물을 우클릭해 골라 감정한다.
/// 미감정 유물은 여러 개를 골라 한 번에 감정할 수 있고 비용은 개수만큼 합산한다 (정건희 12.11).
/// </summary>
public class ScholarSystem : MonoBehaviour
{
    [Header("UI 참조")]
    public GameObject scholarPanel;
    public TMP_Text   dialogueText;
    public Button     identifyButton;
    public Button     closeButton;

    [Header("감정 UI")]
    public TMP_Text identifyCostText;
    public TMP_Text relicInfoText;

    [Tooltip("선택한 유물의 이미지 (감정창에 둔 Image 를 연결)")]
    public Image relicIconImage;

    [Header("감정 설정")]
    public int identifyCost = 50;

    [Header("상세 정보 (툴팁처럼 이름 아래에 표시, 12.09)")]
    [SerializeField] private Vector2 detailSize = new Vector2(540f, 120f);   // 상세 정보 상자 크기 (세로는 글 길이에 맞춰 늘어남)
    [SerializeField] private float detailGap = 6f;                            // 이름 글자와 상자 사이
    [SerializeField] private float detailFontSize = 18f;                      // 상세 정보 글자 크기
    [SerializeField] private float detailLineSpacing = 22f;                   // 상세 정보 줄 간격 (TMP 줄 간격 값)
    [SerializeField] private Vector2 detailPadding = new Vector2(22f, 14f);  // 상자 안 여백 (가로, 세로)
    [SerializeField] private float detailBottomGap = 12f;                     // 상자와 아래 감정 비용 글 사이
    [SerializeField] private Color detailBoxColor = new Color(0f, 0f, 0f, 0.45f);   // 상자 바탕
    [SerializeField] [Range(0f, 1f)] private float detailRarityTint = 0.35f;        // 상자 바탕에 섞을 등급 색

    private Image _detailBox;
    private TMP_Text _detailText;

    // 감정창에서 ESC 로 닫을 때 돌아갈 NPC 대화 메뉴 콜백 (NPCInteractable 가 설정)
    public System.Action onBackToMenu = null;

    public static ScholarSystem Instance { get; private set; }

    private readonly List<RelicInstance> listSelectedRelic = new List<RelicInstance>();   // 감정창에 올린 유물들
    private bool      isOpen = false;

    /// <summary>감정창이 열려 있는지 — InventorySlot 우클릭 분기에서 참조</summary>
    public bool IsOpen => isOpen;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        scholarPanel.SetActive(false);

        identifyButton.onClick.AddListener(OnIdentifyClicked);
        closeButton.onClick.AddListener(CloseScholar);
    }

    private void Update()
    {
        if (isOpen == false)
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

        // ESC: 감정창을 닫고 학자 대화 메뉴로 돌아간다
        GoBackToMenu();
    }

    // 감정창을 닫고 NPC 대화 선택 메뉴로 복귀 (ESC)
    private void GoBackToMenu()
    {
        // 콜백을 먼저 보관 (CloseScholar 에서 비우므로)
        System.Action back = onBackToMenu;

        CloseScholar();

        // 인벤토리 닫힘과 겹치지 않게 한 프레임 뒤에 메뉴를 다시 연다
        if (back != null)
        {
            StartCoroutine(ReopenMenuNextFrame(back));
        }
    }

    private IEnumerator ReopenMenuNextFrame(System.Action back)
    {
        yield return null;
        back?.Invoke();
    }

    public void OpenScholar()
    {
        if (isOpen)
        {
            return;
        }
        scholarPanel.SetActive(true);
        isOpen = true;

        dialogueText.text = "유물 감정이 필요하신가요? 인벤토리에서 유물을 우클릭해 보여주세요.";
        relicInfoText.text = "";
        if (_detailBox != null)
        {
            _detailBox.gameObject.SetActive(false);
        }
        identifyCostText.text = $"감정 비용: {identifyCost} 달란";
        identifyButton.interactable = false;
        SetRelicIcon(null);

        // 감정할 유물을 고를 수 있게 인벤토리를 옆에 같이 연다
        FindFirstObjectByType<InventoryUI>()?.OpenInventoryForShop();

        AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);
    }

    public void CloseScholar()
    {
        scholarPanel.SetActive(false);
        isOpen = false;

        UnmarkSlot();
        listSelectedRelic.Clear();
        onBackToMenu = null;
        SetRelicIcon(null);

        FindFirstObjectByType<InventoryUI>()?.CloseInventory();

        AudioManager.Instance?.PlaySFX(SFXClip.UIClose);
    }

    // 인벤토리 슬롯 우클릭 시 InventorySlot 에서 호출
    public void SelectRelic(ItemInstance _instance)
    {
        RelicInstance relic = _instance as RelicInstance;
        if (relic == null)
        {
            dialogueText.text = "유물만 감정할 수 있습니다.";
            return;
        }

        // 이미 감정창에 올린 유물을 다시 우클릭하면 감정창에서 뺌 (12.09)
        if (listSelectedRelic.Contains(relic) == true)
        {
            listSelectedRelic.Remove(relic);
            UnmarkSlot(relic);
            AudioManager.Instance?.PlaySFX(SFXClip.ItemPlace);
            if (listSelectedRelic.Count == 0)
            {
                ClearSelectedRelic();
                dialogueText.text = "유물을 감정창에서 내렸어요. 다른 유물을 우클릭해 보여주세요.";
                return;
            }
            UpdateIdentificationUI();
            return;
        }

        // 감정된 유물은 정보 보기용이라 혼자 올리고, 미감정 유물을 올릴 때는 감정된 유물을 내림
        bool bViewingIdentified = listSelectedRelic.Count > 0 && listSelectedRelic[0].IsIdentified == true;
        if (relic.IsIdentified == true || bViewingIdentified == true)
        {
            ClearSelectedRelic();
        }

        listSelectedRelic.Add(relic);

        // 인벤토리 칸을 어둡게 해 감정창에 올라간 유물임을 표시 (12.09)
        MarkSlot(relic);
        // 감정창에 올릴 때 찹찹 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.ItemPlace);

        UpdateIdentificationUI();
    }

    private readonly List<InventorySlot> listMarkedSlot = new List<InventorySlot>();   // 감정창에 올라간 유물의 인벤토리 칸

    // 감정창에 올린 유물 칸 어둡게
    private void MarkSlot(RelicInstance _relic)
    {
        if (InventorySystem.Instance == null)
        {
            return;
        }
        for (int i = 0; i < InventorySystem.Instance.slots.Count; i++)
        {
            InventorySlot slot = InventorySystem.Instance.slots[i];
            if (slot != null && slot.IsOwner == true && slot.CurrentInstance == _relic)
            {
                slot.SetSaleMarked(true);
                listMarkedSlot.Add(slot);
                return;
            }
        }
    }

    // 유물 하나의 칸 되돌리기
    private void UnmarkSlot(RelicInstance _relic)
    {
        for (int i = listMarkedSlot.Count - 1; i >= 0; i--)
        {
            if (listMarkedSlot[i] != null && listMarkedSlot[i].CurrentInstance != _relic)
            {
                continue;
            }
            if (listMarkedSlot[i] != null)
            {
                listMarkedSlot[i].SetSaleMarked(false);
            }
            listMarkedSlot.RemoveAt(i);
        }
    }

    // 어둡게 한 칸 모두 되돌리기
    private void UnmarkSlot()
    {
        for (int i = 0; i < listMarkedSlot.Count; i++)
        {
            if (listMarkedSlot[i] != null)
            {
                listMarkedSlot[i].SetSaleMarked(false);
            }
        }
        listMarkedSlot.Clear();
    }

    // 감정창 비우기 (처음 연 상태로, 12.09)
    private void ClearSelectedRelic()
    {
        UnmarkSlot();
        listSelectedRelic.Clear();
        SetRelicIcon(null);
        relicInfoText.text = "";
        if (_detailBox != null)
        {
            _detailBox.gameObject.SetActive(false);
        }
        identifyCostText.text = $"감정 비용: {identifyCost} 달란";
        identifyButton.interactable = false;
    }

    // 감정창에 선택한 유물의 이미지를 표시 (없으면 숨김)
    private void SetRelicIcon(Sprite icon)
    {
        if (relicIconImage == null)
        {
            return;
        }

        if (icon == null)
        {
            relicIconImage.enabled = false;
            return;
        }

        relicIconImage.sprite = icon;
        relicIconImage.preserveAspect = true;
        relicIconImage.enabled = true;
    }

    private void UpdateIdentificationUI()
    {
        if (listSelectedRelic.Count == 0)
        {
            return;
        }

        EnsureDetailBox();

        // 마지막으로 올린 유물의 이미지 표시
        RelicInstance last = listSelectedRelic[listSelectedRelic.Count - 1];
        SetRelicIcon(last.RelicData != null ? last.RelicData.itemIcon : null);

        if (listSelectedRelic.Count == 1 && last.IsIdentified == true)
        {
            // 이름만 크게, 효과와 설명은 아래 상세 상자에 (툴팁과 같은 방식, 12.09)
            RelicData data = last.RelicData;
            Color rarityColor = UIItemTooltip.GetRarityColor(data.rarity);
            relicInfoText.text             = data.itemName;
            relicInfoText.color            = rarityColor;
            SetDetail(BuildDetailText(data), rarityColor);
            identifyCostText.text          = "이미 감정된 유물입니다.";
            identifyButton.interactable    = false;
            return;
        }

        // 여러 개를 한 번에 감정한 직후에는 감정 결과 이름 목록
        if (last.IsIdentified == true)
        {
            string sNames = "";
            for (int i = 0; i < listSelectedRelic.Count; i++)
            {
                sNames += (i > 0 ? "\n" : "") + listSelectedRelic[i].RelicData.itemName;
            }
            relicInfoText.text             = "감정한 유물 " + listSelectedRelic.Count + "개";
            relicInfoText.color            = Color.white;
            SetDetail(sNames, Color.gray);
            identifyCostText.text          = "이미 감정된 유물입니다.";
            identifyButton.interactable    = false;
            return;
        }

        int nCost = identifyCost * listSelectedRelic.Count;
        relicInfoText.text             = listSelectedRelic.Count == 1 ? "미감정 유물" : "미감정 유물 " + listSelectedRelic.Count + "개";
        relicInfoText.color            = Color.white;
        SetDetail("감정하면 효과와 설명을 알 수 있습니다.", Color.gray);
        identifyCostText.text          = $"감정 비용: {nCost} 달란";
        identifyButton.interactable    = PlayerStats.Instance.gold >= nCost;
    }

    // 상세 정보 글: 효과, 판매가, 설명 (12.09)
    private string BuildDetailText(RelicData _data)
    {
        string effect = _data.relicEffect;
        string result = "효과: " + effect;
        result += "\n판매가: " + _data.SellPrice + " 달란";
        if (string.IsNullOrEmpty(_data.itemDescription) == false)
        {
            result += "\n\n" + _data.itemDescription;
        }
        return result;
    }

    // 이름 글자 아래에 상세 정보 상자를 한 번 만들어 둠 (12.09)
    private void EnsureDetailBox()
    {
        if (_detailBox != null || relicInfoText == null)
        {
            return;
        }

        // 이름은 한 줄만 쓰므로 위쪽 정렬
        relicInfoText.alignment = TextAlignmentOptions.Top;

        RectTransform nameRect = relicInfoText.rectTransform;
        GameObject boxObj = new GameObject("RelicDetailBox", typeof(RectTransform));
        boxObj.transform.SetParent(nameRect.parent, false);
        boxObj.transform.SetSiblingIndex(nameRect.GetSiblingIndex() + 1);

        RectTransform boxRect = boxObj.GetComponent<RectTransform>();
        boxRect.anchorMin = nameRect.anchorMin;
        boxRect.anchorMax = nameRect.anchorMin;
        boxRect.pivot = new Vector2(0.5f, 1f);
        boxRect.sizeDelta = detailSize;
        // 이름 글자 칸 위쪽에서 한 줄 내려온 자리부터 시작
        float fNameTop = nameRect.anchoredPosition.y + nameRect.rect.height * (1f - nameRect.pivot.y);
        float fLine = relicInfoText.fontSize * 1.4f;
        boxRect.anchoredPosition = new Vector2(nameRect.anchoredPosition.x, fNameTop - fLine - detailGap);

        _detailBox = boxObj.AddComponent<Image>();
        _detailBox.raycastTarget = false;
        _detailBox.color = detailBoxColor;

        GameObject textObj = new GameObject("RelicDetailText", typeof(RectTransform));
        textObj.transform.SetParent(boxObj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(detailPadding.x, detailPadding.y);
        textRect.offsetMax = new Vector2(-detailPadding.x, -detailPadding.y);

        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.font = relicInfoText.font;
        text.fontSize = detailFontSize;
        text.lineSpacing = detailLineSpacing;
        text.paragraphSpacing = 6f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        _detailText = text;
    }

    // 상세 정보 글과 등급 색 바탕 적용
    private void SetDetail(string _sText, Color _rarityColor)
    {
        if (_detailText != null)
        {
            _detailText.text = _sText;
        }
        if (_detailBox != null)
        {
            Color boxColor = Color.Lerp(detailBoxColor, _rarityColor * 0.5f, detailRarityTint);
            boxColor.a = detailBoxColor.a;
            _detailBox.color = boxColor;
            _detailBox.gameObject.SetActive(true);
            FitDetailBox();
        }
    }

    // 상자는 이름 아래부터 감정 비용 글 위까지만 쓰고, 글이 길면 글자를 줄여 그 안에 맞춤 (버튼과 비용 글은 움직이지 않음, 12.09)
    private void FitDetailBox()
    {
        if (_detailBox == null || _detailText == null)
        {
            return;
        }
        RectTransform boxRect = _detailBox.rectTransform;
        float fTextWidth = detailSize.x - detailPadding.x * 2f;

        // 상자가 쓸 수 있는 최대 높이: 감정 비용 글이 실제로 그려지는 윗선까지
        float fMaxHeight = 9999f;
        if (identifyCostText != null && identifyCostText.rectTransform.parent == boxRect.parent)
        {
            identifyCostText.ForceMeshUpdate();
            float fCostTop = identifyCostText.rectTransform.localPosition.y + identifyCostText.textBounds.max.y;
            float fBoxTop = boxRect.localPosition.y;
            fMaxHeight = fBoxTop - fCostTop - detailBottomGap;
        }

        // 원래 글자 크기로 먼저 재고, 넘치면 한 단계씩 줄임
        float fFont = detailFontSize;
        _detailText.fontSize = fFont;
        Vector2 preferred = _detailText.GetPreferredValues(_detailText.text, fTextWidth, 0f);
        while (preferred.y + detailPadding.y * 2f > fMaxHeight && fFont > 12f)
        {
            fFont = fFont - 1f;
            _detailText.fontSize = fFont;
            preferred = _detailText.GetPreferredValues(_detailText.text, fTextWidth, 0f);
        }

        float fHeight = Mathf.Max(detailSize.y, preferred.y + detailPadding.y * 2f);
        fHeight = Mathf.Min(fHeight, fMaxHeight);
        boxRect.sizeDelta = new Vector2(detailSize.x, fHeight);
    }

    private void OnIdentifyClicked()
    {
        if (listSelectedRelic.Count == 0)
        {
            dialogueText.text = "먼저 감정할 유물을 선택해주세요.";
            return;
        }

        if (listSelectedRelic[0].IsIdentified == true)
        {
            dialogueText.text = "이미 감정된 유물입니다.";
            return;
        }

        // 고른 유물 수만큼 비용 합산
        int nCost = identifyCost * listSelectedRelic.Count;
        if (PlayerStats.Instance.gold < nCost)
        {
            dialogueText.text = "달란이 부족합니다!";
            AudioManager.Instance?.PlaySFX(SFXClip.UIError);
            return;
        }

        PlayerStats.Instance.gold -= nCost;

        for (int i = 0; i < listSelectedRelic.Count; i++)
        {
            listSelectedRelic[i].Identify();
        }

        if (listSelectedRelic.Count == 1)
        {
            RelicData data = listSelectedRelic[0].RelicData;
            dialogueText.text = $"감정 완료! 이건 {data.itemName}이군요!\n{data.relicEffect}";
        }
        else
        {
            dialogueText.text = $"감정 완료! 유물 {listSelectedRelic.Count}개를 감정했어요.";
        }

        UpdateIdentificationUI();

        // 감정하기 소리는 UI 버튼 소리로 고정 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.UIButton);
    }
}
