// TitleVideoBackground.cs
// 타이틀 배경 영상을 화면 가득 반복 재생한다 (12.10)
//  - 같은 오브젝트의 VideoPlayer 영상을 RawImage 에 그린다 (렌더 텍스처는 실행 중에 만듦)
//  - 영상 소리는 끈다 (타이틀 BGM 은 AudioManager 가 냄)
//  - 첫 장면이 준비될 때까지는 안 보이게 해서 검은 화면이 번쩍이지 않게 함
//  - 게임을 켜면 처음 5초(introSeconds)는 영상만 화면 가득, 그 뒤 맨 뒤로 가고 로고와 버튼이 서서히 나타남 (uiFadeInTime, 그동안 버튼 클릭 막음)
//  - 타이틀 씬에서만 보임. 씬을 넘어가도 남는 Canvas 안에 있어도 떼어 내고, 타이틀을 벗어나면 스스로 지움
//  - 소개와 로고, 버튼이 나타나는 동안만 오른쪽 위에 건너뛰기 버튼을 띄움 (서서히 나타나고 사라짐)
//    누르면 영상을 소개가 끝나는 지점(introSeconds)으로 넘기고 로고와 버튼을 바로 보여 줌 (12.10)
//  - 영상이 introSoundDelay(3초) 지점에 오면 소개 사운드 재생 시작, 타이틀에 있는 동안 계속 반복 (건너뛰어서 그 지점을 넘으면 넘어간 만큼 뒤에서부터, 12.11)
//    볼륨은 설정의 배경음 볼륨을 따름 (12.14 효과음에서 변경)
//  - 영상 끝과 처음이 이어지지 않는 장면이라, 끝나기 직전 잠깐 어두워졌다가 처음부터 밝아지게 함
// 위치: 타이틀 씬 맨 위(루트)에 둔다 (12.14). PersistentCanvas 아래에 두면 두 번째 타이틀부터 겹친 PersistentCanvas 와 함께 지워져 영상이 안 나옴
// 사용법: 메뉴 Yggdrasil/타이틀 배경 영상 넣기 가 붙여 준다
// 담당: 김보민

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

[RequireComponent(typeof(RawImage))]
[RequireComponent(typeof(VideoPlayer))]
public class TitleVideoBackground : MonoBehaviour
{
    [Tooltip("반복 지점에서 어두워졌다 밝아지는 시간(초). 0 이면 바로 이어짐")]
    [SerializeField] private float loopFadeTime = 0.6f;

    [Tooltip("영상 밝기 (1 이 원본)")]
    [SerializeField] private float brightness = 1f;

    [Header("소개 사운드")]
    [Tooltip("영상이 시작되고 introSoundDelay 초 뒤부터 반복 재생할 소리")]
    [SerializeField] private AudioClip introSound = null;

    [Tooltip("영상 몇 초 지점에서 소리를 시작할지")]
    [SerializeField] private float introSoundDelay = 3f;

    [Tooltip("소리 크기 (설정의 배경음 볼륨에 곱함)")]
    [SerializeField] [Range(0f, 1f)] private float introSoundVolume = 1f;

    private AudioSource _introAudio = null;
    private bool _bSoundStarted = false;    // 시작은 한 번만 (그 뒤는 반복)

    private const int BACK_ORDER = -100;   // 다른 화면보다 뒤
    private const int FRONT_ORDER = 1000;  // 소개 중에는 다른 화면보다 앞
    private const float PREPARE_TIMEOUT = 4f;   // 영상 준비를 기다리는 최대 시간(초)

    [Tooltip("게임을 켜고 이 시간(초) 동안은 영상만 화면 가득 보여 주고, 그 뒤 로고와 버튼이 보이게 뒤로 감")]
    [SerializeField] private float introSeconds = 5f;

    [Tooltip("소개가 끝난 뒤 로고와 버튼이 서서히 나타나는 시간(초)")]
    [SerializeField] private float uiFadeInTime = 1.2f;

    [Tooltip("서서히 나타날 화면 (비우면 씬의 'Canvas' 를 찾음)")]
    [SerializeField] private GameObject uiRoot = null;

    [Tooltip("이 씬 이름일 때만 영상을 보여 줌")]
    [SerializeField] private string titleSceneName = "Title";

    private bool _bLeftTitleCheck = false;   // 타이틀에서 한 번이라도 돌았는지 (불러오는 중 잘못 지우는 것 방지)
    private Canvas _canvas = null;
    private CanvasGroup _uiGroup = null;

    [Header("건너뛰기 버튼")]
    [Tooltip("건너뛰기 버튼 그림 (비우면 반투명 검은 상자)")]
    [SerializeField] private Sprite skipButtonSprite = null;

