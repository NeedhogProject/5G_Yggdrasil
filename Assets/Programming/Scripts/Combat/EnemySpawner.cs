using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// 층별 적 스폰 관리자
///
/// [기획 반영]
/// - 미리 배치된 SpawnPoint 에서 생성
/// - 플레이어가 SpawnPoint 근처에 접근하면 적 생성 (탐색하면서 만나는 느낌)
/// - 1층: 50마리 / 2·3층: 최소 125마리 기준
/// - 재입장 시 모든 SpawnPoint 리셋 → 적 재생성
/// - 열쇠 소유 적 4마리를 StemManager 에 등록 (열쇠 스폰 포인트당 첫 1마리만, 층당 1회)
///
/// [씬 설정]
/// 1. 씬에 SpawnPoint 오브젝트들을 배치
/// 2. EnemySpawner 의 spawnPoints 리스트에 등록
/// 3. keyEnemyCount 를 4로 설정 (열쇠 소유 적 수)
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // ─────────────────────── 설정 ───────────────────────

    [Header("스폰 포인트 목록")]
    [Tooltip("씬에 배치된 SpawnPoint 오브젝트 등록")]
    [SerializeField] private List<SpawnPoint> spawnPoints = new List<SpawnPoint>();

    [Header("열쇠 소유 적 수")]
    [Tooltip("기획: 4마리가 열쇠 1개씩 소유. 3층은 열쇠가 없어 값과 무관하게 배정되지 않음")]
    [SerializeField] [Range(1, 4)] private int keyEnemyCount = 4;

    [Header("스폰 체크 간격 (초)")]
    [Tooltip("플레이어 거리 체크 주기. 낮을수록 정확하지만 부하 증가")]
    [SerializeField] private float checkInterval = 0.3f;

    [Header("플레이어 근접 회피")]
    [Tooltip("적이 플레이어로부터 최소 이 거리 이상에서 스폰되도록 보장. activationRange 보다 작게 둘 것")]
    [SerializeField] private float minPlayerDistance = 4f;

    [Header("난이도 배율 (DungeonDifficultyScaler 연동)")]
    [SerializeField] private float healthMultiplier = 1f;
    [SerializeField] private float attackMultiplier = 1f;

    [Header("최대 스폰 수 (DungeonDifficultyScaler 에서 자동 설정)")]
    [Tooltip("1층=50 / 2·3층=125 (3층 보스는 스포너 대상 아님)")]
    [SerializeField] private int maxSpawnCount = 50;

    // ─────────────────────── 내부 상태 ───────────────────────

    private Transform _player;

    // 스폰 판정 최소 거리 (김보민 12.07, 3층 포인트가 6m 라 옆을 지나가도 안 걸리던 문제)
    private const float MIN_ACTIVATION_RANGE = 12f;
    // 스폰 자리를 NavMesh 바닥으로 내리는 탐색 반경 (포인트가 공중이나 바위 위에 있어도 바닥에 생성)
    private const float SPAWN_NAVMESH_RADIUS = 25f;
    // 플레이어 발밑 NavMesh 탐색 반경 (도달 가능 판정 시작점)
    private const float PLAYER_NAVMESH_RADIUS = 3f;
    private NavMeshPath _navPath = null; // 도달 가능 판정용 경로
    private float     _checkTimer = 0f;

    /// <summary>열쇠를 부여할 스폰 포인트 인덱스 목록</summary>
    private readonly List<int> _keySpawnIndices = new List<int>();

    /// <summary>현재 살아있는 적 수</summary>
    public int AliveEnemyCount { get; private set; } = 0;

    /// <summary>전체 스폰 완료 여부</summary>
    public bool AllSpawned => spawnPoints.TrueForAll(sp => sp.HasSpawned);

    // ─────────────────────── 초기화 ───────────────────────

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) _player = playerObj.transform;

        // 목록이 비어 있으면 씬의 SpawnPoint 를 자동으로 모은다
        CollectSceneSpawnPoints();

        // 열쇠 소유 적 선정 (랜덤 스폰 포인트 keyEnemyCount 개 선택)
        SelectKeySpawnPoints();
    }

    private void Update()
    {
        if (_player == null) return;

        _checkTimer -= Time.deltaTime;
        if (_checkTimer > 0f) return;
        _checkTimer = checkInterval;

        CheckSpawnPoints();
    }

    // 스폰 포인트 목록의 빈 칸을 지우고, 하나도 없으면 씬에서 찾아 등록 (김보민 12.07)
    // DungeonCore 프리팹 목록이 빈 칸 1개뿐이라 씬마다 등록하지 않으면 몬스터가 안 나오던 문제
    private void CollectSceneSpawnPoints()
    {
        for (int i = spawnPoints.Count - 1; i >= 0; i--)
        {
            if (spawnPoints[i] == null)
            {
                spawnPoints.RemoveAt(i);
            }
        }
        if (spawnPoints.Count > 0)
        {
            return;
        }

        SpawnPoint[] found = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i].gameObject.scene == gameObject.scene)
            {
                spawnPoints.Add(found[i]);
            }
        }
        Debug.Log("[EnemySpawner] 씬 스폰 포인트 자동 등록: " + spawnPoints.Count + "개");
    }

    // ─────────────────────── 스폰 포인트 체크 ───────────────────────

    private void CheckSpawnPoints()
    {
        // 멀티 세션에서는 호스트만, 모든 플레이어가 같은 층에 도착한 뒤에 생성
        if (NetworkEnemy.CanSpawn() == false)
        {
            return;
        }

        foreach (SpawnPoint sp in spawnPoints)
        {
            if (sp == null || sp.HasSpawned) continue;
            if (sp.SelectRandomPrefab() == null) continue;
            if (AliveEnemyCount >= maxSpawnCount) return; // 최대 스폰 수 초과 시 중단

            // 가장 가까운 플레이어 기준으로 판정 (멀티에서는 상대 플레이어 분신 포함)
            Transform trNearest = NetworkPlayerAvatar.FindNearestPlayer(sp.transform.position);
            if (trNearest == null)
            {
                // 살아 있는 플레이어가 없으면 생성하지 않음
                return;
            }
            _player = trNearest;

            // 높이 차이는 빼고 바닥 거리로 판정 (김보민 12.07)
            // 위험: 3층 포인트 일부가 바닥보다 10m 이상 높게 놓여 3D 거리로는 절대 안 걸림
            Vector3 vDiff = _player.position - sp.transform.position;
            vDiff.y = 0f;
            float fRange = Mathf.Max(sp.ActivationRange, MIN_ACTIVATION_RANGE);
            if (vDiff.magnitude <= fRange)
            {
                SpawnEnemy(sp);
            }
        }
    }

    // ─────────────────────── 적 생성 ───────────────────────

    private void SpawnEnemy(SpawnPoint _sp)
    {
        // 가중치 기반 랜덤 프리팹 선택
        GameObject prefab = _sp.SelectRandomPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"[EnemySpawner] {_sp.name} 스폰 프리팹 없음 — 건너뜀");
            _sp.MarkSpawned(null);
            return;
        }

        // 균등 분산 + 플레이어 근접 회피 위치 계산
        Vector3 vSpawnPos = ComputeSpawnPosition(_sp);

        // 멀티 세션이면 네트워크 생성, 아니면 기존처럼 Instantiate
        GameObject enemy = NetworkEnemy.SpawnEnemyObject(prefab, vSpawnPos,
                                       Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        // 난이도 배율 적용
        EnemyBase enemyBase = enemy.GetComponent<EnemyBase>();
        if (enemyBase != null)
        {
            enemyBase.ApplyDifficultyScale(healthMultiplier, attackMultiplier);
            enemyBase.OnDied += OnEnemyDied;
        }

        // 길찾기 몸체를 생성 자리로 순간이동 (김보민 12.07)
        // 위험: 멀티 생성은 원점에서 먼저 만들어져 길찾기 몸체가 원점에서 가장 가까운 바닥(3층은 맵 구석)에 붙고, 이후 자리를 옮겨도 그 구석으로 끌려감
        NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled == true)
        {
            agent.Warp(vSpawnPos);
        }

        _sp.MarkSpawned(enemy);
        AliveEnemyCount++;

        // 열쇠 소유 적 등록 체크
        TryRegisterKeyEnemy(_sp, enemy);

        Debug.Log($"[EnemySpawner] {enemy.name} 스폰 @ {vSpawnPos}");
    }

    // ─────────────────────── 스폰 위치 계산 ───────────────────────

    // 순번 기반 균등 각도 분산 + 플레이어 근접 회피
    private Vector3 ComputeSpawnPosition(SpawnPoint _sp)
    {
        int nIndex = _sp.SpawnedCount;              // 이번에 스폰할 적의 0-based 순번
        int nCount = Mathf.Max(1, _sp.SpawnCount);

        // 순번마다 균등 각도 + 약간의 지터 (기계적인 배치 완화)
        float fAngleStep = 360f / nCount;
        float fAngle     = nIndex * fAngleStep + Random.Range(-fAngleStep * 0.25f, fAngleStep * 0.25f);
        float fRadius    = _sp.SpawnSpreadRadius * Random.Range(0.6f, 1f);

        float fRad = fAngle * Mathf.Deg2Rad;
        Vector3 vDir       = new Vector3(Mathf.Cos(fRad), 0f, Mathf.Sin(fRad));
        Vector3 vCandidate = _sp.transform.position + vDir * fRadius;

        // 플레이어와 너무 가까우면 플레이어 반대 방향으로 최소 거리까지 밀어냄
        if (_player != null)
        {
            Vector3 vToCandidate = vCandidate - _player.position;
            vToCandidate.y = 0f;
            float fDistToPlayer = vToCandidate.magnitude;

            if (fDistToPlayer < minPlayerDistance)
            {
                Vector3 vPushDir = fDistToPlayer > 0.01f ? vToCandidate.normalized : vDir;
                vCandidate   = _player.position + vPushDir * minPlayerDistance;
                vCandidate.y = _sp.transform.position.y;   // 지면 높이 유지
            }
        }

        // 공중이나 지형 속이면 가장 가까운 NavMesh 바닥으로 옮김 (김보민 12.07)
        NavMeshHit hit;
        if (NavMesh.SamplePosition(vCandidate, out hit, SPAWN_NAVMESH_RADIUS, NavMesh.AllAreas) == true)
        {
            vCandidate = hit.position;
        }

        return ClampToReachable(vCandidate);
    }

    // 플레이어가 걸어서 갈 수 없는 자리면 그 자리에 가장 가까운 갈 수 있는 지점으로 옮김 (QA 12.08)
    // 위험: 언덕 위, 바위 위처럼 끊긴 NavMesh 조각에 생성되면 플레이어가 잡을 수 없음
    private Vector3 ClampToReachable(Vector3 _vPos)
    {
        if (_player == null)
        {
            return _vPos;
        }

        NavMeshHit startHit;
        if (NavMesh.SamplePosition(_player.position, out startHit, PLAYER_NAVMESH_RADIUS, NavMesh.AllAreas) == false)
        {
            return _vPos;
        }

        if (_navPath == null)
        {
            _navPath = new NavMeshPath();
        }
        if (NavMesh.CalculatePath(startHit.position, _vPos, NavMesh.AllAreas, _navPath) == false)
        {
            return _vPos;
        }
        if (_navPath.status == NavMeshPathStatus.PathComplete || _navPath.corners.Length == 0)
        {
            return _vPos;
        }

        // 끊긴 경로의 마지막 지점이 플레이어가 갈 수 있는 가장 가까운 자리
        Vector3 vReachable = _navPath.corners[_navPath.corners.Length - 1];
        Debug.Log("[EnemySpawner] 갈 수 없는 스폰 자리 " + _vPos + " 를 " + vReachable + " 로 옮김");
        return vReachable;
    }

    // ─────────────────────── 열쇠 소유 적 선정 ───────────────────────

    /// <summary>
    /// 전체 스폰 포인트 중 keyEnemyCount 개를 랜덤 선택
    /// 해당 스폰 포인트에서 생성된 적이 열쇠를 소유
    /// </summary>
    private void SelectKeySpawnPoints()
    {
        if (spawnPoints.Count < keyEnemyCount)
        {
            Debug.LogWarning($"[EnemySpawner] 스폰 포인트({spawnPoints.Count})가 " +
                             $"열쇠 수({keyEnemyCount})보다 적습니다.");
            return;
        }

        // 스폰 포인트 인덱스 셔플
        List<int> indices = new List<int>();
        for (int i = 0; i < spawnPoints.Count; i++) indices.Add(i);

        for (int i = indices.Count - 1; i > 0; i--)
        {
            int nJ = Random.Range(0, i + 1);
            (indices[i], indices[nJ]) = (indices[nJ], indices[i]);
        }

        // 앞 keyEnemyCount 개를 열쇠 스폰 포인트로 지정
        // 실제 열쇠 배정은 적 생성 시 StemManager.AssignKey() 에서 처리
        _keySpawnIndices.Clear();
        for (int i = 0; i < keyEnemyCount; i++)
            _keySpawnIndices.Add(indices[i]);

        Debug.Log($"[EnemySpawner] 열쇠 소유 스폰 포인트 {keyEnemyCount}개 선정 완료");
    }

    /// <summary>
    /// 스폰된 적이 열쇠 소유 대상이면 StemManager 에 열쇠 배정 요청
    /// SpawnEnemy 내부에서 호출
    /// </summary>
    private void TryRegisterKeyEnemy(SpawnPoint _sp, GameObject _enemy)
    {
        // 열쇠 스폰 포인트에서 처음 나온 1마리만 열쇠 소유 (같은 포인트의 다음 적은 제외)
        int nIdx = spawnPoints.IndexOf(_sp);
        if (_keySpawnIndices.Remove(nIdx) == false) return;

        if (StemManager.Instance != null)
        {
            StemManager.Instance.AssignKey(_enemy);
        }
    }

    // ─────────────────────── 적 사망 콜백 ───────────────────────

    private void OnEnemyDied(EnemyBase _enemy)
    {
        AliveEnemyCount = Mathf.Max(0, AliveEnemyCount - 1);
        Debug.Log($"[EnemySpawner] 잔여 적: {AliveEnemyCount}");
    }

    // ─────────────────────── 재입장 시 리셋 ───────────────────────

    /// <summary>
    /// 던전 재입장 시 FloorManager 에서 호출
    /// 모든 SpawnPoint 리셋 → 다음 입장 시 재생성
    /// </summary>
    public void ResetSpawner()
    {
        _keySpawnIndices.Clear();
        AliveEnemyCount = 0;

        // SpawnPoint 리셋은 씬 재로드 시 자동으로 초기화됨
        SelectKeySpawnPoints();
        Debug.Log("[EnemySpawner] 스포너 리셋 완료");
    }

    // ─────────────────────── 난이도 설정 ───────────────────────

    /// <summary>DungeonDifficultyScaler 에서 호출 — 난이도 배율 설정</summary>
    public void SetDifficultyScale(float _healthMult, float _attackMult)
    {
        healthMultiplier = _healthMult;
        attackMultiplier = _attackMult;
    }

    /// <summary>DungeonDifficultyScaler 에서 호출 — 층별 최대 스폰 수 설정</summary>
    public void SetMaxSpawnCount(int _nCount)
    {
        maxSpawnCount = Mathf.Max(1, _nCount);
        Debug.Log($"[EnemySpawner] 최대 스폰 수 설정: {maxSpawnCount}마리");
    }
}
