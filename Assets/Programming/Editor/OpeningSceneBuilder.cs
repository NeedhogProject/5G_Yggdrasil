// OpeningSceneBuilder.cs
// 오프닝 씬(Assets/Scenes/Opening.unity)을 메뉴 한 번으로 만들고, 엔딩 씬에 건너뛰기 버튼을 넣는 에디터 도구 (12.10)
// 메뉴: Yggdrasil > 오프닝 씬 만들기
//  - 엔딩 씬과 같은 구성: 카메라, EventSystem, Canvas(검은 배경, 크로스페이드용 이미지 2장, 하단 문구 띠)
//  - CutscenePlayer 와 OpeningUI 를 붙이고, Opening 폴더의 그림 4장과 임시 문구를 컷에 넣는다
//  - 오른쪽 위 건너뛰기 버튼 (새 둥근 버튼 그림)
//  - 빌드 설정(씬 목록)에 등록. 새 캐릭터로 시작하면 GameManager 가 이 씬을 먼저 연다
// 메뉴: Yggdrasil > 엔딩 씬에 건너뛰기 버튼 넣기
//  - Ending 씬을 열어 같은 모양의 건너뛰기 버튼을 넣고 EndingUI 에 연결한 뒤 저장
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

public static class OpeningSceneBuilder
{
    private const string SCENE_PATH = "Assets/Scenes/Opening.unity";
    private const string ENDING_SCENE_PATH = "Assets/Scenes/Ending.unity";
    private const string IMAGE_DIR = "Assets/Programming/UI/Images/Opening/";
    private const string BUTTON_SPRITE = "Assets/Programming/UI/Images/UI/UI_버튼_둥근.png";
    private const string SKIP_NAME = "SkipButton";

    private static readonly Color TEXT_DARK = new Color(0.24f, 0.17f, 0.13f, 1f);   // 밝은 버튼 위 글씨

    // 임시 문구 (기획 문구를 받으면 OpeningUI 의 Panels 에서 바꾸면 됨)
    private static readonly string[] DEFAULT_LINES =
    {
        "세계수 위그드라실의 뿌리가 검게 물들기 시작했다.",
        "뿌리를 지키던 기사단은 하나둘 쓰러졌고, 사람들은 그 이름을 잊어 갔다.",
        "그리고 한 기사는 죽음과 깨어남을 끝없이 되풀이하고 있었다.",
        "다시 눈을 뜬 기사는, 세계수의 뿌리로 향한다."
    };

