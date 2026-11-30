// TitleJoinPanelBuilder.cs
// 타이틀 씬의 방 코드 입력 창(JoinPanel)을 메뉴 한 번으로 만들고 TitleSceneUI 칸에 연결하는 에디터 도구.
// 메뉴: Yggdrasil > 타이틀 방 코드 창 만들기 (Title 씬을 연 상태에서 실행)
// 이미 연결된 칸은 건드리지 않고, 비어 있는 칸만 채운다. 만든 창은 꺼진 상태로 둔다.
// Multi Play Button 칸이 비어 있으면 같은 Canvas 안의 "Multi Play Button" 오브젝트를 찾아 연결한다.
// 창에 EscapeButtonClick 을 붙여 ESC 로 취소 버튼을 누르게 하고, PauseMenuManager 감시 목록에 JoinPanel 을 넣는다.
// 실행 후 Ctrl+Z 로 되돌릴 수 있고, 씬 저장(Ctrl+S)은 직접 해야 한다.
// 담당: 김보민

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TitleJoinPanelBuilder
{
    private const string MENU_PATH = "Yggdrasil/타이틀 방 코드 창 만들기";
    private const string PANEL_NAME = "JoinPanel";

    [MenuItem(MENU_PATH)]
    private static void Build()
    {
        TitleSceneUI titleUI = Object.FindFirstObjectByType<TitleSceneUI>(FindObjectsInactive.Include);
        if (titleUI == null)
        {
            EditorUtility.DisplayDialog("방 코드 창 만들기", "TitleSceneUI 를 찾지 못했어요. Title 씬을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        SerializedObject so = new SerializedObject(titleUI);
        Button singleButton = so.FindProperty("singlePlayButton").objectReferenceValue as Button;

        // 창을 넣을 Canvas (혼자 하기 버튼이 있는 Canvas 우선)
        Canvas canvas = null;
        if (singleButton != null)
        {
            canvas = singleButton.GetComponentInParent<Canvas>(true);
        }
        if (canvas == null)
        {
            canvas = Object.FindFirstObjectByType<Canvas>();
        }
        if (canvas == null)
        {
            EditorUtility.DisplayDialog("방 코드 창 만들기", "Canvas 를 찾지 못했어요.", "확인");
            return;
        }
        canvas = canvas.rootCanvas;

        // 버튼 글자와 같은 폰트를 쓴다 (한글 폰트가 깨지지 않게)
        TMP_FontAsset font = null;
        if (singleButton != null)
        {
            TMP_Text buttonText = singleButton.GetComponentInChildren<TMP_Text>(true);
            if (buttonText != null)
            {
                font = buttonText.font;
            }
        }

        Undo.SetCurrentGroupName("타이틀 방 코드 창 만들기");
        int undoGroup = Undo.GetCurrentGroup();

        // 멀티 버튼 칸이 비어 있으면 이름으로 찾아 연결
        SerializedProperty multiProp = so.FindProperty("multiPlayButton");
        if (multiProp.objectReferenceValue == null)
        {
            Transform multiTr = FindChildByName(canvas.transform, "Multi Play Button");
            if (multiTr != null)
            {
                multiProp.objectReferenceValue = multiTr.GetComponent<Button>();
            }
        }

        // 창이 이미 연결돼 있으면 새로 만들지 않는다
        SerializedProperty panelProp = so.FindProperty("joinPanel");
        GameObject panel = panelProp.objectReferenceValue as GameObject;
        bool bCreated = false;
        if (panel == null)
        {
            Transform existing = FindChildByName(canvas.transform, PANEL_NAME);
            if (existing != null)
            {
                panel = existing.gameObject;
            }
            else
            {
                panel = CreatePanel(canvas.transform, font);
                Undo.RegisterCreatedObjectUndo(panel, "방 코드 창 만들기");
                bCreated = true;
            }
            panelProp.objectReferenceValue = panel;
        }

        // 창 안의 부품을 이름으로 찾아 비어 있는 칸만 채운다
        FillIfEmpty(so, "roomCodeInput", FindComponent<TMP_InputField>(panel.transform, "RoomCodeInput"));
        FillIfEmpty(so, "joinConfirmButton", FindComponent<Button>(panel.transform, "JoinConfirmButton"));
        FillIfEmpty(so, "joinCancelButton", FindComponent<Button>(panel.transform, "JoinCancelButton"));
        FillIfEmpty(so, "joinMessageText", FindComponent<TMP_Text>(panel.transform, "JoinMessageText"));

        Undo.RecordObject(titleUI, "방 코드 창 연결");
        so.ApplyModifiedProperties();

        // ESC 로 취소 버튼을 누르게 (없을 때만 붙인다)
        Button cancelButton = so.FindProperty("joinCancelButton").objectReferenceValue as Button;
        EscapeButtonClick escClick = panel.GetComponent<EscapeButtonClick>();
        if (escClick == null)
        {
            escClick = Undo.AddComponent<EscapeButtonClick>(panel);
        }
        SerializedObject escSo = new SerializedObject(escClick);
        SerializedProperty escTarget = escSo.FindProperty("targetButton");
        if (escTarget.objectReferenceValue == null && cancelButton != null)
        {
            escTarget.objectReferenceValue = cancelButton;
            escSo.ApplyModifiedProperties();
        }

        // ESC 를 누를 때 설정창이 같이 열리지 않도록 PauseMenuManager 감시 목록에 창 이름 추가
        bool bWatched = AddWatchedPanelName(PANEL_NAME);

        // 처음에는 꺼진 상태 (코드가 열고 닫음)
        if (panel.activeSelf == true)
        {
            Undo.RecordObject(panel, "방 코드 창 끄기");
            panel.SetActive(false);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(titleUI.gameObject.scene);
        Selection.activeGameObject = panel;

        string sMulti = multiProp.objectReferenceValue != null ? "연결됨" : "못 찾음 (직접 끌어다 넣어 주세요)";
        string sPanel = bCreated == true ? "새로 만듦" : "기존 창 사용";
        string sWatched = bWatched == true ? "등록됨" : "PauseMenuManager 를 못 찾음 (직접 추가해 주세요)";
        EditorUtility.DisplayDialog("방 코드 창 만들기",
            "방 코드 창: " + sPanel + "\n멀티 버튼: " + sMulti + "\nESC 닫기: 연결됨\nESC 감시 목록: " + sWatched + "\n\n씬을 저장(Ctrl+S)해 주세요.", "확인");
    }

    // PauseMenuManager 의 watchedPanelNames 에 이름이 없으면 추가 (찾았으면 true)
    private static bool AddWatchedPanelName(string panelName)
    {
        PauseMenuManager pause = Object.FindFirstObjectByType<PauseMenuManager>(FindObjectsInactive.Include);
        if (pause == null)
        {
            return false;
        }

        SerializedObject pauseSo = new SerializedObject(pause);
        SerializedProperty list = pauseSo.FindProperty("watchedPanelNames");
        if (list == null)
        {
            return false;
        }

        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).stringValue == panelName)
            {
                return true;
            }
        }

        list.arraySize = list.arraySize + 1;
        list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = panelName;
        pauseSo.ApplyModifiedProperties();
        return true;
    }

    // 창 전체를 만든다 (어두운 배경, 가운데 상자, 제목, 입력칸, 안내 문구, 참가/취소 버튼)
    private static GameObject CreatePanel(Transform parent, TMP_FontAsset font)
    {
        TMP_DefaultControls.Resources res = new TMP_DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        res.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");

        // 화면 전체를 덮는 어두운 배경 (뒤의 타이틀 버튼 클릭을 막는다)
        GameObject panel = new GameObject(PANEL_NAME, typeof(RectTransform), typeof(Image));
        panel.layer = parent.gameObject.layer;
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

        // 가운데 상자
        GameObject box = new GameObject("Box", typeof(RectTransform), typeof(Image));
        box.layer = panel.layer;
        RectTransform boxRect = box.GetComponent<RectTransform>();
        boxRect.SetParent(panelRect, false);
        boxRect.sizeDelta = new Vector2(600f, 360f);
        Image boxImage = box.GetComponent<Image>();
        boxImage.sprite = res.background;
        boxImage.type = Image.Type.Sliced;
        boxImage.color = new Color(0.12f, 0.12f, 0.14f, 0.96f);

        // 제목
        TMP_Text title = CreateText("TitleText", boxRect, font, "방 코드 입력", 34f);
        SetRect(title.rectTransform, new Vector2(0f, 130f), new Vector2(520f, 50f));

        // 코드 입력칸 (6자리 영문과 숫자)
        GameObject inputObj = TMP_DefaultControls.CreateInputField(res);
        inputObj.name = "RoomCodeInput";
        SetLayerRecursive(inputObj, panel.layer);
        RectTransform inputRect = inputObj.GetComponent<RectTransform>();
        inputRect.SetParent(boxRect, false);
        SetRect(inputRect, new Vector2(0f, 50f), new Vector2(360f, 64f));
        TMP_InputField input = inputObj.GetComponent<TMP_InputField>();
        input.characterLimit = 6;
        input.contentType = TMP_InputField.ContentType.Alphanumeric;
        if (input.textComponent != null)
        {
            input.textComponent.fontSize = 32f;
            input.textComponent.alignment = TextAlignmentOptions.Center;
        }
        TMP_Text placeholder = input.placeholder as TMP_Text;
        if (placeholder != null)
        {
            placeholder.text = "6자리 코드";
            placeholder.fontSize = 28f;
            placeholder.alignment = TextAlignmentOptions.Center;
        }

        // 안내 문구 (접속 중, 실패 이유. 두 줄까지)
        TMP_Text message = CreateText("JoinMessageText", boxRect, font, "", 22f);
        SetRect(message.rectTransform, new Vector2(0f, -30f), new Vector2(520f, 64f));
        message.color = new Color(1f, 0.85f, 0.55f, 1f);

        // 참가, 취소 버튼
        CreateButton("JoinConfirmButton", boxRect, res, font, "참가", new Vector2(-110f, -120f), panel.layer);
        CreateButton("JoinCancelButton", boxRect, res, font, "취소", new Vector2(110f, -120f), panel.layer);

        // 입력칸, 버튼 안의 글자도 같은 폰트로
        if (font != null)
        {
            TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = font;
            }
        }

        return panel;
    }

    private static TMP_Text CreateText(string name, RectTransform parent, TMP_FontAsset font, string text, float size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateButton(string name, RectTransform parent, TMP_DefaultControls.Resources res, TMP_FontAsset font, string label, Vector2 pos, int layer)
    {
        GameObject obj = TMP_DefaultControls.CreateButton(res);
        obj.name = name;
        SetLayerRecursive(obj, layer);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, pos, new Vector2(180f, 58f));

        TMP_Text text = obj.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = 26f;
            text.color = new Color(0.1f, 0.1f, 0.1f, 1f);
            if (font != null)
            {
                text.font = font;
            }
        }
    }

    // 가운데 기준 위치와 크기
    private static void SetRect(RectTransform rect, Vector2 pos, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
    }

    private static void SetLayerRecursive(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    // 칸이 비어 있을 때만 값을 넣는다
    private static void FillIfEmpty(SerializedObject so, string field, Object value)
    {
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null || prop.objectReferenceValue != null || value == null)
        {
            return;
        }
        prop.objectReferenceValue = value;
    }

    private static T FindComponent<T>(Transform root, string name) where T : Component
    {
        Transform found = FindChildByName(root, name);
        if (found == null)
        {
            return null;
        }
        return found.GetComponent<T>();
    }

    // 꺼진 자식까지 포함해 이름으로 찾는다
    private static Transform FindChildByName(Transform root, string name)
    {
        if (root.name == name)
        {
            return root;
        }
        foreach (Transform child in root)
        {
            Transform found = FindChildByName(child, name);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
}
