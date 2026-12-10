/*
 * NewUIImageApplier1210.cs
 * 메뉴 Yggdrasil/새 UI 이미지 적용 (12.10)
 * 12.10 에 받은 UI 그림 중 크기나 모양이 달라 파일만 덮어쓸 수 없는 것을 씬에 넣는다
 *  - UI_긴막대: 설정창 단축키 줄 배경(설정창 단축키 버튼 그림을 쓰던 곳), NPC 대화 선택지 버튼 배경
 *  - UI_버튼_둥근: 확인창(ConfirmDialogUI) 네, 아니오 버튼 배경 (씬과 ConfirmDialog 프리팹)
 *  - 나머지 버튼: 구매, 판매, 감정, 강화, 각인 같은 NPC 기능 버튼은 UI_버튼_육각, 그 밖의 버튼은 UI_버튼_둥근
 *    (빼는 것: 아이템 칸, X 버튼, 슬라이더와 스크롤, 타이틀 메뉴처럼 자기 그림이 있는 버튼, 투명 버튼)
 *  - 세 그림 모두 모서리가 늘어나지 않게 9칸 자르기(Sliced) 로 설정하고, 버튼 글씨는 밝은 바탕에 보이게 진한 갈색으로
 * 마을(Town), 타이틀(Title) 씬을 열고 각각 실행한 뒤 Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬, 프리팹, 그림 설정만 수정)
 */

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class NewUIImageApplier1210
{
    private const string UI_DIR = "Assets/Programming/UI/Images/UI/";
    private const string BAR = UI_DIR + "UI_긴막대.png";
    private const string ROUND = UI_DIR + "UI_버튼_둥근.png";
    private const string HEX = UI_DIR + "UI_버튼_육각.png";
    private const string OLD_KEY_ROW = UI_DIR + "설정창 단축키 버튼.png";
    private const string CONFIRM_PREFAB = "Assets/Programming/UI/Prefabs/ConfirmDialog.prefab";
    private const string UNDO_NAME = "새 UI 이미지 적용 12.10";

    private static readonly Color TEXT_DARK = new Color(0.24f, 0.17f, 0.13f, 1f);   // 밝은 버튼 위 글씨

    [MenuItem("Yggdrasil/새 UI 이미지 적용 (12.10)")]
    private static void Apply()
    {
        string msg = ApplyCurrentScene();
        EditorUtility.DisplayDialog("새 UI 이미지 적용 (12.10)", msg, "확인");
    }

    // 열린 씬에 적용하고 결과 글을 돌려줌 (전체 씬 적용 메뉴에서도 부름)
    public static string ApplyCurrentScene()
    {
        // 그림을 Sprite 로, 모서리 크기 지정 (왼, 아래, 오른, 위)
        SetupSprite(BAR, new Vector4(26f, 24f, 26f, 24f));
        SetupSprite(ROUND, new Vector4(40f, 40f, 40f, 40f));
        SetupSprite(HEX, new Vector4(70f, 30f, 70f, 30f));

        Sprite bar = AssetDatabase.LoadAssetAtPath<Sprite>(BAR);
        Sprite round = AssetDatabase.LoadAssetAtPath<Sprite>(ROUND);
        Sprite hex = AssetDatabase.LoadAssetAtPath<Sprite>(HEX);
        Sprite oldKeyRow = AssetDatabase.LoadAssetAtPath<Sprite>(OLD_KEY_ROW);
        if (bar == null || round == null)
        {
            return "UI_긴막대.png 또는 UI_버튼_둥근.png 를 찾지 못했습니다.";
        }

        int nKeyRows = 0;
        int nChoices = 0;
        int nConfirm = 0;
        Scene scene = SceneManager.GetActiveScene();

        // 1. 설정창 단축키 줄
        Image[] images = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < images.Length; i++)
        {
            if (oldKeyRow != null && images[i].sprite == oldKeyRow)
            {
                SetSliced(images[i], bar);
                nKeyRows++;
            }
        }

        // 2. NPC 대화 선택지 버튼
        NPCDialogue[] dialogues = Object.FindObjectsByType<NPCDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < dialogues.Length; i++)
        {
            if (dialogues[i].choiceButtons == null)
            {
                continue;
            }
            for (int b = 0; b < dialogues[i].choiceButtons.Length; b++)
            {
                if (ApplyToButton(dialogues[i].choiceButtons[b], bar) == true)
                {
                    nChoices++;
                }
            }
        }

        // 3. 확인창 네, 아니오 (씬)
        ConfirmDialogUI[] confirms = Object.FindObjectsByType<ConfirmDialogUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < confirms.Length; i++)
        {
            nConfirm += ApplyConfirm(confirms[i], round);
        }
        // 4. 나머지 버튼
        int nRound = 0;
        int nHex = 0;
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            Image img = buttons[i].targetGraphic as Image;
            if (img != null && (img.sprite == bar || img.sprite == round || img.sprite == hex))
            {
                continue;   // 위에서 이미 넣음
            }
            if (IsSkipButton(buttons[i]) == true)
            {
                continue;
            }
            if (IsActionButton(buttons[i]) == true && hex != null)
            {
                ApplyToButton(buttons[i], hex);
                nHex++;
            }
            else
            {
                ApplyToButton(buttons[i], round);
                nRound++;
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);

        // 5. 확인창 프리팹
        int nPrefab = 0;
        GameObject root = PrefabUtility.LoadPrefabContents(CONFIRM_PREFAB);
        if (root != null)
        {
            ConfirmDialogUI[] inPrefab = root.GetComponentsInChildren<ConfirmDialogUI>(true);
            for (int i = 0; i < inPrefab.Length; i++)
            {
                nPrefab += ApplyConfirm(inPrefab[i], round);
            }
            PrefabUtility.SaveAsPrefabAsset(root, CONFIRM_PREFAB);
            PrefabUtility.UnloadPrefabContents(root);
        }

        string msg = scene.name + " 씬\n단축키 줄 " + nKeyRows + "개\nNPC 선택지 버튼 " + nChoices + "개\n확인창 버튼 " + nConfirm + "개 (프리팹 " + nPrefab + "개)\n둥근 버튼 " + nRound + "개, 육각 버튼 " + nHex + "개\n\nCtrl+S 로 저장하세요.";
        Debug.Log("[새 UI 12.10] " + msg.Replace("\n", ", "));
        return msg;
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
        if (imp.alphaIsTransparency == false)
        {
            imp.alphaIsTransparency = true;
            bChanged = true;
        }
        if (bChanged == true)
        {
            imp.SaveAndReimport();
        }
    }

    // 모서리가 늘어나지 않게 9칸 자르기, 칸 높이에 맞춰 모서리 크기 조절
    private static void SetSliced(Image _img, Sprite _sprite)
    {
        Undo.RecordObject(_img, UNDO_NAME);
        _img.sprite = _sprite;
        _img.type = Image.Type.Sliced;
        _img.fillCenter = true;
        Color c = _img.color;
        _img.color = new Color(1f, 1f, 1f, c.a < 0.05f ? 1f : c.a);
        float fH = _img.rectTransform.rect.height;
        if (fH > 1f)
        {
            _img.pixelsPerUnitMultiplier = _sprite.rect.height / fH;
        }
        EditorUtility.SetDirty(_img);
    }

    private static bool ApplyToButton(Button _btn, Sprite _sprite)
    {
        if (_btn == null)
        {
            return false;
        }
        Image img = _btn.targetGraphic as Image;
        if (img == null)
        {
            img = _btn.GetComponent<Image>();
        }
        if (img == null)
        {
            img = Undo.AddComponent<Image>(_btn.gameObject);
            _btn.targetGraphic = img;
        }
        SetSliced(img, _sprite);

        TMP_Text[] texts = _btn.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            Undo.RecordObject(texts[i], UNDO_NAME);
            texts[i].color = TEXT_DARK;
            EditorUtility.SetDirty(texts[i]);
        }
        return true;
    }

    // 그림을 바꾸면 안 되는 버튼
    private static bool IsSkipButton(Button _btn)
    {
        if (_btn.GetComponentInParent<Slider>(true) != null || _btn.GetComponentInParent<Scrollbar>(true) != null)
        {
            return true;
        }
        if (_btn.GetComponent<InventorySlot>() != null || _btn.GetComponent<EquipmentSlotUI>() != null || _btn.GetComponent<HoverFadeImage>() != null)
        {
            return true;
        }
        if (_btn.GetComponent<CloseXButton>() != null)
        {
            return true;
        }
        // 닫기, 나가기처럼 글씨 있는 버튼은 바꾸고, X 그림 버튼은 아래 글씨 없음 검사에서 빠짐
        string sName = _btn.name.ToLower();
        if (sName.Contains("slot") == true || sName == "x" || sName == "closex")
        {
            return true;
        }
        Image img = _btn.targetGraphic as Image;
        if (img != null)
        {
            // 투명 버튼 (글씨만 보이게 일부러 둔 것)
            if (img.color.a < 0.05f && img.sprite == null)
            {
                return true;
            }
            if (img.sprite != null)
            {
                string sSprite = img.sprite.name;
                if (sSprite.Contains("슬롯") == true || sSprite.Contains("X버튼") == true || sSprite.Contains("Close") == true || sSprite.Contains("코인") == true
                    || sSprite.StartsWith("Item") == true || sSprite.StartsWith("W_") == true || sSprite.StartsWith("A_") == true)
                {
                    return true;
                }
            }
        }
        // 글씨도 그림도 없는 버튼 (아이콘 칸 등)
        if (_btn.GetComponentInChildren<TMP_Text>(true) == null)
        {
            return true;
        }
        return false;
    }

    // NPC 기능 버튼인지 (글씨로 판단)
    private static readonly string[] ACTION_WORDS = { "구매", "판매", "감정", "강화", "각인", "제작", "수리", "교환" };
    private static bool IsActionButton(Button _btn)
    {
        TMP_Text text = _btn.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            return false;
        }
        for (int i = 0; i < ACTION_WORDS.Length; i++)
        {
            if (text.text.Contains(ACTION_WORDS[i]) == true)
            {
                return true;
            }
        }
        return false;
    }

    // 확인창의 네, 아니오 버튼 (필드 이름으로 찾음)
    private static int ApplyConfirm(ConfirmDialogUI _dialog, Sprite _sprite)
    {
        int nCount = 0;
        SerializedObject so = new SerializedObject(_dialog);
        string[] fields = { "yesButton", "noButton" };
        for (int i = 0; i < fields.Length; i++)
        {
            SerializedProperty prop = so.FindProperty(fields[i]);
            if (prop == null)
            {
                continue;
            }
            Button btn = prop.objectReferenceValue as Button;
            if (ApplyToButton(btn, _sprite) == true)
            {
                nCount++;
            }
        }
        return nCount;
    }
}
