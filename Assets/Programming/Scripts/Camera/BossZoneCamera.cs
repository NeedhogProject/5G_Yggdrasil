// BossZoneCamera.cs
// 보스전 구역 전용 카메라 (구역 전체를 덮는 트리거)
// 플레이어가 들어오면 CameraFollow 거리, 카메라 회전, 시야각을 보스전 값으로 부드럽게 바꾸고, 나가면 원래 값으로 되돌린다.
// 메인 카메라는 다른 씬까지 따라가므로 씬이 끝나면 원래 값으로 되돌린다.
// 멀티: 각 PC 가 자기 카메라만 바꾸므로 동기화하지 않는다.
// 씬 설정: 빈 오브젝트에 Box Collider(Is Trigger 켬) 와 함께 부착, 보스 구역 3개를 모두 덮게 크기 조절
// 담당: 정건희 (12.09)

using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BossZoneCamera : MonoBehaviour
{
    [Header("보스전 카메라")]
    [Tooltip("플레이어 기준 카메라 위치 (CameraFollow 의 Offset 과 같은 뜻)")]
    [SerializeField] private Vector3 vBossOffset = new Vector3(-12f, 22.5f, 0f);
    [Tooltip("카메라 회전")]
    [SerializeField] private Vector3 vBossEuler = new Vector3(60f, 90f, 0f);
    [Tooltip("시야각")]
    [SerializeField] private float fBossFov = 60f;
    [Tooltip("바뀌는 데 걸리는 시간 (초)")]
    [SerializeField] private float fBlendTime = 1f;

    private int nInside = 0;
    private bool bApplied = false;          // 보스전 값 적용 중
    private CameraFollow cameraFollow;
    private Camera cameraMain;

    // 들어오기 전 원래 값
    private Vector3 vSavedOffset;
    private Quaternion qSavedRotation;
    private float fSavedFov = 60f;

    private Coroutine coBlend;

    private void OnTriggerEnter(Collider _other)
    {
        if (_other.CompareTag("Player") == false)
        {
            return;
        }
        nInside++;
        if (nInside == 1)
        {
            ApplyBossCamera();
        }
    }

    private void OnTriggerExit(Collider _other)
    {
        if (_other.CompareTag("Player") == false)
        {
            return;
        }
        nInside = Mathf.Max(0, nInside - 1);
        if (nInside == 0)
        {
            RestoreCamera(false);
        }
    }

    // 씬이 끝나면 원래 값으로 즉시 복구 (메인 카메라는 다음 씬까지 유지됨)
    private void OnDestroy()
    {
        RestoreCamera(true);
    }

    // 원래 값을 저장하고 보스전 값으로 전환
    private void ApplyBossCamera()
    {
        if (bApplied == true)
        {
            return;
        }
        cameraMain = Camera.main;
        if (cameraMain == null)
        {
            Debug.LogWarning("[BossZoneCamera] 메인 카메라 없음");
            return;
        }
        cameraFollow = cameraMain.GetComponent<CameraFollow>();
        if (cameraFollow == null)
        {
            Debug.LogWarning("[BossZoneCamera] 메인 카메라에 CameraFollow 없음");
            return;
        }

        vSavedOffset = cameraFollow.Offset;
        qSavedRotation = cameraMain.transform.rotation;
        fSavedFov = cameraMain.fieldOfView;
        bApplied = true;

        StartBlend(vBossOffset, Quaternion.Euler(vBossEuler), fBossFov);
    }

    // 원래 값으로 복구 (_bInstant 면 즉시)
    private void RestoreCamera(bool _bInstant)
    {
        if (bApplied == false)
        {
            return;
        }
        bApplied = false;

        if (cameraMain == null || cameraFollow == null)
        {
            return;
        }

        if (_bInstant == true)
        {
            if (coBlend != null)
            {
                StopCoroutine(coBlend);
                coBlend = null;
            }
            cameraFollow.Offset = vSavedOffset;
            cameraMain.transform.rotation = qSavedRotation;
            cameraMain.fieldOfView = fSavedFov;
            return;
        }

        StartBlend(vSavedOffset, qSavedRotation, fSavedFov);
    }

    private void StartBlend(Vector3 _vOffset, Quaternion _qRotation, float _fFov)
    {
        if (coBlend != null)
        {
            StopCoroutine(coBlend);
        }
        coBlend = StartCoroutine(BlendRoutine(_vOffset, _qRotation, _fFov));
    }

    // 현재 값에서 목표 값으로 fBlendTime 동안 전환
    private IEnumerator BlendRoutine(Vector3 _vOffset, Quaternion _qRotation, float _fFov)
    {
        Vector3 vStartOffset = cameraFollow.Offset;
        Quaternion qStartRotation = cameraMain.transform.rotation;
        float fStartFov = cameraMain.fieldOfView;
        float fTime = 0f;

        while (fTime < fBlendTime)
        {
            fTime += Time.deltaTime;
            float fT = Mathf.SmoothStep(0f, 1f, fTime / Mathf.Max(0.01f, fBlendTime));
            cameraFollow.Offset = Vector3.Lerp(vStartOffset, _vOffset, fT);
            cameraMain.transform.rotation = Quaternion.Slerp(qStartRotation, _qRotation, fT);
            cameraMain.fieldOfView = Mathf.Lerp(fStartFov, _fFov, fT);
            yield return null;
        }

        cameraFollow.Offset = _vOffset;
        cameraMain.transform.rotation = _qRotation;
        cameraMain.fieldOfView = _fFov;
        coBlend = null;
    }
}
