using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// AudioManager
/// - BGM : 마을 / 층별(1~3층) / 3층 보스 구역 / 전투 상황별 트랙 관리
///         즉시 전환 & 크로스페이드 모두 지원
/// - SFX : 오디오 풀링으로 다수 동시 재생 지원
/// - 볼륨 : PlayerPrefs 영구 저장
///
/// [사용법]
///   AudioManager.Instance.PlayBGM(BGMTrack.Town);
///   AudioManager.Instance.PlayBGM(BGMTrack.Floor1, fadeTime: 1.5f);
///   AudioManager.Instance.PlaySFX(SFXClip.CoinFlip);
///   AudioManager.Instance.SetBGMVolume(0.8f);
/// - 3층 보스(니드호그)가 화면에 처음 보이면 보스 BGM(Floor3Boss)으로 바꾸고, 그 층에 있는 동안 유지 (12.11)
/// - 12.14: 3층 BossArenaZone 상자 안이면 보스 BGM, 밖으로 나가면 3층 BGM, 보스를 처치하면 BGM 끔
/// </summary>

// ───────────────────────────────────────────
// 열거형 — 트랙/클립 추가 시 여기에만 추가
// ───────────────────────────────────────────

public enum BGMTrack
{
    None,
    Town,       // 마을
    Floor1,     // 1층 — 위그드라실의 가호
    Floor2,     // 2층 — 썩어가는 뿌리
    Floor3,     // 3층 — 심연의 둥지 입구
    Floor3Boss, // 3층 보스 구역 (니드호그). 위험: 순서 유지 (기존 Floor4 자리, 인스펙터 값이 번호로 저장됨)
    Battle,     // 전투 (보스 등 별도 전투 BGM)
    Ending,     // 엔딩
    Title,      // 타이틀 화면 (12.09 추가, 인스펙터 번호 유지를 위해 맨 뒤에)
}

public enum SFXClip
{
    // 강화 시스템
    CoinFlip,
    EnhanceSuccess,
    EnhanceFail,

    // 각인 시스템
    InscribeApply,
    InscribeReset,

    // 인벤토리 / 장비
    ItemPickup,
    ItemEquip,
    ItemDrop,

    // 전투
    AttackDagger,
    AttackSword,
    AttackSpear,
    PlayerHit,
    PlayerDeath,
    EnemyHit,
    EnemyDeath,

    // UI
    UIOpen,
    UIClose,
    UIClick,
    UIError,

    // 세트 효과 발동
    SetEffectActivate,

    // 환경
    KeyPickup,
    DoorOpen,

    // 12.09 추가 (인스펙터 번호 유지를 위해 맨 뒤에만 추가)
    DungeonPopup,   // 던전 입장 확인창 뜰 때
    StorageOpen,    // 창고(상자) 열고 닫기
    FootstepWalk,   // 걷는 발소리
    FootstepRun,    // 뛰는 발소리
    HitDagger,      // 단검으로 몬스터를 맞혔을 때
    HitSword,       // 장검으로 몬스터를 맞혔을 때
    HitSpear,       // 창으로 몬스터를 맞혔을 때
    ItemPlace,      // 인벤토리, 창고 안에서 아이템 옮겨 놓기
    UIButton,       // UI 버튼 누를 때 (타이핑 소리를 짧게 자른 것)
}

// ───────────────────────────────────────────
// Inspector 바인딩용 데이터 클래스
// ───────────────────────────────────────────

[System.Serializable]
public class BGMEntry
{
    public BGMTrack track;
    public AudioClip clip;
}

[System.Serializable]
public class SFXEntry
{
    public SFXClip sfx;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.9f, 1.1f)] public float pitchMin = 1f;
    [Range(0.9f, 1.1f)] public float pitchMax = 1f;
}

// ───────────────────────────────────────────
// AudioManager 본체
// ───────────────────────────────────────────

