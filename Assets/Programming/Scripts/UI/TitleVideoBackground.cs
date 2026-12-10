// TitleVideoBackground.cs
// 타이틀 배경 영상을 화면 가득 반복 재생한다 (12.10)
//  - 같은 오브젝트의 VideoPlayer 영상을 RawImage 에 그린다 (렌더 텍스처는 실행 중에 만듦)
//  - 영상 소리는 끈다 (타이틀 BGM 은 AudioManager 가 냄)
//  - 첫 장면이 준비될 때까지는 안 보이게 해서 검은 화면이 번쩍이지 않게 함
//  - 게임을 켜면 처음 5초(introSeconds)는 영상만 화면 가득, 그 뒤 맨 뒤로 가고 로고와 버튼이 서서히 나타남 (uiFadeInTime, 그동안 버튼 클릭 막음)
//  - 타이틀 씬에서만 보임. 씬을 넘어가도 남는 Canvas 안에 있어도 떼어 내고, 타이틀을 벗어나면 스스로 지움
//  - 영상 끝과 처음이 이어지지 않는 장면이라, 끝나기 직전 잠깐 어두워졌다가 처음부터 밝아지게 함
// 사용법: 메뉴 Yggdrasil/타이틀 배경 영상 넣기 가 붙여 준다
// 담당: 김보민

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(RawImage))]
[RequireComponent(typeof(VideoPlayer))]
public class TitleVideoBackground : MonoBehaviour
{
    [Tooltip("반복 지점에서 어두워졌다 밝아지는 시간(초). 0 이면 바로 이어짐")]
    [SerializeField] private float loopFadeTime = 0.6f;

    [Tooltip("영상 밝기 (1 이 원본)")]
    [SerializeField] private float brightness = 1f;

    private const int BACK_ORDER = -100;   // 다른 화면보다 뒤
    private const int FRONT_ORDER = 1000;  // 소개 중에는 다른 화면보다 앞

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
    }

    // 영상이 없어 소개를 못 할 때 화면이 숨은 채로 남지 않게
    private void ShowUIAtOnce()
    {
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
        _player.Prepare();
    }

    private void OnPrepared(VideoPlayer _vp)
    {
        _bReady = true;
        _raw.enabled = true;
        _vp.Play();
        if (introSeconds > 0f)
        {
            StartCoroutine(IntroThenBack());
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
    }

    private void OnDestroy()
    {
        if (_player != null)
        {
            _player.prepareCompleted -= OnPrepared;
            _player.targetTexture = null;
        }
        if (_rt != null)
        {
            _rt.Release();
            Destroy(_rt);
        }
    }
}
