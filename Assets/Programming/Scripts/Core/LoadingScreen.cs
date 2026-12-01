/*
 * LoadingScreen.cs
 * 씬 전환 로딩 화면 - 그림으로 화면을 덮은 뒤 씬을 바꾸고, 새 씬이 준비되면 서서히 걷어낸다
 * 처음 쓸 때 스스로 만들어지고 씬이 바뀌어도 유지된다 (씬에 따로 배치할 필요 없음)
 * 그림 위치: Assets/Resources/UI/LoadingImage.png
 * GameManager.LoadScene 에서 ShowThen, HandleSceneLoaded 에서 Hide 를 부른다
 * 담당: 김보민
 */

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    private const string IMAGE_PATH = "UI/LoadingImage";
    private const string FONT_NAME = "Eulyoo1945-Regular SDF";   // Loading 글자 글꼴
    private const float FADE_IN_TIME = 0.15f;     // 덮는 시간
    private const float FADE_OUT_TIME = 0.2f;    // 걷어내는 시간
    private const float MIN_SHOW_TIME = 1.4f;    // 최소 표시 시간 (너무 빨리 사라져 깜빡이는 것 방지)

    private static LoadingScreen s_instance;

    private CanvasGroup _group;
    private TextMeshProUGUI _loadingText;
    private Coroutine _routine;
    private float _shownTime = 0f;
    private bool _bShowing = false;

    // 서서히 덮은 뒤 onCovered 실행 (다 덮인 상태에서 씬 로드)
    public static void ShowThen(System.Action onCovered)
    {
        LoadingScreen screen = GetOrCreate();
        screen.TryApplyFont();
        screen.StartShow(onCovered);
    }

    // 바로 덮기 (기다릴 수 없는 전환용)
    public static void ShowInstant()
    {
        LoadingScreen screen = GetOrCreate();
        screen.TryApplyFont();
        screen.StopRoutine();
        screen.SetCovered();
    }

    // 새 씬 준비 후 호출, 최소 표시 시간을 채운 뒤 서서히 걷어냄
    public static void Hide()
    {
        if (s_instance == null)
        {
            return;
        }
        if (s_instance._bShowing == false)
        {
            return;
        }
        s_instance.StopRoutine();
        s_instance._routine = s_instance.StartCoroutine(s_instance.HideRoutine());
    }

    private static LoadingScreen GetOrCreate()
    {
        if (s_instance != null)
        {
            return s_instance;
        }

        GameObject obj = new GameObject("LoadingScreen");
        DontDestroyOnLoad(obj);
        s_instance = obj.AddComponent<LoadingScreen>();
        s_instance.BuildUI();
        return s_instance;
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    private void Update()
    {
        if (_bShowing == false || _loadingText == null)
        {
            return;
        }

        // 점 개수 0~3 반복
        int nDots = Mathf.FloorToInt(Time.unscaledTime * 3f) % 4;
        _loadingText.text = "Loading" + new string('.', nDots);
    }

    // 캔버스, 검은 바탕, 그림, 글자 생성
    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // 페이드(999)와 모든 UI 위

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        // 그림 비율이 화면과 달라도 빈 곳이 보이지 않게 검은 바탕
        GameObject objBack = new GameObject("Background");
        objBack.transform.SetParent(transform, false);
        Image back = objBack.AddComponent<Image>();
        back.color = Color.black;
        StretchFull(back.rectTransform);

        Texture2D tex = Resources.Load<Texture2D>(IMAGE_PATH);
        if (tex != null)
        {
            GameObject objImage = new GameObject("LoadingImage");
            objImage.transform.SetParent(transform, false);
            RawImage raw = objImage.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            StretchFull(raw.rectTransform);

            // 화면을 꽉 채우도록 (넘치는 쪽은 잘림)
            AspectRatioFitter fitter = objImage.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)tex.width / (float)tex.height;
        }
        else
        {
            Debug.LogWarning("[LoadingScreen] 그림 없음: Resources/" + IMAGE_PATH);
        }

        GameObject objText = new GameObject("LoadingText");
        objText.transform.SetParent(transform, false);
        _loadingText = objText.AddComponent<TextMeshProUGUI>();
        _loadingText.text = "Loading";
        _loadingText.fontSize = 40f;
        _loadingText.color = Color.white;
        _loadingText.alignment = TextAlignmentOptions.BottomLeft;
        _loadingText.raycastTarget = false;
        RectTransform trText = _loadingText.rectTransform;
        trText.anchorMin = new Vector2(1f, 0f);
        trText.anchorMax = new Vector2(1f, 0f);
        trText.pivot = new Vector2(1f, 0f);
        trText.sizeDelta = new Vector2(260f, 60f);
        trText.anchoredPosition = new Vector2(-40f, 30f);
    }

    // 을유1945 글꼴 적용. Resources 밖에 있는 글꼴이라 이미 불러와진 글꼴 중에서 이름으로 찾는다
    // (다른 UI 가 쓰고 있어 보통 찾아짐, 못 찾으면 다음 로딩 때 다시 시도)
    private void TryApplyFont()
    {
        if (_loadingText == null)
        {
            return;
        }
        if (_loadingText.font != null && _loadingText.font.name == FONT_NAME)
        {
            return;
        }

        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < fonts.Length; i++)
        {
            if (fonts[i] != null && fonts[i].name == FONT_NAME)
            {
                _loadingText.font = fonts[i];
                return;
            }
        }
    }

    private void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void StartShow(System.Action onCovered)
    {
        StopRoutine();
        _routine = StartCoroutine(ShowRoutine(onCovered));
    }

    private void StopRoutine()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    // 다 덮인 상태로 만들기 (클릭도 막음)
    private void SetCovered()
    {
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
        _bShowing = true;
        _shownTime = Time.unscaledTime;
    }

    private IEnumerator ShowRoutine(System.Action onCovered)
    {
        _bShowing = true;
        _group.blocksRaycasts = true;
        _shownTime = Time.unscaledTime;

        float fStart = _group.alpha;
        float fElapsed = 0f;
        while (fElapsed < FADE_IN_TIME)
        {
            fElapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Lerp(fStart, 1f, fElapsed / FADE_IN_TIME);
            yield return null;
        }
        SetCovered();
        _routine = null;

        if (onCovered != null)
        {
            onCovered.Invoke();
        }
    }

    private IEnumerator HideRoutine()
    {
        // 씬 로드 직후 프레임은 시간이 튀므로 두 프레임 쉬고 시작
        yield return null;
        yield return null;

        float fRemain = MIN_SHOW_TIME - (Time.unscaledTime - _shownTime);
        if (fRemain > 0f)
        {
            yield return new WaitForSecondsRealtime(fRemain);
        }

        float fElapsed = 0f;
        while (fElapsed < FADE_OUT_TIME)
        {
            fElapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Lerp(1f, 0f, fElapsed / FADE_OUT_TIME);
            yield return null;
        }

        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _bShowing = false;
        _routine = null;
    }
}
