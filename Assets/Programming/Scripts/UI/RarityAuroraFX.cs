/*
 * RarityAuroraFX.cs
 * 아이템이 차지하는 칸 배경(등급 색)에 오로라처럼 일렁이는 효과
 *  - 배경 색이 숨 쉬듯 진해졌다 옅어지고, 색이 살짝 무지갯빛으로 흔들림
 *  - 위에 부드러운 빛 띠 무늬가 천천히 흘러감 (홀로그램 느낌)
 *  - 창고, 인벤토리를 열면 시간이 멈추므로 멈춘 시간과 상관없이 움직임
 *  - RarityAuroraFX.Apply(배경 Image, 등급 색) 한 줄로 붙인다
 * 담당: 김보민 (12.09)
 */

using UnityEngine;
using UnityEngine.UI;

public class RarityAuroraFX : MonoBehaviour
{
    [Header("배경 진하기")]
    [SerializeField] private float alphaMin = 0.26f;   // 가장 옅을 때
    [SerializeField] private float alphaMax = 0.42f;   // 가장 진할 때

    [Header("색 흔들림")]
    [SerializeField] private float hueRange = 0.05f;   // 색상이 흔들리는 폭 (0~1)
    [SerializeField] private float speed = 1f;          // 전체 움직임 속도

    [Header("빛 띠")]
    [SerializeField] private float bandAlpha = 0.35f;   // 빛 띠 진하기
    [SerializeField] private float bandTile = 90f;      // 빛 띠 무늬 한 칸 크기 (픽셀)

    private const int TEX_SIZE = 128;
    private const float CONTRAST_LUMA_LINE = 0.5f;   // 이 밝기보다 밝은 바탕이면 검은 글자
    private const float DARK_TINT_BRIGHTNESS = 0.55f; // 물들이는 등급 색 밝기 (흰 글자용으로 어둡게)
    private const float DARK_TINT_AMOUNT = 0.7f;      // 바탕에 등급 색이 섞이는 정도
    private const float TEXT_OUTLINE_WIDTH = 0.15f;   // 흰 글자 테두리 두께
    private const float SHAPED_BAND_ALPHA = 0.18f;    // 버튼 오로라 빛 띠 진하기 (기본 0.35 의 절반쯤)
    private const float ICON_BACKDROP_MIN = 0.35f;    // 아이콘 뒤 칸 가장 옅을 때
    private const float ICON_BACKDROP_MAX = 0.55f;    // 아이콘 뒤 칸 가장 진할 때
    private static Texture2D _bandTexture;   // 모든 칸이 같이 쓰는 빛 띠 무늬

    private Image _image;
    private RawImage _band;
    private Color _baseColor = Color.white;
    private float _fPhase = 0f;   // 칸마다 다르게 움직이도록 시작 위치를 다르게

    // 배경 Image 에 효과를 붙이고 기준 색을 정한다
    public static void Apply(Image _target, Color _rarityColor)
    {
        if (_target == null)
        {
            return;
        }
        RarityAuroraFX fx = _target.GetComponent<RarityAuroraFX>();
        if (fx == null)
        {
            fx = _target.gameObject.AddComponent<RarityAuroraFX>();
        }
        fx.SetColor(_rarityColor);
    }

    // 진하기 범위까지 정해서 붙이기 (장비칸 등급 배경용)
    public static void Apply(Image _target, Color _rarityColor, float _fAlphaMin, float _fAlphaMax)
    {
        if (_target == null)
        {
            return;
        }
        RarityAuroraFX fx = _target.GetComponent<RarityAuroraFX>();
        if (fx == null)
        {
            fx = _target.gameObject.AddComponent<RarityAuroraFX>();
        }
        fx.alphaMin = _fAlphaMin;
        fx.alphaMax = _fAlphaMax;
        fx.SetColor(_rarityColor);
    }

