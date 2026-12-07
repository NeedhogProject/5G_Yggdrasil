/*
 * SceneCameraAngle.cs
 * 이 씬에 있는 동안만 메인 카메라 각도를 바꾼다 (예: 3층은 X 56.02)
 *  - 씬 안의 아무 오브젝트에 붙이고 각도를 적는다
 *  - 메인 카메라는 다른 씬까지 따라가므로, 씬이 끝나면 원래 각도로 되돌린다
 *  - 위치는 CameraFollow 가 계속 플레이어를 따라가며 정하고, 이 스크립트는 회전만 바꾼다
 * 담당: 김보민
 */

using UnityEngine;

public class SceneCameraAngle : MonoBehaviour
{
    [SerializeField] private Vector3 cameraEuler = new Vector3(56.02f, 0f, 0f); // 이 씬의 카메라 회전

    private Transform _camTr;            // 메인 카메라
    private Quaternion _savedRotation;   // 원래 각도

    private void Start()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[SceneCameraAngle] 메인 카메라 없음");
            return;
        }
        _camTr = cam.transform;
        _savedRotation = _camTr.rotation;
        _camTr.rotation = Quaternion.Euler(cameraEuler);
    }

    // 씬이 끝날 때 원래 각도로
    private void OnDestroy()
    {
        if (_camTr == null)
        {
            return;
        }
        _camTr.rotation = _savedRotation;
    }
}
