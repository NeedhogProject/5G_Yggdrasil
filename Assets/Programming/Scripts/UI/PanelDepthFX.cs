/*
 * PanelDepthFX.cs
 * 창(사망 화면, 확인창 등)에 깊이감 연출
 *  - 뒤 배경을 검붉게 어둡게 덮어 창이 떠 보이게 함
 *  - 창 아래쪽에 그림자 판을 깔아 바닥에서 떠 있는 느낌
 *  - 창이 페이드 인으로 서서히 나타남
 *  - 제목 글자(titleObjectName)에 번지는 빛 (비우면 생략, 글자는 움직이지 않음)
 *  - 버튼에 그림자
 * 사망 시 시간이 멈춰도 움직이도록 unscaled 시간 사용
 * GameOverPanel 루트에 부착, ConfirmDialogUI 는 코드에서 자동으로 붙임 (12.08)
 * 담당: 김보민
 */

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PanelDepthFX : MonoBehaviour
{
    [Header("뒤 배경 어둡게")]
    [SerializeField] private Color dimColor = new Color(0.06f, 0f, 0.02f, 0.7f);
    [SerializeField][Min(0.01f)] private float dimFadeTime = 0.5f;

    [Header("창 그림자")]
    [SerializeField] private Color panelShadowColor = new Color(0f, 0f, 0f, 0.65f);
    [SerializeField] private Vector2 panelShadowOffset = new Vector2(14f, -22f);

    [Header("창 등장 (페이드 인)")]
    [SerializeField][Min(0.01f)] private float fadeInTime = 0.4f;

    [Header("제목 글자 (비우면 빛남 없음)")]
    [SerializeField] private string titleObjectName = "DeathText";
    [SerializeField] private Color titleGlowColor = new Color(0.55f, 0f, 0f, 0.85f);
    [SerializeField][Range(0f, 1f)] private float titleGlowSoftness = 0.6f;

    [Header("버튼 그림자")]
    [SerializeField] private Color buttonShadowColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Vector2 buttonShadowOffset = new Vector2(4f, -6f);

    private const string DIM_NAME = "PanelDim";
    private const string SHADOW_NAME = "PanelShadow";

    private RectTransform _rect;
    private CanvasGroup _group;
    private Image _dim;
    private Image _panelShadow;
    private TMP_Text _title;
    private Vector3 _vBaseScale = Vector3.one;
    private Vector3 _vTitleBaseScale = Vector3.one;
    private bool _bReady = false;
    private Coroutine _routine;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _vBaseScale = transform.localScale;

        _group = GetComponent<CanvasGroup>();
        if (_group == null)
        {
            _group = gameObject.AddComponent<CanvasGroup>();
        }

        Transform trTitle = string.IsNullOrEmpty(titleObjectName) == true ? null : FindDeep(transform, titleObjectName);
        if (trTitle != null)
        {
            _title = trTitle.GetComponent<TMP_Text>();
            _vTitleBaseScale = trTitle.localScale;
        }

        AddButtonShadows();
        SetupTitleGlow();
    }

    private void OnEnable()
    {
        EnsureBackLayers();
        if (_dim != null)
        {
            _dim.gameObject.SetActive(true);
        }
        if (_panelShadow != null)
        {
            _panelShadow.gameObject.SetActive(true);
        }

        if (_routine != null)
        {
            StopCoroutine(_routine);
        }
        _routine = StartCoroutine(AppearRoutine());
    }

    private void OnDisable()
    {
        if (_dim != null)
        {
            _dim.gameObject.SetActive(false);
        }
        if (_panelShadow != null)
        {
            _panelShadow.gameObject.SetActive(false);
        }
        transform.localScale = _vBaseScale;
        if (_group != null)
        {
            _group.alpha = 1f;
        }
        if (_title != null)
        {
            _title.transform.localScale = _vTitleBaseScale;
        }
    }

    private void Update()
    {
        // 창이 움직이는 동안 그림자도 같이 따라감
        SyncPanelShadow();
        SyncSortOrder();
    }

    // 창이 자체 Canvas 로 앞에 그려지면(UIPopupLayer) 덮개와 그림자도 창 바로 아래 순서로 맞춤
    private void SyncSortOrder()
    {
        Canvas panelCanvas = GetComponent<Canvas>();
        if (panelCanvas == null || panelCanvas.overrideSorting == false)
        {
            return;
        }
        MatchOrder(_dim, panelCanvas.sortingOrder - 1, true);
        MatchOrder(_panelShadow, panelCanvas.sortingOrder - 1, false);
    }

    private static void MatchOrder(Image _img, int _nOrder, bool _bBlockClicks)
    {
        if (_img == null)
        {
            return;
        }
        Canvas c = _img.GetComponent<Canvas>();
        if (c == null)
        {
            c = _img.gameObject.AddComponent<Canvas>();
            if (_bBlockClicks == true)
            {
                _img.gameObject.AddComponent<GraphicRaycaster>();
            }
        }
        if (c.overrideSorting == false || c.sortingOrder != _nOrder)
        {
            c.overrideSorting = true;
            c.sortingOrder = _nOrder;
        }
    }

    // 뒤 배경 덮개와 창 그림자를 창 바로 뒤 형제로 만듦 (한 번만)
    private void EnsureBackLayers()
    {
        if (_bReady == true)
        {
            return;
        }
        Transform parent = transform.parent;
        if (parent == null)
        {
            return;
        }

        // 뒤 배경 덮개 (화면 전체)
        GameObject goDim = new GameObject(DIM_NAME, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        goDim.layer = gameObject.layer;
        RectTransform rtDim = goDim.GetComponent<RectTransform>();
        rtDim.SetParent(parent, false);
        rtDim.anchorMin = Vector2.zero;
        rtDim.anchorMax = Vector2.one;
        rtDim.offsetMin = new Vector2(-2000f, -2000f);
        rtDim.offsetMax = new Vector2(2000f, 2000f);
        _dim = goDim.GetComponent<Image>();
        _dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, 0f);
        // 위험: 덮개가 클릭을 막아야 뒤의 게임 UI 가 눌리지 않음
        _dim.raycastTarget = true;

        // 창 그림자 (창과 같은 그림을 검게, 아래로 비켜서)
        GameObject goShadow = new GameObject(SHADOW_NAME, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        goShadow.layer = gameObject.layer;
        RectTransform rtShadow = goShadow.GetComponent<RectTransform>();
        rtShadow.SetParent(parent, false);
        _panelShadow = goShadow.GetComponent<Image>();
        Image panelImage = GetComponent<Image>();
        if (panelImage != null)
        {
            _panelShadow.sprite = panelImage.sprite;
            _panelShadow.type = panelImage.type;
        }
        _panelShadow.color = panelShadowColor;
        _panelShadow.raycastTarget = false;

        // 순서: 덮개, 그림자, 창
        int nIndex = transform.GetSiblingIndex();
        rtDim.SetSiblingIndex(nIndex);
        rtShadow.SetSiblingIndex(nIndex + 1);
        transform.SetSiblingIndex(nIndex + 2);

        SyncPanelShadow();
        _bReady = true;
    }

    // 그림자를 창 위치, 크기, 배율에 맞춰 비켜 놓음
    private void SyncPanelShadow()
    {
        if (_panelShadow == null || _rect == null)
        {
            return;
        }
        RectTransform rtShadow = _panelShadow.rectTransform;
        rtShadow.anchorMin = _rect.anchorMin;
        rtShadow.anchorMax = _rect.anchorMax;
        rtShadow.pivot = _rect.pivot;
        rtShadow.sizeDelta = _rect.sizeDelta;
        rtShadow.anchoredPosition = _rect.anchoredPosition + panelShadowOffset;
        rtShadow.localScale = _rect.localScale;
        Color shadowColor = panelShadowColor;
        shadowColor.a = panelShadowColor.a * (_group != null ? _group.alpha : 1f);
        _panelShadow.color = shadowColor;
    }

    // 배경이 어두워지고 창이 페이드 인으로 나타남
    private IEnumerator AppearRoutine()
    {
        float fTime = 0f;
        float fTotal = Mathf.Max(dimFadeTime, fadeInTime);
        while (fTime < fTotal)
        {
            fTime += Time.unscaledDeltaTime;

            if (_dim != null)
            {
                float fDim = Mathf.Clamp01(fTime / dimFadeTime);
                _dim.color = new Color(dimColor.r, dimColor.g, dimColor.b, dimColor.a * fDim);
            }

            float fFade = Mathf.Clamp01(fTime / fadeInTime);
            if (_group != null)
            {
                _group.alpha = Mathf.SmoothStep(0f, 1f, fFade);
            }
            yield return null;
        }

        transform.localScale = _vBaseScale;
        if (_group != null)
        {
            _group.alpha = 1f;
        }
        if (_dim != null)
        {
            _dim.color = dimColor;
        }
        _routine = null;
    }

    // 코드에서 붙일 때 설정 (Awake 전에 호출해야 제목 설정이 반영됨)
    public void Configure(string _sTitleName, Color _dimColor)
    {
        titleObjectName = _sTitleName;
        dimColor = _dimColor;
    }

    // 제목 글자 뒤에 번지는 빛 (TMP 언더레이)
    private void SetupTitleGlow()
    {
        if (_title == null)
        {
            return;
        }
        Material mat = _title.fontMaterial;
        if (mat == null || mat.HasProperty(ShaderUtilities.ID_UnderlayColor) == false)
        {
            return;
        }
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, titleGlowColor);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.3f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, titleGlowSoftness);
        _title.UpdateMeshPadding();
    }

    // 버튼마다 그림자 (UI Shadow)
    private void AddButtonShadows()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Image img = buttons[i].GetComponent<Image>();
            if (img == null)
            {
                continue;
            }
            Shadow shadow = img.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = img.gameObject.AddComponent<Shadow>();
            }
            shadow.effectColor = buttonShadowColor;
            shadow.effectDistance = buttonShadowOffset;
        }
    }

    // 자식 중 이름으로 찾기 (깊이 상관없이)
    private static Transform FindDeep(Transform _parent, string _sName)
    {
        for (int i = 0; i < _parent.childCount; i++)
        {
            Transform child = _parent.GetChild(i);
            if (child.name == _sName)
            {
                return child;
            }
            Transform found = FindDeep(child, _sName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
}
