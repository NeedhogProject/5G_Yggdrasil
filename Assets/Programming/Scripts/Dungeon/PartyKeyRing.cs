// PartyKeyRing.cs
// 파티 공유 줄기 열쇠 목록 (11.27 열쇠 확정 기획)
// - 열쇠 소유 몬스터를 처치한 순간 파티 전원의 목록에 추가 (바닥 드롭 없음)
// - 한 번 얻은 열쇠는 소모되지 않고, 마을에 도착하면 비움 (GameManager 에서 Clear)
// - 던전에서 종료해도 저장에 포함 (SaveSystem)
// - 획득과 부족 문구는 임시 화면 표시 (정식 UI 가 나오면 OnChanged 와 GetCurrentFloorKeys 를 쓰고 OnGUI 제거)
// 씬 배치 불필요: 처음 사용할 때 자동 생성

using System.Collections.Generic;
using UnityEngine;

public class PartyKeyRing : MonoBehaviour
{
    private const float NOTICE_DURATION = 3f;

    private static PartyKeyRing instance = null;
    private static readonly HashSet<string> keyIds = new HashSet<string>();   // FloorKeyData 에셋 이름

    /// <summary>목록이 바뀔 때 (보유 열쇠 UI 갱신용)</summary>
    public static event System.Action OnChanged;

    /// <summary>안내 문구 (KeyNoticeUI 가 받아서 표시, 받는 곳이 있으면 임시 OnGUI 는 쓰지 않음)</summary>
    public static event System.Action<string> OnNotice;

    private string sNotice = "";
    private float fNoticeUntil = 0f;

    // 임시 문구 표시용 오브젝트 (씬 전환에도 유지)
    private static PartyKeyRing Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject obj = new GameObject("PartyKeyRing");
                DontDestroyOnLoad(obj);
                instance = obj.AddComponent<PartyKeyRing>();
            }
            return instance;
        }
    }

    /// <summary>열쇠를 가지고 있는지 (StemManager 에서 줄기 열 때 확인)</summary>
    public static bool Has(FloorKeyData _key)
    {
        if (_key == null)
        {
            return false;
        }
        if (keyIds.Contains(_key.name) == true)
        {
            return true;
        }
        // 몬스터 드롭으로 주워 인벤토리에 들어온 열쇠 아이템도 인정 (김보민 12.08)
        // 위험: Drop 표에 FloorKey 가 아이템으로 들어 있어, 주운 열쇠를 들고 있어도 줄기가 안 열리던 문제
        return HasKeyItemInInventory(_key);
    }

    // 인벤토리에 같은 열쇠 아이템이 있는지 (에셋 이름으로 비교, 김보민 12.08)
    private static bool HasKeyItemInInventory(FloorKeyData _key)
    {
        if (InventorySystem.Instance == null)
        {
            return false;
        }
        List<ItemInstance> items = InventorySystem.Instance.GetAllInstances();
        if (items == null)
        {
            return false;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].Data != null && items[i].Data.name == _key.name)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>줄기를 연 뒤 인벤토리의 같은 열쇠 아이템을 모두 없앰 (파티 목록은 그대로, 김보민 12.08)</summary>
    public static void ConsumeKeyItem(FloorKeyData _key)
    {
        if (_key == null || InventorySystem.Instance == null)
        {
            return;
        }
        List<ItemInstance> items = InventorySystem.Instance.GetAllInstances();
        if (items == null)
        {
            return;
        }
        // 위험: 지우면서 목록이 줄어들므로 복사본을 돌며 지움
        List<ItemInstance> copy = new List<ItemInstance>(items);
        for (int i = 0; i < copy.Count; i++)
        {
            if (copy[i] != null && copy[i].Data != null && copy[i].Data.name == _key.name)
            {
                InventorySystem.Instance.RemoveItem(copy[i]);
            }
        }
    }

    // 인벤토리의 열쇠 아이템을 모두 없앰 (마을 도착 시, 김보민 12.09)
    private static void RemoveAllKeyItems()
    {
        if (InventorySystem.Instance == null)
        {
            return;
        }
        List<ItemInstance> items = InventorySystem.Instance.GetAllInstances();
        if (items == null)
        {
            return;
        }
        List<ItemInstance> copy = new List<ItemInstance>(items);
        for (int i = 0; i < copy.Count; i++)
        {
            if (copy[i] != null && copy[i].Data is FloorKeyData)
            {
                InventorySystem.Instance.RemoveItem(copy[i]);
            }
        }
    }

    /// <summary>열쇠 몬스터 처치 시 호출 (호스트 또는 싱글). 세션이면 모든 PC 에 알림</summary>
    public static void AddFromKill(FloorKeyData _key)
    {
        if (NetworkPlayerAvatar.RouteKeyGained(_key.name) == false)
        {
            Add(_key.name);
        }
    }

    /// <summary>목록에 추가하고 획득 문구 표시 (멀티는 RPC 로 각 PC 에서 호출)</summary>
    public static void Add(string _sKeyId)
    {
        if (keyIds.Add(_sKeyId) == false)
        {
            return;
        }

        ItemData data = ItemDataRegistry.Instance != null ? ItemDataRegistry.Instance.FindById(_sKeyId) : null;
        ShowNotice("[열쇠 획득] " + (data != null ? data.itemName : _sKeyId));
        OnChanged?.Invoke();
    }

    /// <summary>마을 도착 시 비움</summary>
    public static void Clear()
    {
        // 지난 탐험 열쇠가 인벤토리에 남아 헷갈리지 않게 마을에 오면 열쇠 아이템도 비움 (김보민 12.09)
        RemoveAllKeyItems();

        if (keyIds.Count == 0)
        {
            return;
        }
        keyIds.Clear();
        OnChanged?.Invoke();
    }

    /// <summary>저장용 목록</summary>
    public static List<string> GetIdsForSave()
    {
        return new List<string>(keyIds);
    }

    /// <summary>이어하기 복원 (문구 없이)</summary>
    public static void LoadIds(List<string> _ids)
    {
        keyIds.Clear();
        keyIds.UnionWith(_ids);
        OnChanged?.Invoke();
    }

    /// <summary>현재 층 열쇠 중 보유한 것 (보유 열쇠 UI 용)</summary>
    public static List<FloorKeyData> GetCurrentFloorKeys()
    {
        List<FloorKeyData> result = new List<FloorKeyData>();
        if (StemManager.Instance == null)
        {
            return result;
        }

        foreach (FloorKeyData key in StemManager.Instance.FloorKeys)
        {
            if (Has(key) == true)
            {
                result.Add(key);
            }
        }
        return result;
    }

    /// <summary>임시 안내 문구 (열쇠 부족 안내에도 사용)</summary>
    public static void ShowNotice(string _sText)
    {
        // 정식 UI(KeyNoticeUI) 가 있으면 그쪽으로 넘김 (김보민 12.01)
        if (OnNotice != null)
        {
            OnNotice.Invoke(_sText);
            return;
        }

        Instance.sNotice = _sText;
        Instance.fNoticeUntil = Time.time + NOTICE_DURATION;
    }

    // 임시 표시 (정식 UI 로 교체 예정)
    private void OnGUI()
    {
        if (Time.time >= fNoticeUntil)
        {
            return;
        }

        GUI.Box(new Rect(Screen.width * 0.5f - 220f, 100f, 440f, 36f), sNotice);
    }
}
