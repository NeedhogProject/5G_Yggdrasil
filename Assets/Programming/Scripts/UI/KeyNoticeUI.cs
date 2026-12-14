/*
 * KeyNoticeUI.cs
 * 열쇠 획득, 열쇠 부족 같은 안내를 화면 위쪽 가운데에 카드로 띄운다 (PartyKeyRing 임시 OnGUI 대체)
 * 멀티 안내(층 이동, 관전, 전원 사망)도 같은 카드로 띄운다 (NetworkPlayerAvatar 임시 OnGUI 대체)
 * 같은 문구가 계속 들어오면(관전 중처럼 매 프레임) 다시 나타나지 않고 표시 시간만 늘린다
 * 어두운 바탕 + 금색 테두리, 왼쪽 열쇠 아이콘, 위 작은 제목, 아래 큰 글자. 내려오며 나타났다가 서서히 사라짐
 * 문구가 길면 카드 크기에 맞게 글자 크기를 자동으로 줄인다 (12.14)
 * 게임 시작 때 스스로 만들어지고 씬이 바뀌어도 유지된다 (씬에 배치할 필요 없음)
 * 담당: 김보민
 */

using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KeyNoticeUI : MonoBehaviour
{
    private const string KEY_PREFIX = "[열쇠 획득] ";
    private const string FONT_NAME = "Eulyoo1945-Regular SDF";
    private const float CARD_WIDTH = 560f;
    private const float CARD_HEIGHT = 96f;
    private const float CARD_TOP = 120f;        // 화면 위에서 떨어진 거리
    private const float SLIDE = 24f;            // 나타날 때 내려오는 거리
    private const float FADE_IN = 0.25f;
    private const float AUTO_SIZE_MIN_RATIO = 0.5f;   // 긴 문구일 때 글자가 줄어드는 최소 비율 (12.14)
    private const float HOLD = 2.6f;
    private const float FADE_OUT = 0.45f;

    private static readonly Color BACK_COLOR = new Color(0.07f, 0.06f, 0.05f, 0.92f);
    private static readonly Color GOLD = new Color(0.86f, 0.70f, 0.38f, 1f);

    private static KeyNoticeUI s_instance;

    private CanvasGroup _group;
    private RectTransform _card;
    private Image _icon;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _message;
    private Coroutine _routine;
    private string _sShowing = "";        // 지금 떠 있는 원래 문구
    private float _fHoldUntil = 0f;       // 이 시각까지 유지 (실제 시간)

    // 게임 시작 때 한 번 생성
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (s_instance != null)
        {
            return;
        }
        GameObject obj = new GameObject("KeyNoticeUI");
        DontDestroyOnLoad(obj);
        s_instance = obj.AddComponent<KeyNoticeUI>();
    }

    private void Awake()
    {
        BuildUI();
        PartyKeyRing.OnNotice += Show;
        NetworkPlayerAvatar.OnNotice += ShowTimed;
    }

    private void OnDestroy()
    {
        PartyKeyRing.OnNotice -= Show;
        NetworkPlayerAvatar.OnNotice -= ShowTimed;
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    // 열쇠 안내 (기본 유지 시간)
    private void Show(string text)
    {
        ShowTimed(text, HOLD);
    }

    // 안내 문구 받기 (duration 초 동안 유지)
    private void ShowTimed(string text, float duration)
    {
        // 빌드에서 카드가 안 보이는 원인 확인용 기록 (12.08)
        Debug.Log("[KeyNoticeUI] 표시 요청: " + text + " / 켜짐=" + gameObject.activeInHierarchy + " / 화면=" + Screen.width + "x" + Screen.height);

        float holdUntil = Time.unscaledTime + Mathf.Max(duration, 0.1f);

        // 새 안내가 뜰 때 강화 성공 소리 (같은 문구 연장일 때는 안 냄, 12.09)
        if (_routine == null || text != _sShowing)
        {
            AudioManager.Instance?.PlaySFX(SFXClip.EnhanceSuccess);
        }

        // 같은 문구가 이미 떠 있으면 다시 나타나지 않고 유지 시간만 늘림
        if (_routine != null && text == _sShowing)
        {
            if (holdUntil > _fHoldUntil)
            {
                _fHoldUntil = holdUntil;
            }
            return;
        }
        _sShowing = text;
        _fHoldUntil = holdUntil;

        ApplyFont();

        string title = "알림";
        string message = text;
        Sprite icon = null;

        if (text.StartsWith(KEY_PREFIX) == true)
        {
            string keyId = text.Substring(KEY_PREFIX.Length);
            title = "열쇠 획득";
            message = GetKeyName(keyId);
            icon = GetKeyIcon(keyId);
        }
        else if (text.Contains("필요") == true)
        {
            title = "열쇠가 필요해요";
        }
        else if (text.Contains(" - ") == true)
        {
            // 멀티 안내: "관전 중 - 파티가 마을로 ..." 를 제목과 본문으로 나눔
            int split = text.IndexOf(" - ");
            title = text.Substring(0, split);
            message = text.Substring(split + 3);
        }
        else if (text.Contains("이동합니다") == true)
        {
            title = "파티 이동";
        }

        _title.text = title;
        _message.text = message;

        bool hasIcon = icon != null;
        _icon.gameObject.SetActive(hasIcon);
        _icon.sprite = icon;
        float textLeft = hasIcon == true ? 104f : 28f;
        _title.rectTransform.offsetMin = new Vector2(textLeft, _title.rectTransform.offsetMin.y);
        _message.rectTransform.offsetMin = new Vector2(textLeft, _message.rectTransform.offsetMin.y);

        if (_routine != null)
        {
            StopCoroutine(_routine);
        }
        _routine = StartCoroutine(PlayRoutine());
    }

    // 열쇠 이름: 지금 층 열쇠 데이터에서 찾고, 없으면 "1층 동쪽 줄기 열쇠" 로 풀어 씀
    private string GetKeyName(string keyId)
    {
        FloorKeyData key = FindKey(keyId);
        if (key != null && string.IsNullOrEmpty(key.itemName) == false && key.itemName != keyId)
        {
            return key.itemName;
        }

        Match match = Regex.Match(keyId, "FloorKey_(North|South|East|West)_Floor_(\\d+)");
        if (match.Success == false)
        {
            return keyId;
        }
        string direction = "북쪽";
        if (match.Groups[1].Value == "South")
        {
            direction = "남쪽";
        }
        else if (match.Groups[1].Value == "East")
        {
            direction = "동쪽";
        }
        else if (match.Groups[1].Value == "West")
        {
            direction = "서쪽";
        }
        return match.Groups[2].Value + "층 " + direction + " 줄기 열쇠";
    }

    private Sprite GetKeyIcon(string keyId)
    {
        FloorKeyData key = FindKey(keyId);
        if (key == null)
        {
            return null;
        }
        return key.itemIcon;
    }

    private FloorKeyData FindKey(string keyId)
    {
        if (StemManager.Instance == null)
        {
            return null;
        }
        foreach (FloorKeyData key in StemManager.Instance.FloorKeys)
        {
            if (key != null && key.name == keyId)
            {
                return key;
            }
        }
        return null;
    }

    // 위에서 살짝 내려오며 나타남, 잠시 유지, 서서히 사라짐
    private IEnumerator PlayRoutine()
    {
        float elapsed = 0f;
        while (elapsed < FADE_IN)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / FADE_IN);
            float eased = 1f - (1f - t) * (1f - t);
            _group.alpha = eased;
            _card.anchoredPosition = new Vector2(0f, -CARD_TOP + SLIDE * (1f - eased));
            yield return null;
        }
        _group.alpha = 1f;
        _card.anchoredPosition = new Vector2(0f, -CARD_TOP);

        // 유지 시간은 같은 문구가 다시 오면 늘어날 수 있어 매 프레임 확인
        while (Time.unscaledTime < _fHoldUntil)
        {
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < FADE_OUT)
        {
            elapsed += Time.unscaledDeltaTime;
            _group.alpha = 1f - Mathf.Clamp01(elapsed / FADE_OUT);
            yield return null;
        }
        _group.alpha = 0f;
        _routine = null;
        _sShowing = "";
    }

    // 캔버스, 카드, 아이콘, 글자 생성
    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;   // 다른 UI 위, 페이드(999)와 로딩(1000) 아래

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        // 카드 바탕 (금색 테두리)
        GameObject objCard = new GameObject("Card");
        objCard.transform.SetParent(transform, false);
        Image back = objCard.AddComponent<Image>();
        back.color = BACK_COLOR;
        back.raycastTarget = false;
        Outline outline = objCard.AddComponent<Outline>();
        outline.effectColor = GOLD;
        outline.effectDistance = new Vector2(2f, -2f);
        _card = back.rectTransform;
        _card.anchorMin = new Vector2(0.5f, 1f);
        _card.anchorMax = new Vector2(0.5f, 1f);
        _card.pivot = new Vector2(0.5f, 1f);
        _card.sizeDelta = new Vector2(CARD_WIDTH, CARD_HEIGHT);
        _card.anchoredPosition = new Vector2(0f, -CARD_TOP);

        // 안쪽 얇은 금색 선 (아래쪽 장식)
        GameObject objLine = new GameObject("Accent");
        objLine.transform.SetParent(objCard.transform, false);
        Image line = objLine.AddComponent<Image>();
        line.color = new Color(GOLD.r, GOLD.g, GOLD.b, 0.5f);
        line.raycastTarget = false;
        RectTransform trLine = line.rectTransform;
        trLine.anchorMin = new Vector2(0f, 0f);
        trLine.anchorMax = new Vector2(1f, 0f);
        trLine.pivot = new Vector2(0.5f, 0f);
        trLine.offsetMin = new Vector2(12f, 8f);
        trLine.offsetMax = new Vector2(-12f, 10f);

        // 아이콘
        GameObject objIcon = new GameObject("Icon");
        objIcon.transform.SetParent(objCard.transform, false);
        _icon = objIcon.AddComponent<Image>();
        _icon.preserveAspect = true;
        _icon.raycastTarget = false;
        RectTransform trIcon = _icon.rectTransform;
        trIcon.anchorMin = new Vector2(0f, 0.5f);
        trIcon.anchorMax = new Vector2(0f, 0.5f);
        trIcon.pivot = new Vector2(0f, 0.5f);
        trIcon.anchoredPosition = new Vector2(24f, 0f);
        trIcon.sizeDelta = new Vector2(64f, 64f);

        // 제목 (작은 금색)
        _title = CreateText(objCard.transform, "Title", 20f, GOLD);
        RectTransform trTitle = _title.rectTransform;
        trTitle.anchorMin = new Vector2(0f, 0.5f);
        trTitle.anchorMax = new Vector2(1f, 1f);
        trTitle.offsetMin = new Vector2(104f, 4f);
        trTitle.offsetMax = new Vector2(-24f, -10f);
        _title.alignment = TextAlignmentOptions.BottomLeft;

        // 본문 (큰 흰색)
        _message = CreateText(objCard.transform, "Message", 30f, Color.white);
        RectTransform trMessage = _message.rectTransform;
        trMessage.anchorMin = new Vector2(0f, 0f);
        trMessage.anchorMax = new Vector2(1f, 0.5f);
        trMessage.offsetMin = new Vector2(104f, 14f);
        trMessage.offsetMax = new Vector2(-24f, 2f);
        _message.alignment = TextAlignmentOptions.TopLeft;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, float size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        // 긴 문구는 카드 크기에 맞게 글자를 줄여서 끝까지 보이게 (12.14)
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * AUTO_SIZE_MIN_RATIO;
        return text;
    }

    // 을유1945 글꼴 (Resources 밖이라 불러와진 글꼴 중 이름으로 찾음)
    private void ApplyFont()
    {
        if (_message.font != null && _message.font.name == FONT_NAME)
        {
            return;
        }
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < fonts.Length; i++)
        {
            if (fonts[i] != null && fonts[i].name == FONT_NAME)
            {
                _title.font = fonts[i];
                _message.font = fonts[i];
                return;
            }
        }
    }
}
