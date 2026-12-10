// CutscenePlayer.cs
// 공용 컷신 재생기 (오프닝/엔딩 공용).
// 이미지를 하나씩 보여주며 텍스트를 타자기 효과로 출력한다.
// 키 입력이나 클릭으로 타자기 출력을 건너뛰고, 전체 출력 후 일정 시간 뒤 다음 컷으로 넘어간다.
// 이미지 전환은 크로스페이드(앞 컷은 서서히 사라지고 뒤 컷이 서서히 나타남)로 처리한다.
// Time.timeScale 이 0이어도 동작하도록 unscaled 시간을 사용한다.
// 담당: 김보민 (오프닝은 정건희가 같은 컴포넌트를 재사용)

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class CutscenePlayer : MonoBehaviour
{
    // 컷 하나 = 이미지 1장 + 그 위에 출력할 텍스트 1개
    [System.Serializable]
    public class CutscenePanel
    {
        [Tooltip("이 컷에 보여줄 이미지")]
        public Sprite image;

        [Tooltip("이 컷에서 타자기로 출력할 텍스트")]
        [TextArea(2, 4)]
        public string text;
    }

    [Header("이미지 레이어 (크로스페이드용으로 2장을 겹쳐서 연결)")]
    [Tooltip("이미지 레이어 A (화면을 꽉 채우도록 배치)")]
    public Image imageLayerA;

    [Tooltip("이미지 레이어 B (A와 같은 위치/크기로 겹쳐 배치)")]
    public Image imageLayerB;

    [Header("텍스트")]
    [Tooltip("타자기 효과로 글자를 출력할 텍스트")]
    public TMP_Text dialogueText;

    [Tooltip("텍스트 페이드용 CanvasGroup (dialogueText 쪽에 붙이면 됨)")]
    public CanvasGroup textGroup;

    [Header("연출 속도")]
    [Tooltip("글자 한 자당 출력 간격(초). 작을수록 빠르게 타이핑")]
    [SerializeField] private float typeInterval = 0.04f;

    [Tooltip("전체 텍스트 출력 후 다음 컷까지 자동 대기 시간(초)")]
    [SerializeField] private float autoAdvanceDelay = 3f;

    [Tooltip("이미지 크로스페이드에 걸리는 시간(초)")]
    [SerializeField] private float fadeDuration = 1f;

    [Header("기본 재생 컷 (오프닝처럼 고정 컷은 여기에 채워두고 Play() 호출)")]
    [SerializeField] private List<CutscenePanel> panels = new List<CutscenePanel>();

    // 컷신이 모두 끝나면 호출된다 (엔딩 버튼 표시, 다음 씬 전환 등에 연결)
    public event Action OnCutsceneFinished;

    // 현재 재생 중인 컷 목록
    private List<CutscenePanel> activePanels = new List<CutscenePanel>();

    // 지금 앞(보이는) 레이어가 A인지 여부
    private bool frontIsA = true;

    // 재생 중인 코루틴 핸들
    private Coroutine playRoutine;

    private void Awake()
    {
        // 시작 시 두 레이어 모두 투명하게 (검은 배경에서 첫 컷이 페이드인 되도록)
        SetImageAlpha(imageLayerA, 0f);
        SetImageAlpha(imageLayerB, 0f);

        if (textGroup != null)
        {
            textGroup.alpha = 0f;
        }
    }

    // 인스펙터에 채워둔 기본 컷(panels)으로 재생
    public void Play()
    {
        Play(panels);
    }

    // 외부에서 만든 컷 목록으로 재생 (엔딩처럼 상황에 따라 다른 컷을 넘길 때)
    public void Play(List<CutscenePanel> targetPanels)
    {
        if (targetPanels == null || targetPanels.Count == 0)
        {
            // 보여줄 컷이 없으면 바로 끝난 것으로 처리
            if (OnCutsceneFinished != null)
            {
                OnCutsceneFinished.Invoke();
            }
            return;
        }

        // 이미 재생 중이면 멈추고 새로 시작
        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        activePanels = targetPanels;
        frontIsA = true;

        SetImageAlpha(imageLayerA, 0f);
        SetImageAlpha(imageLayerB, 0f);

        playRoutine = StartCoroutine(PlaySequence());
    }

    // 남은 컷을 모두 건너뛰고 바로 끝냄 (스킵 버튼, 12.10)
    public void SkipAll()
    {
        if (playRoutine == null)
        {
            return;
        }
        StopAllCoroutines();
        playRoutine = null;
        if (OnCutsceneFinished != null)
        {
            OnCutsceneFinished.Invoke();
        }
    }

    // 재생 중인지
    public bool IsPlaying
    {
        get
        {
            return playRoutine != null;
        }
    }

    // 전체 컷을 순서대로 재생
    private IEnumerator PlaySequence()
    {
        for (int i = 0; i < activePanels.Count; i++)
        {
            bool isFirst = (i == 0);
            yield return StartCoroutine(ShowPanel(activePanels[i], isFirst));
        }

        playRoutine = null;

        // 모든 컷 종료 알림
        if (OnCutsceneFinished != null)
        {
            OnCutsceneFinished.Invoke();
        }
    }

    // 컷 한 장 처리: 이미지 전환에서 텍스트 출력에서 대기에서 텍스트 사라짐
    private IEnumerator ShowPanel(CutscenePanel panel, bool isFirst)
    {
        if (panel == null)
        {
            yield break;
        }

        // 1. 이미지 크로스페이드
        yield return StartCoroutine(CrossfadeTo(panel.image, isFirst));

        // 2. 타자기 텍스트 출력
        yield return StartCoroutine(TypeText(panel.text));

        // 3. 전체 출력 후 대기 (대기 중 입력 시 즉시 넘어감)
        yield return StartCoroutine(WaitOrSkip(autoAdvanceDelay));

        // 4. 다음 컷 전에 텍스트를 서서히 사라지게
        yield return StartCoroutine(FadeTextOut());
    }

    // 새 이미지를 뒤 레이어에 올리고, 앞 레이어와 교차로 페이드
    private IEnumerator CrossfadeTo(Sprite sprite, bool isFirst)
    {
        // 뒤(숨은) 레이어에 새 이미지를 올린다
        Image incoming = frontIsA ? imageLayerB : imageLayerA;
        Image outgoing = frontIsA ? imageLayerA : imageLayerB;

        if (incoming != null)
        {
            incoming.sprite = sprite;
            incoming.enabled = true;
            SetImageAlpha(incoming, 0f);
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / fadeDuration);

            SetImageAlpha(incoming, k);

            // 첫 컷은 검은 배경에서 나타나므로 앞 레이어를 건드리지 않는다
            if (isFirst == false)
            {
                SetImageAlpha(outgoing, 1f - k);
            }

            yield return null;
        }

        SetImageAlpha(incoming, 1f);

        if (isFirst == false)
        {
            SetImageAlpha(outgoing, 0f);
            if (outgoing != null)
            {
                outgoing.enabled = false;
            }
        }

        // 앞/뒤 레이어 역할 교체
        frontIsA = (frontIsA == false);
    }

    // 텍스트를 한 글자씩 출력. 입력이 들어오면 전체를 즉시 표시
    private IEnumerator TypeText(string full)
    {
        if (dialogueText == null)
        {
            yield break;
        }

        if (textGroup != null)
        {
            textGroup.alpha = 1f;
        }

        string safe = full != null ? full : "";
        dialogueText.text = safe;
        dialogueText.ForceMeshUpdate();

        int total = dialogueText.textInfo.characterCount;
        dialogueText.maxVisibleCharacters = 0;

        int shown = 0;
        float timer = 0f;

        while (shown < total)
        {
            // 입력 시 전체 출력하고 종료
            if (IsSkipPressedThisFrame() == true)
            {
                shown = total;
                break;
            }

            timer += Time.unscaledDeltaTime;

            while (timer >= typeInterval && shown < total)
            {
                timer -= typeInterval;
                shown++;
            }

            dialogueText.maxVisibleCharacters = shown;
            yield return null;
        }

        dialogueText.maxVisibleCharacters = total;
    }

    // 지정 시간만큼 대기. 중간에 입력이 들어오면 즉시 종료
    private IEnumerator WaitOrSkip(float seconds)
    {
        // 타자기 종료와 같은 프레임의 입력이 겹쳐 소비되지 않도록 한 프레임 넘긴다
        yield return null;

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            if (IsSkipPressedThisFrame() == true)
            {
                yield break;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // 텍스트를 서서히 투명하게
    private IEnumerator FadeTextOut()
    {
        if (textGroup == null)
        {
            yield break;
        }

        float start = textGroup.alpha;
        float elapsed = 0f;
        float duration = 0.3f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            textGroup.alpha = Mathf.Lerp(start, 0f, k);
            yield return null;
        }

        textGroup.alpha = 0f;
    }

    // 이번 프레임에 키 입력 또는 좌클릭이 있었는지
    private bool IsSkipPressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame == true)
        {
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame == true)
        {
            return true;
        }

        return false;
    }

    // 이미지 알파값만 바꾼다 (색조는 흰색 유지)
    private void SetImageAlpha(Image img, float alpha)
    {
        if (img == null)
        {
            return;
        }

        Color c = img.color;
        c.a = alpha;
        img.color = c;
    }
}
