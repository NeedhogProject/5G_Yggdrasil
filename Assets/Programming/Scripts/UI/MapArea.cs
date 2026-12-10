// MapArea.cs
// M 키 지도에 찍힐 범위. 씬마다 하나 배치하고, 상자 크기(vSize)로 맵 전체를 덮는다.
// 범위 밖(예: 마을의 집 내부)에 있는 플레이어는 trOutsideAnchor 위치에 표시한다.
// 지도 화면(MapUI)은 이 컴포넌트가 시작할 때 자동으로 만든다.
// 범위는 씬 뷰에서 손잡이를 끌어 조절하고, 인스펙터의 미리보기로 결과를 확인한다 (MapAreaEditor).
// 담당: 정건희

using System.Collections.Generic;
using UnityEngine;

public class MapArea : MonoBehaviour
{
    private const float CAMERA_MARGIN = 20f;
    private const string HIDE_NAME_PREFIX = "grass5"; // 지도에서 뺄 오브젝트 이름 (위를 덮는 큰 수풀)
    private const string COVER_NAME = "DangerArea";   // 지도에서 가릴 구역 이름 (3층 보스 구역)

    public static readonly Color COVER_FILL = new Color(0.08f, 0.08f, 0.1f, 1f);
    public static readonly Color COVER_RIM = new Color(0.7f, 0.1f, 0.1f, 1f);

    [Header("지도 범위")]
    [Tooltip("이 오브젝트 위치를 중심으로 한 상자 크기 (X, 높이, Z)")]
    [SerializeField] private Vector3 vSize = new Vector3(100f, 60f, 100f);

    [Header("범위 밖 표시 위치")]
    [Tooltip("플레이어가 범위 밖에 있을 때 지도에 표시할 위치 (마을은 집 입구). 비우면 표시하지 않음")]
    [SerializeField] private Transform trOutsideAnchor;

    public static MapArea Current { get; private set; }

    // 지도에 찍을 레이어 (지형과 건물만)
    public static int CullingMask
    {
        get
        {
            return LayerMask.GetMask("Default", "Ground", "Water");
        }
    }

    public Bounds WorldBounds
    {
        get
        {
            return new Bounds(transform.position, vSize);
        }
    }

    private void Awake()
    {
        Current = this;

        if (FindFirstObjectByType<MapUI>() == null)
        {
            GameObject objMap = new GameObject("MapUI");
            objMap.AddComponent<MapUI>();
        }
    }

    private void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    // 지도에 표시할 위치 (범위 밖이면 대체 위치, 대체 위치가 없으면 false)
    public bool TryGetMapPosition(Vector3 _vWorld, out Vector3 _vMapPos)
    {
        if (WorldBounds.Contains(_vWorld) == true)
        {
            _vMapPos = _vWorld;
            return true;
        }
        if (trOutsideAnchor != null)
        {
            _vMapPos = trOutsideAnchor.position;
            return true;
        }
        _vMapPos = _vWorld;
        return false;
    }

    // 카메라 Y 회전을 90도 단위(0~3)로 변환 (범위 상자가 축 정렬이라 90도 단위로만 돌림)
    public static int ToQuarter(float _fYaw)
    {
        int nQuarter = Mathf.RoundToInt(_fYaw / 90f) % 4;
        if (nQuarter < 0)
        {
            nQuarter += 4;
        }
        return nQuarter;
    }

    // 지도 가로, 세로 길이 (90도, 270도면 가로세로가 바뀜)
    public Vector2 GetMapSize(int _nQuarter)
    {
        if (_nQuarter % 2 == 1)
        {
            return new Vector2(vSize.z, vSize.x);
        }
        return new Vector2(vSize.x, vSize.z);
    }

