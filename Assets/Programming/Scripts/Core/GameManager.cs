using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 전체 상태 및 씬 전환 관리 싱글턴
///
/// [기획 반영]
/// - 게임 흐름: 타이틀에서 마을, 던전(1~3층, 3층 보스 구역), 엔딩 순서로 진행
/// - 게임 상태: Playing / Paused / GameOver / Ending
/// - 플레이어 사망 시 인벤 드롭 후 마을 복귀
/// - DontDestroyOnLoad 로 씬 전환에도 유지
///
/// [저장]
/// - 슬롯 없이 SaveSystem 파일 1개. 타이틀 이어하기로 불러오기
/// - 마을 도착, 층 이동 때 자동 저장 (새 캐릭터도 처음부터 자동 저장)
/// - 게임 나가기(타이틀)와 종료 때도 저장하며, 이때는 위치까지 저장해 이어하기가 그 위치에서 시작
/// - CurrentSlot 프로퍼티는 다른 파일 호환을 위해 남겨둠
///
/// [씬 이름 설정]
/// 인스펙터에서 각 씬 이름을 프로젝트에 맞게 설정
/// </summary>
public class GameManager : MonoBehaviour
{
    // 싱글턴

    public static GameManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    // 게임 상태

    public enum GameState
    {
        Title,      // 타이틀 화면
        Town,       // 마을
        Dungeon,    // 던전 (1~3층)
        Paused,     // 일시정지
        GameOver,   // 플레이어 사망
        Ending,     // 엔딩 (니드호그 처치)
        Opening     // 오프닝 (새 캐릭터 시작 전, 12.10)
    }

    public GameState CurrentState { get; private set; } = GameState.Title;

    /// <summary>게임 상태 변경 이벤트 (UI 등에서 구독)</summary>
    public event System.Action<GameState> OnGameStateChanged;

    // 씬 이름

    [Header("씬 이름 설정")]
    [SerializeField] private string titleSceneName = "Title";
    [SerializeField] private string townSceneName = "Town";
    [SerializeField] private string floor1SceneName = "Floor_1";
    [SerializeField] private string floor2SceneName = "Floor_2";
    [SerializeField] private string floor3SceneName = "Floor_3";
    [SerializeField] private string endingSceneName = "Ending";
    [SerializeField] private string openingSceneName = "Opening";   // 새 캐릭터 시작 전 오프닝 (12.10)

    // 런타임 상태

    // 최하층 (4층 제거, 3층에 보스 구역)
    public const int MAX_FLOOR = 3;

    /// <summary>현재 층 (0=마을, 1~3=던전)</summary>
    public int CurrentFloor { get; private set; } = 0;

    // 마을 진입 종류 (스폰 위치 분기용)
    public enum TownEntry
    {
        NewGame,
        DungeonReturn,
        Respawn
    }

    private TownEntry _townEntry = TownEntry.NewGame;

    /// <summary>일시정지 이전 상태 (Resume 시 복귀용)</summary>
    private GameState _stateBeforePause;

    // 씬 로드 진행 중 여부 (로드 완료 전 중복 요청 차단)
    private bool _bSceneLoading = false;

    // 씬 이동 중인지 (몬스터 공격 멈춤용, 김보민 12.07)
    public bool IsSceneLoading
    {
        get { return _bSceneLoading; }
    }

    // 이어하기로 불러온 데이터 (씬 로드 후 플레이어에 적용하고 비움)
    private SaveSystem.SaveData _pendingLoad = null;

    // 이어하기 위치 보정: 저장된 위치에서 이 거리 안의 NavMesh 로 옮김
    private const float SAVED_POSITION_SNAP_RANGE = 2f;

    // 줄기로 위층에 올라갈 때 탄 줄기 방향 (도착 층의 같은 방향 줄기 앞에서 시작)
    private bool _bHasArrivalStem = false;
    private StemDirection _arrivalStemDirection = StemDirection.North;