public class AudioManager : MonoBehaviour
{
    // ── 싱글톤 ──────────────────────────────
    public static AudioManager Instance { get; private set; }

    // ── Inspector 설정 ───────────────────────
    [Header("BGM 트랙 목록")]
    [SerializeField] private List<BGMEntry> bgmEntries = new();

    [Header("SFX 클립 목록")]
    [SerializeField] private List<SFXEntry> sfxEntries = new();

    [Header("풀링")]
    [SerializeField] private int sfxPoolSize = 10;

    [Header("기본 볼륨 (첫 실행 시 적용)")]
    [SerializeField] [Range(0f, 1f)] private float defaultBGMVolume = 0.7f;
    [SerializeField] [Range(0f, 1f)] private float defaultSFXVolume = 0.9f;

    // ── PlayerPrefs 키 ───────────────────────
    private const string KEY_BGM_VOL = "BGMVolume";
    private const string KEY_SFX_VOL = "SFXVolume";

    // ── 내부 상태 ────────────────────────────
    private AudioSource bgmSourceA;        // 크로스페이드 채널 A
    private readonly Dictionary<AudioSource, int> sfxPlayIds = new Dictionary<AudioSource, int>();   // 소스마다 몇 번째 재생인지 (12.09)
    private AudioSource bgmSourceB;        // 크로스페이드 채널 B
    private bool        isChannelA = true; // 현재 메인 채널

    private float bgmVolume;
    private float sfxVolume;

    private BGMTrack currentTrack = BGMTrack.None;
    private Coroutine fadeCoroutine;

    // SFX 오디오 풀
    private Queue<AudioSource> sfxPool = new();
    private List<AudioSource>  sfxActive = new();

    // 빠른 조회용 딕셔너리
    private Dictionary<BGMTrack, BGMEntry> bgmMap = new();
    private Dictionary<SFXClip,  SFXEntry> sfxMap = new();

    // ── 프로퍼티 ─────────────────────────────
    public float BGMVolume => bgmVolume;
    public float SFXVolume => sfxVolume;
    public BGMTrack CurrentTrack => currentTrack;

    // ════════════════════════════════════════
    // 초기화
    // ════════════════════════════════════════

    private void Awake()
    {
        // 싱글톤 — 씬 전환 시 유지
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        BuildLookupMaps();
        LoadVolumeSettings();
        SetupAudioSources();
        BuildSFXPool();
    }

    private void BuildLookupMaps()
    {
        foreach (BGMEntry entry in bgmEntries)
            bgmMap[entry.track] = entry;
        foreach (SFXEntry entry in sfxEntries)
            sfxMap[entry.sfx] = entry;
    }

    private void LoadVolumeSettings()
    {
        bgmVolume = PlayerPrefs.GetFloat(KEY_BGM_VOL, defaultBGMVolume);
        sfxVolume = PlayerPrefs.GetFloat(KEY_SFX_VOL, defaultSFXVolume);
    }

    private void SetupAudioSources()
    {
        // BGM 채널 A / B 생성
        bgmSourceA = CreateAudioSource("BGM_A", loop: true);
        bgmSourceB = CreateAudioSource("BGM_B", loop: true);
        bgmSourceA.volume = bgmVolume;
        bgmSourceB.volume = 0f;
    }

    private void BuildSFXPool()
    {
        for (int i = 0; i < sfxPoolSize; i++)
        {
            AudioSource src = CreateAudioSource($"SFX_Pool_{i}", loop: false);
            src.volume = 0f;
            sfxPool.Enqueue(src);
        }
    }

    private AudioSource CreateAudioSource(string sourceName, bool loop)
    {
        GameObject go = new(sourceName);
        go.transform.SetParent(transform);
        AudioSource src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        return src;
    }

    // ════════════════════════════════════════
    // BGM — 공개 API
    // ════════════════════════════════════════

