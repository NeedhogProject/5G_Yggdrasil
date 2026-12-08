// DebugGameOver.cs
// 사망 화면(GameOverPanel) 연출 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴 (플레이 중에만 동작)
//   Yggdrasil > 테스트 > 사망 화면만 띄우기 : 창만 띄움 (진짜로 죽지 않음, 인벤토리 그대로)
//   Yggdrasil > 테스트 > 사망 화면 닫기     : 띄운 창을 닫음
// 위험: 띄운 창의 회귀하기/메인화면 버튼은 실제 사망 처리 버튼이라 누르면 마을/타이틀로 이동할 수 있음. 확인 후 닫기 메뉴로 닫을 것
// 담당: 김보민 (12.08)

using UnityEditor;
using UnityEngine;

public static class DebugGameOver
{
    private const string PANEL_NAME = "GameOverPanel";

    [MenuItem("Yggdrasil/테스트/사망 화면만 띄우기")]
    private static void ShowPanel()
    {
        if (CheckPlaying() == false)
        {
            return;
        }
        GameObject panel = FindPanel();
        if (panel == null)
        {
            Debug.LogWarning("[사망화면테스트] 지금 씬에 GameOverPanel 이 없음 (던전 층에서 실행)");
            return;
        }
        // 다시 띄울 때도 등장 연출이 나오게 껐다 켬
        panel.SetActive(false);
        panel.SetActive(true);
        Debug.Log("[사망화면테스트] 사망 화면 표시 (진짜 사망 아님)");
    }

    [MenuItem("Yggdrasil/테스트/사망 화면 닫기")]
    private static void HidePanel()
    {
        if (CheckPlaying() == false)
        {
            return;
        }
        GameObject panel = FindPanel();
        if (panel != null)
        {
            panel.SetActive(false);
            Debug.Log("[사망화면테스트] 사망 화면 닫음");
        }
    }

    // 지금 열린 씬에서 꺼진 것까지 포함해 GameOverPanel 찾기
    private static GameObject FindPanel()
    {
        GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < all.Length; i++)
        {
            GameObject go = all[i];
            if (go.name != PANEL_NAME)
            {
                continue;
            }
            // 프리팹 원본은 제외하고 씬에 있는 것만
            if (go.scene.IsValid() == false || go.scene.isLoaded == false)
            {
                continue;
            }
            return go;
        }
        return null;
    }

    private static bool CheckPlaying()
    {
        if (EditorApplication.isPlaying == false)
        {
            Debug.LogWarning("[사망화면테스트] 플레이 중에만 동작");
            return false;
        }
        return true;
    }
}
