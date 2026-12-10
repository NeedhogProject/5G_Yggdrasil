// MapAreaEditor.cs
// MapArea 범위를 씬 뷰에서 손잡이로 끌어 조절하고, 인스펙터에서 지도 미리보기를 보여주는 에디터 도구.
// 손잡이로 바꾼 크기와 위치는 Ctrl+Z 로 되돌릴 수 있다.
// 미리보기는 MapArea 가 있는 씬만 찍으므로 여러 씬을 함께 열어도 섞이지 않는다.
// 담당: 정건희

using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

[CustomEditor(typeof(MapArea))]
public class MapAreaEditor : Editor
{
    private const int PREVIEW_LONG_SIDE = 512;

    private readonly BoxBoundsHandle boxHandle = new BoxBoundsHandle();
    private Texture2D texPreview;

    private void OnDisable()
    {
        if (texPreview != null)
        {
            DestroyImmediate(texPreview);
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("씬 뷰에서 파란 상자의 면 손잡이를 끌어 범위를 조절합니다.", MessageType.Info);

        if (GUILayout.Button("지도 미리보기") == true)
        {
            RenderPreview((MapArea)target);
        }

        if (texPreview != null)
        {
            Rect rect = GUILayoutUtility.GetAspectRect((float)texPreview.width / texPreview.height);
            GUI.DrawTexture(rect, texPreview, ScaleMode.ScaleToFit);
        }
    }

    // 씬 뷰 범위 손잡이
    private void OnSceneGUI()
    {
        MapArea area = (MapArea)target;
        SerializedObject so = new SerializedObject(area);
        SerializedProperty propSize = so.FindProperty("vSize");

        boxHandle.center = area.transform.position;
        boxHandle.size = propSize.vector3Value;
        boxHandle.SetColor(new Color(0.3f, 0.8f, 1f, 1f));

        EditorGUI.BeginChangeCheck();
        boxHandle.DrawHandle();
        if (EditorGUI.EndChangeCheck() == true)
        {
            Undo.RecordObjects(new Object[] { area, area.transform }, "지도 범위 조절");
            area.transform.position = boxHandle.center;
            propSize.vector3Value = boxHandle.size;
            so.ApplyModifiedProperties();
        }
    }

    // 가릴 구역을 미리보기 그림에 타원으로 칠함 (테두리 3픽셀)
    private void DrawCovers(System.Collections.Generic.List<Rect> _listRect, int _nWidth, int _nHeight)
    {
        for (int i = 0; i < _listRect.Count; i++)
        {
            Rect rect = _listRect[i];
            float fCx = rect.center.x * _nWidth;
            float fCy = rect.center.y * _nHeight;
            float fRx = rect.width * 0.5f * _nWidth;
            float fRy = rect.height * 0.5f * _nHeight;
            int nMinX = Mathf.Max(0, Mathf.FloorToInt(fCx - fRx));
            int nMaxX = Mathf.Min(_nWidth - 1, Mathf.CeilToInt(fCx + fRx));
            int nMinY = Mathf.Max(0, Mathf.FloorToInt(fCy - fRy));
            int nMaxY = Mathf.Min(_nHeight - 1, Mathf.CeilToInt(fCy + fRy));
            for (int y = nMinY; y <= nMaxY; y++)
            {
                for (int x = nMinX; x <= nMaxX; x++)
                {
                    float fDx = (x + 0.5f - fCx) / fRx;
                    float fDy = (y + 0.5f - fCy) / fRy;
                    float fDist = Mathf.Sqrt(fDx * fDx + fDy * fDy);
                    if (fDist > 1f)
                    {
                        continue;
                    }
                    bool bRim = (1f - fDist) * Mathf.Min(fRx, fRy) < 3f;
                    texPreview.SetPixel(x, y, bRim == true ? MapArea.COVER_RIM : MapArea.COVER_FILL);
                }
            }
        }
    }

    // 같은 씬의 메인 카메라 방향 (없으면 0)
    private static int FindCameraQuarter(MapArea _area)
    {
        GameObject[] arrRoot = _area.gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < arrRoot.Length; i++)
        {
            Camera[] arrCam = arrRoot[i].GetComponentsInChildren<Camera>(true);
            for (int j = 0; j < arrCam.Length; j++)
            {
                if (arrCam[j].CompareTag("MainCamera") == true)
                {
                    return MapArea.ToQuarter(arrCam[j].transform.eulerAngles.y);
                }
            }
        }
        return 0;
    }

    // 지금 범위로 지도를 한 번 찍어 인스펙터에 표시
    private void RenderPreview(MapArea _area)
    {
        int nQuarter = FindCameraQuarter(_area);
        Vector2 vMapSize = _area.GetMapSize(nQuarter);
        float fAspect = vMapSize.x / vMapSize.y;
        int nWidth = PREVIEW_LONG_SIDE;
        int nHeight = PREVIEW_LONG_SIDE;
        if (fAspect >= 1f)
        {
            nHeight = Mathf.Max(16, Mathf.RoundToInt(PREVIEW_LONG_SIDE / fAspect));
        }
        else
        {
            nWidth = Mathf.Max(16, Mathf.RoundToInt(PREVIEW_LONG_SIDE * fAspect));
        }

        GameObject objCam = new GameObject("MapPreviewCamera");
        objCam.hideFlags = HideFlags.HideAndDontSave;
        Camera cam = objCam.AddComponent<Camera>();
        cam.enabled = false;
        cam.scene = _area.gameObject.scene;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        cam.cullingMask = MapArea.CullingMask;
        _area.SetupCamera(cam, nQuarter);

        RenderTexture rt = new RenderTexture(nWidth, nHeight, 24);
        cam.targetTexture = rt;
        _area.RenderMap(cam);

        RenderTexture rtPrev = RenderTexture.active;
        RenderTexture.active = rt;
        if (texPreview != null)
        {
            DestroyImmediate(texPreview);
        }
        texPreview = new Texture2D(nWidth, nHeight, TextureFormat.RGB24, false);
        texPreview.ReadPixels(new Rect(0f, 0f, nWidth, nHeight), 0, 0);
        DrawCovers(_area.GetCoverRects(nQuarter), nWidth, nHeight);
        texPreview.Apply();
        RenderTexture.active = rtPrev;

        cam.targetTexture = null;
        rt.Release();
        DestroyImmediate(rt);
        DestroyImmediate(objCam);
    }
}