    // 도착 줄기 앞 위치 보정: 줄기에서 맵 가운데 쪽으로 감지 범위 밖 + 이 거리만큼 떨어진 곳
    private const float STEM_ARRIVAL_MARGIN = 1.5f;
    private const float STEM_ARRIVAL_SNAP_RANGE = 6f;

    [Header("멀티 도착 위치")]
    [Tooltip("참가자가 호스트와 겹치지 않도록 도착 지점에서 옆으로 비켜서는 거리")]
    [SerializeField] private float fPartySpawnOffset = 1.5f;
    private const float PARTY_SPAWN_SNAP_RANGE = 2f;

    // 게임 시작 흐름

    /// <summary>새 게임 여부 — StartingEquipment 가 참조 (타이틀을 거치지 않고 씬에서 바로 시작해도 지급되도록 기본 true)</summary>
    public bool IsNewGame { get; private set; } = true;

    /// <summary>엔딩 때 함께 싸운 인원 (1 또는 2). TriggerEnding 에서 기록, EndingUI 가 엔딩 이미지 선택에 사용</summary>
    public int EndingPartySize { get; private set; } = 1;

    /// <summary>
    /// 저장 슬롯 개념은 제거되었으나 다른 파일 호환을 위해 프로퍼티만 남겨둔다.
    /// 항상 -1 을 유지한다.
    /// </summary>
    public int CurrentSlot { get; private set; } = -1;

    /// <summary>
    /// 새 캐릭터로 시작 — 마을 집 안부터 시작
    /// 저장이 없을 때 타이틀의 싱글/멀티 접속 후 호출
    /// </summary>
    public void StartNewGame()
    {
        _townEntry = TownEntry.NewGame;
        IsNewGame = true;
        CurrentFloor = 0;

        // 이전 플레이의 영속 상태가 남지 않도록 정리 (씬에 배치된 새 오브젝트가 깨끗하게 시작)
        DestroyPersistentPlayerObjects();
        HouseSystem.ClearStorage();

        // 새 캐릭터는 처음부터 자동 저장 (저장이 없을 때만 호출되므로 기존 저장을 덮지 않음)
        SaveSystem.IsAutoSaveEnabled = true;

        // 오프닝은 게임을 켤 때 타이틀 전에 나오므로 새 캐릭터는 바로 마을로 (12.10)
        LoadScene(townSceneName, GameState.Town);
    }

    /// <summary>오프닝이 끝나거나 건너뛰면 마을 집 안에서 시작 (OpeningUI 에서 호출, 12.10)</summary>
    public void FinishOpening()
    {
        if (CurrentState != GameState.Opening)
        {
            return;
        }
        LoadScene(townSceneName, GameState.Town);
    }

    /// <summary>이어하기 — 저장된 층에서 시작 (타이틀 이어하기 버튼에서 호출)</summary>
    public void ContinueGame()
    {
        SaveSystem.SaveData data = SaveSystem.Load();
        if (data == null)
        {
            Debug.LogWarning("[GameManager] 불러올 저장 데이터가 없음");
            return;
        }

        // 저장 데이터가 장비를 복원하므로 기본 무기 지급을 막음
        IsNewGame = false;
        DestroyPersistentPlayerObjects();

        // 창고는 씬과 무관하게 유지되므로 바로 복원, 플레이어는 씬 로드 후 복원
        HouseSystem.ClearStorage();
        SaveSystem.ApplyStorage(data);
        _pendingLoad = data;
        SaveSystem.IsAutoSaveEnabled = true;

        GoToFloor(data.floor);
    }

