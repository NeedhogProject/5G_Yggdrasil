/*
 * HealthBarBillboard.cs
 * 월드 공간 체력바가 항상 카메라를 바라보도록 회전
 * 적 머리 위 HPBar Canvas 에 부착
 * 몬스터 크기를 줄여도 체력바는 원래 크기 유지 (12.07)
 * 몸이 큰 몬스터(땅 속성 등)는 체력바를 몸 위로 올려 가려지지 않게 함 (12.10)
 * 담당: 김보민
 */

using UnityEngine;

public class HealthBarBillboard : MonoBehaviour
{
    [Header("크기 유지")]
    // 몬스터 크기(루트 Scale)와 상관없이 체력바를 원래 크기로 유지
    [SerializeField] private bool keepOriginalSize = true;

    [Header("몸 위로 올리기")]
    [Tooltip("모델 꼭대기보다 이만큼 위에 체력바를 둠 (원래 자리가 더 높으면 그대로)")]
    [SerializeField] private float aboveModelMargin = 0.5f;

    private static Mesh _bakeMesh = null;

    // 바라볼 카메라 (없으면 메인 카메라 자동 사용)
    private Camera _targetCamera;

    private void Start()
    {
        _targetCamera = Camera.main;
        KeepSizeIgnoringMonsterScale();
        RaiseAboveModel();
    }

    // 모델 꼭대기 위로 체력바를 올림 (원래 자리보다 낮아지지는 않음)
    private void RaiseAboveModel()
    {
        Transform root = transform.parent;
        if (root == null)
        {
            return;
        }
        bool bFound = false;
        float fTop = 0f;
        Renderer[] rends = root.GetComponentsInChildren<Renderer>(false);
        for (int i = 0; i < rends.Length; i++)
        {
            Renderer r = rends[i];
            if (r.enabled == false || r.transform.IsChildOf(transform) == true || r.GetComponentInParent<Canvas>() != null)
            {
                continue;
            }
            if (r is SkinnedMeshRenderer == false && r is MeshRenderer == false)
            {
                continue;
            }
            if (r.gameObject.name.StartsWith("VFX") == true)
            {
                continue;
            }
            float fY = GetTop(r);
            if (bFound == false || fY > fTop)
            {
                fTop = fY;
                bFound = true;
            }
        }
        if (bFound == false)
        {
            return;
        }
        float fWant = fTop + aboveModelMargin;
        if (fWant > transform.position.y)
        {
            transform.position = new Vector3(transform.position.x, fWant, transform.position.z);
        }
    }

    // 그림의 가장 높은 점 (뼈대 모델은 지금 자세를 구워서, bounds 가 실제보다 크게 잡히는 것 방지)
    private static float GetTop(Renderer _r)
    {
        SkinnedMeshRenderer skin = _r as SkinnedMeshRenderer;
        if (skin == null || skin.sharedMesh == null)
        {
            return _r.bounds.max.y;
        }
        if (_bakeMesh == null)
        {
            _bakeMesh = new Mesh();
        }
        skin.BakeMesh(_bakeMesh, true);
        Vector3[] verts = _bakeMesh.vertices;
        if (verts.Length == 0)
        {
            return _r.bounds.max.y;
        }
        Transform t = skin.transform;
        float fMax = float.MinValue;
        for (int i = 0; i < verts.Length; i++)
        {
            float fY = t.position.y + (t.rotation * verts[i]).y;
            if (fY > fMax)
            {
                fMax = fY;
            }
        }
        return fMax;
    }

    // 몬스터 루트를 줄인 만큼 체력바를 되돌려 키움 (루트 Scale 1 일 때와 같은 크기)
    private void KeepSizeIgnoringMonsterScale()
    {
        if (keepOriginalSize == false || transform.parent == null)
        {
            return;
        }

        Vector3 vParentScale = transform.parent.lossyScale;
        // 위험: 크기가 0 이면 나눗셈 오류라 건너뜀
        if (Mathf.Approximately(vParentScale.x, 0f) == true || Mathf.Approximately(vParentScale.y, 0f) == true || Mathf.Approximately(vParentScale.z, 0f) == true)
        {
            return;
        }

        Vector3 vLocal = transform.localScale;
        transform.localScale = new Vector3(vLocal.x / vParentScale.x, vLocal.y / vParentScale.y, vLocal.z / vParentScale.z);
    }

    // 카메라 이동/회전이 모두 끝난 뒤 갱신하기 위해 LateUpdate 사용
    private void LateUpdate()
    {
        if (_targetCamera == null)
        {
            _targetCamera = Camera.main;
            if (_targetCamera == null)
            {
                return;
            }
        }

        // 카메라가 바라보는 방향과 같은 방향을 보게 해서 화면에 평평하게 보이게 함
        Vector3 cameraForward = _targetCamera.transform.forward;
        transform.forward = cameraForward;
    }
}
