using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 자원 드랍 몬스터 컴포넌트 — EnemyBase 에 추가
///
/// [기획 반영]
/// - 일반 몬스터와 외관으로 구분 (다른 프리팹)
/// - 자원 드랍 몬스터만 자원 드롭 (일반 몬스터는 자원 미드롭)
/// - 층별 등장 종류:
///   · 1층: 불, 물, 어둠
///   · 2층: 땅, 바람, 어둠
///   · 3층: 불, 물, 바람, 땅, 어둠 전부
/// - 어둠 자원은 이 컴포넌트로만 획득 가능 (자원 노드 없음)
///
/// [사용법]
/// 1. 자원 드랍 몬스터 프리팹에 EnemyBase + ResourceDropEnemy 부착
/// 2. 드랍 자원과 수량은 Tables/Monster.xlsx(드롭 그룹, 횟수)와 Tables/Drop.xlsx(자원 항목)에서 설정
/// 3. EnemyBase.OnDied 이벤트에 자동 연동
/// </summary>
[RequireComponent(typeof(EnemyBase))]
public class ResourceDropEnemy : MonoBehaviour
{
    // ─────────────────────── 설정 ───────────────────────

    [Header("드랍 아이템 프리팹")]
    [Tooltip("바닥에 스폰할 DroppedItem 프리팹")]
    [SerializeField] private GameObject droppedItemPrefab;

    [Header("드랍 위치")]
    [SerializeField] private float dropSpreadRadius = 0.6f;
    [SerializeField] private float dropHeightOffset = 0.2f;

    [Header("등장 가능 층 설정")]
    [Tooltip("이 몬스터가 등장할 수 있는 층 번호 목록\n" +
             "불/물/어둠 → {1,3} / 땅/바람/어둠 → {2,3} / 3층전용 → {3}")]
    [SerializeField] private List<int> availableFloors = new List<int> { 1, 2, 3 };

    // ─────────────────────── 참조 ───────────────────────

    private EnemyBase _enemyBase;

    // ─────────────────────── 초기화 ───────────────────────

    private void Awake()
    {
        _enemyBase = GetComponent<EnemyBase>();
        _enemyBase.OnDied += OnEnemyDied;

        // 현재 층에 등장 불가한 경우 비활성화
        ValidateFloor();
    }

    private void OnDestroy()
    {
        if (_enemyBase != null)
            _enemyBase.OnDied -= OnEnemyDied;
    }

    // ─────────────────────── 층 유효성 검사 ───────────────────────

    private void ValidateFloor()
    {
        int currentFloor = FloorManager.Instance?.CurrentFloor ?? 1;
        if (availableFloors.Contains(currentFloor) == false)
        {
            // 층 필터는 SpawnPoint.SelectRandomPrefab 이 담당 — 여기 도달하면 설정 오류이므로 경고만
            // (비활성화하면 EnemySpawner 잔여 카운트가 영구 인플레이션되고 열쇠 적이면 열쇠 증발)
            Debug.LogWarning($"[ResourceDropEnemy] {gameObject.name} — " +
                             $"{currentFloor}층 등장 불가 설정인데 스폰됨. 프리팹/스폰 포인트 설정 확인 필요.");
        }
    }

    // ─────────────────────── 사망 → 자원 드랍 ───────────────────────

    private void OnEnemyDied(EnemyBase enemy)
    {
        // 멀티에서는 막타 친 플레이어의 PC 에서만 드랍
        if (enemy.DropsForLocalPlayer == false)
        {
            return;
        }

        // 테이블 드롭 그룹에서 뽑은 자원을 1개씩 바닥에 생성
        List<(ItemData item, int count)> listResult = LootTable.RollFromTable(gameObject.name);
        foreach ((ItemData item, int count) drop in listResult)
        {
            ResourceData resourceData = drop.item as ResourceData;
            if (resourceData == null)
            {
                Debug.LogWarning($"[ResourceDropEnemy] {gameObject.name}, 드롭 그룹에 자원이 아닌 항목 {drop.item.name} 이 있어 건너뜀");
                continue;
            }
            for (int i = 0; i < drop.count; i++)
            {
                SpawnDroppedResource(resourceData);
            }
            Debug.Log($"[ResourceDropEnemy] {resourceData.ResourceType} 원소 x{drop.count} 드랍");
        }
    }

    private void SpawnDroppedResource(ResourceData _resourceData)
    {
        if (droppedItemPrefab == null)
        {
            Debug.LogWarning($"[ResourceDropEnemy] droppedItemPrefab 미설정");
            return;
        }

        Vector2 spread   = Random.insideUnitCircle * dropSpreadRadius;
        Vector3 spawnPos = transform.position
                         + new Vector3(spread.x, dropHeightOffset, spread.y);

        GameObject dropped = Instantiate(droppedItemPrefab, spawnPos, Quaternion.identity);

        DroppedItem droppedItem = dropped.GetComponent<DroppedItem>();
        if (droppedItem != null)
            droppedItem.Initialize(new ResourceInstance(_resourceData, 1));
    }

    // ─────────────────────── 프로퍼티 ───────────────────────

    public List<int>    AvailableFloors => availableFloors;
}