    // 버튼이나 카드 그림 모양에 딱 맞는 오로라 겹을 만들고 색을 정한다 (김보민 12.14)
    // _aura 가 null 이면 새로 만들어 돌려주고, 있으면 색만 바꾼다. 아이콘과 글자보다 아래에 깔림
    public static Image ApplyShaped(Image _card, Image _aura, Color _color, float _fAlphaMin, float _fAlphaMax)
    {
        if (_card == null)
        {
            return _aura;
        }
        if (_aura == null)
        {
            GameObject objAura = new GameObject("RarityAura", typeof(RectTransform));
            objAura.transform.SetParent(_card.transform, false);
            objAura.transform.SetAsFirstSibling();
            RectTransform trAura = objAura.GetComponent<RectTransform>();
            trAura.anchorMin = Vector2.zero;
            trAura.anchorMax = Vector2.one;
            trAura.offsetMin = Vector2.zero;
            trAura.offsetMax = Vector2.zero;
            _aura = objAura.AddComponent<Image>();
            _aura.raycastTarget = false;
            // 카드 그림과 같은 모양으로 그려서 테두리 밖으로 넘치지 않게
            _aura.sprite = _card.sprite;
            _aura.type = _card.type;
            _aura.pixelsPerUnitMultiplier = _card.pixelsPerUnitMultiplier;
            _aura.preserveAspect = _card.preserveAspect;
            // 빛 띠도 카드 모양 안에서만 보이게 자름
            Mask maskAura = objAura.AddComponent<Mask>();
            maskAura.showMaskGraphic = true;
            // 줄 안에 가로 정렬이 있어도 글자 자리를 밀지 않게 정렬에서 빼냄
            LayoutElement layoutAura = objAura.AddComponent<LayoutElement>();
            layoutAura.ignoreLayout = true;
        }
        Apply(_aura, _color, _fAlphaMin, _fAlphaMax);
        // 버튼 위 빛 띠는 칸보다 은은하게 (12.14)
        RarityAuroraFX fx = _aura.GetComponent<RarityAuroraFX>();
        if (fx != null)
        {
            fx.bandAlpha = SHAPED_BAND_ALPHA;
        }
        return _aura;
    }

    // 카드나 버튼 바탕을 어두운 등급 색으로 물들인 색 (흰 글자가 잘 읽히게, 12.14)
    public static Color GetDarkTint(Color _orig, Color _color)
    {
        Color tint = Color.Lerp(_orig, _color * DARK_TINT_BRIGHTNESS, DARK_TINT_AMOUNT);
        tint.a = _orig.a;
        return tint;
    }

    // 흰 글자에 얇은 어두운 테두리를 둘러 어느 바탕에서도 읽히게 (12.14)
    public static void SetWhiteText(TMPro.TMP_Text _text)
    {
        if (_text == null)
        {
            return;
        }
        _text.color = Color.white;
        _text.outlineWidth = TEXT_OUTLINE_WIDTH;
        _text.outlineColor = new Color32(20, 16, 12, 255);
    }

    // 아이콘 바로 뒤에 등급 색 오로라 칸을 깔거나 숨긴다 (가운데 큰 아이콘 칸용, 12.14)
    // _backdrop 이 null 이면 새로 만들어 돌려준다. 아이콘보다 _fPadding 만큼 크게
    public static Image SetIconBackdrop(Image _icon, Image _backdrop, Color _color, bool _bShow, float _fPadding)
    {
        if (_icon == null)
        {
            return _backdrop;
        }
        if (_backdrop == null)
        {
            GameObject objBack = new GameObject("RarityBackdrop", typeof(RectTransform));
            objBack.transform.SetParent(_icon.transform.parent, false);
            objBack.transform.SetSiblingIndex(_icon.transform.GetSiblingIndex());
            RectTransform trIcon = _icon.rectTransform;
            RectTransform trBack = objBack.GetComponent<RectTransform>();
            trBack.anchorMin = trIcon.anchorMin;
            trBack.anchorMax = trIcon.anchorMax;
            trBack.pivot = trIcon.pivot;
            trBack.anchoredPosition = trIcon.anchoredPosition;
            trBack.sizeDelta = trIcon.sizeDelta + new Vector2(_fPadding * 2f, _fPadding * 2f);
            trBack.localRotation = trIcon.localRotation;
            trBack.localScale = trIcon.localScale;
            _backdrop = objBack.AddComponent<Image>();
            _backdrop.raycastTarget = false;
            LayoutElement layoutBack = objBack.AddComponent<LayoutElement>();
            layoutBack.ignoreLayout = true;
        }
        _backdrop.gameObject.SetActive(_bShow);
        if (_bShow == true)
        {
            Apply(_backdrop, _color, ICON_BACKDROP_MIN, ICON_BACKDROP_MAX);
        }
        return _backdrop;
    }

    // 바탕 색 밝기에 따라 읽기 좋은 글자 색 (밝으면 검정, 어두우면 흰색, 12.14)
    public static Color GetContrastTextColor(Color _background)
    {
        float fLuma = 0.2126f * _background.r + 0.7152f * _background.g + 0.0722f * _background.b;
        if (fLuma > CONTRAST_LUMA_LINE)
        {
            return new Color(0.08f, 0.06f, 0.05f, 1f);
        }
        return Color.white;
    }

