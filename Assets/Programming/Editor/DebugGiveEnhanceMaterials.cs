// DebugGiveEnhanceMaterials.cs
// 대장장이 강화 재료 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴: Yggdrasil > 테스트 > 강화 재료 넣기 (플레이 중에만 동작)
// 하는 일: 강화에 쓰는 재료 4종(젤리, 목도리, 독니, 등껍질)을 각각 10개씩 인벤토리에 넣는다.
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DebugGiveEnhanceMaterials
{
    private const string MENU_PATH = "Yggdrasil/테스트/강화 재료 넣기";
    private const int GIVE_COUNT = 10;

    // 강화 재료 에셋 GUID (BlacksmithSystem 의 재료 표와 같음)
    private static readonly string[] MATERIAL_GUIDS = new string[]
    {
        "cd248aaf0a2bce64e862bef0d222330c", // 슬라임 젤리
        "bea588e8ff4251c47b41bc45f216e313", // 머슈룸의 목도리
        "2722ca1185d55ea458ff8db81f2dba9c", // 날카로운 독니
        "1d758dffce48332489bf3ad9de0fd5ec"  // 단단한 등껍질
    };

    [MenuItem(MENU_PATH)]
    private static void Give()
    {
        if (EditorApplication.isPlaying == false)
        {
            EditorUtility.DisplayDialog("강화 재료 넣기", "게임을 플레이한 상태에서 눌러 주세요.", "확인");
            return;
        }

        if (InventorySystem.Instance == null)
        {
            EditorUtility.DisplayDialog("강화 재료 넣기", "인벤토리를 찾지 못했어요. 마을이나 던전에 들어간 뒤 다시 눌러 주세요.", "확인");
            return;
        }

        int failCount = 0;
        for (int i = 0; i < MATERIAL_GUIDS.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(MATERIAL_GUIDS[i]);
            ItemData material = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (material == null)
            {
                Debug.LogWarning("[DebugGiveEnhanceMaterials] 재료 에셋을 찾지 못함: " + MATERIAL_GUIDS[i]);
                continue;
            }

            int left = InventorySystem.Instance.AddItemStack(material, GIVE_COUNT);
            failCount = failCount + left;
            Debug.Log("[DebugGiveEnhanceMaterials] " + material.itemName + " x" + (GIVE_COUNT - left).ToString() + " 지급");
        }

        if (failCount > 0)
        {
            EditorUtility.DisplayDialog("강화 재료 넣기", "인벤토리 자리가 모자라 " + failCount.ToString() + "개를 못 넣었어요.", "확인");
        }
    }
}