    /// <summary>
    /// BGM 재생.
    /// fadeTime = 0 → 즉시 전환 / fadeTime > 0 → 크로스페이드
    /// </summary>
    public void PlayBGM(BGMTrack track, float fadeTime = 0f)
    {
        if (track == currentTrack) return;
        if (bgmMap.TryGetValue(track, out BGMEntry entry) == false || entry.clip == null)
        {
            Debug.LogWarning($"[AudioManager] BGM 클립 없음: {track}");
            return;
        }

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        currentTrack = track;

        if (fadeTime <= 0f)
            SwitchBGMImmediate(entry.clip);
        else
            fadeCoroutine = StartCoroutine(CrossFadeBGM(entry.clip, fadeTime));
    }

    /// <summary>BGM 정지</summary>
    public void StopBGM(float fadeTime = 0f)
    {
        if (fadeTime <= 0f)
        {
            bgmSourceA.Stop();
            bgmSourceB.Stop();
        }
        else
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeOutCurrent(fadeTime));
        }
        currentTrack = BGMTrack.None;
    }

    // ── BGM 내부 처리 ────────────────────────

    private void SwitchBGMImmediate(AudioClip clip)
    {
        AudioSource main = isChannelA ? bgmSourceA : bgmSourceB;
        AudioSource sub  = isChannelA ? bgmSourceB : bgmSourceA;

        sub.Stop();
        sub.volume = 0f;

        main.clip   = clip;
        main.volume = bgmVolume;
        main.Play();
    }

    private IEnumerator CrossFadeBGM(AudioClip newClip, float duration)
    {
        // 다음 채널에 새 클립 준비
        AudioSource incoming = isChannelA ? bgmSourceB : bgmSourceA;
        AudioSource outgoing = isChannelA ? bgmSourceA : bgmSourceB;

        incoming.clip   = newClip;
        incoming.volume = 0f;
        incoming.Play();

        float elapsed = 0f;
        float startVol = outgoing.volume;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            outgoing.volume = Mathf.Lerp(startVol, 0f, t);
            incoming.volume = Mathf.Lerp(0f, bgmVolume, t);
            yield return null;
        }

        outgoing.Stop();
        outgoing.volume = 0f;
        incoming.volume = bgmVolume;

        isChannelA = !isChannelA;
        fadeCoroutine = null;
    }

    private IEnumerator FadeOutCurrent(float duration)
    {
        AudioSource main = isChannelA ? bgmSourceA : bgmSourceB;
        float startVol = main.volume;
        float elapsed  = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            main.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }
        main.Stop();
        main.volume = 0f;
    }

    // ════════════════════════════════════════
    // SFX — 공개 API
    // ════════════════════════════════════════

    // 효과음 클립 꺼내기 (발소리처럼 직접 반복 재생할 때, 12.09)
    public AudioClip GetSFXClip(SFXClip sfx, out float entryVolume)
    {
        entryVolume = 1f;
        SFXEntry entry = null;
        if (sfxMap.TryGetValue(sfx, out entry) == false || entry == null)
        {
            return null;
        }
        entryVolume = entry.volume;
        return entry.clip;
    }

    /// <summary>효과음 재생 (풀링)</summary>
    public void PlaySFX(SFXClip sfx)
    {
        // 같은 프레임에 같은 효과음이 두 번 오면 한 번만 (버튼 공통 클릭음과 코드 클릭음 겹침 방지, 12.09)
        if (_nLastSfxFrame == Time.frameCount && _lastSfx == sfx)
        {
            return;
        }
        _nLastSfxFrame = Time.frameCount;
        _lastSfx = sfx;

        if (sfxMap.TryGetValue(sfx, out SFXEntry entry) == false || entry.clip == null)
        {
            Debug.LogWarning($"[AudioManager] SFX 클립 없음: {sfx}");
            return;
        }

        AudioSource src = GetPooledSFXSource();
        if (src == null) return; // 풀 소진 시 스킵

        src.clip   = entry.clip;
        src.volume = entry.volume * sfxVolume;
        src.pitch  = Random.Range(entry.pitchMin, entry.pitchMax);
        src.Play();

        // 이번 재생 번호 (예전 재생의 반납 예약이 새 소리를 끊지 않게, 12.09)
        int nPlayId = 1;
        int nOldId = 0;
        if (sfxPlayIds.TryGetValue(src, out nOldId) == true)
        {
            nPlayId = nOldId + 1;
        }
        sfxPlayIds[src] = nPlayId;

        if (sfxActive.Contains(src) == false)
        {
            sfxActive.Add(src);
        }
        StartCoroutine(ReturnToPool(src, entry.clip.length / src.pitch, nPlayId));
    }

    /// <summary>
    /// 위치 기반 3D SFX 재생 (추후 공간음향 확장용)
    /// </summary>
    public void PlaySFXAt(SFXClip sfx, Vector3 position)
    {
        if (sfxMap.TryGetValue(sfx, out SFXEntry entry) == false || entry.clip == null) return;
        AudioSource.PlayClipAtPoint(entry.clip, position, entry.volume * sfxVolume);
    }

    // ── SFX 풀링 내부 처리 ───────────────────

    private AudioSource GetPooledSFXSource()
    {
        // 재생 완료된 active 소스 먼저 재활용 시도
        for (int i = sfxActive.Count - 1; i >= 0; i--)
        {
            if (sfxActive[i].isPlaying == false)
            {
                AudioSource recycled = sfxActive[i];
                sfxActive.RemoveAt(i);
                return recycled;
            }
        }

        if (sfxPool.Count > 0)
            return sfxPool.Dequeue();

        Debug.LogWarning("[AudioManager] SFX 풀 소진 — 가장 오래된 소스 강제 재사용");
        if (sfxActive.Count > 0)
        {
            AudioSource oldest = sfxActive[0];
            sfxActive.RemoveAt(0);
            oldest.Stop();
            return oldest;
        }
        return null;
    }

    private IEnumerator ReturnToPool(AudioSource src, float delay, int nPlayId)
    {
        yield return new WaitForSecondsRealtime(delay + 0.05f);

        // 위험: 그 사이 이 소스가 다른 소리로 다시 쓰였으면 건드리지 않음 (예전엔 새 소리를 끊어서 소리가 안 나던 문제, 12.09)
        int nNowId = 0;
        if (src == null || sfxPlayIds.TryGetValue(src, out nNowId) == false || nNowId != nPlayId)
        {
            yield break;
        }

        src.Stop();
        src.clip   = null;
        src.volume = 0f;
        sfxActive.Remove(src);
        if (sfxPool.Contains(src) == false)
        {
            sfxPool.Enqueue(src);
        }
    }

    // ════════════════════════════════════════
    // 볼륨 — 공개 API
    // ════════════════════════════════════════

    /// <summary>BGM 볼륨 설정 및 저장</summary>
    public void SetBGMVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KEY_BGM_VOL, bgmVolume);

        // 현재 재생 중인 BGM 채널에 즉시 반영
        AudioSource main = isChannelA ? bgmSourceA : bgmSourceB;
        if (main.isPlaying) main.volume = bgmVolume;
    }

    /// <summary>SFX 볼륨 설정 및 저장</summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KEY_SFX_VOL, sfxVolume);
        // 재생 중인 SFX는 다음 재생부터 반영됨
    }

    /// <summary>PlayerPrefs 볼륨 저장 강제 플러시 (게임 종료 시 호출 권장)</summary>
    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    // ════════════════════════════════════════
    // 편의 헬퍼 — 층/상황별 BGM 자동 전환
    // ════════════════════════════════════════

    /// <summary>
    /// 층 번호(0 = 마을, 1~3 = 던전 층)로 BGM 자동 전환 (3층 보스 구역은 PlayBossZoneBGM)
    /// </summary>
    public void PlayFloorBGM(int floor, float fadeTime = 1.0f)
    {
        BGMTrack track = floor switch
        {
            0 => BGMTrack.Town,
            1 => BGMTrack.Floor1,
            2 => BGMTrack.Floor2,
            3 => BGMTrack.Floor3,
            _ => BGMTrack.None
        };

        if (track != BGMTrack.None)
            PlayBGM(track, fadeTime);
    }

    /// <summary>3층 보스 구역 BGM 전환 (BossZoneBGM 에서 호출)</summary>
    public void PlayBossZoneBGM(float fadeTime = 1.0f)
    {
        PlayBGM(BGMTrack.Floor3Boss, fadeTime);
    }

    /// <summary>
    /// 전투 BGM 전환 (전투 시작 시 호출)
    /// fadeTime = 0 → 즉시 / 기본 0.5초 페이드
    /// </summary>
    public void EnterBattle(float fadeTime = 0.5f)
    {
        PlayBGM(BGMTrack.Battle, fadeTime);
    }

    /// <summary>
    /// 전투 종료 후 이전 필드 BGM으로 복귀
    /// </summary>
    public void ExitBattle(int currentFloor, float fadeTime = 1.0f)
    {
        PlayFloorBGM(currentFloor, fadeTime);
    }

    // ════════════════════════════════════════
    // 생명주기z
    // ════════════════════════════════════════

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveSettings();
    }

    private int _nLastSfxFrame = -1;
    private SFXClip _lastSfx = SFXClip.CoinFlip;
    private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    // UI 버튼을 누르면 공통 클릭음 (버튼마다 따로 연결하지 않아도 됨, 12.09)
    private void PlayButtonClickSound()
    {
        if (Mouse.current == null || Mouse.current.leftButton.wasPressedThisFrame == false)
        {
            return;
        }
        if (EventSystem.current == null)
        {
            return;
        }
        PointerEventData pointer = new PointerEventData(EventSystem.current);
        pointer.position = Mouse.current.position.ReadValue();
        _uiHits.Clear();
        EventSystem.current.RaycastAll(pointer, _uiHits);
        if (_uiHits.Count == 0)
        {
            return;
        }
        Button button = _uiHits[0].gameObject.GetComponentInParent<Button>();
        if (button == null || button.IsInteractable() == false)
        {
            return;
        }
        // 따로 소리를 정한 버튼(타이틀 싱글, 멀티 등)은 건너뜀
        if (button.GetComponent<SkipClickSound>() != null)
        {
            return;
        }
        PlaySFX(SFXClip.UIButton);
    }

    // 보스 구역(BossArenaZone 상자) 안이면 보스 BGM, 밖으로 나가면 3층 BGM, 보스 처치하면 끔 (12.11, 12.14 구역 상자 기준으로 변경)
    [Header("보스 구역 BGM")]
    [Tooltip("구역 상자 밖으로 이 거리(미터)만큼 더 나가야 3층 BGM 으로 돌아감. 경계에서 음악이 왔다 갔다 하지 않게")]
    [SerializeField] private float bossExitMargin = 3f;
    [Tooltip("구역 상자를 못 찾았을 때만 쓰는 거리. 보스 머리에서 이 거리 안이면 보스 구역")]
    [SerializeField] private float bossEnterDistance = 40f;
    private const float BOSS_BGM_FADE = 1.5f;
    private const float BOSS_DEFEAT_FADE = 2f;      // 보스 처치 후 음악이 줄어드는 시간
    private BossHead[] _bossHeads = null;
    private BossNidhogg _cachedBoss = null;          // 아래 캐시를 만든 보스
    private Collider _bossZone = null;               // BossArenaZone 상자
    private BossNidhogg _defeatedBoss = null;        // 처치 음악 정리를 이미 한 보스

    // 매 프레임 확인 (김보민 12.14)
    private void CheckBossMusic()
    {
        BossNidhogg boss = BossNidhogg.Instance;
        if (boss == null || PlayerController.Instance == null)
        {
            return;
        }
        if (_cachedBoss != boss)
        {
            _cachedBoss = boss;
            _bossHeads = boss.GetComponentsInChildren<BossHead>(true);
            _bossZone = null;
            BossZoneCamera zone = FindFirstObjectByType<BossZoneCamera>();
            if (zone != null)
            {
                _bossZone = zone.GetComponent<Collider>();
            }
        }

        // 보스를 처치하면 보스 음악을 끄고, 그 뒤로는 다시 켜지 않음
        if (boss.Phase == BossNidhogg.BossPhase.Dead || boss.Phase == BossNidhogg.BossPhase.Ending)
        {
            if (_defeatedBoss != boss)
            {
                _defeatedBoss = boss;
                Debug.Log("[AudioManager] 보스 처치, BGM 끔");
                StopBGM(BOSS_DEFEAT_FADE);
            }
            return;
        }

        // 사망 등으로 음악을 끈 상태면 건드리지 않음
        if (currentTrack == BGMTrack.None)
        {
            return;
        }

        Vector3 playerPos = PlayerController.Instance.transform.position;
        if (currentTrack != BGMTrack.Floor3Boss && IsInBossZone(boss, playerPos, 0f) == true)
        {
            Debug.Log("[AudioManager] 보스 구역 들어감, 보스 BGM 재생");
            PlayBossZoneBGM(BOSS_BGM_FADE);
        }
        else if (currentTrack == BGMTrack.Floor3Boss && IsInBossZone(boss, playerPos, bossExitMargin) == false)
        {
            Debug.Log("[AudioManager] 보스 구역 벗어남, 3층 BGM 재생");
            PlayBGM(BGMTrack.Floor3, BOSS_BGM_FADE);
        }
    }

    // 플레이어가 보스 구역 안인지. _margin 만큼 구역을 넓혀서 확인 (높이는 무시)
    private bool IsInBossZone(BossNidhogg _boss, Vector3 _playerPos, float _margin)
    {
        if (_bossZone != null)
        {
            Bounds b = _bossZone.bounds;
            float fHalfX = b.extents.x + _margin;
            float fHalfZ = b.extents.z + _margin;
            bool bInX = Mathf.Abs(_playerPos.x - b.center.x) <= fHalfX;
            bool bInZ = Mathf.Abs(_playerPos.z - b.center.z) <= fHalfZ;
            return bInX == true && bInZ == true;
        }

        // 구역 상자가 없으면 가장 가까운 머리까지 거리로 판단
        for (int i = 0; i < _bossHeads.Length; i++)
        {
            if (_bossHeads[i] == null)
            {
                continue;
            }
            if (Vector3.Distance(_bossHeads[i].transform.position, _playerPos) < bossEnterDistance + _margin)
            {
                return true;
            }
        }
        return false;
    }

    private void Update()
    {
        PlayButtonClickSound();
        CheckBossMusic();

        // 내 플레이어에 발소리 붙이기 (플레이어 스크립트를 건드리지 않고 여기서 붙임, 12.09)
        if (PlayerController.Instance != null && PlayerController.Instance.GetComponent<PlayerFootstepAudio>() == null)
        {
            PlayerController.Instance.gameObject.AddComponent<PlayerFootstepAudio>();
        }

        // 재생 완료된 active SFX 정리 (풀 복귀 코루틴과 이중 보호)
        for (int i = sfxActive.Count - 1; i >= 0; i--)
        {
            if (sfxActive[i] != null && !sfxActive[i].isPlaying)
            {
                AudioSource src = sfxActive[i];
                sfxActive.RemoveAt(i);
                src.clip = null;
                // 같은 소스가 풀에 두 번 들어가면 두 소리가 한 소스를 나눠 써서 서로 끊김 (12.09)
                if (sfxPool.Contains(src) == false)
                {
                    sfxPool.Enqueue(src);
                }
            }
        }
    }
}