    // 기준 색 변경 (등급이 바뀌었을 때)
    public void SetColor(Color _rarityColor)
    {
        _baseColor = _rarityColor;
        _baseColor.a = 1f;
        Setup();
        Tick();
    }

    private void Awake()
    {
        _fPhase = Random.Range(0f, 100f);
    }

    private void Update()
    {
        Tick();
    }

    // 빛 띠 자식 만들기 (한 번만)
    private void Setup()
    {
        if (_image == null)
        {
            _image = GetComponent<Image>();
        }
        if (_band != null)
        {
            return;
        }

        GameObject bandObj = new GameObject("AuroraBand", typeof(RectTransform));
        bandObj.transform.SetParent(transform, false);
        RectTransform rect = bandObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _band = bandObj.AddComponent<RawImage>();
        _band.raycastTarget = false;
        _band.texture = GetBandTexture();
    }

    // 매 프레임 색과 무늬 움직이기
    private void Tick()
    {
        if (_image == null)
        {
            return;
        }

        float fTime = Time.unscaledTime * speed + _fPhase;

        // 배경: 숨 쉬듯 진하기 변화 + 색상 살짝 흔들림
        float fBreath = 0.5f + 0.5f * Mathf.Sin(fTime * 1.6f);
        float fWave = Mathf.Sin(fTime * 0.9f) * 0.6f + Mathf.Sin(fTime * 2.3f + 1.7f) * 0.4f;

        float fHue = 0f;
        float fSat = 0f;
        float fVal = 0f;
        Color.RGBToHSV(_baseColor, out fHue, out fSat, out fVal);
        fHue = Mathf.Repeat(fHue + fWave * hueRange, 1f);
        Color col = Color.HSVToRGB(fHue, fSat, fVal);
        col.a = Mathf.Lerp(alphaMin, alphaMax, fBreath);
        _image.color = col;

        if (_band == null)
        {
            return;
        }

        // 배경이 꺼져 있으면 빛 띠도 숨김 (빈 장비칸 등)
        if (_band.enabled != _image.enabled)
        {
            _band.enabled = _image.enabled;
        }

        // 빛 띠: 기준 색보다 밝게, 천천히 비스듬히 흘러감
        Color bandCol = Color.Lerp(col, Color.white, 0.45f);
        bandCol.a = bandAlpha * (0.6f + 0.4f * Mathf.Sin(fTime * 1.1f + 0.8f));
        _band.color = bandCol;

        Rect area = _image.rectTransform.rect;
        float fTileW = Mathf.Max(area.width, 1f) / bandTile;
        float fTileH = Mathf.Max(area.height, 1f) / bandTile;
        float fScrollX = fTime * 0.12f;
        float fScrollY = fTime * 0.05f + Mathf.Sin(fTime * 0.7f) * 0.08f;
        _band.uvRect = new Rect(fScrollX, fScrollY, fTileW, fTileH);
    }

    // 부드럽게 굽이치는 빛 띠 무늬 (반복 가능한 타일)
    private static Texture2D GetBandTexture()
    {
        if (_bandTexture != null)
        {
            return _bandTexture;
        }

        _bandTexture = new Texture2D(TEX_SIZE, TEX_SIZE, TextureFormat.RGBA32, false);
        _bandTexture.wrapMode = TextureWrapMode.Repeat;
        _bandTexture.filterMode = FilterMode.Bilinear;
        _bandTexture.name = "AuroraBandTex";

        Color[] pixels = new Color[TEX_SIZE * TEX_SIZE];
        float fTau = Mathf.PI * 2f;
        for (int y = 0; y < TEX_SIZE; y++)
        {
            for (int x = 0; x < TEX_SIZE; x++)
            {
                float u = (float)x / TEX_SIZE;
                float v = (float)y / TEX_SIZE;

                // 비스듬한 띠를 물결처럼 굽힘 (모두 정수 배 주기라 이음새 없음)
                float fBend = Mathf.Sin(v * fTau * 2f) * 0.08f + Mathf.Sin(u * fTau) * 0.05f;
                float fBand1 = Mathf.Sin((u + v + fBend) * fTau * 2f);
                float fBand2 = Mathf.Sin((u * 2f - v + fBend * 1.5f) * fTau);
                float fValue = fBand1 * 0.65f + fBand2 * 0.35f;

                // 밝은 부분만 남겨 띠처럼 보이게
                float fAlpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, fValue));
                pixels[y * TEX_SIZE + x] = new Color(1f, 1f, 1f, fAlpha);
            }
        }
        _bandTexture.SetPixels(pixels);
        _bandTexture.Apply();
        return _bandTexture;
    }
}
