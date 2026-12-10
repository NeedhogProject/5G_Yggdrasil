// MapUI.cs
// M 키로 여는 전체 지도. MapArea 가 시작할 때 자동으로 만들어지며 UI 도 코드에서 직접 생성한다.
// 지도를 열 때 위에서 내려다보는 카메라로 한 번 촬영하고, 열려 있는 동안 아이콘 위치만 갱신한다.
// 아이콘: 내 위치(삼각형), 파티원
// 담당: 정건희

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 설정창(PauseMenuManager)보다 먼저 ESC 를 처리하도록 앞당김
[DefaultExecutionOrder(-100)]
public class MapUI : MonoBehaviour
{
    private const float MAP_MAX_WIDTH = 1500f;
    private const float MAP_MAX_HEIGHT = 900f;
    private const int RT_LONG_SIDE = 1024;

    private static readonly Color COLOR_BACK = new Color(0f, 0f, 0f, 0.75f);
    private static readonly Color COLOR_FRAME = new Color(0.85f, 0.75f, 0.5f, 1f);
    private static readonly Color COLOR_ME = new Color(1f, 0.85f, 0.2f, 1f);
    private static readonly Color COLOR_PARTY = new Color(0.3f, 0.8f, 1f, 1f);

    private GameObject objRoot;
    private RectTransform trMapRect;
    private RawImage imgMap;
    private Camera camMap;
    private RenderTexture rtMap;
    private Sprite sprCircle;
    private Sprite sprTriangle;

    private RectTransform trMe;
    private readonly List<RectTransform> listParty = new List<RectTransform>();
    private int nQuarter = 0; // 지도 회전 (메인 카메라 방향, 90도 단위)

    public static bool IsOpen { get; private set; }

    private void Awake()
    {
        sprCircle = CreateSprite(false);
        sprTriangle = CreateSprite(true);
        BuildUI();
        objRoot.SetActive(false);
        IsOpen = false;
    }

    private void OnDestroy()
    {
        IsOpen = false;
        if (rtMap != null)
        {
            rtMap.Release();
        }
    }