    /// <summary>멀티 참가 — 저장이 있으면 불러오되 위치는 무시하고 마을 집 안에서 시작</summary>
    public void StartAsJoiner()
    {
        SaveSystem.SaveData data = SaveSystem.Load();
        if (data == null)
        {
            StartNewGame();
            return;
        }

        IsNewGame = false;
        DestroyPersistentPlayerObjects();

        HouseSystem.ClearStorage();
        SaveSystem.ApplyStorage(data);
        // 참가자 시작 위치는 집 안 고정
        data.hasPosition = false;
        _pendingLoad = data;
        SaveSystem.IsAutoSaveEnabled = true;

        _townEntry = TownEntry.NewGame;
        CurrentFloor = 0;
        LoadScene(townSceneName, GameState.Town);
    }

    /// <summary>마을 → 던전 1층</summary>
    public void EnterDungeon()
    {
        LoadScene(floor1SceneName, GameState.Dungeon);
        CurrentFloor = 1;
    }

    /// <summary>다음 층으로 이동 (FloorManager 에서 호출)</summary>
    public void GoToNextFloor()
    {
        // 최하층에서는 더 내려갈 층이 없음
        if (CurrentFloor >= MAX_FLOOR)
        {
            Debug.LogWarning("[GameManager] 최하층(" + MAX_FLOOR + "층)이라 더 내려갈 수 없음");
            return;
        }

        CurrentFloor++;

        // 내려갈 때는 줄기 방향을 쓰지 않고 기본 시작 지점(이그드라실 포탈 자리)에서 시작
        _bHasArrivalStem = false;

        string sceneName;

        if (CurrentFloor == 1)
        {
            sceneName = floor1SceneName;
        }
        else if (CurrentFloor == 2)
        {
            sceneName = floor2SceneName;
        }
        else if (CurrentFloor == 3)
        {
            sceneName = floor3SceneName;
        }
        else
        {
            sceneName = townSceneName;
        }

        LoadScene(sceneName, GameState.Dungeon);
    }

    /// <summary>씬 이름으로 현재 층 동기화 — YggdrasilPortal 에서 호출</summary>
    public void SyncFloor(string sceneName)
    {
        if (sceneName == floor1SceneName)
        {
            CurrentFloor = 1;
        }
        else if (sceneName == floor2SceneName)
        {
            CurrentFloor = 2;
        }
        else if (sceneName == floor3SceneName)
        {
            CurrentFloor = 3;
        }
        else
        {
            CurrentFloor = 0;
        }
    }

    /// <summary>층 번호로 동기화 — YggdrasilPortal int 호출 호환용</summary>
    public void SyncFloor(int floor)
    {
        CurrentFloor = Mathf.Clamp(floor, 0, MAX_FLOOR);
    }

    /// <summary>층 번호로 직접 씬 이동 — FloorManager.LoadFloor(int) 에서 호출</summary>
    public void GoToFloor(int floor)
    {
        // 위층으로 올라갈 때만 탄 줄기 방향을 기억 (아래로 가거나 포탈로 갈 때는 기본 시작 지점)
        int previousFloor = CurrentFloor;
        CurrentFloor = Mathf.Clamp(floor, 0, MAX_FLOOR);
        _bHasArrivalStem = false;
        if (CurrentFloor > 0 && CurrentFloor < previousFloor)
        {
            RememberUsedStem();
        }

        string sceneName;

        if (CurrentFloor == 0)
        {
            sceneName = townSceneName;
        }
        else if (CurrentFloor == 1)
        {
            sceneName = floor1SceneName;
        }
        else if (CurrentFloor == 2)
        {
            sceneName = floor2SceneName;
        }
        else if (CurrentFloor == 3)
        {
            sceneName = floor3SceneName;
        }
        else
        {
            sceneName = townSceneName;
        }

        LoadScene(sceneName, CurrentFloor == 0 ? GameState.Town : GameState.Dungeon);

        if (CurrentFloor == 0)
        {
            _townEntry = TownEntry.DungeonReturn;
        }
    }

    public void ReturnToTown()
    {
        _townEntry = TownEntry.DungeonReturn;
        CurrentFloor = 0;
        LoadScene(townSceneName, GameState.Town);
    }

