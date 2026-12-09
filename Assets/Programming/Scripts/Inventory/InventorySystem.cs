using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InventorySystem : MonoBehaviour
{
    // ─────────────────────── 싱글턴 ───────────────────────

    public static InventorySystem Instance { get; private set; }

    [Header("Inventory Settings")]
    public int gridWidth = 10;
    public int gridHeight = 8;
    public int maxSlots = 80;

    [Header("UI References")]
    public Transform slotContainer;
    public GameObject slotPrefab;
    public InventoryUI inventoryUI;

    [Header("멀티셀 아이콘 오버레이")]
    [Tooltip("그리드 위에 겹쳐 둔 빈 RectTransform (그리드 다음 형제, GridLayoutGroup 없음). 지정 시 아이템 아이콘을 이 위에 그려 격자선 위로 깨끗하게 표시. 비우면 기존 칸 자식 방식")]
    [SerializeField] private RectTransform iconOverlay;

    [Header("참조")]
    [SerializeField] private PlayerEquipment playerEquipment;

    [Header("드롭")]
    [Tooltip("G키로 아이템을 바닥에 버릴 때 쓸 DroppedItem 프리팹 (LootTable 과 같은 것)")]
    [SerializeField] private GameObject droppedItemPrefab;

    [Header("Inventory Data")]
    public List<InventorySlot> slots = new List<InventorySlot>();

    // ItemData 리스트는 하위 호환용으로 유지
    public List<ItemData> items = new List<ItemData>();

    // 인스턴스 리스트: 강화/각인 등 런타임 상태 보존용
    private List<ItemInstance> _itemInstances = new List<ItemInstance>();

    private InventorySlot _selectedSlot = null;
    private ItemInstance _selectedInstance = null;
    private bool _isDragging = false;

    // 마우스가 현재 올라가 있는 인벤토리 칸 (G키 드롭 대상)
    private InventorySlot _hoveredSlot = null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // 진단: 어떤 인스턴스 때문에 자기 파괴되는지 기록
            Debug.LogWarning("[InventorySystem] 중복 감지 - 새 인스턴스 자기 파괴 (씬: " + gameObject.scene.name
                + ", 기존: " + Instance.gameObject.name + ")");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Debug.Log("[InventorySystem] 싱글턴 등록 (씬: " + gameObject.scene.name + ")");

        // DontDestroyOnLoad 는 루트 오브젝트에만 동작하므로 자식이면 루트로 분리
        if (transform.parent != null)
        {
            Debug.LogWarning("[InventorySystem] 부모('" + transform.parent.name + "') 아래에 있어 루트로 분리함 - 씬에서 루트로 배치 권장");
            transform.SetParent(null);
        }

        // 모든 씬에서 인벤토리(데이터 + UI)를 유지
        DontDestroyOnLoad(gameObject);

        if (playerEquipment == null)
        {
            playerEquipment = FindFirstObjectByType<PlayerEquipment>();
        }
    }

    private void OnDestroy()
    {
        // 어떤 경로로 파괴되어도 static 참조가 파괴된 객체를 가리키지 않도록 정리
        if (Instance == this)
        {
            Debug.Log("[InventorySystem] 현재 인스턴스 파괴됨 - static 정리");
            Instance = null;
        }
    }

    private void Start()
    {
        InitializeInventory();
        Debug.Log("[InventorySystem] 슬롯 " + slots.Count.ToString() + "개 생성 완료");
    }

    private void Update()
    {
        if (_isDragging == true && _selectedInstance != null)
        {
            // 드래그 중 마우스 추적 (InventorySlot의 OnDrag에서 처리)
        }
    }

    // ─────────────────────── 초기화 ───────────────────────

    private void InitializeInventory()
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                GameObject slotObj = Instantiate(slotPrefab, slotContainer);
                InventorySlot slot = slotObj.GetComponent<InventorySlot>();

                slot.slotIndex = y * gridWidth + x;
                slot.gridPosition = new Vector2Int(x, y);

                // 빈 칸은 아이콘을 꺼진 채로 시작한다 (아이템이 들어올 때만 코드가 아이콘을 켬)
                slot.ClearSlot();

                slots.Add(slot);
            }
        }
    }

    // ─────────────────────── 아이템 추가 ───────────────────────

    /// <summary>
    /// ItemInstance 기반 추가 (인게임 드롭, 구매 등 실제 아이템)
    /// 강화/각인 정보가 툴팁에 정상 표시됨
    /// </summary>
    public bool AddItem(ItemInstance instance)
    {
        if (instance == null || instance.Data == null)
        {
            return false;
        }

        // 같은 열쇠는 하나만 가짐. 이미 있으면 새로 넣지 않고 주운 것으로 처리 (12.09)
        if (instance.Data is FloorKeyData && HasItemNamed(instance.Data.name) == true)
        {
            Debug.Log("[InventorySystem] 이미 가진 열쇠라 넣지 않음: " + instance.Data.itemName);
            return true;
        }

        // 소모품(물약, 주문서)은 한 칸에 하나씩만 들어간다. 여러 개 묶음으로 오면 나눠서 넣는다
        if (IsOnePerSlot(instance.Data) == true && instance.StackCount > 1)
        {
            return AddSeparated(instance);
        }

        // 중첩 가능 아이템은 기존 묶음에 전부 들어가면 새 칸을 쓰지 않음
        if (CanMergeAll(instance.Data, instance.StackCount) == true)
        {
            MergeIntoStacks(instance.Data, instance.StackCount);
            Debug.Log("[InventorySystem] 아이템 합침: " + instance.Data.itemName + " x" + instance.StackCount);
            return true;
        }

        // 회전 상태를 반영한 크기로 자리 찾기, 없으면 방향을 바꿔 한 번 더 시도
        InventorySlot emptySlot = FindEmptySlot(instance.Data, instance.EffectiveSize);
        if (emptySlot == null && instance.Data.itemSize.x != instance.Data.itemSize.y)
        {
            instance.ToggleRotation();
            emptySlot = FindEmptySlot(instance.Data, instance.EffectiveSize);
            if (emptySlot == null)
            {
                instance.ToggleRotation();
            }
        }

        if (emptySlot == null)
        {
            Debug.LogWarning("[InventorySystem] 인벤토리가 가득 찼습니다!");
            return false;
        }

        emptySlot.SetItem(instance);
        OccupyAreaOnly(emptySlot, instance.Data);
        _itemInstances.Add(instance);
        items.Add(instance.Data);

        Debug.Log("[InventorySystem] 아이템 추가: " + instance.Data.itemName);
        return true;
    }

    // 같은 에셋 이름의 아이템을 이미 가지고 있는지 (열쇠 중복 방지용, 12.09)
    private bool HasItemNamed(string _sName)
    {
        for (int i = 0; i < _itemInstances.Count; i++)
        {
            ItemInstance owned = _itemInstances[i];
            if (owned != null && owned.Data != null && owned.Data.name == _sName)
            {
                return true;
            }
        }
        return false;
    }

    // 중첩 아이템을 수량째로 추가 (기존 묶음 먼저, 남으면 새 칸 1개), 못 넣은 수량 반환
    public int AddItemStack(ItemData _item, int _nCount)
    {
        if (_item == null || _nCount <= 0)
        {
            return 0;
        }

        // 소모품은 개수만큼 한 칸씩 따로 넣는다
        if (IsOnePerSlot(_item) == true)
        {
            int nLeft = _nCount;
            while (nLeft > 0)
            {
                ItemInstance single = CreateInstanceFromData(_item);
                if (AddItem(single) == false)
                {
                    break;
                }
                nLeft = nLeft - 1;
            }
            return nLeft;
        }

        int nRemain = MergeIntoStacks(_item, _nCount);
        if (nRemain <= 0)
        {
            return 0;
        }

        ItemInstance instance = CreateInstanceFromData(_item);
        int nAmount = Mathf.Min(nRemain, _item.MaxStack);
        instance.AddStack(nAmount - 1);

        if (AddItem(instance) == false)
        {
            return nRemain;
        }
        return nRemain - nAmount;
    }

    // 한 칸에 하나씩만 넣는 아이템인지 (소모품: 체력/정신력 물약, 초기화 주문서)
    private bool IsOnePerSlot(ItemData _item)
    {
        return _item is ConsumableData;
    }

    // 여러 개 묶음으로 온 소모품을 한 칸에 하나씩 나눠 넣는다.
    // 다 못 넣으면 남은 수량을 원래 인스턴스에 남기고 false 를 돌려준다 (바닥 아이템이 남은 수량으로 유지됨)
    private bool AddSeparated(ItemInstance _instance)
    {
        // 원래 인스턴스는 마지막 1개로 쓰고, 나머지는 새 인스턴스로 만든다
        while (_instance.StackCount > 1)
        {
            ItemInstance single = CreateInstanceFromData(_instance.Data);
            if (AddItem(single) == false)
            {
                return false;
            }
            _instance.RemoveStack(1);
        }

        return AddItem(_instance);
    }

    // 해당 아이템이 놓인 주인 칸 목록 (상점 판매창에 담긴 칸은 제외)
    private List<InventorySlot> GetItemSlots(ItemData _item)
    {
        return slots.FindAll(s => s.IsOwner == true && s.IsSaleMarked == false && s.CurrentInstance != null && s.CurrentInstance.Data == _item);
    }

    // 기존 묶음의 남은 칸으로 수량 전부를 받을 수 있는지
    private bool CanMergeAll(ItemData _item, int _nCount)
    {
        if (_item.IsStackable == false || IsOnePerSlot(_item) == true)
        {
            return false;
        }

        int nSpace = 0;
        foreach (InventorySlot slot in GetItemSlots(_item))
        {
            nSpace += _item.MaxStack - slot.CurrentInstance.StackCount;
        }
        return nSpace >= _nCount;
    }

    // 같은 아이템 기존 묶음에 수량을 채우고 남은 수량 반환
    private int MergeIntoStacks(ItemData _item, int _nCount)
    {
        int nRemain = _nCount;

        // 소모품은 기존 칸에 합치지 않는다
        if (IsOnePerSlot(_item) == true)
        {
            return nRemain;
        }

        foreach (InventorySlot slot in GetItemSlots(_item))
        {
            if (nRemain <= 0)
            {
                break;
            }

            int nAdded = slot.CurrentInstance.AddStack(nRemain);
            if (nAdded > 0)
            {
                nRemain -= nAdded;
                slot.SetItem(slot.CurrentInstance); // 수량 표시 갱신
            }
        }
        return nRemain;
    }

    // 흩어진 같은 스택 아이템을 한 칸으로 합친다 (물약 등 스택 가능 아이템 대상)
    // 이미 각각의 칸에 놓인 중복 아이템을 앞 칸으로 몰아넣고, 비워진 칸은 비운다.
    public void ConsolidateStacks()
    {
        List<ItemData> processed = new List<ItemData>();

        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];
            if (slot == null || slot.IsOwner == false || slot.CurrentInstance == null)
            {
                continue;
            }

            ItemData data = slot.CurrentInstance.Data;
            if (data == null || data.IsStackable == false)
            {
                continue;
            }
            // 소모품은 한 칸에 하나씩 두므로 합치지 않는다
            if (IsOnePerSlot(data) == true)
            {
                continue;
            }
            if (processed.Contains(data) == true)
            {
                continue;
            }
            processed.Add(data);

            // 이 종류가 놓인 칸들 (판매 담김 제외)
            List<InventorySlot> group = GetItemSlots(data);
            if (group.Count <= 1)
            {
                continue;
            }

            // 첫 칸을 기준으로 뒤 칸들을 합친다
            InventorySlot baseSlot = group[0];
            for (int g = 1; g < group.Count; g++)
            {
                InventorySlot other = group[g];
                if (other == null || other.CurrentInstance == null)
                {
                    continue;
                }

                int moveCount = other.CurrentInstance.StackCount;
                int added = baseSlot.CurrentInstance.AddStack(moveCount);
                if (added <= 0)
                {
                    // 기준 칸이 가득 차면 합치지 않고 남겨둔다 (MaxStack 이 커서 거의 발생 안 함)
                    continue;
                }

                other.CurrentInstance.RemoveStack(added);
                baseSlot.SetItem(baseSlot.CurrentInstance);

                if (other.CurrentInstance.IsEmpty == true)
                {
                    RemoveItemAtSlot(other);
                }
                else
                {
                    other.SetItem(other.CurrentInstance);
                }
            }
        }
    }

    // 회전을 반영한 아이템 점유 크기를 구한다 (인스턴스가 있으면 회전 상태, 없으면 원본 크기)
    private Vector2Int GetEffectiveSize(InventorySlot ownerSlot)
    {
        if (ownerSlot == null)
        {
            return Vector2Int.one;
        }

        if (ownerSlot.CurrentInstance != null)
        {
            return ownerSlot.CurrentInstance.EffectiveSize;
        }

        if (ownerSlot.currentItem != null)
        {
            return ownerSlot.currentItem.itemSize;
        }

        return Vector2Int.one;
    }

    // SetItem은 호출측에서 이미 한 경우, 영역 점유와 아이콘 크기만 처리
    private void OccupyAreaOnly(InventorySlot ownerSlot, ItemData item)
    {
        ownerSlot.ownerSlot = ownerSlot;

        // 회전을 반영한 점유 크기 (인스턴스가 있으면 회전 상태 반영)
        Vector2Int size = GetEffectiveSize(ownerSlot);
        int startX = ownerSlot.slotIndex % gridWidth;
        int startY = ownerSlot.slotIndex / gridWidth;

        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                if (x == 0 && y == 0)
                {
                    continue;
                }

                int idx = (startY + y) * gridWidth + (startX + x);
                if (idx < 0 || idx >= slots.Count)
                {
                    continue;
                }

                slots[idx].isOccupied = true;
                slots[idx].ownerSlot = ownerSlot;
            }
        }

        ResizeItemIcon(ownerSlot, size);
    }

    /// <summary>
    /// ItemData 기반 추가 (시작 장비 등)
    /// 타입에 맞는 런타임 인스턴스를 생성해 추가한다.
    /// 인스턴스를 가지므로 창고 이동/강화/각인/판매가 정상 동작한다.
    /// </summary>
    public bool AddItem(ItemData item)
    {
        if (item == null)
        {
            return false;
        }

        // 데이터 전용으로 넣지 않고 타입에 맞는 인스턴스를 만들어 추가한다.
        ItemInstance instance = CreateInstanceFromData(item);
        if (instance != null)
        {
            return AddItem(instance);
        }

        // 인스턴스 생성 실패 시에만 기존 데이터 전용 방식으로 추가 (안전장치)
        InventorySlot emptySlot = FindEmptySlot(item, item.itemSize);

        if (emptySlot == null)
        {
            Debug.LogWarning("[InventorySystem] 인벤토리가 가득 찼습니다!");
            return false;
        }

        OccupyArea(emptySlot, item);
        items.Add(item);

        Debug.Log("[InventorySystem] 아이템 추가(데이터 전용): " + item.itemName);
        return true;
    }

    // 아이템 크기만큼 칸을 점유 (주인 슬롯 + 보조 칸)
    private void OccupyArea(InventorySlot ownerSlot, ItemData item)
    {
        ownerSlot.SetItem(item);
        OccupyAreaOnly(ownerSlot, item);
    }

    // 주인 슬롯 아이콘을 아이템 크기에 맞게 확장
    private void ResizeItemIcon(InventorySlot ownerSlot, Vector2Int size)
    {
        if (ownerSlot.itemIcon == null)
        {
            return;
        }

        // 아이콘 원본 비율 유지 (칸에 맞춰 늘어나 찌그러지지 않게 — 디아블로식 표시)
        ownerSlot.itemIcon.preserveAspect = true;

        GridLayoutGroup grid = slotContainer.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            return;
        }

        float cellW = grid.cellSize.x;
        float cellH = grid.cellSize.y;
        float spaceX = grid.spacing.x;
        float spaceY = grid.spacing.y;

        // 차지하는 전체 픽셀 크기 = 셀 크기 × 칸수 + 사이 간격 (size 는 회전 반영된 점유 크기)
        float width = cellW * size.x + spaceX * (size.x - 1);
        float height = cellH * size.y + spaceY * (size.y - 1);

        // 이 아이템이 회전된 상태인지
        bool rotated = ownerSlot.CurrentInstance != null && ownerSlot.CurrentInstance.IsRotated == true;

        RectTransform iconRect = ownerSlot.itemIcon.rectTransform;

        if (iconOverlay != null)
        {
            // 점유 영역 등급색 하이라이트 (아이콘 뒤에 깔아 차지하는 칸을 명확히 표시)
            EnsureFootprintHighlight(ownerSlot, width, height);

            // 방식 A: 아이콘을 오버레이 레이어로 옮겨 모든 칸 위에 렌더 (격자선이 아이콘 위로 비치는 문제 해결)
            iconRect.SetParent(iconOverlay, false);
            iconRect.SetAsLastSibling();

            // 아이콘이 슬롯의 호버/클릭/드래그를 가리지 않도록 레이캐스트 차단 (슬롯 배경이 입력을 받음)
            ownerSlot.itemIcon.raycastTarget = false;

            if (rotated == false)
            {
                // 회전 안 됨 — 점유 영역 정중앙 정렬 (비율 유지로 가운데에 들어감)
                iconRect.localEulerAngles = Vector3.zero;
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(width, height);
                iconRect.position = GetFootprintCenterWorld(ownerSlot, size);
                return;
            }

            // 회전됨 — 점유 영역 중심에 두고 90도 회전 (스프라이트는 원본 방향이라 가로·세로 뒤집어 돌림)
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(height, width);
            iconRect.localEulerAngles = new Vector3(0f, 0f, 90f);
            iconRect.position = GetFootprintCenterWorld(ownerSlot, size);
            return;
        }

        // 오버레이 미지정 시: 기존 방식 (주인 칸 자식으로 확장 — 멀티셀은 격자선 비칠 수 있음)
        if (rotated == false)
        {
            iconRect.localEulerAngles = Vector3.zero;
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(width, height);
            return;
        }

        // 회전됨 (비오버레이) — 주인 칸 기준 중심 근사 배치 후 90도 회전
        iconRect.anchorMin = new Vector2(0f, 1f);
        iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(height, width);
        iconRect.localEulerAngles = new Vector3(0f, 0f, 90f);
        iconRect.anchoredPosition = new Vector2(width * 0.5f, -height * 0.5f);
    }

    // 점유 영역(회전 반영)의 월드 중심 좌표 — 주인칸 좌상단과 우하단칸 우하단의 중점
    private Vector3 GetFootprintCenterWorld(InventorySlot ownerSlot, Vector2Int size)
    {
        int startX = ownerSlot.slotIndex % gridWidth;
        int startY = ownerSlot.slotIndex / gridWidth;

        Vector3[] tl = new Vector3[4];
        ownerSlot.GetComponent<RectTransform>().GetWorldCorners(tl);

        InventorySlot brSlot = GetSlotAt(new Vector2Int(startX + size.x - 1, startY + size.y - 1));
        if (brSlot == null)
        {
            return tl[1];
        }

        Vector3[] br = new Vector3[4];
        brSlot.GetComponent<RectTransform>().GetWorldCorners(br);

        // tl[1] = 주인칸 좌상단(TL), br[3] = 우하단칸 우하단(BR)
        return (tl[1] + br[3]) * 0.5f;
    }

    // 점유 영역에 등급 색 하이라이트를 깐다 (멀티셀이 차지하는 칸을 명확히). 아이콘보다 뒤에 렌더
    private void EnsureFootprintHighlight(InventorySlot ownerSlot, float width, float height)
    {
        if (iconOverlay == null)
        {
            return;
        }

        // 등급 색 (툴팁과 동일), 은은하게
        ItemData data = ownerSlot.currentItem;
        Color col = data != null ? UIItemTooltip.GetRarityColor(data.rarity) : Color.white;
        col.a = 0.13f;

        Image hl = ownerSlot.footprintHighlight;
        if (hl == null)
        {
            GameObject hlObj = new GameObject("FootprintHighlight", typeof(RectTransform));
            hl = hlObj.AddComponent<Image>();
            hl.raycastTarget = false;
            ownerSlot.footprintHighlight = hl;
        }

        RectTransform hr = hl.rectTransform;
        hr.SetParent(iconOverlay, false);
        // 아이콘 바로 뒤에 깔리도록 먼저 올림 (이후 아이콘이 SetAsLastSibling 로 위에 옴)
        hr.SetAsLastSibling();
        hr.localEulerAngles = Vector3.zero;
        hr.anchorMin = new Vector2(0f, 1f);
        hr.anchorMax = new Vector2(0f, 1f);
        hr.pivot = new Vector2(0f, 1f);
        hr.sizeDelta = new Vector2(width, height);

        Vector3[] corners = new Vector3[4];
        ownerSlot.GetComponent<RectTransform>().GetWorldCorners(corners);
        hr.position = corners[1]; // 좌상단(TL)

        hl.color = col;
        hl.enabled = true;

        // 칸 배경을 더 진하게 + 오로라처럼 일렁이게 (12.09)
        RarityAuroraFX.Apply(hl, col);
    }

    // 점유 하이라이트 제거 (아이템이 칸을 떠날 때)
    private void RemoveFootprintHighlight(InventorySlot ownerSlot)
    {
        if (ownerSlot != null && ownerSlot.footprintHighlight != null)
        {
            Destroy(ownerSlot.footprintHighlight.gameObject);
            ownerSlot.footprintHighlight = null;
        }
    }

    // 오버레이 아이콘 위치 재계산 (인벤토리 열기/탭 전환 등 그리드가 보이는 시점에 호출)
    // 패널이 비활성이거나 위치가 바뀐 상태에서 배치된 아이콘을 올바른 칸으로 다시 맞춤
    public void RefreshIconPositions()
    {
        if (iconOverlay == null)
        {
            return;
        }

        // 칸의 월드 좌표가 확정되도록 그리드 레이아웃을 즉시 갱신
        RectTransform gridRect = slotContainer as RectTransform;
        if (gridRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(gridRect);
        }

        foreach (InventorySlot slot in slots)
        {
            if (slot == null)
            {
                continue;
            }
            if (slot.IsOwner == false)
            {
                continue;
            }
            if (slot.currentItem == null)
            {
                continue;
            }
            ResizeItemIcon(slot, GetEffectiveSize(slot));
        }
    }

    // 슬롯 인덱스로 슬롯 가져오기
    public InventorySlot GetSlot(int index)
    {
        if (index < 0 || index >= slots.Count)
        {
            return null;
        }
        return slots[index];
    }

    // 외부(컨테이너 이동 등)에서 특정 슬롯의 점유 영역을 해제할 때 사용
    public void ReleaseSlotArea(InventorySlot ownerSlot)
    {
        if (ownerSlot == null)
        {
            return;
        }

        // 보조 칸이면 주인 슬롯으로 보정
        if (ownerSlot.ownerSlot != null && ownerSlot.ownerSlot != ownerSlot)
        {
            ownerSlot = ownerSlot.ownerSlot;
        }
        ReleaseArea(ownerSlot);
    }

    // 드래그한 아이템을 목표 슬롯으로 이동 (다중 칸 충돌 검사 포함)
    // 성공하면 true, 공간 부족이면 false (원위치 유지)
    public bool MoveItem(InventorySlot fromOwner, InventorySlot toSlot)
    {
        if (fromOwner == null || toSlot == null)
        {
            return false;
        }
        if (fromOwner == toSlot)
        {
            return false;
        }

        ItemData item = fromOwner.currentItem;
        if (item == null)
        {
            return false;
        }

        // 목표 위치가 자기 자신이 차지한 칸이면 무시 (회전 반영 크기 사용)
        Vector2Int size = GetEffectiveSize(fromOwner);
        int toX = toSlot.slotIndex % gridWidth;
        int toY = toSlot.slotIndex / gridWidth;

        // 먼저 출발지 점유를 임시 해제해야 자기 영역과 겹쳐도 배치 가능
        // 위험: 같은 아이템이 여러 칸(묶음, 강화 단계 차이)일 수 있어 아이템 종류로 찾지 않고 칸의 인스턴스를 사용
        ItemInstance movingInstance = fromOwner.CurrentInstance;
        ReleaseAreaSilent(fromOwner);

        // 목표 영역이 비었는지 검사
        if (CanPlaceAt(toX, toY, size) == false)
        {
            // 실패 — 원위치 복원
            OccupyAreaWithInstance(fromOwner, item, movingInstance);
            return false;
        }

        // 출발지 데이터 비우고 목표지에 배치
        ItemData itemData = fromOwner.currentItem;
        fromOwner.ClearSlot();
        RestoreItemIcon(fromOwner);

        if (movingInstance != null)
        {
            toSlot.SetItem(movingInstance);
        }
        else
        {
            toSlot.SetItem(itemData);
        }
        OccupyAreaOnly(toSlot, item);

        // 아이템 옮겨 놓는 찹찹 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.ItemPlace);

        return true;
    }

    // 그리드 좌표로 슬롯 반환 (드롭 시 잡은 위치 보정용). 범위 밖이면 null
    public InventorySlot GetSlotAt(Vector2Int grid)
    {
        if (grid.x < 0 || grid.y < 0 || grid.x >= gridWidth || grid.y >= gridHeight)
        {
            return null;
        }
        int idx = grid.y * gridWidth + grid.x;
        if (idx < 0 || idx >= slots.Count)
        {
            return null;
        }
        return slots[idx];
    }

    // 지정한 슬롯 위치에 인스턴스를 배치한다 (창고 -> 인벤토리 드롭 위치 지정용)
    // 그 위치에 아이템 크기만큼 공간이 있으면 배치하고 true, 없으면 false 를 반환한다.
    // false 면 호출측에서 AddItem 으로 폴백하면 된다.
    public bool AddItemAtSlot(InventorySlot targetSlot, ItemInstance instance)
    {
        if (targetSlot == null || instance == null || instance.Data == null)
        {
            return false;
        }

        int startX = targetSlot.slotIndex % gridWidth;
        int startY = targetSlot.slotIndex / gridWidth;

        // 그 자리에 아이템 크기만큼 들어갈 공간이 있는지 검사
        if (CanPlaceAt(startX, startY, instance.EffectiveSize) == false)
        {
            return false;
        }

        targetSlot.SetItem(instance);
        OccupyAreaOnly(targetSlot, instance.Data);
        _itemInstances.Add(instance);
        items.Add(instance.Data);

        Debug.Log("[InventorySystem] 지정 위치 배치: " + instance.Data.itemName);
        return true;
    }

    // 특정 좌표에 크기만큼 배치 가능한지 (점유/경계 검사)
    private bool CanPlaceAt(int startX, int startY, Vector2Int size)
    {
        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                int checkX = startX + x;
                int checkY = startY + y;

                if (checkX >= gridWidth || checkY >= gridHeight)
                {
                    return false;
                }

                int idx = checkY * gridWidth + checkX;
                if (idx < 0 || idx >= slots.Count)
                {
                    return false;
                }

                if (slots[idx].isOccupied == true)
                {
                    return false;
                }
            }
        }
        return true;
    }

    // 점유만 해제 (아이콘/데이터는 호출측에서 처리)
    private void ReleaseAreaSilent(InventorySlot ownerSlot)
    {
        ItemData item = ownerSlot.currentItem;
        if (item == null)
        {
            return;
        }

        Vector2Int size = GetEffectiveSize(ownerSlot);
        int startX = ownerSlot.slotIndex % gridWidth;
        int startY = ownerSlot.slotIndex / gridWidth;

        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                int idx = (startY + y) * gridWidth + (startX + x);
                if (idx < 0 || idx >= slots.Count)
                {
                    continue;
                }
                slots[idx].isOccupied = false;
                slots[idx].ownerSlot = null;
            }
        }
    }

    // 인스턴스 유무에 따라 영역 점유 (이동 실패 복원용)
    private void OccupyAreaWithInstance(InventorySlot ownerSlot, ItemData item, ItemInstance instance)
    {
        if (instance != null)
        {
            ownerSlot.SetItem(instance);
        }
        else
        {
            ownerSlot.SetItem(item);
        }
        OccupyAreaOnly(ownerSlot, item);
    }

    // ─────────────────────── 아이템 제거 ───────────────────────

    /// <summary>인스턴스 기반 제거</summary>
    public void RemoveItem(ItemInstance instance)
    {
        if (instance == null)
        {
            return;
        }

        // 위험: 같은 아이템 묶음이 여러 칸일 수 있어 아이템 종류가 아닌 인스턴스로 칸을 찾음 (못 찾아도 다른 칸은 건드리지 않음)
        InventorySlot slot = slots.Find(s => s.CurrentInstance == instance && s.IsOwner);

        if (slot != null)
        {
            ReleaseArea(slot);
        }

        _itemInstances.Remove(instance);
        items.Remove(instance.Data);

        Debug.Log("[InventorySystem] 아이템 제거: " + instance.Data.itemName);
    }

    /// <summary>인벤토리에 있는 해당 아이템 총 수량 (여러 묶음 합산)</summary>
    public int GetItemCount(ItemData _item)
    {
        int nTotal = 0;
        foreach (InventorySlot slot in GetItemSlots(_item))
        {
            nTotal += slot.CurrentInstance.StackCount;
        }
        return nTotal;
    }

    // 지정 수량만 제거 (재료 소모 등), 부족하면 아무것도 빼지 않고 false, 0개가 된 묶음은 칸까지 비움
    public bool RemoveItemCount(ItemData _item, int _nCount)
    {
        if (_item == null || _nCount <= 0)
        {
            return false;
        }

        if (GetItemCount(_item) < _nCount)
        {
            Debug.LogWarning("[InventorySystem] 수량 부족: " + _item.itemName + " (필요 " + _nCount + ")");
            return false;
        }

        // 뒤쪽 칸의 묶음부터 빼서 앞쪽 묶음을 최대한 유지
        List<InventorySlot> itemSlots = GetItemSlots(_item);
        int nRemain = _nCount;

        for (int i = itemSlots.Count - 1; i >= 0 && nRemain > 0; i--)
        {
            InventorySlot slot = itemSlots[i];
            nRemain -= slot.CurrentInstance.RemoveStack(nRemain);

            if (slot.CurrentInstance.IsEmpty == true)
            {
                RemoveItemAtSlot(slot);
            }
            else
            {
                slot.SetItem(slot.CurrentInstance); // 수량 표시 갱신
            }
        }

        Debug.Log("[InventorySystem] 수량 제거: " + _item.itemName + " x" + _nCount);
        return true;
    }

    // 주인 슬롯이 차지한 모든 칸을 해제하고 아이콘 크기 복원
    private void ReleaseArea(InventorySlot ownerSlot)
    {
        ItemData item = ownerSlot.currentItem;
        if (item == null)
        {
            ownerSlot.ClearSlot();
            return;
        }

        Vector2Int size = GetEffectiveSize(ownerSlot);
        int startX = ownerSlot.slotIndex % gridWidth;
        int startY = ownerSlot.slotIndex / gridWidth;

        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                int idx = (startY + y) * gridWidth + (startX + x);
                if (idx < 0 || idx >= slots.Count)
                {
                    continue;
                }

                // 보조 칸 점유 해제
                slots[idx].isOccupied = false;
                slots[idx].ownerSlot = null;
            }
        }

        // 아이콘 크기 원래대로 복원 후 주인 슬롯 비우기
        RestoreItemIcon(ownerSlot);
        ownerSlot.ClearSlot();
    }

    // 아이콘을 1칸 크기로 복원
    private void RestoreItemIcon(InventorySlot ownerSlot)
    {
        // 점유 하이라이트도 같이 제거
        RemoveFootprintHighlight(ownerSlot);

        if (ownerSlot.itemIcon == null)
        {
            return;
        }

        // 오버레이에 올려둔 아이콘이면 원래 슬롯의 자식으로 되돌림
        if (iconOverlay != null && ownerSlot.itemIcon.transform.parent == iconOverlay)
        {
            ownerSlot.itemIcon.rectTransform.SetParent(ownerSlot.transform, false);
        }

        GridLayoutGroup grid = slotContainer.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            return;
        }

        RectTransform iconRect = ownerSlot.itemIcon.rectTransform;
        // 슬롯을 꽉 채우는 기본 형태로 복원 (stretch) — 회전도 초기화
        iconRect.localEulerAngles = Vector3.zero;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = Vector2.zero;
    }

    /// <summary>ItemData 기반 제거 (하위 호환용)</summary>
    public void RemoveItem(ItemData item)
    {
        if (item == null)
        {
            return;
        }

        InventorySlot slot = slots.Find(s => s.currentItem == item && s.IsOwner);
        if (slot == null)
        {
            slot = slots.Find(s => s.currentItem == item);
        }

        if (slot != null)
        {
            // 칸의 인스턴스도 목록에서 제거 (남으면 대장간 목록 등에 보이지 않는 아이템으로 남음)
            if (slot.CurrentInstance != null)
            {
                _itemInstances.Remove(slot.CurrentInstance);
            }
            ReleaseArea(slot);
        }

        items.Remove(item);

        Debug.Log("[InventorySystem] 아이템 제거: " + item.itemName);
    }

    // 슬롯은 건드리지 않고 데이터 리스트에서만 제거 (컨테이너 간 이동용)
    public void RemoveInstanceData(ItemInstance instance)
    {
        if (instance == null)
        {
            return;
        }
        _itemInstances.Remove(instance);
        items.Remove(instance.Data);
    }

    // 지정한 슬롯의 아이템을 제거 (멀티셀 영역 해제 + 데이터 제거)
    // 상점 판매창 담기처럼 슬롯 단위로 정확히 제거할 때 사용
    public void RemoveItemAtSlot(InventorySlot slot)
    {
        if (slot == null)
        {
            return;
        }

        // 보조 칸이면 주인 슬롯으로 보정
        InventorySlot ownerSlot = slot;
        if (ownerSlot.ownerSlot != null && ownerSlot.ownerSlot != ownerSlot)
        {
            ownerSlot = ownerSlot.ownerSlot;
        }

        if (ownerSlot.currentItem == null)
        {
            return;
        }

        // 슬롯을 비우기 전에 데이터 참조를 먼저 확보
        ItemData removedItem = ownerSlot.currentItem;
        ItemInstance removedInstance = ownerSlot.CurrentInstance;

        // 멀티셀 점유 해제 + 아이콘 복원 + 슬롯 비우기
        ReleaseArea(ownerSlot);

        // 데이터 리스트에서 제거 (인스턴스 우선, 없으면 데이터 기준)
        if (removedInstance != null)
        {
            _itemInstances.Remove(removedInstance);
        }
        items.Remove(removedItem);

        Debug.Log("[InventorySystem] 슬롯 아이템 제거: " + removedItem.itemName);
    }

    // 데이터 리스트에만 추가 (슬롯 배치는 호출측에서) (컨테이너 간 이동용)
    public void AddInstanceData(ItemInstance instance)
    {
        if (instance == null)
        {
            return;
        }
        _itemInstances.Add(instance);
        items.Add(instance.Data);
    }

    // ─────────────────────── 슬롯 클릭 ───────────────────────

    public void OnSlotClicked(InventorySlot slot)
    {
        if (_selectedSlot == null)
        {
            // 첫 번째 클릭: 아이템 선택
            if (slot.isOccupied == false)
            {
                return;
            }

            _selectedSlot = slot;
            _isDragging = true;

            Debug.Log("[InventorySystem] 아이템 선택: " + slot.currentItem?.itemName);
        }
        else
        {
            // 두 번째 클릭: 아이템 이동
            if (slot.CanPlaceItem(_selectedSlot.currentItem) == true)
            {
                // InventorySlot.OnDrop에서 스왑 처리하므로 여기선 선택 해제만
                Debug.Log("[InventorySystem] 아이템 이동");
            }

            _selectedSlot = null;
            _selectedInstance = null;
            _isDragging = false;
        }
    }

    // ─────────────────────── 아이템 사용/버리기 ───────────────────────

    // _clickedInstance: 우클릭한 칸의 인스턴스 (같은 아이템이 여러 칸이면 클릭한 것을 사용)
    public void UseItem(ItemData item, ItemInstance _clickedInstance = null)
    {
        if (item == null)
        {
            return;
        }

        if (item.itemType == ItemType.Equipment)
        {
            // 장착 직전에 PlayerEquipment 를 다시 확보 (씬 전환/스폰 순서로 Awake 때 null 일 수 있음)
            if (playerEquipment == null)
            {
                playerEquipment = FindFirstObjectByType<PlayerEquipment>();
            }
            // 장비를 못 찾으면 제거하지 않고 중단 (아이템이 그냥 사라지는 것 방지)
            if (playerEquipment == null)
            {
                Debug.LogWarning("[InventorySystem] PlayerEquipment 를 찾지 못해 장착 불가 — 아이템 유지");
                return;
            }

            // 클릭한 칸의 인스턴스 우선, 없으면 해당 데이터의 인스턴스 찾기
            ItemInstance instance = _clickedInstance != null ? _clickedInstance : _itemInstances.Find(i => i.Data == item);

            // 착용 전에 인벤토리에서 먼저 제거 (복사 방지)
            // 교체된 기존 장비는 PlayerEquipment.EquipItem 내부에서 인벤토리로 반환됨
            if (instance is WeaponInstance weaponInstance)
            {
                RemoveItem(instance);
                playerEquipment.EquipItem(weaponInstance);
                AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);   // 장착 소리 (12.09 회전 소리와 맞바꿈)
            }
            else if (instance is ArmorInstance armorInstance)
            {
                RemoveItem(instance);
                playerEquipment.EquipItem(armorInstance);
                AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);   // 장착 소리 (12.09 회전 소리와 맞바꿈)
            }
            else
            {
                // 인스턴스 없으면 WeaponData로 폴백
                WeaponData weaponData = item as WeaponData;
                if (weaponData != null)
                {
                    RemoveItem(item);
                    playerEquipment.EquipItem(new WeaponInstance(weaponData));
                }
            }
        }
        else if (item.itemType == ItemType.Consumable)
        {
            ConsumableData consumable = item as ConsumableData;
            if (consumable == null)
            {
                return;
            }

            // 초기화 주문서는 각인술사 NPC 에서 사용 (우클릭 소모 방지)
            if (consumable.ConsumableType == ConsumableType.ResetScroll)
            {
                return;
            }

            // 클릭한 칸의 묶음에서 1개만 사용 (같은 물약이 여러 칸이면 다른 칸이 비워지지 않게)
            ConsumableInstance instance = _clickedInstance as ConsumableInstance;
            if (instance == null)
            {
                instance = _itemInstances.Find(i => i.Data == item) as ConsumableInstance;
            }
            if (instance == null)
            {
                return;
            }

            // 효과 적용 + 1개 차감. 사용 실패(이미 최대치 등) 시 물약을 소모하지 않음
            if (instance.TryUse(PlayerStats.Instance) == false)
            {
                return;
            }

            if (instance.IsEmpty == true)
            {
                RemoveItem(instance);
            }
            else
            {
                // 남았으면 해당 칸 수량 표시만 갱신
                InventorySlot owner = slots.Find(s => s.CurrentInstance == instance);
                if (owner != null)
                {
                    owner.SetItem(instance);
                }
            }
        }
        else if (item.itemType == ItemType.Relic)
        {
            // 유물 우클릭 → 유물 슬롯에 장착 (교체된 기존 유물은 EquipItem 내부에서 인벤토리로 반환)
            ItemInstance relicInstance = _clickedInstance != null ? _clickedInstance : _itemInstances.Find(i => i.Data == item);
            if (relicInstance == null)
            {
                return;
            }

            // 위험: 판매용, 미감정 유물은 장착이 거부되므로 인벤토리에서 빼기 전에 막아야 사라지지 않음
            RelicInstance relic = relicInstance as RelicInstance;
            if (relic == null || relic.CanEquip == false)
            {
                Debug.Log("[InventorySystem] 장착할 수 없는 유물 (판매용 또는 미감정): " + item.itemName);
                return;
            }

            // 위험: PlayerEquipment 를 못 찾으면 제거하지 않고 중단 (유물이 사라지는 것 방지)
            if (playerEquipment == null)
            {
                playerEquipment = FindFirstObjectByType<PlayerEquipment>();
            }
            if (playerEquipment == null)
            {
                Debug.LogWarning("[InventorySystem] PlayerEquipment 를 찾지 못해 유물 장착 불가, 아이템 유지");
                return;
            }

            // 장착 전에 인벤토리에서 먼저 제거 (복사 방지)
            RemoveItem(relicInstance);
            playerEquipment.EquipItem(relicInstance);
            AudioManager.Instance?.PlaySFX(SFXClip.UIOpen);   // 장착 소리 (12.09 회전 소리와 맞바꿈)
        }
    }

    // ─────────────────────── G키 드롭 (가리키는 칸) ───────────────────────

    // 마우스가 올라간 칸 기록 (InventorySlot.OnPointerEnter 에서 호출)
    public void SetHoveredSlot(InventorySlot _slot)
    {
        _hoveredSlot = _slot;
    }

    // 마우스가 칸에서 벗어남 (InventorySlot.OnPointerExit 에서 호출)
    public void ClearHoveredSlot(InventorySlot _slot)
    {
        if (_hoveredSlot == _slot)
        {
            _hoveredSlot = null;
        }
    }

    // 마우스로 가리키는 칸의 아이템을 90도 회전한다 (R키)
    public bool RotateHoveredItem()
    {
        if (_hoveredSlot == null)
        {
            return false;
        }

        // 보조 칸이면 주인 슬롯 기준
        InventorySlot owner = _hoveredSlot;
        if (owner.ownerSlot != null && owner.ownerSlot != owner)
        {
            owner = owner.ownerSlot;
        }

        return RotateItemAt(owner);
    }

    // 지정한 주인 칸의 아이템을 회전한다. 회전 후 공간이 부족하면 원래대로 되돌린다.
    public bool RotateItemAt(InventorySlot ownerSlot)
    {
        if (ownerSlot == null)
        {
            return false;
        }

        ItemInstance instance = ownerSlot.CurrentInstance;
        if (instance == null || instance.Data == null)
        {
            return false;
        }

        // 판매창에 담긴 칸은 회전하지 않음
        if (ownerSlot.IsSaleMarked == true)
        {
            return false;
        }

        // 정사각형 아이템은 회전해도 똑같으므로 무시
        if (instance.Data.itemSize.x == instance.Data.itemSize.y)
        {
            return false;
        }

        int startX = ownerSlot.slotIndex % gridWidth;
        int startY = ownerSlot.slotIndex / gridWidth;

        ItemData item = ownerSlot.currentItem;

        // 현재 점유를 임시로 풀고 회전
        ReleaseAreaSilent(ownerSlot);
        instance.ToggleRotation();

        // 1) 제자리(좌상단 기준)에 회전해서 들어가면 그대로
        if (CanPlaceAt(startX, startY, instance.EffectiveSize) == true)
        {
            OccupyAreaWithInstance(ownerSlot, item, instance);
            AudioManager.Instance?.PlaySFX(SFXClip.ItemEquip);   // 회전 소리 (12.09 장착 소리와 맞바꿈)
            return true;
        }

        // 2) 제자리 안 되면, 회전한 상태로 들어갈 빈 자리를 찾아 그곳으로 이동
        InventorySlot target = FindSlotForSize(instance.EffectiveSize);
        if (target != null && target != ownerSlot)
        {
            // 기존 주인 칸 비우고(아이콘 복원) 새 자리에 회전 상태로 배치
            ownerSlot.ClearSlot();
            RestoreItemIcon(ownerSlot);

            target.SetItem(instance);
            OccupyAreaOnly(target, item);
            AudioManager.Instance?.PlaySFX(SFXClip.ItemEquip);   // 회전 소리 (12.09 장착 소리와 맞바꿈)
            return true;
        }

        // 3) 어디에도 안 들어가면 회전 취소하고 원래대로 재점유
        instance.ToggleRotation();
        OccupyAreaWithInstance(ownerSlot, item, instance);
        AudioManager.Instance?.PlaySFX(SFXClip.UIError);
        return false;
    }

    // 마우스로 가리키는 칸의 아이템을 바닥에 버린다 (G키). 줍을 수 있게 DroppedItem 으로 생성
    public void DropHoveredItem()
    {
        if (_hoveredSlot == null)
        {
            return;
        }

        // 보조 칸이면 주인 슬롯 기준
        InventorySlot owner = _hoveredSlot;
        if (owner.ownerSlot != null && owner.ownerSlot != owner)
        {
            owner = owner.ownerSlot;
        }

        // 판매창에 담긴 칸은 버리지 않음
        if (owner.IsSaleMarked == true)
        {
            return;
        }

        ItemData data = owner.currentItem;
        if (data == null)
        {
            return;
        }

        ItemInstance instance = owner.CurrentInstance;

        // 바닥에 먼저 생성해 보고, 성공했을 때만 인벤토리에서 제거 (아이템 손실 방지)
        if (SpawnDroppedItem(instance, data) == false)
        {
            return;
        }

        // 인벤토리에서 제거 (가리킨 칸 기준)
        RemoveItemAtSlot(owner);

        // 아이템 버리는 소리 (12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.ItemDrop);

        _hoveredSlot = null;
        Debug.Log("[InventorySystem] 아이템 버림(G): " + data.itemName);
    }

    // 바닥에 떨어진 아이템 생성 (주울 수 있게 DroppedItem 에 인스턴스 주입). 성공하면 true
    private bool SpawnDroppedItem(ItemInstance _instance, ItemData _data)
    {
        if (FindDropPrefab(_data) == null)
        {
            Debug.LogWarning("[InventorySystem] 드롭 프리팹이 없거나 DroppedItem 이 없어 바닥 생성 불가: " + _data.itemName);
            return false;
        }

        // 플레이어가 서 있는 위치에 생성 (벽 안이나 허공에 생기지 않게)
        Vector3 dropPosition = PlayerController.Instance != null
            ? PlayerController.Instance.transform.position
            : Vector3.zero;
        dropPosition.y += 0.3f;

        ItemInstance dropInstance = _instance != null ? _instance : CreateInstanceFromData(_data);

        // 멀티 세션 중이면 모든 플레이어 화면에 생성 (누구나 주울 수 있음)
        if (NetworkPlayerAvatar.ShareDrop(dropInstance, dropPosition) == true)
        {
            return true;
        }

        SpawnDroppedItemAt(dropInstance, dropPosition);
        return true;
    }

    // 바닥 아이템으로 쓸 프리팹 (없으면 null)
    private GameObject FindDropPrefab(ItemData _data)
    {
        GameObject prefab = droppedItemPrefab != null ? droppedItemPrefab : _data.itemPrefab;
        // 위험: DroppedItem 이 없는 프리팹은 주울 수 없으므로 생성하지 않음 (인벤토리에서만 사라지는 것 방지)
        if (prefab == null || prefab.GetComponent<DroppedItem>() == null)
        {
            return null;
        }
        return prefab;
    }

    /// <summary>지정 위치에 바닥 아이템 생성 (G키 드롭, 멀티 공유 드롭). 프리팹이 없으면 null</summary>
    public DroppedItem SpawnDroppedItemAt(ItemInstance _instance, Vector3 _vPosition)
    {
        GameObject prefab = FindDropPrefab(_instance.Data);
        if (prefab == null)
        {
            return null;
        }

        DroppedItem dropped = Instantiate(prefab, _vPosition, Quaternion.identity).GetComponent<DroppedItem>();
        dropped.Initialize(_instance);
        return dropped;
    }

    // ─────────────────────── 유틸 ───────────────────────

    // _vSize: 실제 점유 크기 (회전된 인스턴스는 가로·세로가 바뀜)
    private InventorySlot FindEmptySlot(ItemData item, Vector2Int _vSize)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].CanPlaceItem(item) == false)
            {
                continue;
            }

            if (CheckAreaAvailable(i, _vSize) == true)
            {
                return slots[i];
            }
        }

        return null;
    }

    // 주어진 크기(회전 반영)가 들어갈 빈 영역의 주인 슬롯을 찾는다 (없으면 null)
    private InventorySlot FindSlotForSize(Vector2Int size)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (CheckAreaAvailable(i, size) == true)
            {
                return slots[i];
            }
        }
        return null;
    }

    private bool CheckAreaAvailable(int startIndex, Vector2Int itemSize)
    {
        int startX = startIndex % gridWidth;
        int startY = startIndex / gridWidth;

        for (int y = 0; y < itemSize.y; y++)
        {
            for (int x = 0; x < itemSize.x; x++)
            {
                int checkX = startX + x;
                int checkY = startY + y;

                if (checkX >= gridWidth || checkY >= gridHeight)
                {
                    return false;
                }

                int checkIndex = checkY * gridWidth + checkX;

                if (slots[checkIndex].isOccupied == true)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>이름으로 아이템 보유 여부 확인</summary>
    public bool HasItem(string itemName)
    {
        return items.Exists(item => item.itemName == itemName);
    }

    /// <summary>인스턴스 목록 반환 (SaveSystem 저장 시 사용)</summary>
    public List<ItemInstance> GetAllInstances()
    {
        return _itemInstances;
    }

    // ─────────────────────── 소모품 단축키 연동 ───────────────────────

    // 지정한 소모품(등급 단위, ConsumableData)의 보유 총 수량 (등급별 단축키 표시용)
    // 같은 종류라도 등급(에셋)이 다르면 따로 센다.
    public int GetConsumableCountByData(ConsumableData data)
    {
        if (data == null)
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < _itemInstances.Count; i++)
        {
            ConsumableInstance consumable = _itemInstances[i] as ConsumableInstance;
            if (consumable == null || consumable.ConsumableData == null)
            {
                continue;
            }
            if (consumable.ConsumableData == data)
            {
                total = total + consumable.StackCount;
            }
        }
        return total;
    }

    // 지정한 소모품(등급 단위, ConsumableData)을 1개 사용한다 (등급별 단축키에서 호출)
    // 효과 적용 + 1개 차감. 수량 0이면 인벤토리에서 제거, 아니면 슬롯 수량 표시 갱신.
    // 사용 성공 시 true, 보유 없음/최대치 등 사용 불가면 false.
    public bool UseConsumableByData(ConsumableData data)
    {
        if (data == null)
        {
            return false;
        }

        for (int i = 0; i < _itemInstances.Count; i++)
        {
            ConsumableInstance consumable = _itemInstances[i] as ConsumableInstance;
            if (consumable == null || consumable.ConsumableData == null)
            {
                continue;
            }
            if (consumable.ConsumableData != data)
            {
                continue;
            }

            // 효과 적용 + 1개 차감 (이미 최대치 등이면 false)
            bool success = consumable.TryUse(PlayerStats.Instance);
            if (success == false)
            {
                return false;
            }

            if (consumable.IsEmpty == true)
            {
                RemoveItem(consumable);
            }
            else
            {
                InventorySlot owner = slots.Find(s => s.CurrentInstance == consumable);
                if (owner != null)
                {
                    owner.SetItem(consumable);
                }
            }

            return true;
        }

        // 해당 등급의 소모품이 인벤토리에 없음
        return false;
    }

    /// <summary>
    /// 슬롯에 실제 배치된 모든 아이템을 인스턴스로 반환 (저장용)
    /// 데이터 전용으로 추가된 아이템(_itemInstances 에 없는 것)도
    /// 임시 인스턴스로 변환해서 포함시킴
    /// </summary>
    public List<ItemInstance> GetAllItemsForSave()
    {
        List<ItemInstance> result = new List<ItemInstance>();

        for (int i = 0; i < slots.Count; i++)
        {
            InventorySlot slot = slots[i];

            // 주인 슬롯만 (보조 칸 제외)
            if (slot == null)
            {
                continue;
            }
            if (slot.IsOwner == false)
            {
                continue;
            }
            if (slot.currentItem == null)
            {
                continue;
            }

            // 슬롯에 인스턴스가 이미 있으면 그걸 사용
            ItemInstance instance = slot.CurrentInstance;

            // 인스턴스가 없으면(데이터 전용) 임시 인스턴스 생성
            if (instance == null)
            {
                instance = CreateInstanceFromData(slot.currentItem);
            }

            if (instance != null)
            {
                // 불러올 때 같은 칸에 놓기 위해 위치 기록
                instance.SlotPosition = slot.gridPosition;
                result.Add(instance);
            }
        }

        return result;
    }

    // ItemData 로부터 적절한 ItemInstance 생성 (추가/저장/바닥 드랍 공용)
    public static ItemInstance CreateInstanceFromData(ItemData data)
    {
        if (data == null)
        {
            return null;
        }

        if (data is WeaponData weaponData)
        {
            return new WeaponInstance(weaponData);
        }

        if (data is ArmorData armorData)
        {
            return new ArmorInstance(armorData);
        }

        if (data is ConsumableData consumableData)
        {
            return new ConsumableInstance(consumableData, 1);
        }

        if (data is ResourceData resourceData)
        {
            return new ResourceInstance(resourceData, 1);
        }

        // 유물은 감정 여부를 하나씩 따로 저장해야 해서 전용 인스턴스로 생성
        if (data is RelicData relicData)
        {
            return new RelicInstance(relicData);
        }

        return new ItemInstance(data);
    }
}