    private void Update()
    {
        if (InputReader.Instance != null && InputReader.Instance.MapPressed == true)
        {
            if (IsOpen == true)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        if (IsOpen == true && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame == true)
        {
            Close();
            // 같은 ESC 로 설정창이 열리지 않도록 처리 완료 표시
            EscapeButtonClick.LastHandledFrame = Time.frameCount;
        }

        if (IsOpen == true)
        {
            UpdateMovingIcons();
        }
    }

    // 지도 열기 (범위가 없는 씬에서는 무시)
    private void Open()
    {
        MapArea area = MapArea.Current;
        if (area == null)
        {
            return;
        }

        nQuarter = 0;
        if (Camera.main != null)
        {
            nQuarter = MapArea.ToQuarter(Camera.main.transform.eulerAngles.y);
        }
        SetupCamera(area);
        BuildCovers(area);

        objRoot.SetActive(true);
        IsOpen = true;
        UpdateMovingIcons();
    }

    // 가릴 구역 위에 불투명 원을 다시 만든다 (지도 그림 바로 위, 아이콘 아래)
    private void BuildCovers(MapArea _area)
    {
        for (int i = trMapRect.childCount - 1; i >= 0; i--)
        {
            Transform trChild = trMapRect.GetChild(i);
            if (trChild.name == "Cover")
            {
                Destroy(trChild.gameObject);
            }
        }

        List<Rect> listRect = _area.GetCoverRects(nQuarter);
        for (int i = 0; i < listRect.Count; i++)
        {
            RectTransform trCover = CreateIcon("Cover", sprCircle, MapArea.COVER_FILL, Vector2.zero);
            trCover.anchorMin = listRect[i].min;
            trCover.anchorMax = listRect[i].max;
            trCover.anchoredPosition = Vector2.zero;
            trCover.sizeDelta = Vector2.zero;
            Outline outline = trCover.gameObject.AddComponent<Outline>();
            outline.effectColor = MapArea.COVER_RIM;
            outline.effectDistance = new Vector2(3f, 3f);
            outline.useGraphicAlpha = false;
            // 지도 그림(첫 번째 자식) 바로 위
            trCover.SetSiblingIndex(1);
        }
    }

    private void Close()
    {
        objRoot.SetActive(false);
        IsOpen = false;
    }

    // 범위에 맞춰 카메라와 지도 크기를 정하고 촬영
    private void SetupCamera(MapArea _area)
    {
        Vector2 vMapSize = _area.GetMapSize(nQuarter);
        float fAspect = vMapSize.x / vMapSize.y;

        int nWidth = RT_LONG_SIDE;
        int nHeight = RT_LONG_SIDE;
        if (fAspect >= 1f)
        {
            nHeight = Mathf.Max(16, Mathf.RoundToInt(RT_LONG_SIDE / fAspect));
        }
        else
        {
            nWidth = Mathf.Max(16, Mathf.RoundToInt(RT_LONG_SIDE * fAspect));
        }

        if (rtMap == null || rtMap.width != nWidth || rtMap.height != nHeight)
        {
            if (rtMap != null)
            {
                rtMap.Release();
            }
            rtMap = new RenderTexture(nWidth, nHeight, 24);
            camMap.targetTexture = rtMap;
            imgMap.texture = rtMap;
        }

        float fMapWidth = MAP_MAX_WIDTH;
        float fMapHeight = MAP_MAX_WIDTH / fAspect;
        if (fMapHeight > MAP_MAX_HEIGHT)
        {
            fMapHeight = MAP_MAX_HEIGHT;
            fMapWidth = MAP_MAX_HEIGHT * fAspect;
        }
        trMapRect.sizeDelta = new Vector2(fMapWidth, fMapHeight);

        _area.SetupCamera(camMap, nQuarter);
        _area.RenderMap(camMap);
    }

    // 내 위치와 파티원 위치 갱신
    private void UpdateMovingIcons()
    {
        MapArea area = MapArea.Current;
        if (area == null)
        {
            Close();
            return;
        }

        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            PlaceIcon(trMe, area, player.transform.position);
            trMe.localRotation = Quaternion.Euler(0f, 0f, nQuarter * 90f - player.transform.eulerAngles.y);
        }
        else
        {
            trMe.gameObject.SetActive(false);
        }

        IReadOnlyList<NetworkPlayerAvatar> listRemote = NetworkPlayerAvatar.Remotes;
        while (listParty.Count < listRemote.Count)
        {
            listParty.Add(CreateIcon("Party", sprCircle, COLOR_PARTY, new Vector2(24f, 24f)));
        }
        for (int i = 0; i < listParty.Count; i++)
        {
            bool bShow = i < listRemote.Count && listRemote[i] != null && listRemote[i].IsDead == false;
            // 다른 층에 있는 파티원은 표시하지 않음
            if (bShow == true && GameManager.Instance != null && listRemote[i].Floor != GameManager.Instance.CurrentFloor)
            {
                bShow = false;
            }
            if (bShow == false)
            {
                listParty[i].gameObject.SetActive(false);
                continue;
            }
            PlaceIcon(listParty[i], area, listRemote[i].transform.position);
        }
        trMe.SetAsLastSibling();
    }

    // 월드 위치에 아이콘 배치 (범위 밖이면 대체 위치, 대체 위치도 없으면 숨김)
    private void PlaceIcon(RectTransform _trIcon, MapArea _area, Vector3 _vWorld)
    {
        Vector3 vPos;
        bool bShow = _area.TryGetMapPosition(_vWorld, out vPos);

        _trIcon.gameObject.SetActive(bShow);
        if (bShow == false)
        {
            return;
        }

        Vector2 vNorm = _area.ToNormalized(vPos, nQuarter);
        _trIcon.anchorMin = vNorm;
        _trIcon.anchorMax = vNorm;
        _trIcon.anchoredPosition = Vector2.zero;
    }

