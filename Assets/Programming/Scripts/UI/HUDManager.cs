/*
 * HUDManager.cs
 * 체력 / 방어력 / 정신력 바 실시간 갱신
 * 데미지 비네트 / 정신력 맥동 / 세트 효과 표시
 * 어둠 세트 [영혼] 스택 표시 (체력 바 위, 0 이면 숨김, 실행 중 자동 생성)
 * HUD 그림은 마우스를 막지 않음 (체력바 위에 커서가 가도 캐릭터 이동이 멈추지 않게, 12.10)
 * 담당: 김보민
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

// 세트 효과 표시용 데이터
[System.Serializable]
public class SetEffectHUDEntry
{
    public string setName;
    public string description;
    public Color color;
}

public class HUDManager : MonoBehaviour
{
    // ── 싱글톤 ────────────────────────────────────
    public static HUDManager Instance { get; private set; }

    // ── 체력 바 ───────────────────────────────────
    [Header("체력 바")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Image hpFill;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Color hpColorFull = new Color(0.22f, 0.82f, 0.42f);
    [SerializeField] private Color hpColorLow = new Color(0.90f, 0.20f, 0.20f);
    [SerializeField][Range(0f, 1f)] private float hpLowThreshold = 0.3f;

    // ── 방어력 바 ─────────────────────────────────
    [Header("방어력 바")]
    [SerializeField] private Slider defSlider;
    [SerializeField] private Image defFill;
    [SerializeField] private TMP_Text defText;
    [SerializeField] private Color defColor = new Color(0.40f, 0.70f, 1.00f);

    // ── 정신력 바 ─────────────────────────────────
    [Header("정신력 바")]
    [SerializeField] private Slider sanitySlider;
    [SerializeField] private Image sanityFill;
    [SerializeField] private TMP_Text sanityText;
    [SerializeField] private Color sanityColorFull = new Color(0.70f, 0.45f, 1.00f);
    [SerializeField] private Color sanityColorLow = new Color(0.30f, 0.10f, 0.50f);
    [SerializeField][Range(0f, 1f)] private float sanityLowThreshold = 0.3f;
    [SerializeField][Range(0f, 1f)] private float sanityPulseThreshold = 0.5f;

    // ── 지연 바 ───────────────────────────────────
    [Header("바 감소 지연 (Delay Bar)")]
    [SerializeField] private Image hpDelayFill;
    [SerializeField][Min(0f)] private float delayBarSpeed = 2.5f;

    // ── 데미지 비네트 ─────────────────────────────
    [Header("데미지 비네트")]
    [SerializeField] private Image vignetteImage;
    [SerializeField] private Color vignetteColorDamage = new Color(0.75f, 0.00f, 0.00f, 0.55f);
    [SerializeField] private Color vignetteColorSanity = new Color(0.20f, 0.00f, 0.30f, 0.60f);
    [SerializeField][Min(0f)] private float vignetteFadeInTime = 0.08f;
    [SerializeField][Min(0f)] private float vignetteHoldTime = 0.12f;
    [SerializeField][Min(0f)] private float vignetteFadeOutTime = 0.45f;
    [SerializeField][Min(0f)] private float sanityPulseSpeed = 1.8f;
    // 정신력이 0일 때 화면을 보라색으로 가득 채운 채 유지할 강도 (0~1)
    [SerializeField][Range(0f, 1f)] private float sanityZeroAlpha = 0.78f;

    // ── 정신력 0 전체 화면 보라 ───────────────────
    [Header("정신력 0 전체 화면 보라")]
    // 정신력 0일 때 화면 전체를 덮는 보라 오버레이 (화면 꽉 채운 Image 연결, 선택 사항)
    [SerializeField] private Image sanityFullScreenTint;
    [SerializeField][Range(0f, 1f)] private float sanityScreenTintAlpha = 0.35f;
    // 깜빡일 때 가장 옅어지는 지점의 강도 (이 값과 위 Alpha 사이를 왕복)
    [SerializeField][Range(0f, 1f)] private float sanityScreenTintMinAlpha = 0.05f;
    // 깜빡이는 속도 (작을수록 천천히 깜빡임)
    [SerializeField][Min(0f)] private float sanityScreenTintBlinkSpeed = 0.6f;
    // 전체 화면 보라가 나타나고 사라지는 속도
    [SerializeField][Min(0f)] private float sanityScreenTintSpeed = 2.5f;

    // ── 정신력 0 울렁임 (김보민 12.07) ───────────────
    [Header("정신력 0 울렁임")]
    // 울렁임 전체 세기 (0 이면 끔)
    [SerializeField][Range(0f, 1f)] private float sanityWobbleStrength = 1f;
    // 울렁임 빠르기 (작을수록 느릿하게 출렁임)
    [SerializeField][Min(0.05f)] private float sanityWobbleSpeed = 1f;
    // 화면이 볼록오목하게 일그러지는 렌즈 효과 사용
    [SerializeField] private bool sanityLensWobble = true;
    // 렌즈 일그러짐 최대 세기
    [SerializeField][Range(0f, 0.8f)] private float sanityLensAmount = 0.35f;
    // 가장자리 색 번짐 최대 세기
    [SerializeField][Range(0f, 1f)] private float sanityChromaAmount = 0.6f;
    // 시야 좁아짐: 화면 가장자리가 어두워지는 최대 세기 (12.08)
    [SerializeField][Range(0f, 1f)] private float sanityTunnelAmount = 0.55f;
    // 시야 좁아짐이 숨 쉬듯 출렁이는 폭
    [SerializeField][Range(0f, 0.3f)] private float sanityTunnelPulse = 0.08f;
    // 시야 가장자리 색 (검붉은 보라)
    [SerializeField] private Color sanityTunnelColor = new Color(0.08f, 0f, 0.1f, 1f);

    // ── 세트 효과 ─────────────────────────────────
    [Header("세트 효과")]
    [SerializeField] private List<SetEffectSlotUI> setEffectSlots;

    // ── [영혼] 스택 ───────────────────────────────
    [Header("[영혼] 스택 (체력 바 위)")]
    [SerializeField] private Vector2 soulOffset = new Vector2(0f, 6f);     // 체력 바 왼쪽 위에서 떨어진 거리
    [SerializeField] private float soulFontSize = 22f;
    [SerializeField] private Color soulColor = new Color(0.78f, 0.6f, 1f);

    private TMP_Text _soulText;
    private SetEffectController _boundSetEffect = null;

    // ── 내부 상태 ─────────────────────────────────
    private float hpRatio = 1f;
    private float defRatio = 1f;
    private float sanityRatio = 1f;

    // 울렁임 상태
    private float _fWobbleWeight = 0f;        // 0 에서 1, 정신력 0 이면 서서히 1
    private Volume _sanityVolume;             // 실행 중 만드는 화면 효과
    private LensDistortion _lensDistortion;
    private ChromaticAberration _chromatic;
    private Vignette _tunnel;                 // 시야 좁아짐 (화면 가장자리 어둡게)
    private VolumeProfile _sanityProfile;
    private Vector3 _vVignetteBaseScale = Vector3.one;
    private bool _bVignetteBaseSaved = false;
    private float hpDelayRatio = 1f;

    private Coroutine vignetteCoroutine;
    private Coroutine sanityPulseCoroutine;

    // 현재 연결된 PlayerStats (씬 전환으로 바뀌면 자동으로 다시 연결)
    private PlayerStats _boundStats = null;

    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // HUD 안의 그림, 글자가 마우스를 막지 않게 함
    // 위험: 막고 있으면 이동 키를 누른 채 커서가 체력바 위로 가면 목적지 갱신이 멈춰 캐릭터가 섬
    private void LetMouseThrough()
    {
        Graphic[] graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            // 클릭을 직접 받는 스크립트가 붙은 칸은 그대로 둠 (슬라이더 같은 표시용 Selectable 은 제외)
            UnityEngine.EventSystems.IEventSystemHandler handler = graphics[i].GetComponentInParent<UnityEngine.EventSystems.IEventSystemHandler>(true);
            if (handler != null && handler is Selectable == false)
            {
                continue;
            }
            graphics[i].raycastTarget = false;
        }
    }

    private void OnDestroy()
    {
        // 연결돼 있던 PlayerStats 이벤트에서 안전하게 해제
        if (_boundStats != null)
        {
            _boundStats.OnHealthChanged -= HandlePlayerHealthChanged;
            _boundStats.OnDefenseChanged -= HandlePlayerDefenseChanged;
            _boundStats.OnMentalChanged -= HandlePlayerMentalChanged;
        }
        UnbindSoul();

        // 실행 중 만든 화면 효과 정리
        if (_sanityProfile != null)
        {
            Destroy(_sanityProfile);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        LetMouseThrough();

        if (vignetteImage != null)
        {
            vignetteImage.color = Color.clear;
            vignetteImage.raycastTarget = false;
        }

        // 전체 화면 보라 오버레이는 처음엔 투명하게
        if (sanityFullScreenTint != null)
        {
            Color tintColor = sanityFullScreenTint.color;
            tintColor.a = 0f;
            sanityFullScreenTint.color = tintColor;
            sanityFullScreenTint.raycastTarget = false;
        }

        if (defFill != null)
        {
            defFill.color = defColor;
        }

        foreach (SetEffectSlotUI slot in setEffectSlots)
        {
            if (slot != null)
            {
                slot.SetInactive();
            }
        }

        CreateSoulText();

        // PlayerStats 에 연결 (없으면 Update 에서 생길 때 자동 연결)
        BindToPlayerStats();
    }

    // PlayerStats 에 이벤트를 연결한다. 같은 대상에 이미 연결돼 있으면 아무것도 안 한다.
    // 씬이 바뀌어 PlayerStats 가 새로 생기면 이전 것은 끊고 새 것에 다시 연결한다.
    // (타이틀 → 타운으로 시작했을 때 HUD 가 안 보이던 문제 해결)
    private void BindToPlayerStats()
    {
        PlayerStats stats = PlayerStats.Instance;

        // 이미 같은 대상에 연결돼 있으면 중복 연결하지 않는다
        if (stats == _boundStats)
        {
            return;
        }

        // 이전 대상 구독 해제
        if (_boundStats != null)
        {
            _boundStats.OnHealthChanged -= HandlePlayerHealthChanged;
            _boundStats.OnDefenseChanged -= HandlePlayerDefenseChanged;
            _boundStats.OnMentalChanged -= HandlePlayerMentalChanged;
        }

        _boundStats = stats;

        if (_boundStats == null)
        {
            return;
        }

        // 새 대상 구독 + 현재 값으로 즉시 갱신
        _boundStats.OnHealthChanged += HandlePlayerHealthChanged;
        _boundStats.OnDefenseChanged += HandlePlayerDefenseChanged;
        _boundStats.OnMentalChanged += HandlePlayerMentalChanged;

        // 분모는 고정 100 이 아니라 장비/세트 보너스가 반영된 실제 최대치를 사용
        UpdateHP(_boundStats.Health, _boundStats.MaxHealth);
        UpdateDef(_boundStats.Defense, PlayerStats.MAX_STAT);
        UpdateSanity(_boundStats.Mental, _boundStats.MaxMental);
        BindSoul();

        Debug.Log("[HUDManager] PlayerStats 연결 완료");
    }

    // ── PlayerStats 이벤트 핸들러 ─────────────────

    private void HandlePlayerHealthChanged(float hp)
    {
        float maxHp = _boundStats != null ? _boundStats.MaxHealth : PlayerStats.MAX_STAT;
        UpdateHP(hp, maxHp);
    }

    private void HandlePlayerDefenseChanged(float def)
    {
        UpdateDef(def, PlayerStats.MAX_STAT);
    }

    private void HandlePlayerMentalChanged(float men)
    {
        float maxMen = _boundStats != null ? _boundStats.MaxMental : PlayerStats.MAX_STAT;
        UpdateSanity(men, maxMen);
    }

    // ── [영혼] 스택 ───────────────────────────────

    // 체력 바 바로 위에 스택 글자를 만든다
    private void CreateSoulText()
    {
        if (_soulText != null || hpSlider == null)
        {
            return;
        }

        GameObject objSoul = new GameObject("SoulStackText");
        objSoul.transform.SetParent(hpSlider.transform, false);
        _soulText = objSoul.AddComponent<TextMeshProUGUI>();
        if (hpText != null)
        {
            _soulText.font = hpText.font;
        }
        _soulText.fontSize = soulFontSize;
        _soulText.fontStyle = FontStyles.Bold;
        _soulText.color = soulColor;
        _soulText.alignment = TextAlignmentOptions.BottomLeft;
        _soulText.raycastTarget = false;

        RectTransform trSoul = _soulText.rectTransform;
        trSoul.anchorMin = new Vector2(0f, 1f);
        trSoul.anchorMax = new Vector2(0f, 1f);
        trSoul.pivot = new Vector2(0f, 0f);
        trSoul.anchoredPosition = soulOffset;
        trSoul.sizeDelta = new Vector2(240f, soulFontSize + 8f);

        objSoul.SetActive(false);
    }

    // 플레이어의 SetEffectController 스택 변화 구독
    private void BindSoul()
    {
        SetEffectController setEffect = null;
        if (_boundStats != null)
        {
            setEffect = _boundStats.GetComponent<SetEffectController>();
        }
        if (setEffect == _boundSetEffect)
        {
            return;
        }

        UnbindSoul();
        _boundSetEffect = setEffect;
        if (_boundSetEffect == null)
        {
            UpdateSoul(0);
            return;
        }

        _boundSetEffect.OnSoulStacksChanged += UpdateSoul;
        UpdateSoul(_boundSetEffect.SoulStacks);
    }

    private void UnbindSoul()
    {
        if (_boundSetEffect != null)
        {
            _boundSetEffect.OnSoulStacksChanged -= UpdateSoul;
        }
        _boundSetEffect = null;
    }

    // 스택이 0 이면 숨기고, 있으면 "영혼 3 / 5"
    private void UpdateSoul(int stacks)
    {
        if (_soulText == null)
        {
            return;
        }

        bool show = stacks > 0;
        _soulText.gameObject.SetActive(show);
        if (show == false)
        {
            return;
        }

        int maxStacks = 0;
        if (_boundSetEffect != null)
        {
            maxStacks = _boundSetEffect.SoulMaxStacks;
        }
        _soulText.text = "영혼 " + stacks.ToString() + " / " + maxStacks.ToString();
    }

    private void Update()
    {
        // 씬 전환(타이틀 → 타운 등)으로 PlayerStats 가 새로 생기면 자동으로 다시 연결한다.
        // 이게 없으면 타이틀에서 시작했을 때 HUD 가 새 PlayerStats 에 연결되지 않아 안 보인다.
        if (PlayerStats.Instance != _boundStats)
        {
            BindToPlayerStats();
        }

        UpdateDelayBar();
        UpdateSanityScreenTint();
        UpdateSanityWobble();
    }

    // 정신력 0일 때 화면 전체를 보라색으로 덮고, 0보다 크면 서서히 걷어낸다
    private void UpdateSanityScreenTint()
    {
        if (sanityFullScreenTint == null)
        {
            return;
        }

        Color tintColor = sanityFullScreenTint.color;
        tintColor.r = vignetteColorSanity.r;
        tintColor.g = vignetteColorSanity.g;
        tintColor.b = vignetteColorSanity.b;

        if (sanityRatio <= 0f)
        {
            // 정신력 0: 숨 쉬듯 불규칙하게 짙어졌다 옅어지게 한다 (김보민 12.07)
            float blink = SanityWave(sanityScreenTintBlinkSpeed);
            float blinkAlpha = Mathf.Lerp(sanityScreenTintMinAlpha, sanityScreenTintAlpha, blink);
            tintColor.a = Mathf.MoveTowards(tintColor.a, blinkAlpha, sanityScreenTintSpeed * Time.unscaledDeltaTime);
        }
        else
        {
            // 정신력이 0보다 크면 서서히 걷어낸다
            tintColor.a = Mathf.MoveTowards(tintColor.a, 0f, sanityScreenTintSpeed * Time.unscaledDeltaTime);
        }

        sanityFullScreenTint.color = tintColor;
    }

    // 여러 물결을 겹친 0에서 1 사이 값, 일정하지 않게 출렁여 멀미 나는 느낌
    private float SanityWave(float _fSpeed)
    {
        float t = Time.unscaledTime * _fSpeed * sanityWobbleSpeed * 2f;
        float fWave = Mathf.Sin(t) * 0.5f;
        fWave += Mathf.Sin(t * 2.3f + 1.7f) * 0.3f;
        fWave += (Mathf.PerlinNoise(t * 0.6f, 0.37f) * 2f - 1f) * 0.2f;
        return Mathf.Clamp01(fWave * 0.5f + 0.5f);
    }

    // 정신력 0일 때 화면이 울렁이게 (비네트 흔들림 + 렌즈 일그러짐 + 색 번짐) (김보민 12.07)
    private void UpdateSanityWobble()
    {
        float fTarget = 0f;
        if (sanityRatio <= 0f)
        {
            fTarget = sanityWobbleStrength;
        }
        // 들어갈 때는 천천히, 회복하면 조금 빨리 빠짐
        float fRate = fTarget > _fWobbleWeight ? 0.6f : 1.5f;
        _fWobbleWeight = Mathf.MoveTowards(_fWobbleWeight, fTarget, fRate * Time.unscaledDeltaTime);

        float t = Time.unscaledTime * sanityWobbleSpeed;

        // 비네트를 천천히 부풀었다 줄였다, 살짝 기울여 가장자리가 출렁이게
        if (vignetteImage != null)
        {
            RectTransform rtVignette = vignetteImage.rectTransform;
            if (_bVignetteBaseSaved == false)
            {
                _vVignetteBaseScale = rtVignette.localScale;
                _bVignetteBaseSaved = true;
            }
            float fScale = 1f + (Mathf.Sin(t * 1.3f) * 0.04f + Mathf.Sin(t * 2.9f + 0.5f) * 0.02f) * _fWobbleWeight;
            float fScaleX = fScale + Mathf.Sin(t * 0.9f + 2f) * 0.03f * _fWobbleWeight;
            float fScaleY = fScale + Mathf.Sin(t * 1.1f) * 0.03f * _fWobbleWeight;
            rtVignette.localScale = new Vector3(_vVignetteBaseScale.x * fScaleX, _vVignetteBaseScale.y * fScaleY, _vVignetteBaseScale.z);
            float fRoll = (Mathf.Sin(t * 0.8f) * 1.5f + Mathf.Sin(t * 1.7f + 1f) * 0.7f) * _fWobbleWeight;
            rtVignette.localRotation = Quaternion.Euler(0f, 0f, fRoll);
        }

        if (sanityLensWobble == false)
        {
            if (_sanityVolume != null)
            {
                _sanityVolume.weight = 0f;
            }
            return;
        }
        if (_fWobbleWeight <= 0f && _sanityVolume == null)
        {
            return;
        }

        EnsureSanityVolume();
        _sanityVolume.weight = _fWobbleWeight;

        // 볼록오목이 번갈아 오고 가로세로가 따로 놀아 일렁이는 느낌
        float fLens = Mathf.Sin(t * 1.2f) * 0.7f + Mathf.Sin(t * 2.6f + 0.8f) * 0.3f;
        _lensDistortion.intensity.value = fLens * sanityLensAmount;
        _lensDistortion.xMultiplier.value = 0.75f + Mathf.Sin(t * 0.9f) * 0.25f;
        _lensDistortion.yMultiplier.value = 0.75f + Mathf.Cos(t * 0.7f + 1.3f) * 0.25f;
        _lensDistortion.center.value = new Vector2(0.5f + Mathf.Sin(t * 0.5f) * 0.04f, 0.5f + Mathf.Cos(t * 0.6f) * 0.04f);
        _chromatic.intensity.value = sanityChromaAmount * (0.5f + SanityWave(1.4f) * 0.5f);

        // 시야 좁아짐: 가장자리가 어둡게 조여 오고, 숨 쉬듯 살짝 넓어졌다 좁아짐 (12.08)
        float fTunnel = sanityTunnelAmount + (SanityWave(0.6f) - 0.5f) * 2f * sanityTunnelPulse;
        _tunnel.intensity.value = Mathf.Clamp01(fTunnel);
        _tunnel.center.value = _lensDistortion.center.value;
    }

    // 화면 효과(Volume)를 처음 필요할 때 한 번 만든다
    private void EnsureSanityVolume()
    {
        if (_sanityVolume != null)
        {
            return;
        }

        GameObject goVolume = new GameObject("SanityWobbleVolume");
        goVolume.transform.SetParent(transform, false);
        // 위험: 카메라 Volume Mask 가 Default 만 보므로 UI 레이어면 효과가 안 보임
        goVolume.layer = 0;

        _sanityVolume = goVolume.AddComponent<Volume>();
        _sanityVolume.isGlobal = true;
        _sanityVolume.priority = 100f;
        _sanityVolume.weight = 0f;

        _sanityProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        _lensDistortion = _sanityProfile.Add<LensDistortion>(true);
        _lensDistortion.scale.value = 1.05f; // 일그러질 때 가장자리 빈틈 가리기
        _chromatic = _sanityProfile.Add<ChromaticAberration>(true);
        _tunnel = _sanityProfile.Add<Vignette>(true);
        _tunnel.color.value = sanityTunnelColor;
        _tunnel.smoothness.value = 0.45f;   // 가장자리 번지는 정도
        _tunnel.rounded.value = true;       // 화면 비율과 상관없이 둥글게
        _sanityVolume.sharedProfile = _sanityProfile;
    }

    // ── 스탯 갱신 공개 API ────────────────────────

    // 체력 바 갱신 (PlayerStats에서 호출)
    public void UpdateHP(float current, float max)
    {
        float prev = hpRatio;
        hpRatio = Mathf.Clamp01(current / max);

        SetSlider(hpSlider, hpRatio);
        SetText(hpText, current, max);

        // 체력 비율에 따라 색상 결정
        if (hpFill != null)
        {
            bool isDangerZone = hpRatio <= hpLowThreshold;
            if (isDangerZone == true)
            {
                hpFill.color = Color.Lerp(Color.red, hpColorLow, hpRatio / hpLowThreshold);
            }
            else
            {
                hpFill.color = Color.Lerp(hpColorLow, hpColorFull, hpRatio);
            }
        }

        // 체력이 줄었을 때만 비네트 발동
        if (hpRatio < prev)
        {
            TriggerDamageVignette();
        }
    }

    // 방어력 바 갱신 (OnDefenseChanged 이벤트 수신)
    public void UpdateDef(float current, float max)
    {
        defRatio = Mathf.Clamp01(current / max);
        SetSlider(defSlider, defRatio);
        SetText(defText, current, max);
    }

    // 정신력 바 갱신 (PlayerStats에서 호출)
    public void UpdateSanity(float current, float max)
    {
        float prev = sanityRatio;
        sanityRatio = Mathf.Clamp01(current / max);

        SetSlider(sanitySlider, sanityRatio);
        SetText(sanityText, current, max);

        // 정신력 비율에 따라 색상 결정
        if (sanityFill != null)
        {
            bool isLowZone = sanityRatio <= sanityLowThreshold;
            if (isLowZone == true)
            {
                sanityFill.color = Color.Lerp(Color.magenta, sanityColorLow, sanityRatio / sanityLowThreshold);
            }
            else
            {
                sanityFill.color = Color.Lerp(sanityColorLow, sanityColorFull, sanityRatio);
            }
        }

        // 정신력이 줄었을 때 비네트 발동
        if (sanityRatio < prev)
        {
            TriggerSanityVignette();
        }

        // 임계값 이하: 맥동 시작 / 초과: 맥동 중지
        if (sanityRatio <= sanityPulseThreshold)
        {
            StartSanityPulse();
        }
        else
        {
            StopSanityPulse();
        }
    }

    // ── 비네트 공개 API ───────────────────────────

    // 체력 피해 비네트 (빨간색)
    public void TriggerDamageVignette()
    {
        if (vignetteImage == null)
        {
            return;
        }
        if (vignetteCoroutine != null)
        {
            StopCoroutine(vignetteCoroutine);
        }
        vignetteCoroutine = StartCoroutine(PlayVignette(vignetteColorDamage));
    }

    // 정신력 피해 비네트 (보라색)
    public void TriggerSanityVignette()
    {
        if (vignetteImage == null)
        {
            return;
        }
        if (vignetteCoroutine != null)
        {
            StopCoroutine(vignetteCoroutine);
        }
        vignetteCoroutine = StartCoroutine(PlayVignette(vignetteColorSanity));
    }

    // ── 세트 효과 공개 API ────────────────────────

    // 현재 발동 중인 세트 효과 목록으로 HUD 갱신
    public void UpdateSetEffects(List<SetEffectHUDEntry> activeList)
    {
        for (int i = 0; i < setEffectSlots.Count; i++)
        {
            if (setEffectSlots[i] == null)
            {
                continue;
            }

            if (i < activeList.Count)
            {
                setEffectSlots[i].SetActive(activeList[i]);
            }
            else
            {
                setEffectSlots[i].SetInactive();
            }
        }
    }

    // ── 내부 유틸 ─────────────────────────────────

    private void SetSlider(Slider slider, float ratio)
    {
        if (slider == null)
        {
            return;
        }
        slider.value = ratio;
    }

    private void SetText(TMP_Text label, float current, float max)
    {
        if (label == null)
        {
            return;
        }
        label.text = Mathf.CeilToInt(current).ToString() + " / " + Mathf.CeilToInt(max).ToString();
    }

    // ── 지연 바 ───────────────────────────────────

    private void UpdateDelayBar()
    {
        if (hpDelayFill == null)
        {
            return;
        }

        if (hpDelayRatio > hpRatio)
        {
            hpDelayRatio = Mathf.MoveTowards(
                hpDelayRatio, hpRatio, delayBarSpeed * Time.deltaTime);
            hpDelayFill.fillAmount = hpDelayRatio;
        }
        else
        {
            hpDelayRatio = hpRatio;
            hpDelayFill.fillAmount = hpDelayRatio;
        }
    }

    // ── 비네트 코루틴 ─────────────────────────────

    private IEnumerator PlayVignette(Color targetColor)
    {
        yield return FadeVignette(Color.clear, targetColor, vignetteFadeInTime);
        yield return new WaitForSecondsRealtime(vignetteHoldTime);
        yield return FadeVignette(targetColor, Color.clear, vignetteFadeOutTime);

        vignetteCoroutine = null;

        // 정신력 임계값 이하라면 맥동 재개
        if (sanityRatio <= sanityPulseThreshold)
        {
            StartSanityPulse();
        }
    }

    private IEnumerator FadeVignette(Color from, Color to, float duration)
    {
        if (duration <= 0f)
        {
            vignetteImage.color = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            vignetteImage.color = Color.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        vignetteImage.color = to;
    }

    // ── 정신력 맥동 ───────────────────────────────

    private void StartSanityPulse()
    {
        // 비네트 이미지가 미할당이면 맥동 자체를 건너뜀
        if (vignetteImage == null)
        {
            return;
        }
        if (sanityPulseCoroutine != null)
        {
            return;
        }
        sanityPulseCoroutine = StartCoroutine(SanityPulseLoop());
    }

    private void StopSanityPulse()
    {
        if (sanityPulseCoroutine == null)
        {
            return;
        }
        StopCoroutine(sanityPulseCoroutine);
        sanityPulseCoroutine = null;

        if (vignetteCoroutine == null && vignetteImage != null)
        {
            vignetteImage.color = Color.clear;
        }
    }

    private IEnumerator SanityPulseLoop()
    {
        while (sanityRatio <= sanityPulseThreshold)
        {
            // 비네트 재생 중이면 양보
            if (vignetteCoroutine != null)
            {
                yield return null;
                continue;
            }

            // 정신력이 0이면 진한 보라를 유지하되 숨 쉬듯 출렁이게 한다 (김보민 12.07)
            if (sanityRatio <= 0f)
            {
                float fZeroAlpha = sanityZeroAlpha * Mathf.Lerp(0.6f, 1f, SanityWave(0.8f));
                Color fullColor = new Color(
                    vignetteColorSanity.r,
                    vignetteColorSanity.g,
                    vignetteColorSanity.b,
                    fZeroAlpha);
                vignetteImage.color = fullColor;
                yield return null;
                continue;
            }

            // 정신력이 낮을수록 강하게 맥동
            float intensity = Mathf.Lerp(0.45f, 0.10f, sanityRatio / sanityPulseThreshold);
            Color pulseColor = new Color(
                vignetteColorSanity.r,
                vignetteColorSanity.g,
                vignetteColorSanity.b,
                intensity);

            float t = Mathf.PingPong(Time.unscaledTime * sanityPulseSpeed, 1f);
            vignetteImage.color = Color.Lerp(Color.clear, pulseColor, t);
            yield return null;
        }

        if (vignetteCoroutine == null && vignetteImage != null)
        {
            vignetteImage.color = Color.clear;
        }
        sanityPulseCoroutine = null;
    }
}

// ── 세트 효과 슬롯 UI 컴포넌트 ───────────────────

[System.Serializable]
public class SetEffectSlotUI : MonoBehaviour
{
    [Header("바인딩")]
    [SerializeField] private Image iconBackground;
    [SerializeField] private TMP_Text setNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("발동 / 미발동 투명도")]
    [SerializeField][Range(0f, 1f)] private float activeAlpha = 1.0f;
    [SerializeField][Range(0f, 1f)] private float inactiveAlpha = 0.25f;

    [Header("전환 속도")]
    [SerializeField][Min(0f)] private float transitionSpeed = 6f;

    private float _targetAlpha;
    private Coroutine _transCoroutine;

    // ── 공개 메서드 ───────────────────────────────

    public void SetActive(SetEffectHUDEntry entry)
    {
        if (setNameText != null)
        {
            setNameText.text = entry.setName;
        }
        if (descriptionText != null)
        {
            descriptionText.text = entry.description;
        }
        if (iconBackground != null)
        {
            iconBackground.color = entry.color;
        }

        TransitionAlpha(activeAlpha);
    }

    public void SetInactive()
    {
        TransitionAlpha(inactiveAlpha);
    }

    // ── 내부 ──────────────────────────────────────

    private void TransitionAlpha(float target)
    {
        if (canvasGroup == null)
        {
            return;
        }
        _targetAlpha = target;
        if (_transCoroutine != null)
        {
            StopCoroutine(_transCoroutine);
        }
        _transCoroutine = StartCoroutine(FadeAlpha(target));
    }

    private IEnumerator FadeAlpha(float target)
    {
        while (Mathf.Approximately(canvasGroup.alpha, target) == false)
        {
            canvasGroup.alpha = Mathf.MoveTowards(
                canvasGroup.alpha, target, transitionSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
        canvasGroup.alpha = target;
        _transCoroutine = null;
    }
}