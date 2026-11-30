// StemSetupTool.cs
// 2층 리뉴얼 맵에 줄기 4개(StemConnector)를 다시 놓는 에디터 도구.
// 메뉴: Yggdrasil > 2층 줄기 다시 놓기 (Floor_2 씬을 연 상태, 플레이 중이 아닐 때)
// 하는 일:
//   1. Map 안의 줄기 모델 4묶음(Cube.094 + Cylinder.070 + Retopo_Cylinder.004, 뒤에 (1)(2)(3))을 찾는다
//   2. 각 줄기 자리에 Stem_북/남/동/서 오브젝트를 만들고 StemConnector(위/아래 선택), 트리거 콜라이더, 상호작용 힌트를 붙인다
//      방향은 4개 줄기의 가운데를 기준으로 +Z 북, -Z 남, +X 동, -X 서
//   3. 위/아래 선택 창(StemChoiceCanvas)을 만들고 4개 줄기에 연결한다
//   4. StemManager 의 Stems 목록을 북, 남, 동, 서 순서로 채운다
// 다시 실행하면 만든 것을 지우고 새로 만든다. 씬 저장(Ctrl+S)은 직접 한다. Ctrl+Z 로 되돌릴 수 있다.
// 담당: 김보민

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StemSetupTool
{
    private const string MENU_PATH = "Yggdrasil/2층 줄기 다시 놓기";
    private const string MAP_NAME = "Map";
    private const string CANVAS_NAME = "StemChoiceCanvas";
    private const string PANEL_NAME = "StemChoicePanel";
    private const string HINT_TEXT = "E - 줄기 사용";

    // 줄기 모델 조각 이름 (뒤에 붙는 번호만 다름)
    private static readonly string[] PIECE_NAMES = new string[] { "Cube.094", "Cylinder.070", "Retopo_Cylinder.004" };
    private static readonly string[] SUFFIXES = new string[] { "", " (1)", " (2)", " (3)" };

    // StemDirection 값 (StemConnector.cs 와 같은 순서)
    private const int DIR_NORTH = 0;
    private const int DIR_SOUTH = 1;
    private const int DIR_EAST = 2;
    private const int DIR_WEST = 3;
    private const int MODE_UP_OR_DOWN = 1;

    private class StemSpot
    {
        public List<GameObject> pieces = new List<GameObject>();
        public Bounds bounds;
        public int direction;
    }

    [MenuItem(MENU_PATH)]
    private static void Setup()
    {
        if (EditorApplication.isPlaying == true)
        {
            EditorUtility.DisplayDialog("줄기 다시 놓기", "플레이를 멈춘 뒤 실행해 주세요.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        StemManager manager = Object.FindFirstObjectByType<StemManager>(FindObjectsInactive.Include);
        GameObject map = FindRoot(scene, MAP_NAME);
        if (manager == null || map == null)
        {
            EditorUtility.DisplayDialog("줄기 다시 놓기", "열린 씬에서 StemManager 또는 Map 을 찾지 못했어요. Floor_2 씬을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        // 1. 줄기 모델 찾기
        List<StemSpot> spots = FindSpots(map.transform);
        if (spots.Count != 4)
        {
            EditorUtility.DisplayDialog("줄기 다시 놓기", "줄기 모델을 4개 찾아야 하는데 " + spots.Count.ToString() + "개만 찾았어요.\n(Cube.094, Cylinder.070, Retopo_Cylinder.004 이름 확인)", "확인");
            return;
        }
        AssignDirections(spots);

        // 다시 실행 대비: 예전에 만든 줄기 지우기
        RemoveOldStems(manager.transform);

        // 3. 위/아래 선택 창
        GameObject panel = BuildChoicePanel(scene);

        // 2. 줄기 만들기
        StemConnector[] ordered = new StemConnector[4];
        for (int i = 0; i < spots.Count; i++)
        {
            StemConnector stem = CreateStem(spots[i], manager.transform, panel);
            ordered[spots[i].direction] = stem;
        }

        // 4. StemManager 목록 (북, 남, 동, 서)
        SerializedObject so = new SerializedObject(manager);
        SerializedProperty stemsProp = so.FindProperty("stems");
        stemsProp.ClearArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            stemsProp.InsertArrayElementAtIndex(i);
            stemsProp.GetArrayElementAtIndex(i).objectReferenceValue = ordered[i];
        }
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        string message = "줄기 4개(북/남/동/서)를 놓고 위/아래 선택 창을 연결했어요.\nCtrl+S 로 저장해 주세요.";
        EditorUtility.DisplayDialog("줄기 다시 놓기", message, "확인");
        Debug.Log("[StemSetupTool] " + message);
    }

    // Map 안에서 줄기 모델 4묶음 찾기
    private static List<StemSpot> FindSpots(Transform map)
    {
        List<StemSpot> spots = new List<StemSpot>();
        Transform[] all = map.GetComponentsInChildren<Transform>(true);

        for (int s = 0; s < SUFFIXES.Length; s++)
        {
            StemSpot spot = new StemSpot();
            for (int p = 0; p < PIECE_NAMES.Length; p++)
            {
                string wanted = PIECE_NAMES[p] + SUFFIXES[s];
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == wanted)
                    {
                        spot.pieces.Add(all[i].gameObject);
                        break;
                    }
                }
            }

            if (spot.pieces.Count == 0)
            {
                continue;
            }
            spot.bounds = GetBounds(spot.pieces);
            spots.Add(spot);
        }
        return spots;
    }

    // 4개 줄기 가운데를 기준으로 방향 정하기 (가로가 더 멀면 동/서, 세로가 더 멀면 북/남)
    private static void AssignDirections(List<StemSpot> spots)
    {
        Vector3 center = Vector3.zero;
        for (int i = 0; i < spots.Count; i++)
        {
            center = center + spots[i].bounds.center;
        }
        center = center / spots.Count;

        for (int i = 0; i < spots.Count; i++)
        {
            Vector3 offset = spots[i].bounds.center - center;
            if (Mathf.Abs(offset.x) > Mathf.Abs(offset.z))
            {
                spots[i].direction = offset.x > 0f ? DIR_EAST : DIR_WEST;
            }
            else
            {
                spots[i].direction = offset.z > 0f ? DIR_NORTH : DIR_SOUTH;
            }
        }
    }

    private static string DirectionName(int direction)
    {
        if (direction == DIR_NORTH)
        {
            return "North";
        }
        if (direction == DIR_SOUTH)
        {
            return "South";
        }
        if (direction == DIR_EAST)
        {
            return "East";
        }
        return "West";
    }

    private static void RemoveOldStems(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("Stem_") == true && child.GetComponent<StemConnector>() != null)
            {
                Undo.DestroyObjectImmediate(child.gameObject);
            }
        }
    }

    // 줄기 하나 만들기 (모델 바닥 가운데에 놓고, 모델보다 조금 큰 트리거 상자)
    private static StemConnector CreateStem(StemSpot spot, Transform parent, GameObject panel)
    {
        GameObject go = new GameObject("Stem_" + DirectionName(spot.direction));
        Undo.RegisterCreatedObjectUndo(go, "줄기 다시 놓기");
        go.transform.SetParent(parent, true);

        Bounds b = spot.bounds;
        go.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        Vector3 lossy = go.transform.lossyScale;
        Vector3 size = new Vector3(b.size.x + 4f, b.size.y + 2f, b.size.z + 4f);
        box.size = new Vector3(size.x / Mathf.Abs(lossy.x), size.y / Mathf.Abs(lossy.y), size.z / Mathf.Abs(lossy.z));
        box.center = new Vector3(0f, (b.size.y * 0.5f) / Mathf.Abs(lossy.y), 0f);

        StemConnector stem = go.AddComponent<StemConnector>();
        SerializedObject stemSo = new SerializedObject(stem);
        stemSo.FindProperty("direction").enumValueIndex = spot.direction;
        stemSo.FindProperty("stemMode").enumValueIndex = MODE_UP_OR_DOWN;
        stemSo.FindProperty("interactRange").floatValue = 4f;
        stemSo.FindProperty("transitionDelay").floatValue = 1.5f;
        stemSo.FindProperty("directionChoicePanel").objectReferenceValue = panel;
        stemSo.ApplyModifiedProperties();

        InteractableHighlight highlight = go.AddComponent<InteractableHighlight>();
        SerializedObject hSo = new SerializedObject(highlight);
        hSo.FindProperty("showPrompt").boolValue = true;
        hSo.FindProperty("promptHeightOffset").floatValue = 3f;
        hSo.FindProperty("interactHintText").stringValue = HINT_TEXT;
        SerializedProperty objs = hSo.FindProperty("highlightObjects");
        objs.ClearArray();
        for (int i = 0; i < spot.pieces.Count; i++)
        {
            objs.InsertArrayElementAtIndex(i);
            objs.GetArrayElementAtIndex(i).objectReferenceValue = spot.pieces[i];
        }
        hSo.ApplyModifiedProperties();

        return stem;
    }

    // 위/아래 선택 창 (이미 있으면 그대로 사용)
    private static GameObject BuildChoicePanel(Scene scene)
    {
        GameObject existingCanvas = FindRoot(scene, CANVAS_NAME);
        if (existingCanvas != null)
        {
            Transform existingPanel = existingCanvas.transform.Find(PANEL_NAME);
            if (existingPanel != null)
            {
                return existingPanel.gameObject;
            }
            Undo.DestroyObjectImmediate(existingCanvas);
        }

        TMP_FontAsset font = FindKoreanFont();

        GameObject canvasObj = new GameObject(CANVAS_NAME, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObj, "줄기 선택 창");
        SceneManager.MoveGameObjectToScene(canvasObj, scene);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject(PANEL_NAME, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(560f, 280f);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.06f, 0.92f);

        CreateText(panel.transform, "Title", "어디로 갈까?", new Vector2(0f, 80f), new Vector2(500f, 60f), 38f, font);
        Button up = CreateButton(panel.transform, "UpButton", "위층으로", new Vector2(-130f, -20f), new Vector2(220f, 70f), font);
        Button down = CreateButton(panel.transform, "DownButton", "아래층으로", new Vector2(130f, -20f), new Vector2(220f, 70f), font);
        Button close = CreateButton(panel.transform, "CloseButton", "닫기", new Vector2(0f, -105f), new Vector2(160f, 50f), font);

        StemChoicePanelUI ui = panel.AddComponent<StemChoicePanelUI>();
        SerializedObject uiSo = new SerializedObject(ui);
        uiSo.FindProperty("upButton").objectReferenceValue = up;
        uiSo.FindProperty("downButton").objectReferenceValue = down;
        uiSo.FindProperty("closeButton").objectReferenceValue = close;
        uiSo.ApplyModifiedProperties();

        panel.SetActive(false);
        return panel;
    }

    private static TMP_Text CreateText(Transform parent, string objName, string text, Vector2 pos, Vector2 size, float fontSize, TMP_FontAsset font)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.88f, 0.7f, 1f);
        tmp.raycastTarget = false;
        if (font != null)
        {
            tmp.font = font;
        }
        return tmp;
    }

    private static Button CreateButton(Transform parent, string objName, string label, Vector2 pos, Vector2 size, TMP_FontAsset font)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.32f, 0.24f, 0.14f, 1f);

        TMP_Text text = CreateText(go.transform, "Text", label, Vector2.zero, size, 28f, font);
        RectTransform textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        return go.GetComponent<Button>();
    }

    // 씬에서 가장 많이 쓰인 TMP 글꼴 (한글이 들어간 게임 글꼴을 쓰기 위해)
    private static TMP_FontAsset FindKoreanFont()
    {
        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Dictionary<TMP_FontAsset, int> counts = new Dictionary<TMP_FontAsset, int>();
        TMP_FontAsset best = null;
        int bestCount = 0;

        for (int i = 0; i < texts.Length; i++)
        {
            TMP_FontAsset font = texts[i].font;
            if (font == null)
            {
                continue;
            }

            int count = 0;
            counts.TryGetValue(font, out count);
            count = count + 1;
            counts[font] = count;

            if (count > bestCount)
            {
                bestCount = count;
                best = font;
            }
        }
        return best;
    }

    private static Bounds GetBounds(List<GameObject> objects)
    {
        bool bHas = false;
        Bounds result = new Bounds(Vector3.zero, Vector3.zero);
        for (int i = 0; i < objects.Count; i++)
        {
            Renderer[] renderers = objects[i].GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                if (bHas == false)
                {
                    result = renderers[r].bounds;
                    bHas = true;
                }
                else
                {
                    result.Encapsulate(renderers[r].bounds);
                }
            }
            if (renderers.Length == 0 && bHas == false)
            {
                result = new Bounds(objects[i].transform.position, Vector3.one);
                bHas = true;
            }
        }
        return result;
    }

    private static GameObject FindRoot(Scene scene, string rootName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == rootName)
            {
                return roots[i];
            }
        }
        return null;
    }
}
