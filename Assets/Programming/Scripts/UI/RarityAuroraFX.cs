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
