/*
 * TitleVideoSetup.cs
 * 메뉴 Yggdrasil/타이틀 배경 영상 넣기
 * 타이틀 씬 UI 맨 뒤에 화면 가득 배경 영상(TitleBackground.mp4)을 넣고 반복 재생하게 한다 (12.10)
 *  - 영상 전용 Canvas(TitleVideoCanvas) 를 다른 Canvas 보다 낮은 순서로 만들고 그 안에 TitleVideoBG 를 넣어 로고, 버튼보다 뒤에 그림
 *  - 예전에 다른 Canvas 안에 넣은 TitleVideoBG 가 있으면 이 Canvas 로 옮김
 *  - RawImage + VideoPlayer(반복, 소리 끔) + TitleVideoBackground
 *  - 이미 있으면 영상만 다시 연결
 * 실행 후 Ctrl+S. 되돌리려면 TitleVideoBG 를 지우면 원래 3D 배경이 보임
 * 담당: 김보민 (씬 데이터만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public static class TitleVideoSetup
{
    private const string VIDEO_PATH = "Assets/Programming/UI/Video/TitleBackground.mp4";
    private const string OBJ_NAME = "TitleVideoBG";
    private const string CANVAS_NAME = "TitleVideoCanvas";   // 영상 전용 Canvas (다른 화면보다 뒤)

    [MenuItem("Yggdrasil/타이틀 배경 영상 넣기")]
    private static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Title")
        {
            EditorUtility.DisplayDialog("타이틀 배경 영상", "타이틀(Title) 씬을 먼저 열어 주세요.", "확인");
            return;
        }
        VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VIDEO_PATH);
        if (clip == null)
        {
            EditorUtility.DisplayDialog("타이틀 배경 영상", VIDEO_PATH + " 영상을 찾지 못했어요.", "확인");
            return;
        }

        // 영상 전용 Canvas 를 다른 화면 Canvas 보다 뒤 순서로 만듦
        // 위험: 다른 Canvas 안에 넣으면 그 Canvas 순서가 버튼 Canvas 보다 높을 때 버튼을 덮음
        int nLowest = 0;
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i].isRootCanvas == true && canvases[i].gameObject.name != CANVAS_NAME && canvases[i].sortingOrder < nLowest)
            {
                nLowest = canvases[i].sortingOrder;
            }
        }
        GameObject canvasObj = GameObject.Find(CANVAS_NAME);
        if (canvasObj == null)
        {
            canvasObj = new GameObject(CANVAS_NAME, typeof(RectTransform), typeof(Canvas));
            canvasObj.layer = LayerMask.NameToLayer("UI");
            SceneManager.MoveGameObjectToScene(canvasObj, scene);
            Undo.RegisterCreatedObjectUndo(canvasObj, "타이틀 배경 영상");
        }
        Canvas videoCanvas = canvasObj.GetComponent<Canvas>();
        videoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        videoCanvas.sortingOrder = nLowest - 10;
        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();

        // 예전에 다른 Canvas 에 넣은 영상이 있으면 이 Canvas 로 옮김
        GameObject obj = null;
        RawImage[] raws = Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < raws.Length; i++)
        {
            if (raws[i].gameObject.name == OBJ_NAME)
            {
                obj = raws[i].gameObject;
                break;
            }
        }
        if (obj == null)
        {
            obj = new GameObject(OBJ_NAME, typeof(RectTransform), typeof(RawImage), typeof(VideoPlayer));
            Undo.RegisterCreatedObjectUndo(obj, "타이틀 배경 영상");
        }
        obj.layer = canvasObj.layer;
        RectTransform rt = obj.GetComponent<RectTransform>();
        Undo.SetTransformParent(rt, canvasRect, "타이틀 배경 영상");
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        // 로고, 버튼보다 뒤
        obj.transform.SetAsFirstSibling();

        VideoPlayer player = obj.GetComponent<VideoPlayer>();
        if (player == null)
        {
            player = obj.AddComponent<VideoPlayer>();
        }
        player.source = VideoSource.VideoClip;
        player.clip = clip;
        player.isLooping = true;
        player.playOnAwake = false;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;

        RawImage raw = obj.GetComponent<RawImage>();
        raw.raycastTarget = false;

        if (obj.GetComponent<TitleVideoBackground>() == null)
        {
            obj.AddComponent<TitleVideoBackground>();
        }

        EditorUtility.SetDirty(obj);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = obj;
        EditorUtility.DisplayDialog("타이틀 배경 영상", "타이틀 화면 맨 뒤에 배경 영상을 넣었어요.\n플레이해서 확인한 뒤 Ctrl+S 로 저장하세요.", "확인");
    }
}