    /// <summary>사망 후 다시하기 — 새 게임과 동일하게 집 안에서 부활</summary>
    public void RespawnAtHome()
    {
        _townEntry = TownEntry.Respawn;
        CurrentFloor = 0;
        LoadScene(townSceneName, GameState.Town);
    }

    // 씬 로드 완료 시 스폰 위치 조정
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 로드 완료, 다음 전환 요청 허용
        _bSceneLoading = false;

        // 로딩 화면 걷어내기 (최소 표시 시간 채운 뒤)
        LoadingScreen.Hide();

        // 어떤 경로로 진입해도 층 번호를 씬 이름 기준으로 동기화
        SyncFloor(scene.name);

        // EventSystem 이 없는 씬이면 생성 (없으면 UI 버튼 클릭 불가)
        EnsureEventSystem();

        // 줄기 열쇠는 마을에 도착하면 비움 (저장 전에 처리)
        if (CurrentState == GameState.Town)
        {
            PartyKeyRing.Clear();
        }

        // 이어하기 복원 후 자동 저장 (마을 도착, 층 이동)
        if (CurrentState == GameState.Town || CurrentState == GameState.Dungeon)
        {
            StartCoroutine(LoadAndSaveAfterSceneReady());
        }

        // 마을/층 기본 BGM (3층 보스 구역 BGM 은 BossZoneBGM 에서 전환)
        if ((CurrentState == GameState.Town || CurrentState == GameState.Dungeon) && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayFloorBGM(CurrentFloor);
        }

        if (scene.name != townSceneName)
        {
            // 던전 씬: 영속 플레이어가 이전 씬 위치를 들고 오므로 시작 지점으로 이동
            if (CurrentState == GameState.Dungeon)
            {
                // 위층으로 올라온 경우 시작 지점(포탈 자리)을 거치지 않고 바로 같은 방향 줄기 앞으로 (포탈 힌트가 켜지는 것 방지)
                if (MovePlayerToArrivalStem() == false)
                {
                    MovePlayerToSpawn("Spawn_DungeonStart");
                }
                RestoreSavedPosition();
                ApplyPartySpawnOffset();
            }
            _bHasArrivalStem = false;
            return;
        }

        // 마을로 오면 줄기 기억은 지운다
        _bHasArrivalStem = false;

        // 던전 복귀 시 마을 중앙으로 이동
        if (_townEntry == TownEntry.DungeonReturn)
        {
            MovePlayerToSpawn("Spawn_TownCenter");
            ApplyPartySpawnOffset();

            // 혹시 카메라가 고정 상태로 남아있어도 추적을 켜서 플레이어를 따라가게 보장한다
            StartCoroutine(EnableCameraFollowNextFrame());
        }

        // 새 게임은 집 안에서 시작 — 카메라를 집 고정 위치로 (한 프레임 뒤: CameraFollow Start 완료 후)
        if (_townEntry == TownEntry.NewGame)
        {
            StartCoroutine(MoveCameraToHouseNextFrame());
        }

        // 사망 부활은 집 안에서 시작하므로 새 게임과 같은 집 고정 카메라 (문으로 나가면 추적 재개)
        if (_townEntry == TownEntry.Respawn)
        {
            MovePlayerToSpawn("Spawn_House");
            StartCoroutine(MoveCameraToHouseNextFrame());
        }

