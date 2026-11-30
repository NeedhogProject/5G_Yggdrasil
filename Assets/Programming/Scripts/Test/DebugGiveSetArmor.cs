using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 테스트용 세트 효과 방어구 지급 도구 (임시).
/// 원소별 키를 누르면 해당 원소가 각인된 방어구 4부위(투구/갑옷/각반/장화)를 한 번에 인벤토리에 지급한다.
/// 세트 효과 테스트가 끝나면 이 스크립트와 오브젝트를 삭제해도 된다.
///
/// [사용법]
/// 1. 씬의 아무 오브젝트에 이 스크립트를 부착 (DebugInscriptionTest 와 같은 오브젝트도 가능)
/// 2. 부위별 칸에 방어구(ArmorData) 에셋을 하나씩 연결 (예: D-001-1, D-002-1, D-003-1, D-004-1)
/// 3. 플레이 중 아래 키를 누른다 (키는 인스펙터에서 바꿀 수 있음)
///    F1: 불 / F2: 물 / F3: 바람 / F4: 땅 / F5: 어둠
/// 4. 지급된 방어구를 2개, 3개, 4개씩 착용하며 콘솔의 ArmorSetManager 로그로 단계 확인
/// 주의: DebugInscriptionTest 기본 키(F2~F5)와 겹치므로 둘 중 한쪽 키를 바꿔서 사용
/// </summary>
public class DebugGiveSetArmor : MonoBehaviour
{
    [Header("지급할 방어구 (부위별 ArmorData 에셋 연결)")]
    [SerializeField] private ArmorData dataHelmet;
    [SerializeField] private ArmorData dataChest;
    [SerializeField] private ArmorData dataLegs;
    [SerializeField] private ArmorData dataBoots;

    [Header("원소별 지급 키")]
    [SerializeField] private Key keyFire = Key.F1;
    [SerializeField] private Key keyWater = Key.F2;
    [SerializeField] private Key keyWind = Key.F3;
    [SerializeField] private Key keyEarth = Key.F4;
    [SerializeField] private Key keyDarkness = Key.F5;

    private void Update()
    {
        // 키보드가 없으면 무시
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current[keyFire].wasPressedThisFrame == true)
        {
            GiveSet(RuneElement.Fire);
        }

        if (Keyboard.current[keyWater].wasPressedThisFrame == true)
        {
            GiveSet(RuneElement.Water);
        }

        if (Keyboard.current[keyWind].wasPressedThisFrame == true)
        {
            GiveSet(RuneElement.Wind);
        }

        if (Keyboard.current[keyEarth].wasPressedThisFrame == true)
        {
            GiveSet(RuneElement.Earth);
        }

        if (Keyboard.current[keyDarkness].wasPressedThisFrame == true)
        {
            GiveSet(RuneElement.Darkness);
        }
    }

    // 지정 원소가 각인된 방어구 4부위를 지급
    private void GiveSet(RuneElement _eElement)
    {
        if (InventorySystem.Instance == null)
        {
            Debug.LogWarning("[DebugGiveSetArmor] InventorySystem 을 찾을 수 없음");
            return;
        }

        GiveArmor(dataHelmet, _eElement);
        GiveArmor(dataChest, _eElement);
        GiveArmor(dataLegs, _eElement);
        GiveArmor(dataBoots, _eElement);
    }

    // 방어구 1개를 새 인스턴스로 만들어 각인 후 지급
    private void GiveArmor(ArmorData _dataArmor, RuneElement _eElement)
    {
        if (_dataArmor == null)
        {
            Debug.LogWarning("[DebugGiveSetArmor] 연결되지 않은 부위가 있어 건너뜀");
            return;
        }

        ArmorInstance armorInstance = new ArmorInstance(_dataArmor);

        // 테이블 기본 각인이 있으면 SetRune 이 거부되므로 먼저 비움
        armorInstance.ClearRunes();
        armorInstance.SetRune(_eElement);

        bool bAdded = InventorySystem.Instance.AddItem(armorInstance);
        if (bAdded == true)
        {
            Debug.Log("[DebugGiveSetArmor] 방어구 지급: " + _dataArmor.itemName + " (각인 " + _eElement + ")");
        }
        else
        {
            Debug.LogWarning("[DebugGiveSetArmor] 인벤토리가 가득 차 지급 실패: " + _dataArmor.itemName);
        }
    }
}