    private RectTransform CreateIcon(string _strName, Sprite _spr, Color _color, Vector2 _vSize)
    {
        GameObject objIcon = new GameObject(_strName, typeof(RectTransform), typeof(Image));
        RectTransform trIcon = objIcon.GetComponent<RectTransform>();
        trIcon.SetParent(trMapRect, false);
        trIcon.sizeDelta = _vSize;
        Image imgIcon = objIcon.GetComponent<Image>();
        imgIcon.sprite = _spr;
        imgIcon.color = _color;
        imgIcon.raycastTarget = false;
        return trIcon;
    }

    // 화면 UI 와 촬영 카메라 생성
    private void BuildUI()
    {
        objRoot = new GameObject("MapCanvas", typeof(Canvas), typeof(CanvasScaler));
        objRoot.transform.SetParent(transform, false);
        Canvas canvas = objRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = objRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject objBack = new GameObject("Back", typeof(RectTransform), typeof(Image));
        RectTransform trBack = objBack.GetComponent<RectTransform>();
        trBack.SetParent(objRoot.transform, false);
        trBack.anchorMin = Vector2.zero;
        trBack.anchorMax = Vector2.one;
        trBack.sizeDelta = Vector2.zero;
        Image imgBack = objBack.GetComponent<Image>();
        imgBack.color = COLOR_BACK;

        // 지도 밖으로 나가는 가림 원과 아이콘은 잘라냄
        GameObject objFrame = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(RectMask2D));
        RectTransform trFrame = objFrame.GetComponent<RectTransform>();
        trFrame.SetParent(objRoot.transform, false);
        Image imgFrame = objFrame.GetComponent<Image>();
        imgFrame.color = new Color(0f, 0f, 0f, 0f);
        Outline outline = objFrame.GetComponent<Outline>();
        outline.effectColor = COLOR_FRAME;
        outline.effectDistance = new Vector2(4f, 4f);
        outline.useGraphicAlpha = false;

        // 지도와 아이콘은 프레임 안에 꽉 채우고, 크기는 프레임으로 조절
        trMapRect = trFrame;

        GameObject objMap = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
        RectTransform trMap = objMap.GetComponent<RectTransform>();
        trMap.SetParent(trFrame, false);
        trMap.anchorMin = Vector2.zero;
        trMap.anchorMax = Vector2.one;
        trMap.sizeDelta = Vector2.zero;
        imgMap = objMap.GetComponent<RawImage>();
        imgMap.raycastTarget = false;

        trMe = CreateIcon("Me", sprTriangle, COLOR_ME, new Vector2(34f, 34f));

        GameObject objCam = new GameObject("MapCamera", typeof(Camera));
        objCam.transform.SetParent(transform, false);
        camMap = objCam.GetComponent<Camera>();
        camMap.orthographic = true;
        camMap.clearFlags = CameraClearFlags.SolidColor;
        camMap.backgroundColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        camMap.cullingMask = MapArea.CullingMask;
        camMap.enabled = false;
    }

    // 아이콘용 원 또는 위쪽을 향한 삼각형 스프라이트 생성
    private static Sprite CreateSprite(bool _bTriangle)
    {
        const int SIZE = 64;
        Texture2D tex = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float fHalf = SIZE * 0.5f;
        for (int y = 0; y < SIZE; y++)
        {
            for (int x = 0; x < SIZE; x++)
            {
                float fX = x + 0.5f - fHalf;
                float fY = y + 0.5f;
                bool bInside = false;
                if (_bTriangle == true)
                {
                    // 아래 변 너비에서 꼭짓점으로 갈수록 좁아짐
                    float fHalfWidth = fHalf * (1f - fY / SIZE);
                    bInside = Mathf.Abs(fX) <= fHalfWidth;
                }
                else
                {
                    bInside = new Vector2(fX, fY - fHalf).magnitude <= fHalf - 1f;
                }
                tex.SetPixel(x, y, bInside == true ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, SIZE, SIZE), new Vector2(0.5f, 0.5f));
    }
}
