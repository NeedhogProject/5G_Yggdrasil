using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 집 시스템 — 창고 + 플레이어 상태 회복
///
/// [기획 반영]
/// - 창고: 인벤토리에 넣기 애매한 아이템 보관, 격자 방식, 크기 조정 가능
/// - 침대 휴식 (BedInteractable 에서 RecoverAll 호출) : 체력과 정신력 최대치까지 회복
/// - 마을에서만 사용 가능
///
/// [컴포넌트 설정]
/// - 집 오브젝트에 부착
/// - playerStats 에 PlayerStats 연결
/// </summary>
public class HouseSystem : MonoBehaviour
{
    // ─────────────────────── 참조 ───────────────────────

    [Header("참조")]
    [SerializeField] private PlayerStats playerStats;

    // ─────────────────────── 창고 설정 ───────────────────────

    [Header("창고 설정")]
    [Tooltip("창고 가로 칸 수 (나중에 조정 가능)")]
    [SerializeField] private int storageWidth  = 8;

    [Tooltip("창고 세로 칸 수 (나중에 조정 가능)")]
    [SerializeField] private int storageHeight = 8;

    // ─────────────────────── 창고 런타임 ───────────────────────

    /// <summary>창고에 보관 중인 아이템 목록</summary>
    // 위험: HouseSystem 은 마을 씬과 함께 파괴되므로 목록을 static 으로 둬야 던전에 다녀와도 유지됨
    private static readonly List<ItemInstance> _storageItems = new List<ItemInstance>();

    /// <summary>창고 최대 칸 수</summary>
    public int StorageCapacity => storageWidth * storageHeight;

    /// <summary>현재 사용 중인 칸 수</summary>
    public int UsedSlots
    {
        get
        {
            int used = 0;
            foreach (ItemInstance item in _storageItems)
                used += item.Data.InventoryWidth * item.Data.InventoryHeight;
            return used;
        }
    }

    /// <summary>창고가 가득 찼는지</summary>
    public bool IsFull => UsedSlots >= StorageCapacity;

    // ─────────────────────── 초기화 ───────────────────────

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }
    }

    // ─────────────────────── 회복 시스템 ───────────────────────

    // 침대 휴식: 체력과 정신력을 최대치까지 회복, 둘 다 가득이면 false (정건희 12.10)
    public bool RecoverAll()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsInTown == false)
        {
            return false;
        }

        // 멀티에서도 내 캐릭터를 회복하도록 로컬 플레이어 우선
        PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : playerStats;
        if (stats == null)
        {
            return false;
        }

        bool bNeedHealth = stats.Health < stats.MaxHealth;
        bool bNeedMental = stats.Mental < stats.MaxMental;
        if (bNeedHealth == false && bNeedMental == false)
        {
            return false;
        }

        stats.ModifyHealth(stats.MaxHealth);
        stats.ModifyMental(stats.MaxMental);
        return true;
    }

    // ─────────────────────── 창고 시스템 ───────────────────────

    /// <summary>
    /// 창고에 아이템 추가 — UI 드래그앤드롭에서 호출
    /// 반환값: 성공 여부
    /// </summary>
    /// 

    // 창고 UI 열기 (StorageInteractable 에서 호출)
    public void OpenStorage()
    {
        if (StorageUI.Instance != null)
        {
            StorageUI.Instance.OpenStorage();
        }
    }

    public bool AddToStorage(ItemInstance item)
    {
        if (item == null) return false;

        int itemSize = item.Data.InventoryWidth * item.Data.InventoryHeight;
        if (UsedSlots + itemSize > StorageCapacity)
        {
            Debug.Log("[HouseSystem] 창고가 가득 찼습니다.");
            return false;
        }

        _storageItems.Add(item);
        Debug.Log($"[HouseSystem] 창고 보관: {item.Data.ItemName} " +
                  $"(사용 {UsedSlots}/{StorageCapacity}칸)");
        return true;
    }

    /// <summary>
    /// 창고에서 아이템 꺼내기 — UI 드래그앤드롭에서 호출
    /// 반환값: 꺼낸 아이템 (없으면 null)
    /// </summary>
    public ItemInstance TakeFromStorage(ItemInstance item)
    {
        if (_storageItems.Remove(item) == false) return null;
        Debug.Log($"[HouseSystem] 창고에서 꺼냄: {item.Data.ItemName}");
        return item;
    }

    /// <summary>창고 아이템 목록 반환 (UI 표시용)</summary>
    public IReadOnlyList<ItemInstance> GetStorageItems() => _storageItems.AsReadOnly();

    /// <summary>창고 크기 변경 — 추후 업그레이드 시스템 연동용</summary>
    public void ResizeStorage(int newWidth, int newHeight)
    {
        storageWidth  = Mathf.Max(1, newWidth);
        storageHeight = Mathf.Max(1, newHeight);
        Debug.Log($"[HouseSystem] 창고 크기 변경: {storageWidth}x{storageHeight}");
    }

    // ─────────────────────── 저장/불러오기 ───────────────────────
    // 마을 밖(던전)에서도 저장/불러오기 할 수 있게 static

    /// <summary>창고 데이터 저장용 목록 — SaveSystem 참조</summary>
    public static List<ItemInstance> GetStorageForSave() => new List<ItemInstance>(_storageItems);

    /// <summary>창고 데이터 불러오기 — SaveSystem 참조</summary>
    public static void LoadStorage(List<ItemInstance> items)
    {
        _storageItems.Clear();
        if (items != null) _storageItems.AddRange(items);
    }

    /// <summary>창고 비우기 — 새 게임, 이어하기 시작 시 GameManager 에서 호출</summary>
    public static void ClearStorage()
    {
        _storageItems.Clear();
    }
}
