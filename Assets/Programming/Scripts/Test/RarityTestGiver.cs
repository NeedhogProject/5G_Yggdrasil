/*
 * RarityTestGiver.cs
 * 등급 색 확인용 테스트 키 (Development Build 와 에디터에서만 동작, 일반 빌드에서는 만들어지지 않음)
 * F11: 희귀, 영웅, 전설 등급 장검 3개와 방어구 3개를 인벤토리에 지급
 *  - 대장장이 무기 목록, 각인술사 방어구 목록에서 등급 색(파랑, 보라, 주황) 확인용
 * 게임 시작 때 스스로 만들어지고 씬이 바뀌어도 유지된다 (씬에 배치할 필요 없음)
 * CheatKeys(F6~F9), 애니메이션 방향 확인(F10)과 키가 겹치지 않게 F11 사용
 * 담당: 김보민 (12.14)
 */

using UnityEngine;
using UnityEngine.InputSystem;

public class RarityTestGiver : MonoBehaviour
{
    // 장검: 희귀, 영웅, 전설 (테이블 Id)
    private static readonly string[] ARR_WEAPON = { "W-002-2-1", "W-002-3-1", "W-002-4-1" };
    // 방어구: 희귀 투구, 영웅 갑옷, 전설 바지 (테이블 Id)
    private static readonly string[] ARR_ARMOR = { "D-001-2", "D-002-3", "D-003-4" };

    private static RarityTestGiver s_instance;

    // 게임 시작 때 한 번 생성 (Development Build 와 에디터만)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Debug.isDebugBuild == false)
        {
            return;
        }
        if (s_instance != null)
        {
            return;
        }
        GameObject obj = new GameObject("RarityTestGiver");
        DontDestroyOnLoad(obj);
        s_instance = obj.AddComponent<RarityTestGiver>();
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }
        if (Keyboard.current.f11Key.wasPressedThisFrame == true)
        {
            GiveTestItems();
        }
    }

    // 등급별 장검과 방어구 지급
    private void GiveTestItems()
    {
        if (InventorySystem.Instance == null || ItemDataRegistry.Instance == null)
        {
            Debug.LogWarning("[RarityTestGiver] 마을이나 던전에서 눌러 주세요 (인벤토리를 찾을 수 없음)");
            return;
        }

        for (int i = 0; i < ARR_WEAPON.Length; i++)
        {
            WeaponData dataWeapon = ItemDataRegistry.Instance.FindByName(ARR_WEAPON[i]) as WeaponData;
            if (dataWeapon == null)
            {
                continue;
            }
            WeaponInstance weapon = new WeaponInstance(dataWeapon);
            LogResult(InventorySystem.Instance.AddItem(weapon), dataWeapon);
        }

        for (int i = 0; i < ARR_ARMOR.Length; i++)
        {
            ArmorData dataArmor = ItemDataRegistry.Instance.FindByName(ARR_ARMOR[i]) as ArmorData;
            if (dataArmor == null)
            {
                continue;
            }
            ArmorInstance armor = new ArmorInstance(dataArmor);
            LogResult(InventorySystem.Instance.AddItem(armor), dataArmor);
        }
    }

    // 지급 결과 로그
    private void LogResult(bool _bAdded, ItemData _data)
    {
        if (_bAdded == true)
        {
            Debug.Log("[RarityTestGiver] 지급: " + _data.itemName + " (" + _data.rarity + ")");
        }
        else
        {
            Debug.LogWarning("[RarityTestGiver] 인벤토리가 가득 차 지급 실패: " + _data.itemName);
        }
    }
}