    // 범위를 위에서 수직으로 내려다보고, 카메라가 보는 방향이 지도 위쪽이 되도록 설정 (MapUI 와 에디터 미리보기 공용)
    public void SetupCamera(Camera _cam, int _nQuarter)
    {
        Bounds bounds = WorldBounds;
        Vector2 vMapSize = GetMapSize(_nQuarter);
        _cam.transform.position = new Vector3(bounds.center.x, bounds.max.y + CAMERA_MARGIN, bounds.center.z);
        _cam.transform.rotation = Quaternion.Euler(90f, _nQuarter * 90f, 0f);
        _cam.orthographic = true;
        _cam.aspect = vMapSize.x / vMapSize.y;
        _cam.orthographicSize = vMapSize.y * 0.5f;
        _cam.nearClipPlane = 0.3f;
        _cam.farClipPlane = bounds.size.y + CAMERA_MARGIN * 2f;
    }

    // 지도 카메라로 한 번 촬영 (grass5 는 찍는 동안만 숨겼다가 되돌림)
    public void RenderMap(Camera _cam)
    {
        List<Renderer> listHidden = new List<Renderer>();
        Renderer[] arrRenderer = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        for (int i = 0; i < arrRenderer.Length; i++)
        {
            if (arrRenderer[i].enabled == true && IsHiddenFromMap(arrRenderer[i].transform) == true)
            {
                arrRenderer[i].enabled = false;
                listHidden.Add(arrRenderer[i]);
            }
        }

        try
        {
            _cam.Render();
        }
        finally
        {
            for (int i = 0; i < listHidden.Count; i++)
            {
                if (listHidden[i] != null)
                {
                    listHidden[i].enabled = true;
                }
            }
        }
    }

    // 가릴 구역(DangerArea)의 지도 비율 범위 목록 (같은 씬만 검색)
    public List<Rect> GetCoverRects(int _nQuarter)
    {
        List<Rect> listRect = new List<Rect>();
        GameObject[] arrRoot = gameObject.scene.GetRootGameObjects();
        for (int i = 0; i < arrRoot.Length; i++)
        {
            Collider[] arrCol = arrRoot[i].GetComponentsInChildren<Collider>();
            for (int j = 0; j < arrCol.Length; j++)
            {
                if (arrCol[j].name != COVER_NAME)
                {
                    continue;
                }

                Bounds bounds = arrCol[j].bounds;
                Vector2 vA = ToNormalized(new Vector3(bounds.min.x, 0f, bounds.min.z), _nQuarter);
                Vector2 vB = ToNormalized(new Vector3(bounds.max.x, 0f, bounds.max.z), _nQuarter);
                Vector2 vMin = Vector2.Min(vA, vB);
                Vector2 vMax = Vector2.Max(vA, vB);
                listRect.Add(Rect.MinMaxRect(vMin.x, vMin.y, vMax.x, vMax.y));
            }
        }
        return listRect;
    }

    // 자신이나 부모 이름이 grass5 로 시작하는지
    private static bool IsHiddenFromMap(Transform _tr)
    {
        Transform trCur = _tr;
        while (trCur != null)
        {
            if (trCur.name.StartsWith(HIDE_NAME_PREFIX, System.StringComparison.OrdinalIgnoreCase) == true)
            {
                return true;
            }
            trCur = trCur.parent;
        }
        return false;
    }

    // 월드 위치를 지도 비율(0~1)로 변환 (지도 회전 반영)
    public Vector2 ToNormalized(Vector3 _vWorld, int _nQuarter)
    {
        Vector3 vLocal = _vWorld - transform.position;
        Quaternion qYaw = Quaternion.Euler(0f, _nQuarter * 90f, 0f);
        Vector3 vRight = qYaw * Vector3.right;
        Vector3 vUp = qYaw * Vector3.forward;
        Vector2 vMapSize = GetMapSize(_nQuarter);
        float fX = Vector3.Dot(vLocal, vRight) / vMapSize.x + 0.5f;
        float fY = Vector3.Dot(vLocal, vUp) / vMapSize.y + 0.5f;
        return new Vector2(fX, fY);
    }

#if UNITY_EDITOR
    // 선택하지 않아도 범위가 보이도록 반투명 상자로 표시
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.12f);
        Gizmos.DrawCube(transform.position, vSize);
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(transform.position, vSize);

        if (trOutsideAnchor != null)
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(trOutsideAnchor.position, 1f);
        }
    }
#endif
}
