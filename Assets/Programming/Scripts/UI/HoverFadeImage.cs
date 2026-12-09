/*
 * HoverFadeImage.cs
 * 마우스를 올리면 이미지가 서서히 나타나고(페이드 인), 떼면 서서히 사라진다(페이드 아웃)
 *  - 버튼 오브젝트에 붙인다. 대상 이미지를 비우면 같은 오브젝트의 Image 를 쓴다
 *  - 처음에는 안 보이게 시작한다
 *  - 일시정지 중에도 동작하도록 실제 시간 기준
 *  - 타이틀 화면에서는 마우스를 올릴 때 상점창 열릴 때와 같은 소리(UIOpen) (12.09)
 * 담당: 김보민
 */

using System.Collections;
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
    }
}
