// DebugGiveRelics.cs
// 학자 유물 판매 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴: Yggdrasil > 테스트 > 판매 전용 유물 넣기 / 장착용 유물 넣기 (플레이 중에만 동작)
// 판매 전용 유물: 감정 없이 학자 "유물 판매하기" 판매창에 바로 넣어져야 하고, 넣으면 판매 버튼이 생겨야 함
// 장착용 유물: 감정 전에는 판매창에 안 들어가고 "감정하지 않은 유물은 받을 수 없어요" 대사가 나와야 함
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DebugGiveRelics
{
    private const string SELL_RELIC_PATH = "Assets/Programming/Data/Relic/Sell_Relic/Sell_Relic-002-1.asset";
    private const string EQUIP_RELIC_PATH = "Assets/Programming/Data/Relic/Mental_Relic/Mental_Relic-001.asset";

    [MenuItem("Yggdrasil/테스트/판매 전용 유물 넣기")]
    private static void GiveSellRelic()
    {
        Give(SELL_RELIC_PATH, "판매 전용 유물");
    }

    [MenuItem("Yggdrasil/테스트/장착용 유물 넣기")]
    private static void GiveEquipRelic()
    {
        Give(EQUIP_RELIC_PATH, "장착용 유물");
    }

    private static void Give(string path, string label)
    {
        if (EditorApplication.isPlaying == false)
        {
            EditorUtility.DisplayDialog(label + " 넣기", "게임을 플레이한 상태에서 눌러 주세요.", "확인");
            return;
        }
        if (InventorySystem.Instance == null)
        {
            EditorUtility.DisplayDialog(label + " 넣기", "인벤토리를 찾지 못했어요. 마을에 들어간 뒤 다시 눌러 주세요.", "확인");
            return;
        }
        RelicData relic = AssetDatabase.LoadAssetAtPath<RelicData>(path);
        if (relic == null)
        {
            EditorUtility.DisplayDialog(label + " 넣기", "유물 데이터를 찾지 못했어요.\n" + path, "확인");
            return;
        }
        bool bAdded = InventorySystem.Instance.AddItem(relic);
        if (bAdded == true)
        {
            Debug.Log("[DebugGiveRelics] " + label + " 지급: " + relic.ItemName + " (장착 가능: " + relic.IsEquippable + ")");
        }
        else
        {
            EditorUtility.DisplayDialog(label + " 넣기", "인벤토리에 자리가 없어요. 칸을 비우고 다시 눌러 주세요.", "확인");
        }
    }
}
