/*
 * TitleMenuLayout.cs
 * 메뉴 Yggdrasil/타이틀 버튼 왼쪽 배치 (12.10)
 * 타이틀 화면을 받은 시안처럼 바꾼다
 *  - 로고는 왼쪽 위
 *  - 버튼(싱글 플레이, 멀티 플레이, 설정, 종료)은 로고 아래 왼쪽에 세로로, 글씨는 왼쪽 정렬
 *  - 마우스를 올리면 상자 대신 아래 보라색 밑줄과 왼쪽 마름모가 나타나고 글씨가 하얗게 밝아짐
 *    (밑줄: UI_타이틀밑줄, 마름모: UI_타이틀마름모, 나타나는 효과는 HoverFadeImage)
 * Title 씬을 열고 실행한 뒤 Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TitleMenuLayout
{
    private const string UNDERLINE = "Assets/Programming/UI/Images/UI/UI_타이틀밑줄.png";
    private const string DIAMOND = "Assets/Programming/UI/Images/UI/UI_타이틀마름모.png";
    private const string UNDO_NAME = "타이틀 버튼 왼쪽 배치";

    // 1920x1080 기준, 화면 왼쪽 위에서의 거리
    private static readonly string[] BUTTON_PATHS = { "Canvas/Single Play Button", "Canvas/Multi Play Button", "Canvas/Setting", "Canvas/End" };
    private const string LOGO_PATH = "Canvas/TItle text Image/Title Image";
    private static readonly Vector2 LOGO_POS = new Vector2(110f, 70f);
    private const float LOGO_WIDTH = 560f;
    private static readonly Vector2 FIRST_BUTTON_POS = new Vector2(130f, 500f);
    private static readonly Vector2 BUTTON_SIZE = new Vector2(440f, 72f);
    private const float BUTTON_GAP = 92f;
    private const float TEXT_LEFT = 56f;          // 마름모 자리
    private const float DIAMOND_SIZE = 34f;
    private const float FONT_SIZE = 40f;

    private static readonly Color TEXT_NORMAL = new Color(0.88f, 0.85f, 0.95f, 1f);
    private static readonly Color TEXT_HOVER = Color.white;

    [MenuItem("Yggdrasil/타이틀 버튼 왼쪽 배치")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Title")
        {
            EditorUtility.DisplayDialog("타이틀 버튼 배치", "타이틀(Title) 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        SetupSprite(UNDERLINE);
        SetupSprite(DIAMOND);
        Sprite underline = AssetDatabase.LoadAssetAtPath<Sprite>(UNDERLINE);
        Sprite diamond = AssetDatabase.LoadAssetAtPath<Sprite>(DIAMOND);

        int nDone = 0;
        GameObject logo = FindPath(LOGO_PATH);
        if (logo != null)
        {
            RectTransform lrt = logo.GetComponent<RectTransform>();
            Image limg = logo.GetComponent<Image>();
            float fAspect = 0.75f;
            if (limg != null && limg.sprite != null)
            {
                fAspect = limg.sprite.rect.height / limg.sprite.rect.width;
            }
            PlaceTopLeft(lrt, LOGO_POS, new Vector2(LOGO_WIDTH, LOGO_WIDTH * fAspect));
        }

        for (int i = 0; i < BUTTON_PATHS.Length; i++)
        {
            GameObject btnObj = FindPath(BUTTON_PATHS[i]);
            if (btnObj == null)
            {
                continue;
            }
            RectTransform brt = btnObj.GetComponent<RectTransform>();
            PlaceTopLeft(brt, new Vector2(FIRST_BUTTON_POS.x, FIRST_BUTTON_POS.y + BUTTON_GAP * i), BUTTON_SIZE);

            // 마우스 올림 그림을 밑줄로
            Image img = btnObj.GetComponent<Image>();
            if (img != null && underline != null)
            {
                Undo.RecordObject(img, UNDO_NAME);
                img.sprite = underline;
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                Color c = img.color;
                img.color = new Color(1f, 1f, 1f, c.a);
                EditorUtility.SetDirty(img);
            }

            // 왼쪽 마름모
            Image marker = GetOrCreateMarker(btnObj.transform, diamond);

            // 글씨 왼쪽 정렬
            TMP_Text text = btnObj.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                Undo.RecordObject(text, UNDO_NAME);
                Undo.RecordObject(text.rectTransform, UNDO_NAME);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = new Vector2(TEXT_LEFT, 0f);
                text.rectTransform.offsetMax = Vector2.zero;
                text.text = text.text.Trim();
                text.alignment = TextAlignmentOptions.Left;
                text.fontSize = FONT_SIZE;
                text.color = TEXT_NORMAL;
                EditorUtility.SetDirty(text);
            }

            // 마우스 올림 효과: 밑줄과 마름모가 같이, 글씨는 하얗게
            HoverFadeImage hover = btnObj.GetComponent<HoverFadeImage>();
            if (hover == null)
            {
                hover = Undo.AddComponent<HoverFadeImage>(btnObj);
            }
            SerializedObject so = new SerializedObject(hover);
            SetColor(so, "normalTextColor", TEXT_NORMAL);
            SetColor(so, "hoverTextColor", TEXT_HOVER);
            SerializedProperty extra = so.FindProperty("extraTargets");
            if (extra != null && marker != null)
            {
                extra.arraySize = 1;
                extra.GetArrayElementAtIndex(0).objectReferenceValue = marker;
            }
            so.ApplyModifiedProperties();
            nDone++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("타이틀 버튼 배치", "로고를 왼쪽 위로, 버튼 " + nDone + "개를 그 아래 왼쪽으로 옮겼어요.\n플레이해서 확인한 뒤 Ctrl+S 로 저장하세요.", "확인");
    }

    // 화면 왼쪽 위 기준 자리와 크기 (1920x1080 기준 값)
    private static void PlaceTopLeft(RectTransform _rt, Vector2 _vPos, Vector2 _vSize)
    {
        Canvas canvas = _rt.GetComponentInParent<Canvas>(true);
        if (canvas == null)
        {
            return;
        }
        RectTransform canvasRect = canvas.rootCanvas.GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        canvasRect.GetWorldCorners(corners);
        float fScale = canvasRect.lossyScale.x;
        Vector3 vTopLeft = corners[1];

        Undo.RecordObject(_rt, UNDO_NAME);
        _rt.anchorMin = new Vector2(0.5f, 0.5f);
        _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0f, 1f);
        float fParentScale = _rt.parent != null ? _rt.parent.lossyScale.x : 1f;
        if (fParentScale > 0.0001f)
        {
            _rt.sizeDelta = _vSize * (fScale / fParentScale);
        }
        _rt.position = vTopLeft + new Vector3(_vPos.x * fScale, -_vPos.y * fScale, 0f);
        EditorUtility.SetDirty(_rt);
    }

    private static Image GetOrCreateMarker(Transform _btn, Sprite _sprite)
    {
        Transform found = _btn.Find("Marker");
        GameObject obj;
        if (found != null)
        {
            obj = found.gameObject;
        }
        else
        {
            obj = new GameObject("Marker", typeof(RectTransform), typeof(Image));
            obj.layer = _btn.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(obj, UNDO_NAME);
            obj.transform.SetParent(_btn, false);
        }
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(DIAMOND_SIZE, DIAMOND_SIZE);
        rt.anchoredPosition = new Vector2(TEXT_LEFT * 0.45f, 0f);
        Image img = obj.GetComponent<Image>();
        img.sprite = _sprite;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        EditorUtility.SetDirty(img);
        return img;
    }

    private static void SetColor(SerializedObject _so, string _sName, Color _color)
    {
        SerializedProperty p = _so.FindProperty(_sName);
        if (p != null)
        {
            p.colorValue = _color;
        }
    }

    private static void SetupSprite(string _sPath)
    {
        TextureImporter imp = AssetImporter.GetAtPath(_sPath) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }

    // 꺼져 있어도 경로로 찾기
    private static GameObject FindPath(string _sPath)
    {
        string[] parts = _sPath.Split('/');
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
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
}
