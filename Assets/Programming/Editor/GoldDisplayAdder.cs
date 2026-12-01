/*
 * GoldDisplayAdder.cs
 * 메뉴 Yggdrasil/NPC 창에 보유 달란 넣기
 * 지금 열린 씬의 학자 감정 창, 각인술사 창(각인, 각인 초기화 공용), 대장장이 강화 창 왼쪽 위에
 * 달란 아이콘과 숫자를 만든다
 * 이미 GoldDisplay 가 있으면 지우고 왼쪽 위에 다시 만든다
 * 마을 씬에서 한 번 실행 후 저장
 * 담당: 김보민
 */

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class GoldDisplayAdder
{
    private const string GOLD_NAME = "GoldDisplay";
    private const string ICON_PATH = "Assets/Programming/UI/Images/UI/UI_코인.png";
    private const float ICON_SIZE = 44f;
    private const float LEFT_GAP = 24f;     // 왼쪽 끝에서 떨어진 거리
    private const float TOP_GAP = 20f;

    [MenuItem("Yggdrasil/NPC 창에 보유 달란 넣기")]
    private static void AddAll()
    {
        List<string> added = new List<string>();
        List<string> skipped = new List<string>();

        AddFor<ScholarSystem>("scholarPanel", added, skipped);
        AddFor<InscriptionMasterSystem>("inscriptionPanel", added, skipped);
        AddFor<BlacksmithSystem>("blacksmithPanel", added, skipped);

        if (added.Count > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        string message = "넣음 (왼쪽 위): " + (added.Count > 0 ? string.Join(", ", added) : "없음");
        message = message + "\n건너뜀: " + (skipped.Count > 0 ? string.Join(", ", skipped) : "없음");
        message = message + "\n\n위치가 어긋나면 각 창의 GoldDisplay 를 끌어서 옮긴 뒤 Ctrl+S";
        Debug.Log("[GoldDisplayAdder] " + message.Replace("\n", " / "));
        EditorUtility.DisplayDialog("NPC 창에 보유 달란 넣기", message, "확인");
    }

    private static void AddFor<T>(string panelField, List<string> added, List<string> skipped) where T : MonoBehaviour
    {
        T[] systems = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems.Length == 0)
        {
            skipped.Add(typeof(T).Name + " (씬에 없음)");
            return;
        }

        for (int i = 0; i < systems.Length; i++)
        {
            string label = typeof(T).Name;
            SerializedObject so = new SerializedObject(systems[i]);
            SerializedProperty propPanel = so.FindProperty(panelField);
            GameObject panel = null;
            if (propPanel != null)
            {
                panel = propPanel.objectReferenceValue as GameObject;
            }
            if (panel == null)
            {
                skipped.Add(label + " (창 연결 없음)");
                continue;
            }
            // 예전에 오른쪽 위에 만든 것은 지우고 다시 만든다
            Transform old = panel.transform.Find(GOLD_NAME);
            if (old != null)
            {
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            CreateGold(panel.transform);
            added.Add(label);
        }
    }

    // 왼쪽 위에 [아이콘][숫자] 생성
    private static void CreateGold(Transform panel)
    {
        GameObject objGold = new GameObject(GOLD_NAME, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objGold, "보유 달란 넣기");
        objGold.layer = panel.gameObject.layer;
        objGold.transform.SetParent(panel, false);
        objGold.transform.SetAsLastSibling();

        RectTransform trGold = objGold.GetComponent<RectTransform>();
        trGold.anchorMin = new Vector2(0f, 1f);
        trGold.anchorMax = new Vector2(0f, 1f);
        trGold.pivot = new Vector2(0f, 1f);
        trGold.anchoredPosition = new Vector2(LEFT_GAP, -TOP_GAP);
        trGold.sizeDelta = new Vector2(300f, ICON_SIZE);

        // 숫자
        GameObject objText = new GameObject("GoldText", typeof(RectTransform));
        objText.layer = objGold.layer;
        objText.transform.SetParent(objGold.transform, false);
        TextMeshProUGUI text = objText.AddComponent<TextMeshProUGUI>();
        TMP_Text sourceText = panel.GetComponentInChildren<TMP_Text>(true);
        if (sourceText != null && sourceText.font != null)
        {
            text.font = sourceText.font;
        }
        text.text = "0";
        text.fontSize = 34f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(1f, 0.86f, 0.45f);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        RectTransform trText = text.rectTransform;
        trText.anchorMin = Vector2.zero;
        trText.anchorMax = Vector2.one;
        trText.offsetMin = new Vector2(ICON_SIZE + 8f, 0f);
        trText.offsetMax = Vector2.zero;

        // 아이콘
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(ICON_PATH);
        GameObject objIcon = new GameObject("GoldIcon", typeof(RectTransform));
        objIcon.layer = objGold.layer;
        objIcon.transform.SetParent(objGold.transform, false);
        Image iconImage = objIcon.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        RectTransform trIcon = iconImage.rectTransform;
        trIcon.anchorMin = new Vector2(0f, 0.5f);
        trIcon.anchorMax = new Vector2(0f, 0.5f);
        trIcon.pivot = new Vector2(0f, 0.5f);
        trIcon.anchoredPosition = Vector2.zero;
        trIcon.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);
        if (icon == null)
        {
            Debug.LogWarning("[GoldDisplayAdder] 달란 아이콘을 찾지 못함: " + ICON_PATH);
        }

        GoldDisplayUI display = objGold.AddComponent<GoldDisplayUI>();
        display.SetText(text);
        EditorUtility.SetDirty(display);
    }
}
