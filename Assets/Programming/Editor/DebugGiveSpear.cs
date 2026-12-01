// DebugGiveSpear.cs
// 창 모델 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴: Yggdrasil > 테스트 > 창 인벤에 넣기 (플레이 중에만 동작)
// 하는 일: 창(W-003-1-1)을 인벤토리에 넣는다. 씬에 따로 붙일 것 없이 메뉴만 누르면 된다.
// 넣은 뒤 인벤토리에서 창을 우클릭하면 장착되어 손에 모델이 보인다.
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DebugGiveSpear
{
    private const string MENU_PATH = "Yggdrasil/테스트/창 인벤에 넣기";
    private const string SPEAR_PATH = "Assets/Programming/Data/Weapons/Spear/W-003-1-1.asset";

    [MenuItem(MENU_PATH)]
    private static void Give()
    {
        if (EditorApplication.isPlaying == false)
        {
            EditorUtility.DisplayDialog("창 넣기", "게임을 플레이한 상태에서 눌러 주세요.", "확인");
            return;
        }

        if (InventorySystem.Instance == null)
        {
            EditorUtility.DisplayDialog("창 넣기", "인벤토리를 찾지 못했어요. 마을이나 던전에 들어간 뒤 다시 눌러 주세요.", "확인");
            return;
        }

        WeaponData spear = AssetDatabase.LoadAssetAtPath<WeaponData>(SPEAR_PATH);
        if (spear == null)
        {
            EditorUtility.DisplayDialog("창 넣기", "창 데이터를 찾지 못했어요.\n" + SPEAR_PATH, "확인");
            return;
        }

        if (spear.WeaponModelPrefab == null)
        {
            Debug.LogWarning("[DebugGiveSpear] 창에 손 모델이 비어 있음. 먼저 Yggdrasil > 창 모델 연결 을 눌러 주세요.");
        }

        bool bAdded = InventorySystem.Instance.AddItem(spear);
        if (bAdded == true)
        {
            Debug.Log("[DebugGiveSpear] 창 지급 완료: " + spear.ItemName + " (인벤에서 우클릭하면 장착)");
        }
        else
        {
            EditorUtility.DisplayDialog("창 넣기", "인벤토리에 자리가 없어요. 칸을 비우고 다시 눌러 주세요.", "확인");
        }
    }
}
