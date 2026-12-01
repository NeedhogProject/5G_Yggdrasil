/*
 * KeySettingMoveSlotCleaner.cs
 * 메뉴 Yggdrasil/키 설정 이동키 칸 지우기
 * 이동이 우클릭으로 바뀌면서 없어진 Move 액션 줄(앞, 뒤, 왼쪽, 오른쪽)을 키 설정창에서 지운다
 * KeySettingUI 의 keySlots 목록에서 Move 항목을 빼고, 화면의 Row_Move 줄 오브젝트도 지운다
 * 타이틀 씬을 연 상태에서 한 번 실행 후 저장
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class KeySettingMoveSlotCleaner
{
    private const string MOVE_ACTION = "Move";

    [MenuItem("Yggdrasil/키 설정 이동키 칸 지우기")]
    private static void Clean()
    {
        KeySettingUI[] uis = Object.FindObjectsByType<KeySettingUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (uis.Length == 0)
        {
            EditorUtility.DisplayDialog("키 설정 이동키 칸 지우기", "열린 씬에 KeySettingUI 가 없어. 타이틀 씬을 열고 다시 눌러줘.", "확인");
            return;
        }

        int removedSlots = 0;
        List<string> removedRows = new List<string>();

        for (int u = 0; u < uis.Length; u++)
        {
            SerializedObject so = new SerializedObject(uis[u]);
            SerializedProperty slots = so.FindProperty("keySlots");
            if (slots == null)
            {
                continue;
            }

            // 뒤에서부터 지워야 번호가 밀리지 않음
            for (int i = slots.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty slot = slots.GetArrayElementAtIndex(i);
                SerializedProperty actionName = slot.FindPropertyRelative("actionName");
                if (actionName == null || actionName.stringValue != MOVE_ACTION)
                {
                    continue;
                }

                // 화면 줄: 변경 버튼의 부모가 Row_ 로 시작하면 그 줄 전체
                SerializedProperty changeButton = slot.FindPropertyRelative("changeButton");
                Button button = null;
                if (changeButton != null)
                {
                    button = changeButton.objectReferenceValue as Button;
                }
                if (button != null && button.transform.parent != null)
                {
                    GameObject row = button.transform.parent.gameObject;
                    if (row.name.StartsWith("Row_") == true)
                    {
                        removedRows.Add(row.name);
                        Undo.DestroyObjectImmediate(row);
                    }
                }

                slots.DeleteArrayElementAtIndex(i);
                removedSlots = removedSlots + 1;
            }

            so.ApplyModifiedProperties();
        }

        if (removedSlots > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        string message = "목록에서 뺀 Move 칸: " + removedSlots.ToString() + "개";
        message = message + "\n지운 줄: " + (removedRows.Count > 0 ? string.Join(", ", removedRows) : "없음");
        message = message + "\n\nCtrl+S 로 저장해줘";
        Debug.Log("[KeySettingMoveSlotCleaner] " + message.Replace("\n", " / "));
        EditorUtility.DisplayDialog("키 설정 이동키 칸 지우기", message, "확인");
    }
}
