using UnityEngine;

/// <summary>
/// 판매 전용 아이템 데이터 ScriptableObject — ItemData 상속
/// 아이템 값은 Tables/Sellable.xlsx 에서 관리 (ID 는 에셋 이름)
/// </summary>
[CreateAssetMenu(fileName = "NewSellable", menuName = "Yggdrasil/Items/SellableData")]
public class SellableData : ItemData
{
    [System.NonSerialized] private SellableRow cachedRow = null;
    [System.NonSerialized] private int nCachedVersion = -1;   // 테이블 버전이 바뀌면 다시 찾음
    private static readonly SellableRow EMPTY_ROW = new SellableRow();   // 행이 없을 때 기본값

    // 테이블 행 (없으면 null)
    private SellableRow FindRow()
    {
        if (nCachedVersion != GameTables.TableVersion)
        {
            cachedRow = GameTables.GetSellable(name);
            nCachedVersion = GameTables.TableVersion;
        }
        return cachedRow;
    }

    private SellableRow Row => FindRow() ?? EMPTY_ROW;

    // 행이 없으면 null 을 넘겨 ItemData 가 인스펙터 값을 쓰게 한다
    protected override ItemRow GetTableRow()
    {
        return FindRow();
    }

    protected override ItemType GetFixedItemType()
    {
        return ItemType.Sellable;
    }
}
