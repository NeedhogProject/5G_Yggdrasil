// EndingUI.cs
// 엔딩 씬 진행 담당. 씬이 열리면 엔딩 컷신을 재생하고, 끝나면 타이틀 복귀 버튼을 보여준다.
// 함께 싸운 인원(1명 / 2명)에 따라 다른 컷 목록(이미지)을 재생한다. 인원은 GameManager.EndingPartySize 에서 읽는다.
// 컷 연출(타자기 출력, 스킵, 3초 뒤 자동 전환, 크로스페이드)은 CutscenePlayer 가 담당한다.
// 엔딩 동안 오프닝과 같은 배경 음악(endingMusic)을 반복 재생한다. 볼륨은 설정의 배경음 볼륨 (12.14)
// 각 컷 목록의 문구는 기획 문구로 미리 채워져 있고, 이미지는 인스펙터에서 컷마다 넣으면 된다.
// 담당: 김보민

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EndingUI : MonoBehaviour
{
    [Header("컷신")]
    [Tooltip("엔딩 컷을 재생할 CutscenePlayer")]
    [SerializeField] private CutscenePlayer cutscenePlayer;

    [Tooltip("씬이 열리면 바로 재생할지")]
    [SerializeField] private bool playOnStart = true;

    [Header("혼자 클리어했을 때 엔딩 컷 (이미지만 넣으면 됨)")]
    [SerializeField] private List<CutscenePlayer.CutscenePanel> soloPanels = CreateDefaultPanels();

    [Header("둘이 클리어했을 때 엔딩 컷 (이미지만 넣으면 됨)")]
    [SerializeField] private List<CutscenePlayer.CutscenePanel> duoPanels = CreateDefaultPanels();

    [Header("테스트")]
    [Tooltip("0 이면 실제 인원 사용. 1 또는 2 로 두면 그 인원의 엔딩을 강제로 재생 (엔딩 씬 단독 테스트용)")]
    [SerializeField] private int testPartySize = 0;

    [Header("타이틀 복귀")]
    [Tooltip("컷신이 끝나면 나타나는 타이틀 복귀 버튼")]
    public Button returnButton;

    [Header("건너뛰기 (12.10)")]
    [Tooltip("누르면 남은 컷을 건너뛰고 바로 타이틀 복귀 버튼을 보여준다")]
    public Button skipButton;

    [Tooltip("버튼이 서서히 나타나는 시간(초)")]
    [SerializeField] private float returnButtonFadeDuration = 1f;

    [Tooltip("GameManager 가 없을 때(엔딩 씬 단독 테스트) 이동할 타이틀 씬 이름")]
    [SerializeField] private string titleSceneName = "Title";

    [Header("배경 음악 (12.14)")]
    [Tooltip("엔딩 동안 반복 재생할 음악 (오프닝과 같은 곡)")]
    [SerializeField] private AudioClip endingMusic = null;

    [Tooltip("음악 크기 (설정의 배경음 볼륨에 곱함)")]
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 1f;

    private const string KEY_BGM_VOL = "BGMVolume";   // AudioManager 와 같은 저장 이름
    private const float DEFAULT_BGM_VOL = 0.7f;
    private AudioSource _music = null;

    private bool _bPlayed = false;

    // 기획 엔딩 문구 4컷 (이미지는 비워둠)
    private static List<CutscenePlayer.CutscenePanel> CreateDefaultPanels()
    {
        string[] lines =
        {
            "마침내, 뿌리를 갉아먹던 니드호그를 쓰러트렸다.",
            "세계수는 다시 숨을 쉬기 시작했다.",
            "잊힌 기사단의 이름들이 돌아오고, 기사의 죽음도 반복을 멈췄다.",
            "모든 것이 끝났다고 믿었다. 그 틈을 보기 전까지는."
        };

        List<CutscenePlayer.CutscenePanel> result = new List<CutscenePlayer.CutscenePanel>();
        for (int i = 0; i < lines.Length; i++)
        {
            CutscenePlayer.CutscenePanel panel = new CutscenePlayer.CutscenePanel();
            panel.text = lines[i];
            result.Add(panel);
        }
        return result;
    }

    private void Start()
    {
        if (returnButton != null)
        {
            returnButton.onClick.AddListener(ReturnToTitle);
            returnButton.gameObject.SetActive(false);
        }
        if (skipButton != null)
        {
            skipButton.onClick.AddListener(SkipCutscene);
        }

        // 엔딩은 시간이 흐르는 상태로 보여준다 (일시정지로 들어와도 버튼과 연출이 정상 동작하게)
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        PlayMusic();

        if (playOnStart == true)
        {
            Show();
        }
    }

    // 엔딩 음악 반복 재생. 남아 있던 게임 배경 음악은 끔
    private void PlayMusic()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
        }
        if (endingMusic == null)
        {
            return;
        }
        _music = gameObject.AddComponent<AudioSource>();
        _music.clip = endingMusic;
        _music.loop = true;
        _music.playOnAwake = false;
        _music.spatialBlend = 0f;
        _music.volume = GetBGMVolume() * musicVolume;
        _music.Play();
    }

    // AudioManager 가 있으면 그 값, 없으면(엔딩 씬 단독 테스트) 저장된 값
    private float GetBGMVolume()
    {
        if (AudioManager.Instance != null)
        {
            return AudioManager.Instance.BGMVolume;
        }
        return PlayerPrefs.GetFloat(KEY_BGM_VOL, DEFAULT_BGM_VOL);
    }

    private void OnDestroy()
    {
        if (cutscenePlayer != null)
        {
            cutscenePlayer.OnCutsceneFinished -= HandleCutsceneFinished;
        }
    }

    // 엔딩 컷신 재생 (보스 처치 후 엔딩 씬이 열리면 자동 호출)
    public void Show()
    {
        if (_bPlayed == true)
        {
            return;
        }
        _bPlayed = true;

        gameObject.SetActive(true);

        if (cutscenePlayer == null)
        {
            Debug.LogWarning("[EndingUI] CutscenePlayer 가 연결되지 않아 바로 복귀 버튼을 보여줍니다");
            HandleCutsceneFinished();
            return;
        }

        cutscenePlayer.OnCutsceneFinished += HandleCutsceneFinished;
        cutscenePlayer.Play(GetPanelsForParty());
    }

    // 함께 싸운 인원에 맞는 컷 목록 (2명 이상이면 둘이 클리어한 컷)
    private List<CutscenePlayer.CutscenePanel> GetPanelsForParty()
    {
        int partySize = 1;
        if (testPartySize > 0)
        {
            partySize = testPartySize;
        }
        else if (GameManager.Instance != null)
        {
            partySize = GameManager.Instance.EndingPartySize;
        }

        if (partySize >= 2)
        {
            return duoPanels;
        }
        return soloPanels;
    }

    // 건너뛰기: 남은 컷을 넘기고 복귀 버튼 표시
    private void SkipCutscene()
    {
        if (cutscenePlayer != null && cutscenePlayer.IsPlaying == true)
        {
            cutscenePlayer.SkipAll();
        }
    }

    // 컷신이 끝나면 타이틀 복귀 버튼을 서서히 나타나게
    private void HandleCutsceneFinished()
    {
        if (skipButton != null)
        {
            skipButton.gameObject.SetActive(false);
        }
        if (returnButton == null)
        {
            return;
        }

        StartCoroutine(FadeInReturnButton());
    }

    // 버튼을 투명한 상태로 켠 뒤 서서히 보이게 한다. 다 나타나기 전에는 눌리지 않는다
    private IEnumerator FadeInReturnButton()
    {
        CanvasGroup group = returnButton.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = returnButton.gameObject.AddComponent<CanvasGroup>();
        }

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        returnButton.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < returnButtonFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / returnButtonFadeDuration);
            yield return null;
        }

        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    // 타이틀로 복귀
    private void ReturnToTitle()
    {
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GoToTitle();
            return;
        }

        SceneManager.LoadScene(titleSceneName);
    }
}
