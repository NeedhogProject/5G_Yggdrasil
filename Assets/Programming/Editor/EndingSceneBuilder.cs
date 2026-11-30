// EndingSceneBuilder.cs
// 엔딩 씬(Assets/Scenes/Ending.unity)을 메뉴 한 번으로 만드는 에디터 도구.
// 메뉴: Yggdrasil > 엔딩 씬 만들기
// 만드는 것: 카메라, EventSystem, 엔딩 Canvas(검은 배경, 크로스페이드용 이미지 2장, 하단 문구, 타이틀 복귀 버튼),
//            CutscenePlayer 와 EndingUI 를 붙이고 칸을 모두 연결한 뒤 빌드 설정(씬 목록)에 등록한다.
// 엔딩 문구는 EndingUI 에 미리 채워져 있으니, 만든 뒤 EndingUI 의 Solo/Duo Panels 에 이미지만 넣으면 된다.
// 담당: 김보민

using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EndingSceneBuilder
{
    private const string MENU_PATH = "Yggdrasil/엔딩 씬 만들기";
    private const string SCENE_PATH = "Assets/Scenes/Ending.unity";

    [MenuItem(MENU_PATH)]
    private static void Build()
    {
        if (File.Exists(SCENE_PATH) == true)
        {
            bool bOverwrite = EditorUtility.DisplayDialog("엔딩 씬 만들기",
                "이미 Ending 씬이 있어요. 새로 만들면 지금 Ending 씬 내용(넣어둔 이미지 포함)이 사라져요.\n새로 만들까요?",
                "새로 만들기", "취소");
            if (bOverwrite == false)
            {
                return;
            }
        }

        // 지금 열린 씬에 저장 안 한 변경이 있으면 먼저 물어본다
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        CreateEventSystem();

        TMP_FontAsset font = FindKoreanFont();
        Canvas canvas = CreateCanvas();
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();

        // 검은 배경 (첫 컷이 검은 화면에서 서서히 나타남)
        Image background = CreateImage("Background", canvasRect, Color.black);
        Stretch(background.rectTransform);

        // 크로스페이드용 이미지 2장 (같은 위치에 겹침)
        Image layerA = CreateImage("ImageLayerA", canvasRect, new Color(1f, 1f, 1f, 0f));
        Stretch(layerA.rectTransform);
        layerA.preserveAspect = true;
        Image layerB = CreateImage("ImageLayerB", canvasRect, new Color(1f, 1f, 1f, 0f));
        Stretch(layerB.rectTransform);
        layerB.preserveAspect = true;

        // 하단 문구 띠 (반투명 배경 + 문구)
        Image textBand = CreateImage("TextBand", canvasRect, new Color(0f, 0f, 0f, 0.55f));
        RectTransform bandRect = textBand.rectTransform;
        bandRect.anchorMin = new Vector2(0f, 0f);
        bandRect.anchorMax = new Vector2(1f, 0f);
        bandRect.pivot = new Vector2(0.5f, 0f);
        bandRect.anchoredPosition = new Vector2(0f, 60f);
        bandRect.sizeDelta = new Vector2(0f, 180f);
        CanvasGroup textGroup = textBand.gameObject.AddComponent<CanvasGroup>();
        textGroup.alpha = 0f;
        textGroup.blocksRaycasts = false;

        TextMeshProUGUI dialogue = CreateText("DialogueText", bandRect, font, "", 40f);
        Stretch(dialogue.rectTransform);
        dialogue.rectTransform.offsetMin = new Vector2(120f, 20f);
        dialogue.rectTransform.offsetMax = new Vector2(-120f, -20f);
        dialogue.textWrappingMode = TextWrappingModes.Normal;

        // 타이틀 복귀 버튼 (컷신이 끝나면 EndingUI 가 켠다)
        Button returnButton = CreateButton(canvasRect, font);

        // 컷신 재생기와 엔딩 진행 스크립트
        GameObject endingObj = new GameObject("EndingUI");
        endingObj.transform.SetParent(canvasRect, false);
        CutscenePlayer player = endingObj.AddComponent<CutscenePlayer>();
        player.imageLayerA = layerA;
        player.imageLayerB = layerB;
        player.dialogueText = dialogue;
        player.textGroup = textGroup;

        EndingUI ending = endingObj.AddComponent<EndingUI>();
        ending.returnButton = returnButton;
        SerializedObject endingSo = new SerializedObject(ending);
        endingSo.FindProperty("cutscenePlayer").objectReferenceValue = player;
        endingSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        bool bAdded = AddToBuildSettings(SCENE_PATH);
        Selection.activeGameObject = endingObj;

        string sFont = font != null ? font.name : "기본 폰트 (한글이 네모로 보이면 폰트를 바꿔 주세요)";
        string sBuild = bAdded == true ? "씬 목록에 추가함" : "이미 씬 목록에 있음";
        EditorUtility.DisplayDialog("엔딩 씬 만들기",
            "Ending 씬을 만들었어요.\n빌드 설정: " + sBuild + "\n폰트: " + sFont +
            "\n\nEndingUI 의 Solo Panels(혼자) / Duo Panels(둘이) 에 컷마다 이미지를 넣어 주세요.", "확인");
    }

    private static void CreateCamera()
    {
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camObj.AddComponent<AudioListener>();
    }

    private static void CreateEventSystem()
    {
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();
    }

    // 다른 씬의 HUD 보다 위에 그려지도록 정렬 순서를 높게 둔다
    private static Canvas CreateCanvas()
    {
        GameObject canvasObj = new GameObject("EndingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static Image CreateImage(string name, RectTransform parent, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.layer = parent.gameObject.layer;
        obj.GetComponent<RectTransform>().SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, TMP_FontAsset font, string text, float size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.layer = parent.gameObject.layer;
        obj.GetComponent<RectTransform>().SetParent(parent, false);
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

    // 오른쪽 아래 타이틀 복귀 버튼
    private static Button CreateButton(RectTransform parent, TMP_FontAsset font)
    {
        TMP_DefaultControls.Resources res = new TMP_DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject obj = TMP_DefaultControls.CreateButton(res);
        obj.name = "ReturnButton";
        obj.layer = parent.gameObject.layer;
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-60f, 60f);
        rect.sizeDelta = new Vector2(260f, 70f);

        TMP_Text label = obj.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.gameObject.layer = parent.gameObject.layer;
            label.text = "타이틀로";
            label.fontSize = 30f;
            label.color = new Color(0.1f, 0.1f, 0.1f, 1f);
            if (font != null)
            {
                label.font = font;
            }
        }

        obj.SetActive(false);
        return obj.GetComponent<Button>();
    }

    // 한글을 쓸 수 있는 TMP 폰트를 프로젝트에서 찾는다 (없으면 null)
    private static TMP_FontAsset FindKoreanFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                continue;
            }
            if (font.HasCharacter('세', false, true) == true)
            {
                return font;
            }
        }
        return null;
    }

    // 빌드 설정 씬 목록에 없으면 추가 (추가했으면 true)
    private static bool AddToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == scenePath)
            {
                if (scenes[i].enabled == false)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                }
                return false;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return true;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
