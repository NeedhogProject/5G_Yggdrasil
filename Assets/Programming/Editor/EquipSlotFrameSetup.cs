/*
 * EquipSlotFrameSetup.cs
 * 메뉴 Yggdrasil/인벤토리 장비칸에 칸 그림 넣기 (마을, 1~3층)
 * 인벤토리 장비칸 배경을 UI 담당이 준 그림으로 바꾼다 (12.09)
 *   정사각 칸(UI_슬롯칸): 투구, 신발, 유물 1, 유물 2
 *   세로로 긴 칸(UI_창): 무기, 갑옷, 바지
 *  - 원래 칸 그림이 거의 투명(알파 0.1)이라 안 보이던 것을 불투명하게
 *  - 마을, 1층, 2층, 3층 씬을 차례로 열어 바꾸고 저장한 뒤 원래 씬으로 돌아온다
 *  - 실행할 때 UI 그림(슬롯칸, 창, 인벤창)을 먼저 새로 불러와 바뀐 그림을 반영
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class EquipSlotFrameSetup
{
    private const string SQUARE_PATH = "Assets/Programming/UI/Images/UI/UI_슬롯칸.png";
    private const string TALL_PATH = "Assets/Programming/UI/Images/UI/UI_창.png";
    private const string FRAME_PATH = "Assets/Programming/UI/Images/UI/UI_인벤창.png";

    private static readonly string[] SCENES =
    {
        "Assets/Scenes/Town.unity",
        "Assets/Scenes/Floor_1.unity",
        "Assets/Scenes/Floor_2.unity",
        "Assets/Scenes/Floor_3.unity"
    };

    // 세로로 긴 칸을 쓰는 장비칸 이름
    private static readonly string[] TALL_SLOTS = { "Slot_Weapon", "Slot_Chest", "Slot_Legs" };

    [MenuItem("Yggdrasil/인벤토리 장비칸에 칸 그림 넣기 (마을, 1~3층)")]
    private static void Apply()
    {
        if (EditorApplication.isPlaying == true)
        {
            Debug.LogWarning("[장비칸 그림] 플레이를 멈춘 뒤 실행하세요");
            return;
        }

        // 바뀐 UI 그림 파일을 먼저 새로 불러옴 (그림을 덮어쓴 뒤 바로 눌러도 반영되게)
        AssetDatabase.Refresh();
        RefreshImage(SQUARE_PATH);
        RefreshImage(TALL_PATH);
        RefreshImage(FRAME_PATH);

        Sprite square = LoadSprite(SQUARE_PATH);
        Sprite tall = LoadSprite(TALL_PATH);
        if (square == null || tall == null)
        {
            Debug.LogWarning("[장비칸 그림] 그림을 찾지 못함: " + SQUARE_PATH + " / " + TALL_PATH);
            return;
        }

        // 위험: 지금 씬에 저장 안 한 변경이 있으면 먼저 물어봄 (취소하면 중단)
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        string originalScene = SceneManager.GetActiveScene().path;
        string msg = "[장비칸 그림]";

        for (int i = 0; i < SCENES.Length; i++)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENES[i], OpenSceneMode.Single);
            int nChanged = 0;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                EquipmentSlotUI[] slots = roots[r].GetComponentsInChildren<EquipmentSlotUI>(true);
                for (int s = 0; s < slots.Length; s++)
                {
                    Image image = slots[s].GetComponent<Image>();
                    if (image == null)
                    {
                        continue;
                    }
                    bool bTall = IsTallSlot(slots[s].gameObject.name);
                    image.sprite = bTall == true ? tall : square;
                    image.type = Image.Type.Simple;
                    image.preserveAspect = false;
                    Color col = image.color;
                    col.a = 1f;
                    image.color = col;
                    EditorUtility.SetDirty(image);
                    nChanged++;
                }
            }

            if (nChanged > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            msg += "\n- " + scene.name + ": 장비칸 " + nChanged + "개";
        }

        if (string.IsNullOrEmpty(originalScene) == false)
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }
        Debug.Log(msg);
    }

    // 세로로 긴 칸인지 (무기, 갑옷, 바지)
    private static bool IsTallSlot(string sName)
    {
        for (int i = 0; i < TALL_SLOTS.Length; i++)
        {
            if (sName == TALL_SLOTS[i])
            {
                return true;
            }
        }
        return false;
    }

    // 그림 다시 불러오기 (UI 용 스프라이트 설정이 아니면 맞춰 줌)
    private static void RefreshImage(string sPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(sPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
        }
        importer.SaveAndReimport();
    }

    // 그림 파일에서 스프라이트 불러오기
    private static Sprite LoadSprite(string sPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sPath);
        if (sprite != null)
        {
            return sprite;
        }
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(sPath);
        List<Sprite> found = new List<Sprite>();
        for (int i = 0; i < all.Length; i++)
        {
            Sprite one = all[i] as Sprite;
            if (one != null)
            {
                found.Add(one);
            }
        }
        if (found.Count > 0)
        {
            return found[0];
        }
        return null;
    }
}
