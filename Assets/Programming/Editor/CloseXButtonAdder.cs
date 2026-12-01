/*
 * CloseXButtonAdder.cs
 * 메뉴 Yggdrasil/창마다 X 버튼 넣기
 * 지금 열린 씬의 상점, 대장장이, 학자, 각인술사, 설정 창 오른쪽 위에 X 버튼을 만든다
 * X 는 각 창의 원래 닫기 버튼(closeButton)을 대신 누른다 (CloseXButton)
 * 이미 CloseX 가 있는 창은 건너뛴다 (옮겨 놓은 위치 보존)
 * 마을 씬, 타이틀 씬에서 각각 한 번씩 실행 후 저장
 * 담당: 김보민
 */

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CloseXButtonAdder
{
    private const string X_NAME = "CloseX";
    private const float X_SIZE = 52f;
    private const float X_MARGIN = 16f;

    [MenuItem("Yggdrasil/창마다 X 버튼 넣기")]
    private static void AddAll()
    {
        List<string> added = new List<string>();
        List<string> skipped = new List<string>();

        AddFor<ShopSystem>("shopPanel", added, skipped);
        AddFor<BlacksmithSystem>("blacksmithPanel", added, skipped);
        AddFor<ScholarSystem>("scholarPanel", added, skipped);
        AddFor<InscriptionMasterSystem>("inscriptionPanel", added, skipped);
        AddFor<KeySettingUI>("popupRoot", added, skipped);

        if (added.Count > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        string message = "넣음: " + (added.Count > 0 ? string.Join(", ", added) : "없음");
        message = message + "\n건너뜀: " + (skipped.Count > 0 ? string.Join(", ", skipped) : "없음");
        message = message + "\n\n위치가 어긋나면 각 창의 CloseX 를 끌어서 옮긴 뒤 Ctrl+S";
        Debug.Log("[CloseXButtonAdder] " + message.Replace("\n", " / "));
        EditorUtility.DisplayDialog("창마다 X 버튼 넣기", message, "확인");
    }

    // 해당 시스템의 창(panelField) 오른쪽 위에 X 를 만든다
    private static void AddFor<T>(string panelField, List<string> added, List<string> skipped) where T : MonoBehaviour
    {
        T[] systems = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < systems.Length; i++)
        {
            T system = systems[i];
            string label = typeof(T).Name;

            SerializedObject so = new SerializedObject(system);
            SerializedProperty propPanel = so.FindProperty(panelField);
            SerializedProperty propClose = so.FindProperty("closeButton");

            GameObject panel = null;
            if (propPanel != null)
            {
                panel = propPanel.objectReferenceValue as GameObject;
            }
            if (panel == null)
            {
                // 설정창처럼 비어 있으면 자기 자신이 창
                panel = system.gameObject;
            }

            Button closeButton = null;
            if (propClose != null)
            {
                closeButton = propClose.objectReferenceValue as Button;
            }
            if (closeButton == null)
            {
                skipped.Add(label + " (원래 닫기 버튼 없음)");
                continue;
            }

            if (panel.transform.Find(X_NAME) != null)
            {
                skipped.Add(label + " (이미 있음)");
                continue;
            }

            CreateX(panel.transform, closeButton);
            added.Add(label);
        }
    }

    // X 버튼 생성 (어두운 네모 + 흰 X 글자)
    private static void CreateX(Transform panel, Button closeButton)
    {
        GameObject objX = new GameObject(X_NAME, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objX, "X 버튼 넣기");
        objX.layer = panel.gameObject.layer;
        objX.transform.SetParent(panel, false);
        objX.transform.SetAsLastSibling();

        RectTransform trX = objX.GetComponent<RectTransform>();
        trX.anchorMin = new Vector2(1f, 1f);
        trX.anchorMax = new Vector2(1f, 1f);
        trX.pivot = new Vector2(1f, 1f);
        trX.anchoredPosition = new Vector2(-X_MARGIN, -X_MARGIN);
        trX.sizeDelta = new Vector2(X_SIZE, X_SIZE);

        Image bg = objX.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.12f, 0.10f, 0.9f);

        Button button = objX.AddComponent<Button>();
        button.targetGraphic = bg;

        CloseXButton closeX = objX.AddComponent<CloseXButton>();
        closeX.SetLinkedButton(closeButton);

        GameObject objText = new GameObject("Text", typeof(RectTransform));
        objText.layer = objX.layer;
        objText.transform.SetParent(objX.transform, false);
        TextMeshProUGUI text = objText.AddComponent<TextMeshProUGUI>();
        TMP_Text sourceText = closeButton.GetComponentInChildren<TMP_Text>(true);
        if (sourceText != null && sourceText.font != null)
        {
            text.font = sourceText.font;
        }
        text.text = "X";
        text.fontSize = 34f;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        RectTransform trText = text.rectTransform;
        trText.anchorMin = Vector2.zero;
        trText.anchorMax = Vector2.one;
        trText.offsetMin = Vector2.zero;
        trText.offsetMax = Vector2.zero;

        EditorUtility.SetDirty(closeX);
    }
}