    [Tooltip("건너뛰기 글자")]
    [SerializeField] private string skipButtonText = "건너뛰기";

    private const int SKIP_ORDER = 1001;   // 건너뛰기 버튼은 영상보다도 앞
    private const float SKIP_FADE_TIME = 0.4f;   // 건너뛰기 버튼이 나타나고 사라지는 시간(초)
    private CanvasGroup _skipGroup = null;
    private Coroutine _skipFadeRoutine = null;
    private bool _bSeekOnReady = false;    // 영상 준비 전에 건너뛰면 준비된 뒤 넘김
    private GameObject _skipButton = null;
    private bool _bIntroDone = false;      // 소개가 끝났거나 건너뛰었는지
    private Coroutine _introRoutine = null;

    private RawImage _raw = null;
    private VideoPlayer _player = null;
    private RenderTexture _rt = null;
    private bool _bReady = false;

    private void Awake()
    {
        // 씬을 넘어가도 남는 PersistentCanvas 안에 들어 있어도 따라가지 않도록 떼어 냄 (12.10)
        // 위험: 붙어 있으면 마을, 던전에서도 영상이 계속 화면을 덮음
        if (transform.parent != null)
        {
            transform.SetParent(null, false);
        }

        _raw = GetComponent<RawImage>();
        _player = GetComponent<VideoPlayer>();
        _raw.color = Color.black;
        _raw.enabled = false;

        _player.playOnAwake = false;
        _player.isLooping = true;
        _player.skipOnDrop = true;
        _player.waitForFirstFrame = true;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.renderMode = VideoRenderMode.RenderTexture;
        _player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

        // 자기 Canvas 로 그리는 순서를 직접 정함 (12.10)
        // 처음 introSeconds 동안은 맨 앞에서 영상만 보여 주고, 그 뒤 맨 뒤로 가서 로고, 버튼이 보이게 함
        // 위험: 순서가 높은 Canvas(PersistentCanvas 등) 안에 있어도 이 순서를 따름
        _canvas = GetComponent<Canvas>();
        if (_canvas == null)
        {
            _canvas = gameObject.AddComponent<Canvas>();
        }
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.overrideSorting = true;
        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }
        SetFront(introSeconds > 0f);
        PrepareUIFade();
        if (introSeconds > 0f)
        {
            CreateSkipButton();
        }
        // 소개가 있으면 영상 준비 전에도 검은 화면으로 덮어 버튼이 먼저 번쩍 보이지 않게
        _raw.enabled = introSeconds > 0f;
    }

    // 맨 앞(소개 중, 버튼 클릭 막음) 또는 맨 뒤
    private void SetFront(bool _bFront)
    {
        _canvas.sortingOrder = _bFront == true ? FRONT_ORDER : BACK_ORDER;
        _raw.raycastTarget = _bFront;
    }

    // 로고, 버튼 화면을 소개 동안 숨겨 둠 (CanvasGroup 투명)
    private void PrepareUIFade()
    {
        if (introSeconds <= 0f)
        {
            return;
        }
        if (uiRoot == null)
        {
            Scene title = SceneManager.GetSceneByName(titleSceneName);
            if (title.IsValid() == true)
            {
                GameObject[] roots = title.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i].name == "Canvas")
                    {
                        uiRoot = roots[i];
                        break;
                    }
                }
            }
        }
        if (uiRoot == null)
        {
            uiRoot = GameObject.Find("Canvas");
        }
        if (uiRoot == null)
        {
            return;
        }
        _uiGroup = uiRoot.GetComponent<CanvasGroup>();
        if (_uiGroup == null)
        {
            _uiGroup = uiRoot.AddComponent<CanvasGroup>();
        }
        _uiGroup.alpha = 0f;
        _uiGroup.interactable = false;
        _uiGroup.blocksRaycasts = false;
    }

    // 소개 시간이 지나면 영상은 맨 뒤로, 로고와 버튼은 서서히 나타남
    private IEnumerator IntroThenBack()
    {
        float fWait = introSeconds;
        while (fWait > 0f)
        {
            fWait -= Time.unscaledDeltaTime;
            yield return null;
        }
        SetFront(false);

        if (_uiGroup == null)
        {
            yield break;
        }
        float fElapsed = 0f;
        while (fElapsed < uiFadeInTime)
        {
            fElapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(fElapsed / Mathf.Max(0.01f, uiFadeInTime));
            // 처음엔 천천히, 끝엔 부드럽게
            _uiGroup.alpha = k * k * (3f - 2f * k);
            yield return null;
        }
        _uiGroup.alpha = 1f;
        _uiGroup.interactable = true;
        _uiGroup.blocksRaycasts = true;
        _bIntroDone = true;
        HideSkipButton();
    }

    // 건너뛰기 버튼 만들기 (오른쪽 위, 자기 Canvas 로 맨 앞)
    private void CreateSkipButton()
    {
        _skipButton = new GameObject("SkipIntroButton", typeof(RectTransform));
        _skipButton.transform.SetParent(transform, false);
        Canvas skipCanvas = _skipButton.AddComponent<Canvas>();
        skipCanvas.overrideSorting = true;
        skipCanvas.sortingOrder = SKIP_ORDER;
        _skipButton.AddComponent<GraphicRaycaster>();
        _skipGroup = _skipButton.AddComponent<CanvasGroup>();
        _skipGroup.alpha = 0f;

        RectTransform rect = _skipButton.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -40f);
        rect.sizeDelta = new Vector2(220f, 70f);

        Image img = _skipButton.AddComponent<Image>();
        if (skipButtonSprite != null)
        {
            img.sprite = skipButtonSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;   // 둥근 모서리가 버튼 높이보다 커서 눌리지 않게
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0f, 0f, 0f, 0.55f);
        }
        Button btn = _skipButton.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(SkipIntro);

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(_skipButton.transform, false);
        RectTransform textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        TextMeshProUGUI label = textGo.AddComponent<TextMeshProUGUI>();
        label.text = skipButtonText;
        label.fontSize = 30f;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.color = skipButtonSprite != null ? new Color(0.24f, 0.17f, 0.13f, 1f) : Color.white;
        // 한글이 나오는 글꼴을 타이틀 화면 글자에서 빌려 옴
        // 위험: 기본 글꼴에는 한글이 없어 네모로 나옴
        if (uiRoot != null)
        {
            TMP_Text sample = uiRoot.GetComponentInChildren<TMP_Text>(true);
            if (sample != null && sample.font != null)
            {
                label.font = sample.font;
            }
        }
        _skipFadeRoutine = StartCoroutine(FadeSkipButton(1f));
    }

    // 건너뛰기 버튼을 서서히 숨기고 끔
    private void HideSkipButton()
    {
        if (_skipButton == null || _skipButton.activeSelf == false)
        {
            return;
        }
        if (_skipFadeRoutine != null)
        {
            StopCoroutine(_skipFadeRoutine);
        }
        _skipFadeRoutine = StartCoroutine(FadeSkipButton(0f));
    }

    // 건너뛰기 버튼 투명도를 목표값까지 서서히 바꿈 (0 이 되면 끔)
    private IEnumerator FadeSkipButton(float _fTarget)
    {
        if (_skipGroup == null)
        {
            yield break;
        }
        // 사라지는 중에는 눌리지 않게
        _skipGroup.interactable = _fTarget > 0f;
        _skipGroup.blocksRaycasts = _fTarget > 0f;
        float fStart = _skipGroup.alpha;
        float fElapsed = 0f;
        while (fElapsed < SKIP_FADE_TIME)
        {
            fElapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(fElapsed / SKIP_FADE_TIME);
            _skipGroup.alpha = Mathf.Lerp(fStart, _fTarget, k);
            yield return null;
        }
        _skipGroup.alpha = _fTarget;
        if (_fTarget <= 0f)
        {
            _skipButton.SetActive(false);
        }
        _skipFadeRoutine = null;
    }

    // 건너뛰기: 소개를 멈추고 로고와 버튼을 바로 보여 줌 (영상은 뒤에서 계속 재생)
    private void SkipIntro()
    {
        if (_bIntroDone == true)
        {
            return;
        }
        _bIntroDone = true;
        if (_introRoutine != null)
        {
            StopCoroutine(_introRoutine);
            _introRoutine = null;
        }
        SetFront(false);
        if (_bReady == false)
        {
            // 영상이 아직 준비 전이면 검은 덮개를 치우고, 준비되면 소개 끝 지점으로 넘김
            _raw.enabled = false;
            _bSeekOnReady = true;
        }
        else
        {
            SeekToIntroEnd();
        }
        ShowUIAtOnce();
    }

    // 영상을 소개가 끝나는 지점으로 넘김 (영상보다 길면 넘기지 않음)
    private void SeekToIntroEnd()
    {
        if (_player == null || _player.length <= introSeconds)
        {
            return;
        }
        _player.time = introSeconds;
    }

    // 영상이 없어 소개를 못 할 때 화면이 숨은 채로 남지 않게
    private void ShowUIAtOnce()
    {
        _bIntroDone = true;
        HideSkipButton();
        if (_uiGroup != null)
        {
            _uiGroup.alpha = 1f;
            _uiGroup.interactable = true;
            _uiGroup.blocksRaycasts = true;
        }
    }

    private void Start()
    {
        if (_player.clip == null && string.IsNullOrEmpty(_player.url) == true)
        {
            Debug.LogWarning("[TitleVideoBackground] 영상이 연결되지 않았습니다");
            SetFront(false);
            _raw.enabled = false;
            ShowUIAtOnce();
            return;
        }

        int nWidth = 1920;
        int nHeight = 1080;
        if (_player.clip != null)
        {
            nWidth = (int)_player.clip.width;
            nHeight = (int)_player.clip.height;
        }
        _rt = new RenderTexture(nWidth, nHeight, 0);
        _rt.Create();
        _player.targetTexture = _rt;
        _raw.texture = _rt;

        _player.prepareCompleted += OnPrepared;
        _player.errorReceived += OnVideoError;
        _player.Prepare();
        StartCoroutine(PrepareTimeout());
    }

    // 영상을 못 열면 기다리지 않고 버튼을 바로 보여 줌 (빌드에서 영상이 안 열리는 경우 대비)
    private void OnVideoError(VideoPlayer _vp, string _sMessage)
    {
        Debug.LogWarning("[TitleVideoBackground] 영상 오류: " + _sMessage);
        GiveUpVideo();
    }

    private IEnumerator PrepareTimeout()
    {
        float fWait = PREPARE_TIMEOUT;
        while (fWait > 0f && _bReady == false)
        {
            fWait -= Time.unscaledDeltaTime;
            yield return null;
        }
        if (_bReady == false)
        {
            Debug.LogWarning("[TitleVideoBackground] 영상 준비가 " + PREPARE_TIMEOUT + "초 안에 끝나지 않아 버튼을 먼저 보여 줍니다");
            GiveUpVideo();
        }
    }

    private void GiveUpVideo()
    {
        StopAllCoroutines();
        SetFront(false);
        _raw.enabled = false;
        ShowUIAtOnce();
    }

    private void OnPrepared(VideoPlayer _vp)
    {
        _bReady = true;
        _raw.enabled = true;
        _vp.Play();
        if (_bSeekOnReady == true)
        {
            _bSeekOnReady = false;
            SeekToIntroEnd();
        }
        if (introSeconds > 0f && _bIntroDone == false)
        {
            _introRoutine = StartCoroutine(IntroThenBack());
        }
    }

    private void Update()
    {
        // 타이틀을 벗어나면 영상 끄고 지움
        if (SceneManager.GetActiveScene().name != titleSceneName)
        {
            if (_bLeftTitleCheck == true)
            {
                Destroy(gameObject);
            }
            return;
        }
        _bLeftTitleCheck = true;

        if (_bReady == false)
        {
            return;
        }

        // 처음과 끝 근처에서 어둡게 (반복 지점이 튀지 않게)
        float fShade = 1f;
        double dLength = _player.length;
        if (loopFadeTime > 0f && dLength > loopFadeTime * 2f)
        {
            float fTime = (float)_player.time;
            float fToEnd = (float)(dLength - _player.time);
            fShade = Mathf.Clamp01(Mathf.Min(fTime, fToEnd) / loopFadeTime);
        }
        float fValue = fShade * brightness;
        _raw.color = new Color(fValue, fValue, fValue, 1f);

        UpdateIntroSound();
    }

    // 영상 시간이 정한 지점을 지나면 소리를 반복 재생 시작, 볼륨은 설정을 계속 따름
    private void UpdateIntroSound()
    {
        if (introSound == null)
        {
            return;
        }
        if (_bSoundStarted == false)
        {
            float fTime = (float)_player.time;
            if (_player.isPlaying == false || fTime < introSoundDelay)
            {
                return;
            }
            _bSoundStarted = true;
            _introAudio = gameObject.AddComponent<AudioSource>();
            _introAudio.clip = introSound;
            _introAudio.playOnAwake = false;
            _introAudio.loop = true;
            _introAudio.spatialBlend = 0f;
            _introAudio.volume = GetSoundVolume();
            // 건너뛰기로 지점을 넘었으면 넘어간 만큼 뒤에서부터
            float fOffset = fTime - introSoundDelay;
            if (fOffset > 0.05f && fOffset < introSound.length - 0.05f)
            {
                _introAudio.time = fOffset;
            }
            _introAudio.Play();
            return;
        }
        if (_introAudio != null)
        {
            _introAudio.volume = GetSoundVolume();
        }
    }

    private float GetSoundVolume()
    {
        float fVolume = introSoundVolume;
        if (AudioManager.Instance != null)
        {
            fVolume *= AudioManager.Instance.BGMVolume;
        }
        return fVolume;
    }

    private void OnDestroy()
    {
        if (_player != null)
        {
            _player.prepareCompleted -= OnPrepared;
            _player.errorReceived -= OnVideoError;
            _player.targetTexture = null;
        }
        if (_rt != null)
        {
            _rt.Release();
            Destroy(_rt);
        }
    }
}
