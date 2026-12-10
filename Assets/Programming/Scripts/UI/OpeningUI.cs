// OpeningUI.cs
// 오프닝 씬 진행 담당 (12.10). 새 캐릭터로 시작하면 GameManager 가 오프닝 씬을 열고, 이 스크립트가 컷신을 재생한다.
// 컷이 모두 끝나거나 건너뛰기 버튼을 누르면 마을(집 안)로 넘어간다.
// 컷 연출(타자기 출력, 키 입력으로 넘기기, 3초 뒤 자동 전환, 크로스페이드)은 CutscenePlayer 가 담당한다.
// 컷 이미지와 문구는 인스펙터의 Panels 에 컷마다 넣는다.
// 담당: 김보민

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

    [Tooltip("GameManager 가 없을 때(오프닝 씬 단독 테스트) 이동할 마을 씬 이름")]
    [SerializeField] private string townSceneName = "Town";

    private bool _bFinished = false;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (skipButton != null)
        {
            skipButton.onClick.AddListener(Skip);
        }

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

        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Opening)
        {
            GameManager.Instance.FinishOpening();
            return;
        }

        // 오프닝 씬만 따로 열어 테스트할 때
        SceneManager.LoadScene(townSceneName);
    }
}
