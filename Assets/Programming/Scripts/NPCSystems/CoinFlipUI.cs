/*
 * CoinFlipUI.cs
 * 강화 시도 시 코인 앞면/뒷면 연출 및 결과 표시
 * 12.07 화려하게: 코인이 위로 튀어 올랐다 떨어지며 진짜 동전처럼 뒤집힘, 뒤에 빛 번짐,
 *       성공은 금빛 번쩍 + 작은 코인 터짐 + 크게 튀는 효과, 실패는 붉은 번쩍 + 흔들림 + 회색 파편
 *       (그림 파일 추가 없이 코드로 만듦. 수치는 인스펙터 '화려한 연출' 칸에서 조절)
 * 담당: 김보민
 */

using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class CoinFlipUI : MonoBehaviour
{
    public static CoinFlipUI Instance { get; private set; }

    [Header("UI References")]
    public GameObject coinObject;
    public Image coinImage;
    public Sprite headsSprite; // 앞면 (성공)
    public Sprite tailsSprite; // 뒷면 (실패)

    [Header("Animation Settings")]
    public float flipDuration = 2f;
    // 초당 앞뒤 전환 횟수 (높을수록 빠르게 돌아가 보임)
    public float flipFrequency = 8f;
    public AnimationCurve flipCurve;

    [Header("Result Display")]
    public GameObject resultPanel;
    public TMP_Text resultText;
    // 예전 색 칸 (지금은 아래 '결과 글씨' 칸의 색을 씀)
    public Color successColor = Color.green;
    public Color failColor = Color.red;

    [Header("배경 (강화 연출 중에만 보임)")]
    [Tooltip("코인 연출 뒤 어두운 배경. 비워두면 이 오브젝트의 Image 를 쓴다")]
    public Image backgroundImage;

    [Header("Scale Animation")]
    // 애니메이션 중 코인 크기 진동폭
    public float scaleAmplitude = 0.15f;

    [Header("화려한 연출")]
    public float tossHeight = 70f;                                   // 코인이 튀어 오르는 높이(UI 픽셀)
    public int burstCount = 26;                                      // 결과 때 튀는 조각 수
    public float burstDistance = 320f;                               // 조각이 날아가는 거리
    public float burstDuration = 0.9f;                               // 조각이 사라지기까지 시간(초)
    public Color glowColor = new Color(1f, 0.85f, 0.35f, 0.55f);     // 코인 뒤 빛
    public Color successFlash = new Color(1f, 0.92f, 0.55f, 0.55f);  // 성공 번쩍
    public Color failFlash = new Color(0.8f, 0.1f, 0.1f, 0.45f);     // 실패 번쩍
    public float landPunch = 1.45f;                                  // 결과 때 코인이 커졌다 돌아오는 배율

    [Header("결과 글씨 (게임 UI 색에 맞춘 금빛 계열)")]
    public Color resultSuccessColor = new Color(1f, 0.84f, 0.4f, 1f);    // 성공: 밝은 금색
    public Color resultFailColor = new Color(0.8f, 0.42f, 0.36f, 1f);    // 실패: 바랜 붉은 갈색
    [Range(0f, 0.5f)] public float resultThickness = 0.25f;            // 글씨 두께 (굵게 위에 더 두껍게, 0 이면 굵게만)

    private bool _isFlipping = false;
    private Image _glow = null;          // 코인 뒤 빛
    private Image _flash = null;         // 화면 번쩍
    private Vector2 _coinBasePos = Vector2.zero;
    private Vector3 _resultBaseScale = Vector3.one;
    private Vector3 _coinBaseScale = Vector3.one;  // 처음 코인 크기 (연출 중 닫혀도 이 값으로 복구)

    // CoinImage 에 원래 넣어둔 그림 (앞면/뒷면 칸이 비었을 때 대신 쓰는 기본 코인 그림)
    private Sprite _defaultCoinSprite = null;

    // 애니메이션 완료 후 결과를 전달받을 콜백
    // true = 성공(앞면), false = 실패(뒷면)
    private System.Action<bool> _onComplete = null;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // CoinImage 에 인스펙터로 넣어둔 코인 그림을 미리 저장해 둔다 (기본 그림)
        if (coinImage != null)
        {
            _defaultCoinSprite = coinImage.sprite;
        }

        // 배경은 평소에 숨긴다 (이 오브젝트는 켜둬야 Instance 가 유지되므로 Image 만 끈다)
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }
        SetBackgroundVisible(false);

        _coinBaseScale = coinObject.transform.localScale;
        RectTransform startRect = coinObject.GetComponent<RectTransform>();
        if (startRect != null)
        {
            _coinBasePos = startRect.anchoredPosition;
        }
        coinObject.SetActive(false);
        _resultBaseScale = resultPanel.transform.localScale;
        resultPanel.SetActive(false);
    }

    // 배경 보이기/숨기기
    private void SetBackgroundVisible(bool visible)
    {
        if (backgroundImage != null)
        {
            backgroundImage.enabled = visible;
        }
    }

    // 앞면 그림 (앞면 칸이 비어 있으면 CoinImage 에 넣어둔 기본 그림을 쓴다)
    private Sprite GetHeadsSprite()
    {
        if (headsSprite != null)
        {
            return headsSprite;
        }
        return _defaultCoinSprite;
    }

    // 뒷면 그림 (뒷면 칸이 비어 있으면 CoinImage 에 넣어둔 기본 그림을 쓴다)
    private Sprite GetTailsSprite()
    {
        if (tailsSprite != null)
        {
            return tailsSprite;
        }
        return _defaultCoinSprite;
    }

    // ─────────────────────── 공개 API ───────────────────────

    /// <summary>
    /// 코인 플립 연출 시작
    /// successRate: 0~1 범위 성공 확률
    /// onComplete: 애니메이션 완료 후 호출 (true = 성공, false = 실패)
    /// 강화 실제 처리는 onComplete 콜백 안에서 해야 함
    /// </summary>
    public bool PlayCoinFlip(float successRate, System.Action<bool> onComplete = null)
    {
        if (_isFlipping == true)
        {
            return false;
        }

        // 결과를 미리 결정해두고 애니메이션 후 콜백으로 전달
        bool result = Random.value <= successRate;
        _onComplete = onComplete;

        StartCoroutine(CoinFlipAnimation(result));
        return true;
    }

    /// <summary>외부에서 강제로 닫을 때 사용 (씬 전환 등)</summary>
    public void ForceHide()
    {
        StopAllCoroutines();
        // 연출 중에 닫혀도 빛, 번쩍, 조각이 남지 않게
        SetGlow(0f, 1f);
        if (_flash != null)
        {
            _flash.color = new Color(1f, 1f, 1f, 0f);
        }
        if (coinObject.transform.parent != null)
        {
            Transform parent = coinObject.transform.parent;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                if (parent.GetChild(i).name == "CoinBurst")
                {
                    Destroy(parent.GetChild(i).gameObject);
                }
            }
        }
        resultPanel.transform.localScale = _resultBaseScale;
        coinObject.transform.localScale = _coinBaseScale;
        RectTransform hideRect = coinObject.GetComponent<RectTransform>();
        if (hideRect != null)
        {
            hideRect.anchoredPosition = _coinBasePos;
        }
        coinObject.SetActive(false);
        resultPanel.SetActive(false);
        SetBackgroundVisible(false);
        _isFlipping = false;
        _onComplete = null;
    }

    // ─────────────────────── 애니메이션 코루틴 ───────────────────────

    private IEnumerator CoinFlipAnimation(bool result)
    {
        _isFlipping = true;
        SetBackgroundVisible(true);
        coinObject.SetActive(true);
        resultPanel.SetActive(false);
        EnsureEffects();

        AudioManager.Instance?.PlaySFX(SFXClip.CoinFlip);

        RectTransform coinRect = coinObject.GetComponent<RectTransform>();
        Vector3 originalScale = _coinBaseScale;

        float elapsed = 0f;
        float angle = 0f;
        coinImage.sprite = GetHeadsSprite();
        SetGlow(0f, 1f);

        while (elapsed < flipDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / flipDuration;

            // flipCurve: 처음엔 빠르게, 끝으로 갈수록 느려지도록 설정
            float speed = 1f;
            if (flipCurve != null && flipCurve.length > 0)
            {
                speed = flipCurve.Evaluate(progress);
            }
            angle += flipFrequency * speed * Mathf.PI * Time.deltaTime;

            // 진짜 동전처럼 옆으로 얇아졌다 넓어지며 뒤집힘, 얇아지는 순간 앞뒷면 바뀜
            float c = Mathf.Cos(angle);
            bool heads = c >= 0f;
            coinImage.sprite = heads == true ? GetHeadsSprite() : GetTailsSprite();
            float width = Mathf.Max(Mathf.Abs(c), 0.06f);
            coinObject.transform.localScale = new Vector3(originalScale.x * width, originalScale.y, originalScale.z);

            // 위로 튀어 올랐다가 떨어짐 (코인 창 위쪽을 넘지 않게)
            if (coinRect != null)
            {
                float lift = Mathf.Sin(progress * Mathf.PI) * Mathf.Min(tossHeight, MaxLift(coinRect));
                coinRect.anchoredPosition = _coinBasePos + new Vector2(0f, lift);
            }

            // 뒤 빛이 커지며 맥박처럼 깜빡
            float pulse = 0.75f + Mathf.Sin(elapsed * 10f) * 0.25f;
            SetGlow(progress * pulse, 1.4f + progress * 0.8f);

            yield return null;
        }

        // 착지
        coinObject.transform.localScale = originalScale;
        if (coinRect != null)
        {
            coinRect.anchoredPosition = _coinBasePos;
        }

        // 최종 결과 스프라이트 고정
        if (result == true)
        {
            coinImage.sprite = GetHeadsSprite();
            ShowResult("강화 성공!", resultSuccessColor);
            AudioManager.Instance?.PlaySFX(SFXClip.EnhanceSuccess);
            StartCoroutine(Flash(successFlash, 0.5f));
            StartCoroutine(Burst(true));
            StartCoroutine(Punch(originalScale, landPunch, 0.35f));
            StartCoroutine(GlowBurst(2.8f, 0.7f));
        }
        else
        {
            coinImage.sprite = GetTailsSprite();
            ShowResult("강화 실패", resultFailColor);
            AudioManager.Instance?.PlaySFX(SFXClip.EnhanceFail);
            SetGlow(0f, 1f);
            StartCoroutine(Flash(failFlash, 0.4f));
            StartCoroutine(Burst(false));
            StartCoroutine(Shake(coinRect, 18f, 0.45f));
        }
        StartCoroutine(Punch(resultPanel.transform, _resultBaseScale, 1.3f, 0.3f));

        // 결과 표시 후 콜백 실행 (강화 실제 처리 시점)
        if (_onComplete != null)
        {
            _onComplete.Invoke(result);
            _onComplete = null;
        }

        yield return new WaitForSeconds(1.5f);

        coinObject.transform.localScale = originalScale;
        if (coinRect != null)
        {
            coinRect.anchoredPosition = _coinBasePos;
        }
        SetGlow(0f, 1f);
        coinObject.SetActive(false);
        resultPanel.SetActive(false);
        SetBackgroundVisible(false);

        _isFlipping = false;
    }

    // ─────────────────────── 화려한 연출 ───────────────────────

    // 코인이 부모 창 위쪽 테두리를 넘지 않는 최대 높이
    private float MaxLift(RectTransform coinRect)
    {
        RectTransform parent = coinRect.parent as RectTransform;
        if (parent == null)
        {
            return tossHeight;
        }
        float top = parent.rect.yMax;
        float coinTop = coinRect.localPosition.y - (coinRect.anchoredPosition.y - _coinBasePos.y) + coinRect.rect.height * coinRect.localScale.y * (1f - coinRect.pivot.y);
        return Mathf.Max(0f, top - coinTop);
    }

    // 빛, 번쩍 이미지를 처음 한 번 만든다 (그림 파일 없이)
    private void EnsureEffects()
    {
        Transform parent = coinObject.transform.parent;
        if (_glow == null && parent != null)
        {
            GameObject g = new GameObject("CoinGlow", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(parent, false);
            g.transform.SetSiblingIndex(coinObject.transform.GetSiblingIndex());
            RectTransform gr = g.GetComponent<RectTransform>();
            RectTransform cr = coinObject.GetComponent<RectTransform>();
            if (cr != null)
            {
                gr.anchorMin = cr.anchorMin;
                gr.anchorMax = cr.anchorMax;
                gr.pivot = cr.pivot;
                gr.anchoredPosition = cr.anchoredPosition;
                gr.sizeDelta = cr.sizeDelta;
            }
            _glow = g.GetComponent<Image>();
            _glow.sprite = _defaultCoinSprite;
            _glow.raycastTarget = false;
            _glow.preserveAspect = true;
        }
        if (_flash == null)
        {
            GameObject f = new GameObject("CoinFlash", typeof(RectTransform), typeof(Image));
            f.transform.SetParent(transform, false);
            f.transform.SetAsLastSibling();
            RectTransform fr = f.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = Vector2.one;
            fr.offsetMin = Vector2.zero;
            fr.offsetMax = Vector2.zero;
            _flash = f.GetComponent<Image>();
            _flash.raycastTarget = false;
            _flash.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    // 코인 뒤 빛 (진하기, 크기)
    private void SetGlow(float strength, float size)
    {
        if (_glow == null)
        {
            return;
        }
        Color c = glowColor;
        c.a = glowColor.a * Mathf.Clamp01(strength);
        _glow.color = c;
        _glow.transform.localScale = Vector3.one * size;
        RectTransform gr = _glow.rectTransform;
        RectTransform cr = coinObject.GetComponent<RectTransform>();
        if (cr != null)
        {
            gr.anchoredPosition = cr.anchoredPosition;
        }
        _glow.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
    }

    // 성공 때 빛이 크게 퍼지며 사라짐
    private IEnumerator GlowBurst(float maxSize, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = t / time;
            SetGlow(1f - k, Mathf.Lerp(1.6f, maxSize, k));
            yield return null;
        }
        SetGlow(0f, 1f);
    }

    // 화면 전체가 잠깐 번쩍
    private IEnumerator Flash(Color color, float time)
    {
        if (_flash == null)
        {
            yield break;
        }
        _flash.transform.SetAsLastSibling();
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            Color c = color;
            c.a = color.a * (1f - t / time);
            _flash.color = c;
            yield return null;
        }
        _flash.color = new Color(1f, 1f, 1f, 0f);
    }

    // 크게 튀었다가 원래 크기로
    private IEnumerator Punch(Vector3 baseScale, float peak, float time)
    {
        yield return Punch(coinObject.transform, baseScale, peak, time);
    }

    private IEnumerator Punch(Transform target, Vector3 baseScale, float peak, float time)
    {
        if (target == null)
        {
            yield break;
        }
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = t / time;
            // 처음에 확 커졌다가 부드럽게 돌아옴
            float s = Mathf.Lerp(peak, 1f, 1f - (1f - k) * (1f - k));
            target.localScale = baseScale * s;
            yield return null;
        }
        target.localScale = baseScale;
    }

    // 좌우로 흔들림 (실패)
    private IEnumerator Shake(RectTransform target, float power, float time)
    {
        if (target == null)
        {
            yield break;
        }
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float fade = 1f - t / time;
            float x = Mathf.Sin(t * 70f) * power * fade;
            target.anchoredPosition = _coinBasePos + new Vector2(x, 0f);
            yield return null;
        }
        target.anchoredPosition = _coinBasePos;
    }

    // 결과 때 조각이 사방으로 튐 (성공은 작은 금화, 실패는 회색 파편)
    private IEnumerator Burst(bool success)
    {
        Transform parent = coinObject.transform.parent;
        if (parent == null || burstCount <= 0)
        {
            yield break;
        }
        RectTransform cr = coinObject.GetComponent<RectTransform>();
        Vector3 coinLocal = coinObject.transform.localPosition;
        // 조각이 튈 수 있는 범위 = 코인이 들어 있는 창 안쪽
        Rect area = new Rect(-2000f, -2000f, 4000f, 4000f);
        RectTransform parentRect = parent as RectTransform;
        if (parentRect != null)
        {
            area = parentRect.rect;
        }
        float size = 28f;
        if (cr != null)
        {
            size = Mathf.Max(cr.rect.width, 40f) * 0.18f;
        }

        int count = success == true ? burstCount : burstCount / 2;
        RectTransform[] parts = new RectTransform[count];
        Image[] images = new Image[count];
        Vector2[] velocity = new Vector2[count];
        float[] spin = new float[count];
        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("CoinBurst", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(parent, false);
            RectTransform pr = p.GetComponent<RectTransform>();
            if (cr != null)
            {
                pr.anchorMin = cr.anchorMin;
                pr.anchorMax = cr.anchorMax;
            }
            pr.localPosition = cr != null ? coinLocal : Vector3.zero;
            float scale = Random.Range(0.6f, 1.3f);
            pr.sizeDelta = new Vector2(size * scale, size * scale);
            Image img = p.GetComponent<Image>();
            img.raycastTarget = false;
            if (success == true)
            {
                img.sprite = _defaultCoinSprite;
                img.preserveAspect = true;
                img.color = new Color(1f, Random.Range(0.8f, 1f), Random.Range(0.4f, 0.8f), 1f);
            }
            else
            {
                img.color = new Color(0.45f, 0.42f, 0.42f, 1f);
            }
            float dir = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            float speed = burstDistance * Random.Range(0.6f, 1.2f) / burstDuration;
            velocity[i] = new Vector2(Mathf.Cos(dir), Mathf.Sin(dir)) * speed;
            spin[i] = Random.Range(-540f, 540f);
            parts[i] = pr;
            images[i] = img;
        }

        float t = 0f;
        float gravity = success == true ? 500f : 900f;
        while (t < burstDuration)
        {
            float dt = Time.deltaTime;
            t += dt;
            float fade = 1f - t / burstDuration;
            for (int i = 0; i < count; i++)
            {
                if (parts[i] == null)
                {
                    continue;
                }
                velocity[i] += new Vector2(0f, -gravity * dt);
                Vector3 lp = parts[i].localPosition + (Vector3)(velocity[i] * dt);
                // 창 테두리에 닿으면 튕겨서 안쪽에 머무름
                float half = parts[i].sizeDelta.x * 0.5f;
                if (lp.x < area.xMin + half)
                {
                    lp.x = area.xMin + half;
                    velocity[i].x = Mathf.Abs(velocity[i].x) * 0.6f;
                }
                if (lp.x > area.xMax - half)
                {
                    lp.x = area.xMax - half;
                    velocity[i].x = -Mathf.Abs(velocity[i].x) * 0.6f;
                }
                if (lp.y < area.yMin + half)
                {
                    lp.y = area.yMin + half;
                    velocity[i].y = Mathf.Abs(velocity[i].y) * 0.5f;
                }
                if (lp.y > area.yMax - half)
                {
                    lp.y = area.yMax - half;
                    velocity[i].y = -Mathf.Abs(velocity[i].y) * 0.6f;
                }
                parts[i].localPosition = lp;
                parts[i].Rotate(0f, 0f, spin[i] * dt);
                Color c = images[i].color;
                c.a = fade;
                images[i].color = c;
            }
            yield return null;
        }
        for (int i = 0; i < count; i++)
        {
            if (parts[i] != null)
            {
                Destroy(parts[i].gameObject);
            }
        }
    }

    // ─────────────────────── 내부 유틸 ───────────────────────

    private void ShowResult(string message, Color color)
    {
        resultPanel.SetActive(true);

        if (resultText != null)
        {
            resultText.text = message;
            resultText.color = color;
            // 테두리 없이 굵고 두꺼운 글씨
            resultText.fontStyle = FontStyles.Bold;
            resultText.outlineWidth = 0f;
            Material mat = resultText.fontMaterial;
            if (mat != null && mat.HasProperty(ShaderUtilities.ID_FaceDilate) == true)
            {
                mat.SetFloat(ShaderUtilities.ID_FaceDilate, resultThickness);
            }
        }
    }
}