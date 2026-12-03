using UnityEngine;
using System.Collections.Generic;

// ─────────────────────── LootTable ───────────────────────

/// <summary>
/// 적 드롭 컴포넌트
///
/// [기획 반영]
/// - 드롭 그룹과 드롭 횟수는 Tables/Monster.xlsx, 그룹 항목(아이템, 가중치, 수량)은 Tables/Drop.xlsx 에서 관리
/// - 열쇠는 StemManager 에서 별도 처리 (LootTable 불필요)
/// - EnemyBase.DieLocal() 에서 RollDrop() 호출
///
/// [사용법]
/// 1. 적 프리팹에 LootTable 부착 (프리팹 이름이 Monster.xlsx 의 Id)
/// 2. droppedItemPrefab 연결
/// </summary>
public class LootTable : MonoBehaviour
{
    // ─────────────────────── 드롭 설정 ───────────────────────

    [Header("드롭 아이템 프리팹")]
    [Tooltip("DroppedItem 컴포넌트가 붙은 프리팹 — 없으면 ItemData.Prefab3D 사용")]
    [SerializeField] private GameObject droppedItemPrefab;
    [Tooltip("아이템이 스폰될 위치의 랜덤 반경")]
    [SerializeField] private float dropSpreadRadius = 0.5f;

    // ─────────────────────── 드롭 실행 ───────────────────────

    /// <summary>
    /// 드롭 실행, EnemyBase.DieLocal() 에서 호출
    /// 결과 드롭 목록 반환
    /// </summary>
    public List<(ItemData item, int count)> RollDrop(Vector3 dropPosition)
    {
        List<(ItemData item, int count)> listResult = RollFromTable(gameObject.name);

        foreach ((ItemData item, int count) drop in listResult)
        {
            SpawnItemInWorld(drop.item, dropPosition, drop.count);
        }

        if (listResult.Count > 0)
        {
            Debug.Log($"[LootTable] {gameObject.name} 드롭: {listResult.Count}종");
        }

        return listResult;
    }

    // 몬스터 테이블의 드롭 그룹에서 드롭 횟수만큼 뽑기 (ResourceDropEnemy 도 사용)
    public static List<(ItemData item, int count)> RollFromTable(string _strObjectName)
    {
        List<(ItemData item, int count)> listResult = new List<(ItemData item, int count)>();

        MonsterRow row = GameTables.GetMonster(_strObjectName.Replace("(Clone)", "").Trim());
        if (row == null || string.IsNullOrEmpty(row.DropGroup) == true)
        {
            return listResult;
        }

        List<DropRow> listEntry = GameTables.GetDropGroup(row.DropGroup);
        if (listEntry == null || listEntry.Count == 0)
        {
            return listResult;
        }

        if (ItemDataRegistry.Instance == null)
        {
            Debug.LogWarning("[LootTable] ItemDataRegistry 가 없어 드롭하지 못함 (GameCore 확인)");
            return listResult;
        }

        // 이번에 떨어뜨릴 횟수 (최소~최대, 같은 항목이 여러 번 나올 수 있음)
        int nMaxDrop = Mathf.Max(row.nMinDrop, row.nMaxDrop);
        int nDropTimes = Random.Range(row.nMinDrop, nMaxDrop + 1);

        for (int i = 0; i < nDropTimes; i++)
        {
            DropRow entry = SelectEntry(listEntry);
            if (entry == null)
            {
                continue;
            }

            ItemData item = ItemDataRegistry.Instance.FindByName(entry.ItemId);
            if (item == null)
            {
                continue;
            }

            // 중첩 가능 아이템만 항목의 최소~최대 수량, 그 외는 1개
            int nCount = 1;
            if (item.IsStackable == true)
            {
                int nMin = Mathf.Max(1, entry.nMinCount);
                int nMax = Mathf.Max(nMin, entry.nMaxCount);
                nCount = Mathf.Min(Random.Range(nMin, nMax + 1), item.MaxStack);
            }
            listResult.Add((item, nCount));
        }

        return listResult;
    }

    // ─────────────────────── 가중치 추첨 ───────────────────────

    // 가중치 기반 랜덤 항목 선택
    private static DropRow SelectEntry(List<DropRow> _listEntry)
    {
        int nTotalWeight = 0;
        foreach (DropRow entry in _listEntry)
        {
            nTotalWeight += Mathf.Max(0, entry.nWeight);
        }

        if (nTotalWeight <= 0)
        {
            return null;
        }

        int nRoll = Random.Range(0, nTotalWeight);
        foreach (DropRow entry in _listEntry)
        {
            nRoll -= Mathf.Max(0, entry.nWeight);
            if (nRoll < 0)
            {
                return entry;
            }
        }

        return null;
    }

    // ─────────────────────── 월드 스폰 ───────────────────────

    private void SpawnItemInWorld(ItemData item, Vector3 position, int count)
    {
        // DroppedItem 전용 프리팹 우선, 없으면 ItemData.Prefab3D 사용
        GameObject prefab = droppedItemPrefab != null ? droppedItemPrefab : item.Prefab3D;

        if (prefab == null)
        {
            Debug.Log($"[LootTable] 드롭: {item.ItemName} x{count} (프리팹 미설정)");
            return;
        }

        // 수량은 바닥 아이템 1개에 묶어서 생성 (줍는 순간 수량만큼 획득)
        Vector2 spread   = Random.insideUnitCircle * dropSpreadRadius;
        Vector3 spawnPos = position + new Vector3(spread.x, 0.3f, spread.y);

        GameObject dropped = Instantiate(prefab, spawnPos, Quaternion.identity);

        // DroppedItem에 아이템 데이터 주입
        DroppedItem droppedComp = dropped.GetComponent<DroppedItem>();
        if (droppedComp != null)
        {
            ItemInstance instance = new ItemInstance(item);
            instance.AddStack(count - 1);
            droppedComp.Initialize(instance);
        }

        Debug.Log($"[LootTable] {item.ItemName} x{count} 드롭");
    }

#if UNITY_EDITOR
    [ContextMenu("드롭 테스트 (에디터)")]
    private void TestRoll()
    {
        List<(ItemData item, int count)> results = RollDrop(transform.position);
        foreach ((ItemData item, int count) in results)
            Debug.Log($"  → {item.ItemName} x{count}");
    }
#endif
}
