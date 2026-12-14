// OpeningUI.cs
// 오프닝 씬 진행 담당 (12.10). 게임을 켜면 첫 씬(빌드 목록 0번)으로 오프닝이 나오고, 이 스크립트가 컷신을 재생한다.
// 컷이 모두 끝나거나 건너뛰기 버튼을 누르면 타이틀로 넘어간다.
// 컷 연출(타자기 출력, 키 입력으로 넘기기, 3초 뒤 자동 전환, 크로스페이드)은 CutscenePlayer 가 담당한다.
// 컷 이미지와 문구는 인스펙터의 Panels 에 컷마다 넣는다.
// 오프닝 동안 배경 음악(openingMusic)을 반복 재생하고, 끝나면 살짝 줄이며 꺼진 뒤 다음 씬으로 간다 (12.11)
// 볼륨은 설정의 배경음 볼륨(BGMVolume)을 따른다.
// 담당: 김보민

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OpeningUI : MonoBehaviour
{
    [Header("컷신")]
    [Tooltip("오프닝 컷을 재생할 CutscenePlayer")]
    [SerializeField] private CutscenePlayer cutscenePlayer;

    [Tooltip("오프닝 컷 (컷마다 이미지와 문구를 넣음)")]
    [SerializeField] private List<CutscenePlayer.CutscenePanel> panels = new List<CutscenePlayer.CutscenePanel>();

    [Header("건너뛰기")]
    [Tooltip("누르면 남은 컷을 건너뛰고 바로 마을로")]
    public Button skipButton;

    [Tooltip("오프닝이 끝나면 갈 씬 (게임을 켜면 오프닝 다음 타이틀)")]
    [SerializeField] private string nextSceneName = "Title";

    [Header("배경 음악")]
    [Tooltip("오프닝 동안 반복 재생할 음악")]
    [SerializeField] private AudioClip openingMusic = null;

    [Tooltip("음악 크기 (설정의 배경음 볼륨에 곱함)")]
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 1f;

    [Tooltip("끝날 때 음악을 줄이는 시간(초)")]
    [SerializeField] private float musicFadeOutTime = 0.8f;

    private const string KEY_BGM_VOL = "BGMVolume";   // AudioManager 와 같은 저장 이름
    private const float DEFAULT_BGM_VOL = 0.7f;

    private bool _bFinished = false;
    private AudioSource _music = null;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (skipButton != null)
        {
            skipButton.onClick.AddListener(Skip);
        }

        PlayMusic();

        if (cutscenePlayer == null)
        {
            Debug.LogWarning("[OpeningUI] CutscenePlayer 가 연결되지 않아 바로 마을로 넘어갑니다");
            Finish();
            return;
        }

        cutscenePlayer.OnCutsceneFinished += Finish;
        cutscenePlayer.Play(panels);
    }

    private void OnDestroy()
    {
        if (cutscenePlayer != null)
        {
            cutscenePlayer.OnCutsceneFinished -= Finish;
        }
    }

    // 건너뛰기 버튼
    private void Skip()
    {
        if (cutscenePlayer != null && cutscenePlayer.IsPlaying == true)
        {
            cutscenePlayer.SkipAll();
            return;
        }
        Finish();
    }

    // 컷이 끝나면 마을로 (한 번만)
    private void Finish()
    {
        if (_bFinished == true)
        {
            return;
        }
        _bFinished = true;

        if (skipButton != null)
        {
            skipButton.interactable = false;
        }

        StartCoroutine(FadeMusicThenLeave());
    }

    // 음악을 서서히 줄인 뒤 다음 씬으로
    private IEnumerator FadeMusicThenLeave()
    {
        if (_music != null && _music.isPlaying == true && musicFadeOutTime > 0f)
        {
            float fStart = _music.volume;
            float fElapsed = 0f;
            while (fElapsed < musicFadeOutTime)
            {
                fElapsed += Time.unscaledDeltaTime;
                _music.volume = Mathf.Lerp(fStart, 0f, fElapsed / musicFadeOutTime);
                yield return null;
            }
            _music.Stop();
        }

        // 게임 중에 GameManager 가 오프닝을 연 경우 (예전 흐름 호환)
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Opening)
        {
            GameManager.Instance.FinishOpening();
            yield break;
        }

        // 게임을 켜면 첫 씬이 오프닝, 끝나면 타이틀로
        SceneManager.LoadScene(nextSceneName);
    }

    // 오프닝 음악 반복 재생 (볼륨은 설정의 배경음 볼륨)
    private void PlayMusic()
    {
        if (openingMusic == null)
        {
            return;
        }
        _music = gameObject.AddComponent<AudioSource>();
        _music.clip = openingMusic;
        _music.loop = true;
        _music.playOnAwake = false;
        _music.spatialBlend = 0f;
        _music.volume = GetBGMVolume() * musicVolume;
        _music.Play();
    }

    // AudioManager 가 있으면 그 값, 없으면(게임을 막 켰을 때) 저장된 값
    private float GetBGMVolume()
    {
        if (AudioManager.Instance != null)
        {
            return AudioManager.Instance.BGMVolume;
        }
        return PlayerPrefs.GetFloat(KEY_BGM_VOL, DEFAULT_BGM_VOL);
    }
}
