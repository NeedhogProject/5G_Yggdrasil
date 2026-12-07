/*
 * HoverFadeAdder.cs
 * 메뉴 Yggdrasil/NPC 대화 버튼에 마우스 페이드 붙이기
 * 지금 열린 씬의 NPCDialogue 선택지 버튼(choiceButtons) 전부에 HoverFadeImage 를 붙인다 (이미 있으면 건너뜀)
 *  - 버튼 배경 이미지가 평소엔 안 보이고, 마우스를 올리면 나타났다가 떼면 사라진다. 글자는 항상 보임
 * Town 씬을 열어 실행, 확인 후 Ctrl+S
 * 담당: 김보민 (씬에 컴포넌트만 추가)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class HoverFadeAdder
{
    [MenuItem("Yggdrasil/NPC 대화 버튼에 마우스 페이드 붙이기")]
    private static void AddToNpcButtons()
    {
        NPCDialogue[] dialogs = Object.FindObjectsByType<NPCDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (dialogs.Length == 0)
        {
            Debug.LogError("[마우스페이드] NPCDialogue 를 못 찾음 (Town 씬을 열고 실행)");
            return;
        }
        int added = 0;
        string msg = "[마우스페이드]";
        for (int d = 0; d < dialogs.Length; d++)
        {
            Button[] buttons = dialogs[d].choiceButtons;
            if (buttons == null)
            {
                continue;
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null)
                {
                    continue;
                }
                GameObject go = buttons[i].gameObject;
                if (go.GetComponent<HoverFadeImage>() != null)
                {
                    continue;
                }
                Undo.AddComponent<HoverFadeImage>(go);
                msg += "\n- " + go.name;
                added++;
            }
        }
        if (added > 0)
        {
            EditorSceneManager.MarkSceneDirty(dialogs[0].gameObject.scene);
        }
        Debug.Log(msg + "\n완료: " + added + "개에 붙임. 확인 후 Ctrl+S");
    }
}
