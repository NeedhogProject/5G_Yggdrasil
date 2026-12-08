/*
 * TitleCameraRotator.cs
 * 타이틀 화면 대기 중 메인 카메라를 y축으로 천천히 360도 회전
 *  - 타이틀 씬 오브젝트에 붙인다 (카메라에 직접 붙이지 않음)
 *  - 메인 카메라는 다른 씬까지 따라가므로, 타이틀 씬이 끝나면 처음 위치, 각도, 시야각으로 되돌린다
 *  - secondsPerTurn 을 0 으로 하면 돌지 않고 타이틀 시작 자리에 고정
 * 담당: 김보민
 */

using UnityEngine;

public class TitleCameraRotator : MonoBehaviour
{
    [SerializeField] private float secondsPerTurn = 60f;   // 한 바퀴 걸리는 시간(초)
    [SerializeField] private bool useStartRotation = true; // 시작 각도 직접 지정 여부
    [SerializeField] private Vector3 startPosition = new Vector3(10.32f, 1.88f, 12.29f);
    [SerializeField] private Vector3 startEuler = new Vector3(-24.37f, 212.51f, 0f);
    [SerializeField] private float startFov = 0f;                  // 타이틀 시야각 (0 이면 그대로)

    private Transform _camTr;           // 메인 카메라
    private Vector3 _savedPosition;     // 원래 위치
    private Quaternion _savedRotation;  // 원래 각도
    private Camera _cam;                // 메인 카메라 컴포넌트
    private float _savedFov = 0f;       // 원래 시야각
    private float _yaw = 0f;            // 지금까지 돈 각도
    private float _pitch = 0f;
    private float _baseYaw = 0f;

    private void Start()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[TitleCameraRotator] 메인 카메라 없음");
            enabled = false;
            return;
        }

        _cam = cam;
        _camTr = cam.transform;
        _savedPosition = _camTr.position;
        _savedRotation = _camTr.rotation;
        _savedFov = cam.fieldOfView;
        if (startFov > 0f)
        {
            cam.fieldOfView = startFov;
        }

        if (useStartRotation == true)
        {
            _camTr.position = startPosition;
            _camTr.rotation = Quaternion.Euler(startEuler);
        }

        Vector3 euler = _camTr.eulerAngles;
        _pitch = euler.x;
        _baseYaw = euler.y;
        _yaw = 0f;
    }

    private void LateUpdate()
    {
        if (_camTr == null)
        {
            return;
        }
        if (secondsPerTurn <= 0f)
        {
            return;
        }

        // 일시정지와 상관없이 돌도록 unscaled 사용
        _yaw += 360f / secondsPerTurn * Time.unscaledDeltaTime;
        if (_yaw >= 360f)
        {
            _yaw -= 360f;
        }
        _camTr.rotation = Quaternion.Euler(_pitch, _baseYaw + _yaw, 0f);
    }

    // 타이틀 씬이 끝날 때 카메라를 원래대로
    private void OnDestroy()
    {
        if (_camTr == null)
        {
            return;
        }
        _camTr.position = _savedPosition;
        _camTr.rotation = _savedRotation;
        if (_cam != null)
        {
            _cam.fieldOfView = _savedFov;
        }
    }
}
