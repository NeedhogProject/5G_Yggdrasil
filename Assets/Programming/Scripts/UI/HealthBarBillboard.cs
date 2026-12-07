/*
 * HealthBarBillboard.cs
 * 월드 공간 체력바가 항상 카메라를 바라보도록 회전
 * 적 머리 위 HPBar Canvas 에 부착
 * 몬스터 크기를 줄여도 체력바는 원래 크기 유지 (12.07)
 * 담당: 김보민
 */

using UnityEngine;

public class HealthBarBillboard : MonoBehaviour
{
    [Header("크기 유지")]
    // 몬스터 크기(루트 Scale)와 상관없이 체력바를 원래 크기로 유지
    [SerializeField] private bool keepOriginalSize = true;

    // 바라볼 카메라 (없으면 메인 카메라 자동 사용)
    private Camera _targetCamera;

    private void Start()
    {
        _targetCamera = Camera.main;
        KeepSizeIgnoringMonsterScale();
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
