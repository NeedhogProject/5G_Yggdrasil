using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 바닥에 떨어진 아이템 오브젝트
/// </summary>
public class DroppedItem : MonoBehaviour
{
    [Header("획득 범위")]
    [SerializeField] private float pickupRange = 1.5f;

    [Header("회전 연출")]
    [SerializeField] private float rotateSpeed = 90f;
    [SerializeField] private float bobSpeed    = 2f;
    [SerializeField] private float bobHeight   = 0.15f;

    [Header("테스트용 — 씬에 직접 배치 시 연결")]
    [SerializeField] private ItemData testItemData;

    private ItemInstance _itemInstance;
    private bool _playerInRange = false;
    private int _nSharedId = 0;              // 멀티 공유 드롭 번호 (0 이면 내 화면에만 있는 아이템)
    private static int _nInRangeCount = 0;   // 플레이어가 줍기 범위 안에 있는 아이템 수

    /// <summary>주울 수 있는 아이템이 범위 안에 있는지 (포털, 줄기보다 줍기를 우선)</summary>
    public static bool AnyInRange => _nInRangeCount > 0;
    private Vector3 _startPos;
    private const float GROUND_RAY_UP = 1f;        // 바닥 찾기 시작 높이 (아이템 위치에서)
    private const float GROUND_RAY_LENGTH = 40f;   // 바닥 찾는 거리
    private const float GROUND_LIFT = 0.3f;        // 바닥에서 띄우는 높이

    private void Start()
    {
        SnapToGround();
        _startPos = transform.position;

        // 씬에 직접 배치한 경우 testItemData로 자동 초기화
        if (_itemInstance == null && testItemData != null)
        {
            Initialize(new ItemInstance(testItemData));
            Debug.Log($"[DroppedItem] testItemData로 자동 초기화: {testItemData.ItemName}");
        }
        else if (_itemInstance == null)
        {
            Debug.LogWarning("[DroppedItem] ItemData 없음 — testItemData 슬롯에 에셋 연결 필요");
        }
    }

    /// <summary>ResourceNode / LootTable 에서 스폰 후 호출</summary>
    public void Initialize(ItemInstance item)
    {
        _itemInstance = item;
        SnapToGround();
        _startPos     = transform.position;

        SpawnModel();

        Debug.Log($"[DroppedItem] {item?.Data?.ItemName ?? "아이템"} 바닥에 스폰");
    }

