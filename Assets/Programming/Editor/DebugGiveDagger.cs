// DebugGiveDagger.cs
// 단검 모델 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴: Yggdrasil > 테스트 > 단검 인벤에 넣기 (플레이 중에만 동작)
// 하는 일: 단검(W-001-1-1)을 인벤토리에 넣는다. 씬에 따로 붙일 것 없이 메뉴만 누르면 된다.
// 넣은 뒤 인벤토리에서 단검을 우클릭하면 장착되어 손에 모델이 보인다.
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DebugGiveDagger
{
    private const string MENU_PATH = "Yggdrasil/테스트/단검 인벤에 넣기";
    private const string DAGGER_PATH = "Assets/Programming/Data/Weapons/Dagger/W-001-1-1.asset";

    [MenuItem(MENU_PATH)]
    private static void Give()
    {
        if (EditorApplication.isPlaying == false)
        {
            EditorUtility.DisplayDialog("단검 넣기", "게임을 플레이한 상태에서 눌러 주세요.", "확인");
            return;
        }

        if (InventorySystem.Instance == null)
        {
            EditorUtility.DisplayDialog("단검 넣기", "인벤토리를 찾지 못했어요. 마을이나 던전에 들어간 뒤 다시 눌러 주세요.", "확인");
            return;
        }

        WeaponData dagger = AssetDatabase.LoadAssetAtPath<WeaponData>(DAGGER_PATH);
        if (dagger == null)
        {
            EditorUtility.DisplayDialog("단검 넣기", "단검 데이터를 찾지 못했어요.\n" + DAGGER_PATH, "확인");
            return;
        }

        if (dagger.WeaponModelPrefab == null)
        {
            Debug.LogWarning("[DebugGiveDagger] 단검에 손 모델이 비어 있음. 먼저 Yggdrasil > 단검 모델 연결 을 눌러 주세요.");
        }

        bool bAdded = InventorySystem.Instance.AddItem(dagger);
        if (bAdded == true)
        {
            Debug.Log("[DebugGiveDagger] 단검 지급 완료: " + dagger.ItemName + " (인벤에서 우클릭하면 장착)");
        }
        else
        {
            EditorUtility.DisplayDialog("단검 넣기", "인벤토리에 자리가 없어요. 칸을 비우고 다시 눌러 주세요.", "확인");
        }
    }
}
