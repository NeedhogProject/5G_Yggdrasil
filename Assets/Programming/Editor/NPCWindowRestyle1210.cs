/*
 * NPCWindowRestyle1210.cs
 * 메뉴 Yggdrasil/NPC 창 새 UI 정리 (12.10)
 * 마을 NPC 창(상인, 학자, 각인술사, 대장장이)과 대화창을 12.10 새 UI 그림에 맞춘다
 *  - 대화창(NPC 대사, 대화창 UI 그림): 검게 칠해져 있던 색을 원래 색으로, 화면 전체 크기로 맨 아래에 맞추고
 *    다른 창보다 뒤에 그려지게 함(자기 Canvas 순서를 한 칸 뒤로). 뒤 어둡게 하는 Back 은 그보다 한 칸 더 뒤
 *  - 대화창 이름 글씨(이름에 Name 이 들어가거나 판 안의 짧은 글씨)를 이름판 가운데, 이름판 크기로 옮기고 진한 갈색
 *  - 초상화(이름에 Portrait)는 대화창 뒤, Back 은 그보다 뒤
 *  - 선택지 버튼(가로로 긴 버튼)은 대화창 판 위로 올림 (몇 번 실행해도 같은 자리)
 *  - 나가기, 닫기 버튼은 그림과 상관없이 둥근 버튼
 *  - 대사 글씨(이름에 Dialogue, Talk)는 옮기지 않고 원래 자리로 되돌림
 *  - 대화창이 있는 씬에서는 HUD(체력바, 퀵슬롯)를 대화창, 초상화보다 뒤에 그림
 *  - NPC 창 배경 테두리는 얇게 (WINDOW_PPU)
 *  - NPC 메뉴 버튼(구매하기, 판매하기, 대화하기 등 대화창 페이드 효과 그림): UI_긴막대
 *  - 금테 버튼 그림을 쓰던 곳(나가기, 감정하기, 아이템 카드 등): UI_버튼_둥근. 카드 프리팹 3개도 같이
 *  - NPC 창 배경(상점창, InventoryPanel 그림): UI_창
 *  - 확인창 글씨: 본문은 밝은 크림색, 이름판의 '안내', '진입' 은 진한 갈색 (씬과 ConfirmDialog 프리팹)
 *  - 설정창 글씨: 밝은 버튼, 막대 위는 진한 갈색, 나머지는 밝은 크림색 (금색은 바탕과 비슷해 잘 안 보임)
 *  - 모든 새 그림은 모서리가 늘어나지 않게 9칸 자르기(Sliced)
 * 메뉴 Yggdrasil/새 UI 전체 씬 적용 (12.10): 타이틀, 마을, 1~3층을 차례로 열어 이 정리와 새 UI 이미지 적용을 모두 하고 저장
 * Town 씬을 열고 실행한 뒤 Ctrl+S. 되돌리려면 Ctrl+Z (프리팹은 Git 에서 되돌림)
 * 담당: 김보민 (씬, 프리팹, 그림 설정만 수정)
 */

