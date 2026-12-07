/*
 * NewUIImageApplier.cs
 * 메뉴 Yggdrasil/새 UI 이미지 적용 (12.07)
 * 디자인에서 받은 새 UI 이미지로 예전 이미지를 바꾼다 (모든 게임 씬과 UI 프리팹)
 *  - 아이템 슬롯 InventorySlot 에서 UI_슬롯칸 으로 (인벤, 장비칸, HUD 퀵슬롯, NPC 창 아이콘 칸 전부)
 *  - 닫기 버튼 Close_ 에서 UI_X버튼 으로
 *  - 타이틀 로고 타이틀 텍스트 에서 UI_ 타이틀로고 로 (비율 유지)
 *  - 인벤 소지품 배경 인벤토리 에서 UI_인벤창 으로
 *  - 구매/판매 확인 팝업(BuyConfirmPopup, SellConfirmPopup) 배경 UI_상점창 에서 UI_ 구매,판매컨펌창 으로
 *  - 공격 유물 4종 아이콘 (기사 지망생/하급 기사/상급 기사/기사왕의 부서진 칼날)
 *  - 새 이미지 가져오기 설정을 Sprite 로 맞춘다
 * 씬을 하나씩 열어 바꾸고 저장한다. 되돌리려면 GitHub Desktop 에서 변경 취소
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NewUIImageApplier
{
    private const string UI_DIR = "Assets/Programming/UI/Images/UI/";
    private const string ITEM_DIR = "Assets/Programming/UI/Images/Item/";
    private const string RELIC_DIR = "Assets/Programming/Data/Relic/Attack_Rlelic/";

    private static readonly string[] SCENES =
    {
        "Assets/Scenes/Title.unity", "Assets/Scenes/Town.unity", "Assets/Scenes/Floor_1.unity",
        "Assets/Scenes/Floor_2.unity", "Assets/Scenes/Floor_3.unity", "Assets/Scenes/Ending.unity",
        "Assets/Programming/TestScenes/BossTest.unity"
    };
    private const string PREFAB_DIR = "Assets/Programming/UI/Prefabs";

    // 어디서나 바꾸는 것 (예전 파일, 새 파일)
    private static readonly string[,] SWAP_ALL =
    {
        { "InventorySlot.png", "UI_슬롯칸.png" },
        { "아이템 슬롯.png", "UI_슬롯칸.png" },
        { "Close_.png", "UI_X버튼.png" },
        { "타이틀 텍스트.png", "UI_ 타이틀로고.png" },
        { "게임 로고.png", "UI_ 타이틀로고.png" },
        { "인벤토리.png", "UI_인벤창.png" }
    };

    // 이 이름의 오브젝트에서만 바꾸는 것
    private static readonly string[] POPUP_NAMES = { "BuyConfirmPopup", "SellConfirmPopup" };
    private const string POPUP_OLD = "UI_상점창.png";
    private const string POPUP_NEW = "UI_ 구매,판매컨펌창.png";

    // 비율을 지킬 새 이미지
    private const string KEEP_ASPECT = "UI_ 타이틀로고.png";

    private static readonly string[,] RELIC_ICONS =
    {
        { "Attack_Relic-001", "Item_기사 지망생의 부서진 칼날.png" },
        { "Attack_Relic-002", "Item_하급 기사의 부서진 칼날.png" },
        { "Attack_Relic-003", "Item_상급 기사의 부서진 칼날.png" },
        { "Attack_Relic-004", "Item_기사왕의 부서진 칼날.png" }
    };

    private static readonly string[] NEW_FILES =
    {
        UI_DIR + "UI_슬롯칸.png", UI_DIR + "UI_X버튼.png", UI_DIR + "UI_ 타이틀로고.png", UI_DIR + "UI_인벤창.png",
        UI_DIR + "UI_ 구매,판매컨펌창.png", UI_DIR + "UI_창.png",
        ITEM_DIR + "Item_기사 지망생의 부서진 칼날.png", ITEM_DIR + "Item_하급 기사의 부서진 칼날.png",
        ITEM_DIR + "Item_상급 기사의 부서진 칼날.png", ITEM_DIR + "Item_기사왕의 부서진 칼날.png"
    };

    [MenuItem("Yggdrasil/새 UI 이미지 적용 (12.07)")]
    private static void Apply()
    {
        bool ok = EditorUtility.DisplayDialog("새 UI 이미지 적용",
            "모든 게임 씬과 UI 프리팹의 예전 이미지를 새 이미지로 바꾸고 저장합니다.\n시작 전에 커밋해 두는 걸 추천합니다.\n진행할까요?",
            "진행", "취소");
        if (ok == false)
        {
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        string startScene = SceneManager.GetActiveScene().path;

        List<string> report = new List<string>();
        FixImporters(report);

        // 예전 스프라이트에서 새 스프라이트로
        Dictionary<Sprite, Sprite> all = new Dictionary<Sprite, Sprite>();
        for (int i = 0; i < SWAP_ALL.GetLength(0); i++)
        {
            Sprite from = LoadSprite(UI_DIR + SWAP_ALL[i, 0]);
            Sprite to = LoadSprite(UI_DIR + SWAP_ALL[i, 1]);
            if (from == null || to == null)
            {
                report.Add("건너뜀: " + SWAP_ALL[i, 0] + " 에서 " + SWAP_ALL[i, 1] + " (파일 없음)");
                continue;
            }
            all[from] = to;
        }
        Sprite popupOld = LoadSprite(UI_DIR + POPUP_OLD);
        Sprite popupNew = LoadSprite(UI_DIR + POPUP_NEW);
        Sprite keepAspect = LoadSprite(UI_DIR + KEEP_ASPECT);

        // 씬
        for (int s = 0; s < SCENES.Length; s++)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENES[s]) == null)
            {
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(SCENES[s], OpenSceneMode.Single);
            int n = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                n += SwapIn(roots[r], all, popupOld, popupNew, keepAspect);
            }
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.Add(scene.name + ": " + n + "곳");
        }

        // UI 프리팹
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new string[] { PREFAB_DIR });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            int n = SwapIn(contents, all, popupOld, popupNew, keepAspect);
            if (n > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                report.Add(System.IO.Path.GetFileNameWithoutExtension(path) + " 프리팹: " + n + "곳");
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }

        // 유물 아이콘
        for (int i = 0; i < RELIC_ICONS.GetLength(0); i++)
        {
            string assetPath = RELIC_DIR + RELIC_ICONS[i, 0] + ".asset";
            Object relic = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
            Sprite icon = LoadSprite(ITEM_DIR + RELIC_ICONS[i, 1]);
            if (relic == null || icon == null)
            {
                report.Add("유물 아이콘 건너뜀: " + RELIC_ICONS[i, 0]);
                continue;
            }
            SerializedObject so = new SerializedObject(relic);
            SerializedProperty prop = so.FindProperty("_icon");
            if (prop != null)
            {
                prop.objectReferenceValue = icon;
                so.ApplyModifiedPropertiesWithoutUndo();
                report.Add("유물 아이콘: " + RELIC_ICONS[i, 0]);
            }
        }
        AssetDatabase.SaveAssets();

        if (string.IsNullOrEmpty(startScene) == false)
        {
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        }

        string msg = "[새UI이미지] 완료";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\nUI_창.png 는 어디에 쓸지 정해지지 않아 바꾸지 않음";
        Debug.Log(msg);
    }

    // 오브젝트 아래 Image 의 스프라이트 교체, 바꾼 수 반환
    private static int SwapIn(GameObject root, Dictionary<Sprite, Sprite> all, Sprite popupOld, Sprite popupNew, Sprite keepAspect)
    {
        int count = 0;
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            Sprite cur = img.sprite;
            if (cur == null)
            {
                continue;
            }
            Sprite next = null;
            Sprite mapped;
            if (all.TryGetValue(cur, out mapped) == true)
            {
                next = mapped;
            }
            else if (popupOld != null && popupNew != null && cur == popupOld && System.Array.IndexOf(POPUP_NAMES, img.gameObject.name) >= 0)
            {
                next = popupNew;
            }
            if (next == null)
            {
                continue;
            }
            Undo.RecordObject(img, "새 UI 이미지");
            img.sprite = next;
            if (next == keepAspect)
            {
                img.preserveAspect = true;
            }
            // 새 이미지는 9분할 테두리가 없어서 늘려 그리기로
            if (img.type == Image.Type.Sliced && next.border == Vector4.zero)
            {
                img.type = Image.Type.Simple;
            }
            EditorUtility.SetDirty(img);
            count++;
        }
        return count;
    }

    // 새 이미지를 Sprite(Single) 로
    private static void FixImporters(List<string> report)
    {
        for (int i = 0; i < NEW_FILES.Length; i++)
        {
            TextureImporter imp = AssetImporter.GetAtPath(NEW_FILES[i]) as TextureImporter;
            if (imp == null)
            {
                report.Add("이미지 없음: " + NEW_FILES[i]);
                continue;
            }
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single)
            {
                continue;
            }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            report.Add("Sprite 로 설정: " + System.IO.Path.GetFileName(NEW_FILES[i]));
        }
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
