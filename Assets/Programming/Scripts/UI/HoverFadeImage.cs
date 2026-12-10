/*
 * HoverFadeImage.cs
 * 마우스를 올리면 이미지가 서서히 나타나고(페이드 인), 떼면 서서히 사라진다(페이드 아웃)
 *  - 버튼 오브젝트에 붙인다. 대상 이미지를 비우면 같은 오브젝트의 Image 를 쓴다
 *  - 처음에는 안 보이게 시작한다
 *  - 일시정지 중에도 동작하도록 실제 시간 기준
 *  - 타이틀 화면에서는 마우스를 올릴 때 상점창 열릴 때와 같은 소리(UIOpen) (12.09)
 *  - 버튼 글씨는 평소 밝은 색, 배경이 나타나는 만큼 어두운 색으로 바뀐다 (12.10)
 *  - extraTargets 에 넣은 그림도 같이 나타났다 사라진다 (12.10)
 * 담당: 김보민
 */

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HoverFadeImage : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image target = null;          // 나타났다 사라질 이미지
    [SerializeField] private float fadeInTime = 0.2f;      // 나타나는 시간(초)
    [SerializeField] private float fadeOutTime = 0.3f;     // 사라지는 시간(초)
    [SerializeField] private float maxAlpha = 1f;          // 다 나타났을 때 불투명도
    [SerializeField] private bool hoverSoundEverywhere = false;  // 켜면 타이틀이 아니어도 올릴 때 소리
    [SerializeField] private bool changeTextColor = true;                                // 글씨 색도 같이 바꿀지
    [SerializeField] private Color normalTextColor = new Color(0.96f, 0.91f, 0.82f, 1f); // 평소 글씨 (밝은 크림)
    [SerializeField] private Color hoverTextColor = new Color(0.24f, 0.17f, 0.13f, 1f);  // 배경 위 글씨 (진한 갈색)

    [SerializeField] private Graphic[] extraTargets = new Graphic[0];                    // 같이 나타났다 사라질 그림 (타이틀 마름모 표시 등, 12.10)

    private TMP_Text[] _texts = new TMP_Text[0];

    private Coroutine _fade = null;

    private void Awake()
    {
        if (target == null)
        {
            target = GetComponent<Image>();
        }
        if (target != null)
        {
            // 투명해도 마우스를 감지하도록
            target.raycastTarget = true;
        }
        _texts = GetComponentsInChildren<TMP_Text>(true);
    }

    private void OnEnable()
    {
        SetAlpha(0f);
    }

    private void OnDisable()
    {
        _fade = null;
        SetAlpha(0f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        StartFade(maxAlpha, fadeInTime);

        // 진해질 때 소리 (타이틀 화면 버튼, 12.09)
        if (hoverSoundEverywhere == true || gameObject.scene.name == "Title")
        {
            AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StartFade(0f, fadeOutTime);
    }

    private void StartFade(float to, float time)
    {
        if (target == null || isActiveAndEnabled == false)
        {
            return;
        }
        if (_fade != null)
        {
            StopCoroutine(_fade);
        }
        _fade = StartCoroutine(Fade(to, time));
    }

    private IEnumerator Fade(float to, float time)
    {
        float from = target.color.a;
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        SetAlpha(to);
        _fade = null;
    }

    private void SetAlpha(float a)
    {
        if (target == null)
        {
            return;
        }
        Color c = target.color;
        c.a = a;
        target.color = c;
        for (int i = 0; i < extraTargets.Length; i++)
        {
            if (extraTargets[i] != null)
            {
                Color ec = extraTargets[i].color;
                ec.a = maxAlpha > 0.001f ? a / maxAlpha : 0f;
                extraTargets[i].color = ec;
            }
        }

        // 배경이 진해지는 만큼 글씨는 어둡게
        if (changeTextColor == true)
        {
            float k = maxAlpha > 0.001f ? Mathf.Clamp01(a / maxAlpha) : 0f;
            Color textColor = Color.Lerp(normalTextColor, hoverTextColor, k);
            for (int i = 0; i < _texts.Length; i++)
            {
                if (_texts[i] != null)
                {
                    _texts[i].color = textColor;
                }
            }
        }
    }
}
