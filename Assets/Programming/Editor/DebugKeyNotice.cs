// DebugKeyNotice.cs
// 열쇠 알림 카드(KeyNoticeUI) 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴 (플레이 중에만 동작)
//   Yggdrasil > 테스트 > 열쇠 획득 알림 보기 : 카드만 띄움 (열쇠는 안 생김)
//   Yggdrasil > 테스트 > 열쇠 필요 알림 보기 : 줄기에 열쇠 없이 갔을 때 카드
//   Yggdrasil > 테스트 > 지금 층 열쇠 하나 받기 : 실제로 열쇠를 얻음 (카드도 뜸, 줄기 열기 확인용)
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DebugKeyNotice
{
    [MenuItem("Yggdrasil/테스트/열쇠 획득 알림 보기")]
    private static void ShowGained()
    {
        if (CheckPlaying() == false)
        {
            return;
        }
        PartyKeyRing.ShowNotice("[열쇠 획득] FloorKey_East_Floor_1");
    }

    [MenuItem("Yggdrasil/테스트/열쇠 필요 알림 보기")]
    private static void ShowNeeded()
    {
        if (CheckPlaying() == false)
        {
            return;
        }
        PartyKeyRing.ShowNotice("1층 동쪽 줄기 열쇠 가 필요합니다.");
    }

    [MenuItem("Yggdrasil/테스트/지금 층 열쇠 하나 받기")]
    private static void GiveKey()
    {
        if (CheckPlaying() == false)
        {
            return;
        }
        if (StemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("열쇠 받기", "던전 층에 들어간 뒤 눌러 주세요.", "확인");
            return;
        }

        // 아직 없는 열쇠 하나를 받음
        foreach (FloorKeyData key in StemManager.Instance.FloorKeys)
        {
            if (key != null && PartyKeyRing.Has(key) == false)
            {
                PartyKeyRing.Add(key.name);
                Debug.Log("[DebugKeyNotice] 열쇠 받음: " + key.name);
                return;
            }
        }
        EditorUtility.DisplayDialog("열쇠 받기", "이 층 열쇠를 이미 다 가지고 있어요.", "확인");
    }

    private static bool CheckPlaying()
    {
        if (EditorApplication.isPlaying == false)
        {
            EditorUtility.DisplayDialog("열쇠 알림 테스트", "게임을 플레이한 상태에서 눌러 주세요.", "확인");
            return false;
        }
        return true;
    }
}
