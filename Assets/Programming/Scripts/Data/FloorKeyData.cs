using UnityEngine;

/// <summary>
/// 줄기 열쇠 종류 — 방향과 1:1 대응
/// </summary>
public enum KeyDirection
{
    North,  // 북쪽 줄기 열쇠
    South,  // 남쪽 줄기 열쇠
    East,   // 동쪽 줄기 열쇠
    West    // 서쪽 줄기 열쇠
}

/// <summary>
/// 줄기 열쇠 아이템 데이터 ScriptableObject — ItemData 상속
///
/// [기획 반영]
/// - 각 층 생명체가 열쇠 1개씩 랜덤 소유 (층 내 중복 없음)
/// - 해당 방향 줄기 앞에서 E키로 삽입
/// - 삽입 시 구멍 연출 후 다음 층 입장
/// - 3→4층은 줄기 1개 고정이지만 동일하게 열쇠 삽입 연출 있음
/// - 방향과 아이템 값은 Tables/FloorKey.xlsx 에서 관리 (ID 는 에셋 이름)
/// </summary>
[CreateAssetMenu(fileName = "NewFloorKey", menuName = "Yggdrasil/Items/FloorKeyData")]
public class FloorKeyData : ItemData
{
    [System.NonSerialized] private FloorKeyRow cachedRow = null;
    [System.NonSerialized] private int nCachedVersion = -1;   // 테이블 버전이 바뀌면 다시 찾음
    private static readonly FloorKeyRow EMPTY_ROW = new FloorKeyRow();   // 행이 없을 때 기본값

    // 테이블 행 (없으면 null)
    private FloorKeyRow FindRow()
    {
        if (nCachedVersion != GameTables.TableVersion)
        {
            cachedRow = GameTables.GetFloorKey(name);
            nCachedVersion = GameTables.TableVersion;
        }
        return cachedRow;
    }

    private FloorKeyRow Row => FindRow() ?? EMPTY_ROW;

    // 행이 없으면 null 을 넘겨 ItemData 가 인스펙터 값을 쓰게 한다
    protected override ItemRow GetTableRow()
    {
        return FindRow();
    }

    protected override ItemType GetFixedItemType()
    {
        return ItemType.QuestItem;
    }

    // 이 열쇠가 열 수 있는 줄기 방향
    public KeyDirection KeyDirection => Row.KeyDirection;
}