        RestoreSavedPosition();
    }

    // 인벤토리 칸이 만들어진 뒤 이어하기 데이터 적용, 이후 자동 저장
    private System.Collections.IEnumerator LoadAndSaveAfterSceneReady()
    {
        // 칸 생성(InventorySystem.Start) 대기 - 최대 10프레임
        int nWaitFrames = 0;
        while (nWaitFrames < 10)
        {
            yield return null;
            nWaitFrames = nWaitFrames + 1;

            if (InventorySystem.Instance != null && InventorySystem.Instance.slots.Count > 0)
            {
                break;
            }
        }

        if (_pendingLoad != null)
        {
            SaveSystem.ApplyPlayer(_pendingLoad);
            _pendingLoad = null;
            yield break;
        }

        SaveSystem.Save();
    }

    // 씬에 EventSystem 이 없을 때만 New Input System 용으로 생성 (씬 소속이라 씬 전환 시 함께 제거)
    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject objEventSystem = new GameObject("EventSystem");
        objEventSystem.AddComponent<EventSystem>();
        objEventSystem.AddComponent<InputSystemUIInputModule>();
        Debug.LogWarning("[GameManager] 씬에 EventSystem 이 없어 생성함. 씬에 직접 배치 권장");
    }

    // 플레이어를 지정한 이름의 스폰 지점으로 이동 (Rigidbody 기반)
    private void MovePlayerToSpawn(string spawnName)
    {
        GameObject spawn = GameObject.Find(spawnName);

        if (spawn == null)
        {
            Debug.LogWarning("[GameManager] " + spawnName + " 를 찾을 수 없습니다.");
            return;
        }

        if (PlayerController.Instance == null)
        {
            return;
        }

        MovePlayerTo(spawn.transform.position);
    }

    // 지금 씬에서 열린(사용한) 줄기 방향을 기억한다 (없으면 기억 안 함, 기본 시작 지점 사용)
    private void RememberUsedStem()
    {
        _bHasArrivalStem = false;

        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            if (stems[i].IsUnlocked == true)
            {
                _arrivalStemDirection = stems[i].Direction;
                _bHasArrivalStem = true;
                return;
            }
        }
    }

    // 도착한 층에서 탄 줄기와 같은 방향 줄기 앞으로 이동 (같은 방향 줄기가 없으면 시작 지점 유지)
    // 옮겼으면 true, 같은 방향 줄기가 없거나 바닥을 못 찾으면 false (그때는 시작 지점 사용)
    private bool MovePlayerToArrivalStem()
    {
        if (_bHasArrivalStem == false || PlayerController.Instance == null)
        {
            return false;
        }

        StemConnector target = null;
        StemConnector[] stems = FindObjectsByType<StemConnector>(FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            if (stems[i].Direction == _arrivalStemDirection)
            {
                target = stems[i];
                break;
            }
        }
        if (target == null)
        {
            return false;
        }

        // 줄기에서 맵 가운데(시작 지점) 쪽으로 감지 범위 바깥까지 떨어진 곳
        Vector3 stemPos = target.transform.position;
        Vector3 center = Vector3.zero;
        GameObject spawn = GameObject.Find("Spawn_DungeonStart");
        if (spawn != null)
        {
            center = spawn.transform.position;
        }

        Vector3 toCenter = center - stemPos;
        toCenter.y = 0f;
        if (toCenter.sqrMagnitude < 0.0001f)
        {
            toCenter = Vector3.forward;
        }
        toCenter.Normalize();

        float radius = 0f;
        Collider area = target.GetComponent<Collider>();
        if (area != null)
        {
            radius = Mathf.Max(area.bounds.extents.x, area.bounds.extents.z);
        }

        Vector3 wanted = stemPos + toCenter * (radius + STEM_ARRIVAL_MARGIN);

        NavMeshHit hit;
        if (NavMesh.SamplePosition(wanted, out hit, STEM_ARRIVAL_SNAP_RANGE, NavMesh.AllAreas) == false)
        {
            Debug.LogWarning("[GameManager] " + _arrivalStemDirection + " 줄기 앞에 걸을 수 있는 바닥이 없어 시작 지점에서 출발");
            return false;
        }

        MovePlayerTo(hit.position);
        return true;
    }

    // 멀티 참가자는 도착 지점에서 옆으로 비켜 배치 (호스트 분신과 겹쳐 튕겨나는 것 방지)
    private void ApplyPartySpawnOffset()
    {
        if (NetworkPlayerAvatar.IsSessionClient == false || PlayerController.Instance == null)
        {
            return;
        }

        Rigidbody rbPlayer = PlayerController.Instance.GetComponent<Rigidbody>();
        Vector3 vBase = rbPlayer != null ? rbPlayer.position : PlayerController.Instance.transform.position;

        // 오른쪽에 바닥이 없으면 왼쪽으로
        NavMeshHit hit;
        if (NavMesh.SamplePosition(vBase + Vector3.right * fPartySpawnOffset, out hit, PARTY_SPAWN_SNAP_RANGE, NavMesh.AllAreas) == false)
        {
            if (NavMesh.SamplePosition(vBase - Vector3.right * fPartySpawnOffset, out hit, PARTY_SPAWN_SNAP_RANGE, NavMesh.AllAreas) == false)
            {
                Debug.LogWarning("[GameManager] 참가자 도착 위치 옆에 바닥이 없어 같은 자리에서 시작");
                return;
            }
        }

        MovePlayerTo(hit.position);
    }

    // 위치 직접 설정 후 속도 0 으로 (옮긴 뒤 미끄러짐 방지)
    private void MovePlayerTo(Vector3 _vPosition)
    {
        Rigidbody body = PlayerController.Instance.GetComponent<Rigidbody>();

        // 이전 씬 좌표로 낙하 복귀하지 않도록 안전 위치 초기화
        PlayerController.Instance.ResetSafePosition();

        if (body != null)
        {
            body.position = _vPosition;
            body.linearVelocity = Vector3.zero;
        }
        else
        {
            PlayerController.Instance.transform.position = _vPosition;
        }
    }

    // 이어하기: 나가기 저장 때의 위치로 이동 (NavMesh 위로 보정, 근처에 NavMesh 가 없으면 시작 지점 유지)
    private void RestoreSavedPosition()
    {
        if (_pendingLoad == null || _pendingLoad.hasPosition == false || PlayerController.Instance == null)
        {
            return;
        }

        NavMeshHit hit;
        if (NavMesh.SamplePosition(_pendingLoad.position, out hit, SAVED_POSITION_SNAP_RANGE, NavMesh.AllAreas) == false)
        {
            return;
        }

        MovePlayerTo(hit.position);

        // 집 안에서 나갔으면 카메라를 집 고정 위치로 (추적 설정 뒤에 실행되도록 한 프레임 뒤)
        if (_pendingLoad.inHouse == true)
        {
            StartCoroutine(MoveCameraToHouseNextFrame());
        }
    }

    // 한 프레임 뒤 카메라 고정 (씬의 CameraFollow Awake/Start 완료를 보장)
    private System.Collections.IEnumerator MoveCameraToHouseNextFrame()
    {
        yield return null;
        MoveCameraToHousePoint();
    }

    // 새 게임 시작 시 카메라를 집 고정 위치(HouseCameraPoint)로 이동하고 추적 정지
    private void MoveCameraToHousePoint()
    {
        GameObject objPoint = GameObject.Find("HouseCameraPoint");
        if (objPoint == null)
        {
            Debug.LogWarning("[GameManager] HouseCameraPoint 를 찾을 수 없습니다. 카메라 고정 생략.");
            return;
        }

        CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
        if (camFollow == null)
        {
            return;
        }

        camFollow.MoveToFixedPoint(objPoint.transform);
    }

    // 부활/복귀 직후 카메라를 플레이어 추적 상태로 되돌린다 (집 고정 대신 바로 따라가기)
    // 한 프레임 뒤에 실행해 플레이어 이동과 CameraFollow 초기화가 끝난 뒤 스냅한다
    private System.Collections.IEnumerator EnableCameraFollowNextFrame()
    {
        yield return null;

        CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
        if (camFollow == null)
        {
            yield break;
        }

        // 추적 다시 켜고 플레이어 위치로 즉시 스냅 (뚝 끊겨 보이지 않게)
        camFollow.SetFollowEnabled(true);
        camFollow.SnapToTarget();
    }

    /// <summary>타이틀로 복귀</summary>
    public void GoToTitle()
    {
        // 나가기 저장 (층 번호를 바꾸기 전에, 위치 포함)
        SaveSystem.SaveOnExit();
        // 멀티 세션에서 나감 (호스트면 참가자도 저장 후 타이틀로 돌아감)
        NetworkPlayerAvatar.LeaveSession();

        CurrentFloor = 0;

        // 타이틀 씬에 플레이어/인벤토리가 남지 않도록 영속 오브젝트 정리
        DestroyPersistentPlayerObjects();

        LoadScene(titleSceneName, GameState.Title);
    }

    /// <summary>사망 화면 타이틀로 버튼 — 부활 상태로 마을 기준 저장 후 타이틀로 (김보민 12.14)</summary>
    // 이어하기를 누르면 마을에서 다시 시작하고, 사망 패널티(잃은 아이템)는 그대로 남음
    // 위험: GameOver 상태에서는 저장이 막혀 있어 상태를 먼저 풀어야 함. 안 풀면 죽기 전 저장으로 이어하기가 되어 아이템이 되살아남
    public void GoToTitleAfterDeath()
    {
        Time.timeScale = 1f;
        CurrentFloor = 0;
        PartyKeyRing.Clear();
        ChangeState(GameState.Town);
        SaveSystem.Save();
        NetworkPlayerAvatar.LeaveSession();

        DestroyPersistentPlayerObjects();

        LoadScene(titleSceneName, GameState.Title);
    }

    /// <summary>영속(DontDestroyOnLoad) 플레이어 단위 오브젝트 파괴</summary>
    // 새 게임/타이틀 복귀 시 호출. 다음 씬에 배치된 오브젝트가 새 인스턴스가 된다
    // 주의: 지연 파괴(Destroy)를 쓰면 새 씬의 싱글턴 Awake 가 아직 살아있는 이전 인스턴스를 보고
    // 자기 자신을 파괴해 인벤토리/플레이어가 사라진다. 즉시 파괴(DestroyImmediate)가 필수
    private void DestroyPersistentPlayerObjects()
    {
        // 퀵슬롯 보관 소모품은 static 이라 따로 비움 (12.11)
        QuickSlotSystem.ClearAll();

        if (PlayerController.Instance != null)
        {
            DestroyImmediate(PlayerController.Instance.gameObject);
        }

        if (InventorySystem.Instance != null)
        {
            DestroyImmediate(InventorySystem.Instance.gameObject);
        }

        if (ResourceInventory.Instance != null)
        {
            DestroyImmediate(ResourceInventory.Instance.gameObject);
        }
    }

    // 일시정지

    /// <summary>일시정지 토글</summary>
    public void TogglePause()
    {
        if (CurrentState == GameState.Paused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (CurrentState == GameState.Paused)
        {
            return;
        }

        _stateBeforePause = CurrentState;
        Time.timeScale = 0f;
        ChangeState(GameState.Paused);
    }

    public void Resume()
    {
        if (CurrentState != GameState.Paused)
        {
            return;
        }

        Time.timeScale = 1f;
        ChangeState(_stateBeforePause);
    }

    // 플레이어 사망

    private const float DEATH_BGM_FADE = 0.5f;   // 죽을 때 배경 음악이 줄어드는 시간(초)

    /// <summary>
    /// 플레이어 사망 처리 — PlayerDeath 에서 호출
    /// GameOver 상태로 전환. 마을 복귀는 PlayerDeath 다시하기 버튼에서 RespawnAtHome 호출
    /// </summary>
    public void OnPlayerDeath()
    {
        if (CurrentState == GameState.GameOver) return;

        ChangeState(GameState.GameOver);
        Time.timeScale = 0f;

        // 죽는 순간 배경 음악을 0.5초 동안 줄여서 끔. 다시하기로 마을에 가면 마을 음악이 다시 나옴 (김보민 12.14)
        // 줄이는 처리는 unscaled 시간이라 timeScale 0 에서도 끝까지 줄어듦
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM(DEATH_BGM_FADE);
        }

        Debug.Log("[GameManager] 플레이어 사망 후 GameOver 로 전환");
    }   // ← 여기서 끝 (Invoke 없음)

    // 엔딩

    /// <summary>니드호그 처치 후 엔딩으로 전환. BossNidhogg 에서 호출</summary>
    public void TriggerEnding()
    {
        // 엔딩 씬으로 넘어가기 전에 함께 싸운 인원을 기록 (씬이 바뀌면 동료 정보가 사라질 수 있음)
        EndingPartySize = 1;
        if (NetworkPlayerAvatar.HasTeammates == true)
        {
            EndingPartySize = 2;
        }

        ChangeState(GameState.Ending);
        LoadScene(endingSceneName, GameState.Ending);
    }

    // 씬 전환

    private void LoadScene(string sceneName, GameState nextState)
    {
        // 위험: 로드 완료 전 같은 씬을 다시 로드하면 마을 씬이 겹쳐 NPC 시스템 싱글턴이 자기 파괴됨
        if (_bSceneLoading == true)
        {
            Debug.LogWarning("[GameManager] 씬 로드 중 중복 요청 무시: " + sceneName);
            return;
        }

        // 빌드 설정에 없는 씬이면 로드가 안 되어 플래그가 풀리지 않으므로 먼저 확인
        if (Application.CanStreamedLevelBeLoaded(sceneName) == false)
        {
            Debug.LogError("[GameManager] 로드할 수 없는 씬: " + sceneName);
            return;
        }

        _bSceneLoading = true;

        // 타이틀로 갈 때는 플레이어를 이미 지운 뒤라 기다리지 않고 바로 덮고 로드
        if (nextState == GameState.Title)
        {
            LoadingScreen.ShowInstant();
            DoLoadScene(sceneName, nextState);
            return;
        }

        // 로딩 화면으로 서서히 덮은 뒤 로드 (새 씬 준비되면 HandleSceneLoaded 에서 걷어냄)
        LoadingScreen.ShowThen(() => DoLoadScene(sceneName, nextState));
    }

    // 실제 씬 로드
    private void DoLoadScene(string sceneName, GameState nextState)
    {
        ChangeState(nextState);
        // 멀티 호스트: 떠나는 씬의 몬스터를 네트워크에서 먼저 제거 (세션 밖이면 아무 일도 하지 않음)
        NetworkEnemy.DespawnAll();
        SceneManager.LoadScene(sceneName);
        Debug.Log("[GameManager] 씬 전환 후 로드: " + sceneName + " (" + nextState + ")");
    }

    private void ChangeState(GameState newState)
    {
        CurrentState = newState;

        if (OnGameStateChanged != null)
        {
            OnGameStateChanged.Invoke(newState);
        }
    }

    // 유틸

    /// <summary>현재 던전 안인지</summary>
    public bool IsInDungeon => CurrentState == GameState.Dungeon;

    /// <summary>현재 마을인지</summary>
    public bool IsInTown => CurrentState == GameState.Town;

    /// <summary>게임 플레이 가능한 상태인지 (일시정지/사망/엔딩 제외)</summary>
    public bool IsPlaying => CurrentState == GameState.Town
                          || CurrentState == GameState.Dungeon;

    private void OnApplicationQuit()
    {
        // 종료 저장 (위치 포함)
        SaveSystem.SaveOnExit();
        Time.timeScale = 1f;
    }

#if UNITY_EDITOR
    [ContextMenu("테스트: 마을로")] private void TestTown() { ReturnToTown(); }
    [ContextMenu("테스트: 던전으로")] private void TestDungeon() { EnterDungeon(); }
    [ContextMenu("테스트: 사망")] private void TestDeath() { OnPlayerDeath(); }
#endif
}