using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NPCWindowRestyle1210
{
    private const string UI_DIR = "Assets/Programming/UI/Images/UI/";
    private const string BAR = UI_DIR + "UI_긴막대.png";
    private const string ROUND = UI_DIR + "UI_버튼_둥근.png";
    private const string WINDOW = UI_DIR + "UI_창.png";
    private const string GOLD_FRAME_GUID = "932a1f952708c43478edc9610f3b24ac";   // 예전 금테 버튼 그림
    private const string UNDO_NAME = "NPC 창 새 UI 정리";

    private static readonly string[] DIALOGUE_SPRITES = { "NPC 대사", "대화창 UI" };
    private static readonly string[] PANEL_SPRITES = { "UI_상점창", "InventoryPanel" };
    private static readonly string[] PANEL_NAMES = { "ShopPanel", "ScholarPanel", "InscriptionPanel", "BlackSmithPanel", "InscribeView", "ResetView" };
    private static readonly string[] CARD_PREFABS =
    {
        "Assets/Programming/UI/Prefabs/ShopItemCard.prefab",
        "Assets/Programming/UI/Prefabs/BlackSmithItemCard.prefab",
        "Assets/Programming/UI/Prefabs/InscriptionItemCard.prefab"
    };
    private const string CONFIRM_PREFAB = "Assets/Programming/UI/Prefabs/ConfirmDialog.prefab";

    // 새 대화창 그림(1920x1080) 안 이름판 가운데 (왼쪽 아래 기준 비율)
    private static readonly Vector2 NAME_PLATE_CENTER = new Vector2(0.497f, 0.249f);
    private static readonly Vector2 NAME_PLATE_SIZE = new Vector2(0.36f, 0.085f);   // 이름판 크기 (그림 대비)
    private const float PANEL_TOP_RATIO = 0.315f;    // 대화창 판 윗선 (그림 아래에서 비율)
    private const float CHOICE_GAP_RATIO = 0.06f;    // 선택지 버튼과 대화창 판 사이 띄움
    private const float WINDOW_PPU = 2.5f;           // NPC 창 배경 모서리 크기 (클수록 테두리 얇음)

    // 대사 글씨 원래 자리 (12.10 정리 중 이름판으로 잘못 옮겨진 것 되돌리기용)
    // 경로, 앵커 최소, 앵커 최대, 위치, 크기, 기준점
    private struct RectBackup
    {
        public string sPath;
        public Vector2 vMin;
        public Vector2 vMax;
        public Vector2 vPos;
        public Vector2 vSize;
        public Vector2 vPivot;
        public RectBackup(string _sPath, Vector2 _vMin, Vector2 _vMax, Vector2 _vPos, Vector2 _vSize, Vector2 _vPivot)
        {
            sPath = _sPath;
            vMin = _vMin;
            vMax = _vMax;
            vPos = _vPos;
            vSize = _vSize;
            vPivot = _vPivot;
        }
    }
    private static readonly RectBackup[] DIALOGUE_TEXT_BACKUP =
    {
        new RectBackup("HUD_Canvas/Canvas/DialoguePanel/DialogueText", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1200f, 50f), new Vector2(0.5f, 1f)),
        new RectBackup("HUD_Canvas/Canvas/ShopMenuPanel/TalkText", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, -243f), new Vector2(0f, 80f), new Vector2(0.5f, 0f))
    };

    private static readonly Color TEXT_DARK = new Color(0.24f, 0.17f, 0.13f, 1f);    // 밝은 바탕 위 글씨
    private static readonly Color TEXT_CREAM = new Color(0.96f, 0.91f, 0.82f, 1f);   // 어두운 바탕 위 글씨

    private static readonly string[] ALL_SCENES =
    {
        "Assets/Scenes/Title.unity",
        "Assets/Scenes/Town.unity",
        "Assets/Scenes/Floor_1.unity",
        "Assets/Scenes/Floor_2.unity",
        "Assets/Scenes/Floor_3.unity"
    };

    [MenuItem("Yggdrasil/NPC 창 새 UI 정리 (12.10)")]
    private static void Run()
    {
        string msg = RunCurrentScene();
        EditorUtility.DisplayDialog("NPC 창 새 UI 정리 (12.10)", msg, "확인");
    }

    // 타이틀, 마을, 1~3층 씬을 차례로 열어 새 UI 를 모두 넣고 저장
    [MenuItem("Yggdrasil/새 UI 전체 씬 적용 (12.10)")]
    private static void RunAllScenes()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        if (EditorUtility.DisplayDialog("새 UI 전체 씬 적용", "타이틀, 마을, 1~3층 씬을 차례로 열어 새 UI 그림을 넣고 저장합니다.\n계속할까요?", "적용", "취소") == false)
        {
            return;
        }
        string sResult = "";
        for (int i = 0; i < ALL_SCENES.Length; i++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ALL_SCENES[i]) == null)
            {
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(ALL_SCENES[i], OpenSceneMode.Single);
            string a = NewUIImageApplier1210.ApplyCurrentScene();
            string b = RunCurrentScene();
            EditorSceneManager.SaveScene(scene);
            sResult += scene.name + " 완료\n";
            Debug.Log("[새 UI 전체] " + scene.name + "\n" + a + "\n" + b);
        }
        EditorUtility.DisplayDialog("새 UI 전체 씬 적용", sResult + "\n자세한 내용은 Console 에 있습니다.", "확인");
    }

    // 열린 씬에 적용하고 결과 글을 돌려줌
    private static string RunCurrentScene()
    {
        SetupSprite(BAR, new Vector4(26f, 24f, 26f, 24f));
        SetupSprite(ROUND, new Vector4(40f, 40f, 40f, 40f));
        SetupSprite(WINDOW, new Vector4(36f, 36f, 36f, 36f));
        Sprite bar = AssetDatabase.LoadAssetAtPath<Sprite>(BAR);
        Sprite round = AssetDatabase.LoadAssetAtPath<Sprite>(ROUND);
        Sprite window = AssetDatabase.LoadAssetAtPath<Sprite>(WINDOW);
        Sprite hex = AssetDatabase.LoadAssetAtPath<Sprite>(UI_DIR + "UI_버튼_육각.png");
        Sprite goldFrame = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(GOLD_FRAME_GUID));
        if (bar == null || round == null || window == null)
        {
            return "UI_긴막대, UI_버튼_둥근, UI_창 그림 중 없는 것이 있습니다.";
        }

        Scene scene = SceneManager.GetActiveScene();
        int nDialogue = 0;
        int nName = 0;
        int nMenu = 0;
        int nFrame = 0;
        int nPanel = 0;

        Image[] images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            string sSprite = img.sprite != null ? img.sprite.name : "";

            if (IsOneOf(sSprite, DIALOGUE_SPRITES) == true)
            {
                nName += FixDialogueBar(img);
                nDialogue++;
            }
            else if (sSprite == "대화창 페이드 효과" && img.GetComponent<Button>() != null)
            {
                SetSliced(img, bar);
                SetTextColor(img.gameObject, TEXT_DARK);
                nMenu++;
            }
            else if (img.GetComponent<Button>() != null && IsExitButton(img.GetComponent<Button>()) == true && img.sprite != round)
            {
                SetSliced(img, round);
                SetTextColor(img.gameObject, TEXT_DARK);
                nFrame++;
            }
            else if (goldFrame != null && img.sprite == goldFrame)
            {
                SetSliced(img, round);
                SetTextColor(img.gameObject, TEXT_DARK);
                nFrame++;
            }
            else if ((IsOneOf(sSprite, PANEL_SPRITES) == true || img.sprite == window) && IsOneOf(img.gameObject.name, PANEL_NAMES) == true)
            {
                SetSliced(img, window);
                // 바깥 어두운 테두리가 두껍지 않게 모서리를 작게
                img.pixelsPerUnitMultiplier = WINDOW_PPU;
                nPanel++;
            }
        }

        int nConfirm = 0;
        ConfirmDialogUI[] confirms = Object.FindObjectsByType<ConfirmDialogUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < confirms.Length; i++)
        {
            nConfirm += FixConfirmText(confirms[i]);
        }
        // 대사 글씨 원래 자리로
        for (int i = 0; i < DIALOGUE_TEXT_BACKUP.Length; i++)
        {
            GameObject textObj = GameObject.Find(DIALOGUE_TEXT_BACKUP[i].sPath);
            if (textObj == null)
            {
                textObj = FindInactive(DIALOGUE_TEXT_BACKUP[i].sPath);
            }
            if (textObj == null)
            {
                continue;
            }
            RectTransform trt = textObj.GetComponent<RectTransform>();
            Undo.RecordObject(trt, UNDO_NAME);
            trt.anchorMin = DIALOGUE_TEXT_BACKUP[i].vMin;
            trt.anchorMax = DIALOGUE_TEXT_BACKUP[i].vMax;
            trt.pivot = DIALOGUE_TEXT_BACKUP[i].vPivot;
            trt.sizeDelta = DIALOGUE_TEXT_BACKUP[i].vSize;
            trt.anchoredPosition = DIALOGUE_TEXT_BACKUP[i].vPos;
            EditorUtility.SetDirty(trt);
            TMP_Text dt = textObj.GetComponent<TMP_Text>();
            if (dt != null)
            {
                Undo.RecordObject(dt, UNDO_NAME);
                dt.color = Color.white;
                EditorUtility.SetDirty(dt);
            }
        }

        // 대화창이 있는 씬: HUD(체력바, 퀵슬롯)는 대화창과 초상화보다 뒤에 그림
        if (Object.FindObjectsByType<NPCDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length > 0)
        {
            HUDManager[] huds = Object.FindObjectsByType<HUDManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < huds.Length; i++)
            {
                Canvas hudRoot = huds[i].GetComponentInParent<Canvas>(true);
                if (hudRoot != null)
                {
                    SetBehind(huds[i].gameObject, hudRoot.rootCanvas.sortingOrder - 4);
                }
            }
        }

        // 설정창 글씨: 밝은 버튼, 막대 위 글씨는 진한 갈색, 나머지는 밝은 크림색
        int nSetting = 0;
        TMP_Text[] settingTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < settingTexts.Length; i++)
        {
            TMP_Text text = settingTexts[i];
            if (text.GetComponentInParent<SettingUI>(true) == null && text.GetComponentInParent<KeySettingUI>(true) == null)
            {
                continue;
            }
            Image under = text.GetComponentInParent<Image>(true);
            bool bOnLight = under != null && (under.sprite == bar || under.sprite == round || under.sprite == hex);
            Color want = bOnLight == true ? TEXT_DARK : TEXT_CREAM;
            if (text.color != want)
            {
                Undo.RecordObject(text, UNDO_NAME);
                text.color = want;
                EditorUtility.SetDirty(text);
                nSetting++;
            }
        }

        // 확인창이 아닌 안내 창의 이름판 글씨도
        TMP_Text[] allTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTexts.Length; i++)
        {
            string sPlate = allTexts[i].text.Trim();
            if ((sPlate == "안내" || sPlate == "진입") && allTexts[i].color != TEXT_DARK)
            {
                Undo.RecordObject(allTexts[i], UNDO_NAME);
                allTexts[i].color = TEXT_DARK;
                EditorUtility.SetDirty(allTexts[i]);
                nConfirm++;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);

        // 프리팹: 아이템 카드, 확인창
        int nCard = 0;
        for (int p = 0; p < CARD_PREFABS.Length; p++)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CARD_PREFABS[p]);
            if (root == null)
            {
                continue;
            }
            Image cardImg = root.GetComponent<Image>();
            if (cardImg != null)
            {
                SetSliced(cardImg, round);
                SetTextColor(root, TEXT_DARK);
                nCard++;
            }
            PrefabUtility.SaveAsPrefabAsset(root, CARD_PREFABS[p]);
            PrefabUtility.UnloadPrefabContents(root);
        }
        GameObject confirmRoot = PrefabUtility.LoadPrefabContents(CONFIRM_PREFAB);
        if (confirmRoot != null)
        {
            ConfirmDialogUI[] inPrefab = confirmRoot.GetComponentsInChildren<ConfirmDialogUI>(true);
            for (int i = 0; i < inPrefab.Length; i++)
            {
                nConfirm += FixConfirmText(inPrefab[i]);
            }
            PrefabUtility.SaveAsPrefabAsset(confirmRoot, CONFIRM_PREFAB);
            PrefabUtility.UnloadPrefabContents(confirmRoot);
        }

        string msg = scene.name + " 씬\n대화창 " + nDialogue + "개 (이름 글씨 " + nName + "개)\nNPC 메뉴 버튼 " + nMenu + "개\n금테 버튼에서 둥근 버튼 " + nFrame + "개\nNPC 창 배경 " + nPanel + "개\n아이템 카드 프리팹 " + nCard + "개\n확인창 글씨 " + nConfirm + "개\n설정창 글씨 " + nSetting + "개\n\nCtrl+S 로 저장하세요.";
        Debug.Log("[NPC 창 12.10] " + msg.Replace("\n", ", "));
        return msg;
    }

    // 대화창: 색 되돌리기, 화면 전체 크기로 맨 아래, 다른 창보다 뒤에 그리기, 이름 글씨 옮기기
    private static int FixDialogueBar(Image _img)
    {
        Undo.RecordObject(_img, UNDO_NAME);
        _img.color = Color.white;
        _img.type = Image.Type.Simple;
        _img.preserveAspect = false;
        EditorUtility.SetDirty(_img);

        Canvas rootCanvas = _img.canvas != null ? _img.canvas.rootCanvas : null;
        RectTransform rt = _img.rectTransform;
        if (rootCanvas != null)
        {
            // 화면(최상위 Canvas) 네 모서리에 맞춤
            RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            canvasRt.GetWorldCorners(corners);
            RectTransform parent = rt.parent as RectTransform;
            Undo.RecordObject(rt, UNDO_NAME);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (parent != null)
            {
                Vector3 vBL = parent.InverseTransformPoint(corners[0]);
                Vector3 vTR = parent.InverseTransformPoint(corners[2]);
                rt.sizeDelta = new Vector2(Mathf.Abs(vTR.x - vBL.x), Mathf.Abs(vTR.y - vBL.y));
            }
            rt.position = (corners[0] + corners[2]) * 0.5f;
            EditorUtility.SetDirty(rt);

            // 같은 Canvas 의 다른 창보다 뒤에 그리기
            SetBehind(_img.gameObject, rootCanvas.sortingOrder - 1);
            if (rt.parent != null)
            {
                Transform back = rt.parent.Find("Back");
                if (back != null)
                {
                    SetBehind(back.gameObject, rootCanvas.sortingOrder - 3);
                }
            }
        }

        // 이름 글씨를 이름판 위로, 초상화는 대화창 뒤로, 선택지 버튼은 대화창 위로
        int nMoved = 0;
        if (rt.parent == null)
        {
            return 0;
        }
        Vector3[] barCorners = new Vector3[4];
        rt.GetWorldCorners(barCorners);
        float fBarH = barCorners[2].y - barCorners[0].y;
        float fBarW = barCorners[2].x - barCorners[0].x;
        float fPanelTop = barCorners[0].y + fBarH * PANEL_TOP_RATIO;
        Vector3 vPlate = new Vector3(
            Mathf.Lerp(barCorners[0].x, barCorners[2].x, NAME_PLATE_CENTER.x),
            Mathf.Lerp(barCorners[0].y, barCorners[2].y, NAME_PLATE_CENTER.y),
            barCorners[0].z);

        TMP_Text[] texts = rt.parent.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (IsNameText(texts[i], fPanelTop + fBarH * 0.05f) == false)
            {
                continue;
            }
            RectTransform trt = texts[i].rectTransform;
            Undo.RecordObject(trt, UNDO_NAME);
            Undo.RecordObject(texts[i], UNDO_NAME);
            // 가운데 기준으로 이름판 크기에 맞춤
            Vector3 vLossy = trt.lossyScale;
            trt.anchorMin = new Vector2(0.5f, 0.5f);
            trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            if (vLossy.x > 0.0001f && vLossy.y > 0.0001f)
            {
                trt.sizeDelta = new Vector2(fBarW * NAME_PLATE_SIZE.x / vLossy.x, fBarH * NAME_PLATE_SIZE.y / vLossy.y);
            }
            trt.position = vPlate;
            texts[i].alignment = TextAlignmentOptions.Center;
            texts[i].color = TEXT_DARK;
            EditorUtility.SetDirty(trt);
            EditorUtility.SetDirty(texts[i]);
            nMoved++;
        }

        // 초상화는 대화창 뒤 (뒤 어둡게 하는 Back 보다는 앞)
        Canvas root = _img.canvas != null ? _img.canvas.rootCanvas : null;
        if (root != null)
        {
            Image[] siblingsImg = rt.parent.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < siblingsImg.Length; i++)
            {
                if (siblingsImg[i].gameObject.name.ToLower().Contains("portrait") == true)
                {
                    SetBehind(siblingsImg[i].gameObject, root.sortingOrder - 2);
                }
            }
            Transform back = rt.parent.Find("Back");
            if (back != null)
            {
                SetBehind(back.gameObject, root.sortingOrder - 3);
            }
        }

        // 선택지 버튼(가로로 긴 버튼)을 대화창 위로 올림
        Button[] buttons = rt.parent.GetComponentsInChildren<Button>(true);
        List<RectTransform> choices = new List<RectTransform>();
        float fLowest = float.MaxValue;
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform brt = buttons[i].transform as RectTransform;
            Vector3[] bc = new Vector3[4];
            brt.GetWorldCorners(bc);
            float fW = bc[2].x - bc[0].x;
            float fH = bc[2].y - bc[0].y;
            // 가로가 화면 1/5 이상이고 세로보다 4배 이상 긴 버튼만 (나가기, 아이템 카드 제외)
            if (fW < fBarW * 0.2f || fW < fH * 4f)
            {
                continue;
            }
            choices.Add(brt);
            if (bc[0].y < fLowest)
            {
                fLowest = bc[0].y;
            }
        }
        if (choices.Count > 0)
        {
            float fTarget = fPanelTop + fBarH * CHOICE_GAP_RATIO;
            float fDelta = fTarget - fLowest;
            if (Mathf.Abs(fDelta) > 0.01f)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    Undo.RecordObject(choices[i], UNDO_NAME);
                    choices[i].position += new Vector3(0f, fDelta, 0f);
                    EditorUtility.SetDirty(choices[i]);
                }
            }
        }
        return nMoved;
    }

    // 꺼져 있는 오브젝트도 경로로 찾기
    private static GameObject FindInactive(string _sPath)
    {
        string[] parts = _sPath.Split('/');
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name != parts[0])
            {
                continue;
            }
            Transform t = roots[i].transform;
            for (int k = 1; k < parts.Length && t != null; k++)
            {
                t = t.Find(parts[k]);
            }
            if (t != null)
            {
                return t.gameObject;
            }
        }
        return null;
    }

    // 나가기, 닫기 버튼인지 (글씨로 판단)
    private static bool IsExitButton(Button _btn)
    {
        TMP_Text text = _btn.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            return false;
        }
        string sText = text.text.Trim();
        return sText == "나가기" || sText == "닫기";
    }

    // 대화창 이름 글씨인지 (오브젝트 이름으로 판단)
    private static bool IsNameText(TMP_Text _text, float _fMaxY)
    {
        // 대화창 판 안쪽(아래쪽)에 있는 글씨만
        Vector3[] tc = new Vector3[4];
        _text.rectTransform.GetWorldCorners(tc);
        if ((tc[0].y + tc[1].y) * 0.5f > _fMaxY)
        {
            return false;
        }
        string sName = _text.gameObject.name.ToLower();
        string sText = _text.text.Trim();
        // 대사 글씨는 이름이 아님 (자리 고정)
        if (sName.Contains("dialogue") == true || sName.Contains("talk") == true)
        {
            return false;
        }
        bool bShortName = sText.Length >= 2 && sText.Length <= 5 && sText.Contains(" ") == false && System.Text.RegularExpressions.Regex.IsMatch(sText, "[0-9]") == false;
        if (sName.Contains("name") == false && bShortName == false)
        {
            return false;
        }
        if (sText == "나가기" || sText == "닫기")
        {
            return false;
        }
        string[] skip = { "item", "weapon", "armor", "element", "relic" };
        for (int i = 0; i < skip.Length; i++)
        {
            if (sName.Contains(skip[i]) == true)
            {
                return false;
            }
        }
        // 버튼 안 글씨는 제외
        return _text.GetComponentInParent<Button>(true) == null;
    }

    // 자기 Canvas 를 달아 정해진 순서로 그림 (클릭이 계속 되도록 GraphicRaycaster 도)
    private static void SetBehind(GameObject _obj, int _nOrder)
    {
        Canvas c = _obj.GetComponent<Canvas>();
        if (c == null)
        {
            c = Undo.AddComponent<Canvas>(_obj);
        }
        Undo.RecordObject(c, UNDO_NAME);
        c.overrideSorting = true;
        c.sortingOrder = _nOrder;
        EditorUtility.SetDirty(c);
        if (_obj.GetComponent<GraphicRaycaster>() == null)
        {
            Undo.AddComponent<GraphicRaycaster>(_obj);
        }
    }

    // 확인창: 본문 크림색, '안내' 같은 이름판 글씨 진한 갈색
    private static int FixConfirmText(ConfirmDialogUI _dialog)
    {
        int nCount = 0;
        SerializedObject so = new SerializedObject(_dialog);
        SerializedProperty prop = so.FindProperty("messageText");
        TMP_Text message = prop != null ? prop.objectReferenceValue as TMP_Text : null;
        if (message != null)
        {
            Undo.RecordObject(message, UNDO_NAME);
            message.color = TEXT_CREAM;
            EditorUtility.SetDirty(message);
            nCount++;
        }
        TMP_Text[] texts = _dialog.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i].text.Trim() == "안내")
            {
                Undo.RecordObject(texts[i], UNDO_NAME);
                texts[i].color = TEXT_DARK;
                EditorUtility.SetDirty(texts[i]);
                nCount++;
            }
        }
        return nCount;
    }

    private static bool IsOneOf(string _s, string[] _list)
    {
        for (int i = 0; i < _list.Length; i++)
        {
            if (_s == _list[i])
            {
                return true;
            }
        }
        return false;
    }

    private static void SetupSprite(string _sPath, Vector4 _vBorder)
    {
        TextureImporter imp = AssetImporter.GetAtPath(_sPath) as TextureImporter;
        if (imp == null)
        {
            return;
        }
        bool bChanged = false;
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            bChanged = true;
        }
        if (imp.spriteBorder != _vBorder)
        {
            imp.spriteBorder = _vBorder;
            bChanged = true;
        }
        if (bChanged == true)
        {
            imp.SaveAndReimport();
        }
    }

    // 모서리가 늘어나지 않게 9칸 자르기, 칸 크기에 맞춰 모서리 크기 조절
    private static void SetSliced(Image _img, Sprite _sprite)
    {
        Undo.RecordObject(_img, UNDO_NAME);
        _img.sprite = _sprite;
        _img.type = Image.Type.Sliced;
        _img.fillCenter = true;
        float fAlpha = _img.color.a < 0.05f ? 1f : _img.color.a;
        _img.color = new Color(1f, 1f, 1f, fAlpha);
        float fMin = Mathf.Min(_img.rectTransform.rect.height, _img.rectTransform.rect.width);
        float fBorder = Mathf.Max(_sprite.border.y + _sprite.border.w, 1f);
        if (fMin > 1f)
        {
            // 위아래 모서리가 칸 높이의 절반을 넘지 않게
            _img.pixelsPerUnitMultiplier = Mathf.Max(1f, fBorder / (fMin * 0.5f));
        }
        EditorUtility.SetDirty(_img);
    }

    // 버튼, 카드 안 흰 글씨를 진한 색으로 (등급 색 같은 색 있는 글씨는 그대로)
    private static void SetTextColor(GameObject _root, Color _color)
    {
        TMP_Text[] texts = _root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Color c = texts[i].color;
            bool bWhitish = c.r > 0.8f && c.g > 0.8f && c.b > 0.8f;
            if (bWhitish == false)
            {
                continue;
            }
            Undo.RecordObject(texts[i], UNDO_NAME);
            texts[i].color = _color;
            EditorUtility.SetDirty(texts[i]);
        }
    }
}