    [MenuItem("Yggdrasil/오프닝 씬 만들기")]
    private static void BuildOpening()
    {
        if (File.Exists(SCENE_PATH) == true)
        {
            bool bOverwrite = EditorUtility.DisplayDialog("오프닝 씬 만들기",
                "이미 Opening 씬이 있어요. 새로 만들면 지금 Opening 씬 내용이 사라져요.\n새로 만들까요?",
                "새로 만들기", "취소");
            if (bOverwrite == false)
            {
                return;
            }
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        CreateEventSystem();

        TMP_FontAsset font = FindKoreanFont();
        Canvas canvas = CreateCanvas("OpeningCanvas");
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();

        // 검은 배경
        Image background = CreateImage("Background", canvasRect, Color.black);
        Stretch(background.rectTransform);

        // 크로스페이드용 이미지 2장
        Image layerA = CreateImage("ImageLayerA", canvasRect, new Color(1f, 1f, 1f, 0f));
        Stretch(layerA.rectTransform);
        layerA.preserveAspect = true;
        Image layerB = CreateImage("ImageLayerB", canvasRect, new Color(1f, 1f, 1f, 0f));
        Stretch(layerB.rectTransform);
        layerB.preserveAspect = true;

        // 하단 문구 띠 (엔딩과 같음)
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

        TextMeshProUGUI dialogue = CreateText("DialogueText", bandRect, font, "", 40f, Color.white);
        Stretch(dialogue.rectTransform);
        dialogue.rectTransform.offsetMin = new Vector2(120f, 20f);
        dialogue.rectTransform.offsetMax = new Vector2(-120f, -20f);
        dialogue.textWrappingMode = TextWrappingModes.Normal;

        Button skip = CreateSkipButton(canvasRect, font);

        // 컷신 재생기와 오프닝 진행 스크립트
        GameObject openingObj = new GameObject("OpeningUI");
        openingObj.transform.SetParent(canvasRect, false);
        CutscenePlayer player = openingObj.AddComponent<CutscenePlayer>();
        player.imageLayerA = layerA;
        player.imageLayerB = layerB;
        player.dialogueText = dialogue;
        player.textGroup = textGroup;

        OpeningUI opening = openingObj.AddComponent<OpeningUI>();
        opening.skipButton = skip;
        SerializedObject so = new SerializedObject(opening);
        so.FindProperty("cutscenePlayer").objectReferenceValue = player;
        int nImages = FillPanels(so.FindProperty("panels"));
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        bool bAdded = AddToBuildSettings(SCENE_PATH);
        Selection.activeGameObject = openingObj;

        EditorUtility.DisplayDialog("오프닝 씬 만들기",
            "Opening 씬을 만들었어요.\n컷 그림 " + nImages + "장 연결\n빌드 설정: " + (bAdded == true ? "씬 목록에 추가함" : "이미 씬 목록에 있음") +
            "\n\n문구는 임시예요. OpeningUI 의 Panels 에서 컷마다 바꿀 수 있어요.\n새 캐릭터로 시작하면 이 오프닝이 나온 뒤 마을로 갑니다.", "확인");
    }

    [MenuItem("Yggdrasil/엔딩 씬에 건너뛰기 버튼 넣기")]
    private static void AddSkipToEnding()
    {
        if (File.Exists(ENDING_SCENE_PATH) == false)
        {
            EditorUtility.DisplayDialog("엔딩 건너뛰기 버튼", "Ending 씬이 없어요. 먼저 엔딩 씬 만들기를 실행해 주세요.", "확인");
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ENDING_SCENE_PATH, OpenSceneMode.Single);
        EndingUI ending = Object.FindFirstObjectByType<EndingUI>(FindObjectsInactive.Include);
        if (ending == null)
        {
            EditorUtility.DisplayDialog("엔딩 건너뛰기 버튼", "Ending 씬에서 EndingUI 를 찾지 못했어요.", "확인");
            return;
        }

        Canvas canvas = ending.GetComponentInParent<Canvas>(true);
        RectTransform canvasRect = canvas != null ? canvas.rootCanvas.GetComponent<RectTransform>() : null;
        if (canvasRect == null)
        {
            return;
        }

        // 이미 있으면 지우고 새로 (모양 통일)
        Transform old = canvasRect.Find(SKIP_NAME);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        Button skip = CreateSkipButton(canvasRect, FindKoreanFont());
        ending.skipButton = skip;
        EditorUtility.SetDirty(ending);

        // 타이틀 복귀 버튼도 같은 둥근 버튼 모양으로
        if (ending.returnButton != null)
        {
            StyleButton(ending.returnButton);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("엔딩 건너뛰기 버튼", "Ending 씬 오른쪽 위에 건너뛰기 버튼을 넣고 저장했어요.", "확인");
    }

    // 컷 목록에 그림과 임시 문구 채우기 (그림 수 반환)
    private static int FillPanels(SerializedProperty _panels)
    {
        List<Sprite> sprites = LoadOpeningSprites();
        int nCount = Mathf.Max(sprites.Count, DEFAULT_LINES.Length);
        _panels.arraySize = nCount;
        for (int i = 0; i < nCount; i++)
        {
            SerializedProperty panel = _panels.GetArrayElementAtIndex(i);
            panel.FindPropertyRelative("image").objectReferenceValue = i < sprites.Count ? sprites[i] : null;
            panel.FindPropertyRelative("text").stringValue = i < DEFAULT_LINES.Length ? DEFAULT_LINES[i] : "";
        }
        return sprites.Count;
    }

    // Opening 폴더의 그림을 이름순으로, Sprite 로 설정해서 불러오기
    private static List<Sprite> LoadOpeningSprites()
    {
        List<Sprite> result = new List<Sprite>();
        if (AssetDatabase.IsValidFolder(IMAGE_DIR.TrimEnd('/')) == false)
        {
            return result;
        }
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new string[] { IMAGE_DIR.TrimEnd('/') });
        List<string> paths = new List<string>();
        for (int i = 0; i < guids.Length; i++)
        {
            paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
        }
        paths.Sort();
        for (int i = 0; i < paths.Count; i++)
        {
            TextureImporter imp = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize < 2048))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
            if (sp != null)
            {
                result.Add(sp);
            }
        }
        return result;
    }

    // 오른쪽 위 건너뛰기 버튼
    private static Button CreateSkipButton(RectTransform _parent, TMP_FontAsset _font)
    {
        GameObject obj = new GameObject(SKIP_NAME, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.layer = _parent.gameObject.layer;
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(_parent, false);
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-50f, -40f);
        rect.sizeDelta = new Vector2(220f, 64f);
        Button btn = obj.GetComponent<Button>();
        btn.targetGraphic = obj.GetComponent<Image>();

        TextMeshProUGUI label = CreateText("Text (TMP)", rect, _font, "건너뛰기", 30f, TEXT_DARK);
        Stretch(label.rectTransform);

        StyleButton(btn);
        return btn;
    }

    // 새 둥근 버튼 그림, 9칸 자르기, 진한 글씨
    private static void StyleButton(Button _btn)
    {
        Image img = _btn.targetGraphic as Image;
        if (img == null)
        {
            img = _btn.GetComponent<Image>();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BUTTON_SPRITE);
        if (img != null && sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;
            float fH = img.rectTransform.rect.height;
            if (fH > 1f && sprite.border.y + sprite.border.w > 0f)
            {
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, (sprite.border.y + sprite.border.w) / (fH * 0.5f));
            }
            EditorUtility.SetDirty(img);
        }
        TMP_Text[] texts = _btn.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i].color = TEXT_DARK;
            EditorUtility.SetDirty(texts[i]);
        }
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
    private static Canvas CreateCanvas(string _sName)
    {
        GameObject canvasObj = new GameObject(_sName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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

    private static Image CreateImage(string _sName, RectTransform _parent, Color _color)
    {
        GameObject obj = new GameObject(_sName, typeof(RectTransform), typeof(Image));
        obj.layer = _parent.gameObject.layer;
        obj.GetComponent<RectTransform>().SetParent(_parent, false);
        Image img = obj.GetComponent<Image>();
        img.color = _color;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI CreateText(string _sName, RectTransform _parent, TMP_FontAsset _font, string _sText, float _fSize, Color _color)
    {
        GameObject obj = new GameObject(_sName, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.layer = _parent.gameObject.layer;
        obj.GetComponent<RectTransform>().SetParent(_parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (_font != null)
        {
            tmp.font = _font;
        }
        tmp.text = _sText;
        tmp.fontSize = _fSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = _color;
        tmp.raycastTarget = false;
        return tmp;
    }

    // 한글을 쓸 수 있는 TMP 폰트 (을유체 우선)
    private static TMP_FontAsset FindKoreanFont()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        TMP_FontAsset found = null;
        for (int i = 0; i < guids.Length; i++)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (font == null || font.HasCharacter('세', false, true) == false)
            {
                continue;
            }
            if (font.name.Contains("Eulyoo") == true)
            {
                return font;
            }
            if (found == null)
            {
                found = font;
            }
        }
        return found;
    }

    private static bool AddToBuildSettings(string _sPath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == _sPath)
            {
                if (scenes[i].enabled == false)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                }
                return false;
            }
        }
        scenes.Add(new EditorBuildSettingsScene(_sPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return true;
    }

    private static void Stretch(RectTransform _rect)
    {
        _rect.anchorMin = Vector2.zero;
        _rect.anchorMax = Vector2.one;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