    // 떨어진 자리를 바닥 높이로 내림 (김보민 12.10)
    // 위험: 나는 몬스터(바람 속성)는 몸이 공중에 있어 그 높이에 아이템이 떠서 못 주움
    private void SnapToGround()
    {
        Vector3 vFrom = transform.position + Vector3.up * GROUND_RAY_UP;
        RaycastHit[] hits = Physics.RaycastAll(vFrom, Vector3.down, GROUND_RAY_LENGTH, ~0, QueryTriggerInteraction.Ignore);
        float fBestDist = float.MaxValue;
        bool bFound = false;
        float fGroundY = transform.position.y;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            // 몬스터, 플레이어, 다른 아이템은 바닥이 아님
            if (col.GetComponentInParent<EnemyBase>() != null || col.GetComponentInParent<PlayerController>() != null || col.GetComponentInParent<DroppedItem>() != null)
            {
                continue;
            }
            if (hits[i].distance < fBestDist)
            {
                fBestDist = hits[i].distance;
                fGroundY = hits[i].point.y;
                bFound = true;
            }
        }
        if (bFound == false)
        {
            // 콜라이더가 없으면 길찾기 바닥 높이
            UnityEngine.AI.NavMeshHit navHit;
            if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out navHit, GROUND_RAY_LENGTH, UnityEngine.AI.NavMesh.AllAreas) == true)
            {
                fGroundY = navHit.position.y;
                bFound = true;
            }
        }
        if (bFound == true)
        {
            transform.position = new Vector3(transform.position.x, fGroundY + GROUND_LIFT, transform.position.z);
        }
    }

    /// <summary>멀티 공유 드롭으로 지정 (NetworkPlayerAvatar 에서 호출)</summary>
    public void SetSharedId(int _nId)
    {
        _nSharedId = _nId;
    }

    /// <summary>호스트가 줍기를 승인함. 내 화면에만 있는 아이템으로 바꾼 뒤 기존 방식으로 획득</summary>
    public void PickupGranted()
    {
        _nSharedId = 0;
        TryPickup();
    }

    // 아이템 데이터의 3D 프리팹을 자식으로 생성 (드롭 비주얼)
    private void SpawnModel()
    {
        GameObject prefab = _itemInstance?.Data?.Prefab3D;
        if (prefab == null)
        {
            Debug.LogWarning($"[DroppedItem] {_itemInstance?.Data?.ItemName ?? "아이템"} 의 Prefab3D 미설정 — 모델 표시 불가");
            return;
        }

        GameObject model = Instantiate(prefab, transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        // 회전 + 둥실둥실 연출 (unscaled time 사용)
        transform.Rotate(Vector3.up, rotateSpeed * Time.unscaledDeltaTime);
        float newY = _startPos.y + Mathf.Sin(Time.unscaledTime * bobSpeed) * bobHeight;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);

        // E키 획득 — unscaledTime 기반으로 체크
        if (_playerInRange && InputReader.Instance != null && InputReader.Instance.InteractPressed)
            TryPickup();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") == false && other.GetComponent<PlayerStats>() == null) return;
        SetPlayerInRange(true);
        Debug.Log($"[DroppedItem] 범위 진입 — E키로 {_itemInstance?.Data?.ItemName ?? "아이템"} 획득");
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") == false && other.GetComponent<PlayerStats>() == null) return;
        SetPlayerInRange(false);
    }

    // 주웠거나 씬이 바뀌어 사라질 때 범위 기록 해제
    private void OnDestroy()
    {
        SetPlayerInRange(false);
    }

    private void SetPlayerInRange(bool _bInRange)
    {
        if (_playerInRange == _bInRange)
        {
            return;
        }
        _playerInRange = _bInRange;
        _nInRangeCount += _bInRange == true ? 1 : -1;
    }

    private const string FULL_NOTICE_TEXT = "인벤토리에 공간이 없습니다";   // 공간 부족 토스트 (정건희 12.11)
    private const float FULL_NOTICE_TIME = 1.5f;

    private void TryPickup()
    {
        if (_itemInstance == null)
        {
            Debug.LogWarning("[DroppedItem] _itemInstance null — testItemData 슬롯 확인 필요");
            return;
        }

        // 위험: 멀티 공유 드롭은 호스트 승인 후에 획득 (두 사람이 동시에 주워 복사되는 것 방지)
        if (_nSharedId != 0 && NetworkPlayerAvatar.RequestSharedPickup(_nSharedId) == true)
        {
            return;
        }

        // 자원 아이템은 자원 인벤토리로, 그 외에는 장비 인벤토리로
        if (_itemInstance.Data is ResourceData resourceData)
        {
            TryPickupResource(resourceData);
            return;
        }

        InventorySystem inventory = InventorySystem.Instance;
        if (inventory == null)
        {
            Debug.LogWarning("[DroppedItem] InventorySystem.Instance 없음");
            Destroy(gameObject);
            return;
        }

        Debug.Log($"[DroppedItem] 획득 시도: {_itemInstance.Data?.ItemName} / 슬롯 수: {inventory.slots.Count}");

        // 중첩 가능 아이템은 수량째로 넣고, 다 못 넣으면 남은 수량만 바닥에 남김
        if (_itemInstance.Data.IsStackable == true)
        {
            int nTotal = _itemInstance.StackCount;
            int nLeft = inventory.AddItemStack(_itemInstance.Data, nTotal);

            if (nLeft < nTotal)
            {
                AudioManager.Instance?.PlaySFX(SFXClip.ItemPickup);
                Debug.Log($"[DroppedItem] {_itemInstance.Data.ItemName} x{nTotal - nLeft} 획득");
            }

            if (nLeft <= 0)
            {
                Destroy(gameObject);
                return;
            }

            _itemInstance.RemoveStack(nTotal - nLeft);
            Debug.LogWarning($"[DroppedItem] 인벤토리 가득 참 — {nLeft}개 남음");
            NetworkPlayerAvatar.ShowNotice(FULL_NOTICE_TEXT, FULL_NOTICE_TIME);
            return;
        }

        // 위험: 버렸다 줍는 아이템은 인스턴스째 넣어야 강화/각인/감정 정보가 유지됨 (LootTable 드롭은 기본 인스턴스라 데이터로 새로 생성)
        bool bAdded = _itemInstance.GetType() == typeof(ItemInstance)
            ? inventory.AddItem(_itemInstance.Data)
            : inventory.AddItem(_itemInstance);
        if (bAdded == true)
        {
            AudioManager.Instance?.PlaySFX(SFXClip.ItemPickup);
            Debug.Log($"[DroppedItem] {_itemInstance.Data.ItemName} 획득 성공");
            Destroy(gameObject);
        }
        else
        {
            Debug.LogWarning("[DroppedItem] 인벤토리 가득 참");
            NetworkPlayerAvatar.ShowNotice(FULL_NOTICE_TEXT, FULL_NOTICE_TIME);
        }
    }

    // 자원 아이템 획득 — 자원 인벤토리에 원소별로 누적
    private void TryPickupResource(ResourceData resourceData)
    {
        ResourceInventory resourceInventory = ResourceInventory.Instance;
        if (resourceInventory == null)
        {
            Debug.LogWarning("[DroppedItem] ResourceInventory.Instance 없음");
            return;
        }

        InscriptionType type = resourceData.ToInscriptionType();
        if (type == InscriptionType.None)
        {
            Debug.LogWarning($"[DroppedItem] {resourceData.ItemName} 원소 변환 실패 — 획득 불가");
            return;
        }

        int amount = _itemInstance.StackCount;
        resourceInventory.AddResource(type, amount);
        AudioManager.Instance?.PlaySFX(SFXClip.ItemPickup);
        Debug.Log($"[DroppedItem] 자원 획득: {resourceData.ItemName} ({type}) x{amount}");
        Destroy(gameObject);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, pickupRange);
    }
#endif
}