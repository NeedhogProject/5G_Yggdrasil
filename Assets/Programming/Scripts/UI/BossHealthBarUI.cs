// BossHealthBarUI.cs
// 보스 전용 체력바 (화면 상단). 보스 구역에 들어가면 자동으로 뜬다.
//  - 처음에는 서브 머리 2개(왼쪽, 오른쪽) 체력바만 나란히 표시
//  - 서브 머리 2개가 모두 죽으면 메인 머리(가운데, 니드호그) 체력바 하나로 바뀜
//  - 메인 머리까지 죽으면 사라짐
//  - 씬에 따로 배치하지 않아도 게임 시작 시 스스로 만들어지고, 씬의 BossHead 를 찾아 체력을 읽는다
//  - 맞으면 흰 잔상이 천천히 따라 줄어듦
// 담당: 김보민 (12.09 자동 생성 방식으로 다시 만듦)

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthBarUI : MonoBehaviour
{
    public static BossHealthBarUI Instance { get; private set; }

    [Header("표시 조건")]
    [Tooltip("플레이어가 메인 머리에서 이 거리 안에 있으면 체력바 표시")]
    [SerializeField] private float showRange = 45f;

    [Header("이름")]
    [SerializeField] private string leftName = "니드호그의 왼쪽 머리";
    [SerializeField] private string rightName = "니드호그의 오른쪽 머리";
    [SerializeField] private string mainName = "니드호그";

    [Header("크기, 위치")]
    [SerializeField] private float topMargin = 40f;           // 화면 위에서 떨어진 거리
    [SerializeField] private float subBarWidth = 380f;        // 서브 머리 바 가로
    [SerializeField] private float subBarGap = 60f;           // 서브 바 두 개 사이
    [SerializeField] private float mainBarWidth = 760f;       // 메인 바 가로
    [SerializeField] private float barHeight = 22f;           // 바 세로
    [SerializeField] private float nameFontSize = 22f;        // 이름 글자
    [SerializeField] private float hpFontSize = 15f;          // 체력 숫자 글자

    [Header("색")]
    [SerializeField] private Color fillColor = new Color(0.78f, 0.12f, 0.12f, 1f);
    [SerializeField] private Color mainFillColor = new Color(0.62f, 0.08f, 0.32f, 1f);
    [SerializeField] private Color chipColor = new Color(1f, 0.95f, 0.85f, 0.85f);
    [SerializeField] private Color backColor = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] private Color frameColor = new Color(0.75f, 0.62f, 0.38f, 1f);
    [SerializeField] private float chipSpeed = 0.6f;          // 흰 잔상이 줄어드는 속도 (비율/초)

    // 바 하나 구성
    private class Bar
    {
        public RectTransform root;
        public Image fill;
        public Image chip;
        public TMP_Text nameText;
        public TMP_Text hpText;
        public float shown = 1f;    // 흰 잔상 비율
    }

    private Canvas _canvas;
    private Bar _leftBar;
    private Bar _rightBar;
    private Bar _mainBar;

    private BossHead _leftHead;
    private BossHead _rightHead;
    private BossHead _centerHead;
    private float _fNextSearchTime = 0f;

    // 미리보기 (보스 없이 모양만 확인, 0 끄기, 1 서브 바, 2 메인 바)
    private int _nPreview = 0;
    private float _fPreviewLeft = 1f;
    private float _fPreviewRight = 1f;
    private float _fPreviewMain = 1f;
    private float _fNextPreviewHit = 0f;

    // 게임 시작 시 스스로 하나 만들어 둠 (씬 배치 불필요)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateSelf()
    {
        if (Instance != null)
        {
            return;
        }
        GameObject obj = new GameObject("BossHealthBarUI");
        DontDestroyOnLoad(obj);
        obj.AddComponent<BossHealthBarUI>();
    }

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

    // 미리보기 켜기, 끄기 (테스트 메뉴에서 호출)
    public static void SetPreview(int _nMode)
    {
        if (Instance == null)
        {
            return;
        }
        Instance._nPreview = _nMode;
        Instance._fPreviewLeft = 1f;
        Instance._fPreviewRight = 1f;
        Instance._fPreviewMain = 1f;
        Instance._fNextPreviewHit = Time.unscaledTime + 0.8f;
    }

    // 가짜 체력으로 바를 보여 주고, 1초마다 맞은 것처럼 깎음 (흰 잔상 확인용)
    private void UpdatePreview()
    {
        EnsureUI();
        SetVisible(true);

        bool bSub = _nPreview == 1;
        _leftBar.root.gameObject.SetActive(bSub == true);
        _rightBar.root.gameObject.SetActive(bSub == true);
        _mainBar.root.gameObject.SetActive(bSub == false);

        if (Time.unscaledTime >= _fNextPreviewHit)
        {
            _fNextPreviewHit = Time.unscaledTime + 1f;
            _fPreviewLeft = _fPreviewLeft <= 0.15f ? 1f : _fPreviewLeft - 0.12f;
            _fPreviewRight = _fPreviewRight <= 0.15f ? 1f : _fPreviewRight - 0.07f;
            _fPreviewMain = _fPreviewMain <= 0.15f ? 1f : _fPreviewMain - 0.09f;
        }

        if (bSub == true)
        {
            ApplyValues(_leftBar, _fPreviewLeft * 1500f, 1500f);
            ApplyValues(_rightBar, _fPreviewRight * 1500f, 1500f);
        }
        else
        {
            ApplyValues(_mainBar, _fPreviewMain * 1200f, 1200f);
        }
    }

    private void Update()
    {
        if (_nPreview != 0)
        {
            UpdatePreview();
            return;
        }

        FindHeadsIfNeeded();

        bool bShow = ShouldShow();
        if (bShow == false)
        {
            SetVisible(false);
            return;
        }

        EnsureUI();
        SetVisible(true);

        bool bSubAlive = IsAlive(_leftHead) == true || IsAlive(_rightHead) == true;

        // 서브 머리가 하나라도 살아 있으면 서브 바 2개, 둘 다 죽으면 메인 바
        _leftBar.root.gameObject.SetActive(bSubAlive == true);
        _rightBar.root.gameObject.SetActive(bSubAlive == true);
        _mainBar.root.gameObject.SetActive(bSubAlive == false);

        if (bSubAlive == true)
        {
            UpdateBar(_leftBar, _leftHead);
            UpdateBar(_rightBar, _rightHead);
        }
        else
        {
            UpdateBar(_mainBar, _centerHead);
        }
    }

    // 씬의 보스 머리 3개 찾기 (1초에 한 번만, 씬이 바뀌면 다시)
    private void FindHeadsIfNeeded()
    {
        if (_centerHead != null)
        {
            return;
        }
        if (Time.unscaledTime < _fNextSearchTime)
        {
            return;
        }
        _fNextSearchTime = Time.unscaledTime + 1f;

        _leftHead = null;
        _rightHead = null;
        BossHead[] heads = FindObjectsByType<BossHead>(FindObjectsSortMode.None);
        for (int i = 0; i < heads.Length; i++)
        {
            if (heads[i].Role == BossHead.HeadRole.Left)
            {
                _leftHead = heads[i];
            }
            else if (heads[i].Role == BossHead.HeadRole.Right)
            {
                _rightHead = heads[i];
            }
            else if (heads[i].Role == BossHead.HeadRole.Center)
            {
                _centerHead = heads[i];
            }
        }
    }

    // 보스가 있고, 메인 머리가 살아 있고, 플레이어가 가까이 있을 때만
    private bool ShouldShow()
    {
        if (_centerHead == null || _centerHead.IsDead == true)
        {
            return false;
        }
        if (PlayerController.Instance == null)
        {
            return false;
        }
        Vector3 vGap = PlayerController.Instance.transform.position - _centerHead.transform.position;
        vGap.y = 0f;
        return vGap.magnitude <= showRange;
    }

    private static bool IsAlive(BossHead _head)
    {
        return _head != null && _head.IsDead == false && _head.Health > 0f;
    }

    // 머리 체력으로 바 갱신
    private void UpdateBar(Bar _bar, BossHead _head)
    {
        float fHealth = 0f;
        float fMax = 0f;
        if (_head != null)
        {
            fHealth = Mathf.Max(0f, _head.Health);
            fMax = _head.MaxHealth;
        }
        ApplyValues(_bar, fHealth, fMax);
    }

    // 체력 비율, 흰 잔상, 숫자 갱신
    private void ApplyValues(Bar _bar, float fHealth, float fMax)
    {
        float fRatio = 0f;
        if (fMax > 0f)
        {
            fRatio = Mathf.Clamp01(fHealth / fMax);
        }

        _bar.fill.fillAmount = fRatio;

        // 흰 잔상: 늘어날 때는 바로 맞추고, 줄어들 때는 천천히 따라감
        if (_bar.shown < fRatio)
        {
            _bar.shown = fRatio;
        }
        else
        {
            _bar.shown = Mathf.MoveTowards(_bar.shown, fRatio, chipSpeed * Time.unscaledDeltaTime);
        }
        _bar.chip.fillAmount = _bar.shown;

        _bar.hpText.text = Mathf.CeilToInt(fHealth) + " / " + Mathf.CeilToInt(fMax);
    }

    private void SetVisible(bool _bVisible)
    {
        if (_canvas == null)
        {
            return;
        }
        if (_canvas.gameObject.activeSelf != _bVisible)
        {
            _canvas.gameObject.SetActive(_bVisible);
        }
    }

    // 체력바 UI 를 한 번만 만든다
    private void EnsureUI()
    {
        if (_canvas != null)
        {
            return;
        }

        GameObject canvasObj = new GameObject("BossHealthBarCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        _canvas = canvasObj.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 15;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        TMP_FontAsset font = FindGameFont();
        float fSubOffset = (subBarWidth + subBarGap) * 0.5f;
        _leftBar = CreateBar(canvasObj.transform, leftName, subBarWidth, -fSubOffset, fillColor, font);
        _rightBar = CreateBar(canvasObj.transform, rightName, subBarWidth, fSubOffset, fillColor, font);
        _mainBar = CreateBar(canvasObj.transform, mainName, mainBarWidth, 0f, mainFillColor, font);
    }

    // 이름 + 테두리 + 바탕 + 흰 잔상 + 체력 + 숫자
    private Bar CreateBar(Transform _parent, string _sName, float _fWidth, float _fX, Color _fill, TMP_FontAsset _font)
    {
        Bar bar = new Bar();

        GameObject rootObj = new GameObject("Bar_" + _sName, typeof(RectTransform));
        rootObj.transform.SetParent(_parent, false);
        RectTransform root = rootObj.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(_fWidth, barHeight + nameFontSize + 10f);
        root.anchoredPosition = new Vector2(_fX, -topMargin);
        bar.root = root;

        // 이름
        bar.nameText = CreateText(root, "Name", _sName, nameFontSize, _font, TextAlignmentOptions.Bottom);
        RectTransform nameRect = bar.nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.sizeDelta = new Vector2(0f, nameFontSize + 6f);
        nameRect.anchoredPosition = Vector2.zero;
        bar.nameText.color = new Color(0.95f, 0.88f, 0.75f, 1f);

        // 테두리 (바보다 조금 큼)
        Image frame = CreateImage(root, "Frame", frameColor);
        RectTransform frameRect = frame.rectTransform;
        frameRect.anchorMin = new Vector2(0f, 0f);
        frameRect.anchorMax = new Vector2(1f, 0f);
        frameRect.pivot = new Vector2(0.5f, 0f);
        frameRect.sizeDelta = new Vector2(4f, barHeight + 4f);
        frameRect.anchoredPosition = new Vector2(0f, -2f);

        // 바탕
        Image back = CreateImage(root, "Back", backColor);
        RectTransform backRect = back.rectTransform;
        backRect.anchorMin = new Vector2(0f, 0f);
        backRect.anchorMax = new Vector2(1f, 0f);
        backRect.pivot = new Vector2(0.5f, 0f);
        backRect.sizeDelta = new Vector2(0f, barHeight);
        backRect.anchoredPosition = Vector2.zero;

        bar.chip = CreateFilled(backRect, "Chip", chipColor);
        bar.fill = CreateFilled(backRect, "Fill", _fill);

        // 숫자 (바 안 가운데)
        bar.hpText = CreateText(backRect, "HP", "", hpFontSize, _font, TextAlignmentOptions.Center);
        RectTransform hpRect = bar.hpText.rectTransform;
        hpRect.anchorMin = Vector2.zero;
        hpRect.anchorMax = Vector2.one;
        hpRect.offsetMin = Vector2.zero;
        hpRect.offsetMax = Vector2.zero;
        bar.hpText.color = Color.white;

        return bar;
    }

    private Image CreateImage(Transform _parent, string _sName, Color _color)
    {
        GameObject obj = new GameObject(_sName, typeof(RectTransform));
        obj.transform.SetParent(_parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = _color;
        image.raycastTarget = false;
        return image;
    }

    // 왼쪽부터 채워지는 바 (스프라이트 없이 Filled 를 쓰려고 흰 텍스처를 넣음)
    private Image CreateFilled(Transform _parent, string _sName, Color _color)
    {
        Image image = CreateImage(_parent, _sName, _color);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = 0;
        image.fillAmount = 1f;
        return image;
    }

    private TMP_Text CreateText(Transform _parent, string _sName, string _sText, float _fSize, TMP_FontAsset _font, TextAlignmentOptions _align)
    {
        GameObject obj = new GameObject(_sName, typeof(RectTransform));
        obj.transform.SetParent(_parent, false);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        if (_font != null)
        {
            text.font = _font;
        }
        text.text = _sText;
        text.fontSize = _fSize;
        text.alignment = _align;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // 을유1945 글꼴 사용, 못 찾으면 한글이 들어 있는 다른 글꼴 (없으면 네모로 나옴)
    private const string FONT_NAME = "Eulyoo1945-Regular SDF";   // 을유1945 글꼴 (Assets/Programming/UI/Fonts)

    private TMP_FontAsset FindGameFont()
    {
        // 0) 을유1945 글꼴을 이름으로 먼저 찾음
        TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < loaded.Length; i++)
        {
            if (loaded[i] != null && loaded[i].name == FONT_NAME)
            {
                return loaded[i];
            }
        }

        // 1) 씬의 다른 글자들이 쓰는 글꼴 중 한글이 있는 것
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null && HasKorean(texts[i].font) == true)
            {
                return texts[i].font;
            }
        }

        // 2) 불러와 있는 모든 글꼴 중 한글이 있는 것
        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < fonts.Length; i++)
        {
            if (HasKorean(fonts[i]) == true)
            {
                return fonts[i];
            }
        }
        return null;
    }

    // 이름에 쓰는 한글 글자가 글꼴에 있는지
    private static bool HasKorean(TMP_FontAsset _font)
    {
        if (_font == null)
        {
            return false;
        }
        string sCheck = "니드호그머리";
        for (int i = 0; i < sCheck.Length; i++)
        {
            if (_font.HasCharacter(sCheck[i], true, true) == false)
            {
                return false;
            }
        }
        return true;
    }
}
