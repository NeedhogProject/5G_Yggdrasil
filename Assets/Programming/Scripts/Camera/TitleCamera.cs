/*
 * TitleCamera.cs
 * 타이틀 화면 전용 카메라 (게임용 Main Camera 와 완전히 따로)
 *  - 타이틀 씬에만 있는 카메라 오브젝트에 붙인다. 위치, 각도, 시야각은 이 오브젝트에서 바로 고치면 된다
 *  - 타이틀에 있는 동안 GameCore 의 Main Camera 를 꺼 두고, 타이틀 씬이 끝나면 다시 켠다
 *    (그래서 타이틀에서 무엇을 바꿔도 마을 카메라에는 영향 없음)
 *  - secondsPerTurn 이 0 보다 크면 y축으로 천천히 한 바퀴씩 돈다 (0 이면 고정)
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEngine;

public class TitleCamera : MonoBehaviour
{
    [SerializeField] private float secondsPerTurn = 0f; // 한 바퀴 시간(초), 0 이면 돌지 않음

    private readonly List<Camera> _disabled = new List<Camera>(); // 꺼 둔 게임 카메라
    private Camera _self;
    private float _baseYaw = 0f;
    private float _pitch = 0f;
    private float _roll = 0f;
    private float _yaw = 0f;

    private void Awake()
    {
        _self = GetComponent<Camera>();
        Vector3 e = transform.eulerAngles;
        _pitch = e.x;
        _baseYaw = e.y;
        _roll = e.z;
    }

    private void OnEnable()
    {
        DisableOthers();
    }

    // 씬의 다른 오브젝트가 나중에 켜졌을 수도 있어서 한 번 더
    private void Start()
    {
        DisableOthers();
    }

    // 다른 카메라(게임용 Main Camera 등)는 타이틀 동안 끈다
    private void DisableOthers()
    {
        Camera[] all = Camera.allCameras;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == _self)
            {
                continue;
            }
            if (all[i].enabled == true)
            {
                all[i].enabled = false;
                _disabled.Add(all[i]);
            }
        }
    }

    private void OnDisable()
    {
        // 타이틀이 끝나면 다시 켠다
        for (int i = 0; i < _disabled.Count; i++)
        {
            if (_disabled[i] != null)
            {
                _disabled[i].enabled = true;
            }
        }
        _disabled.Clear();
    }

    private void LateUpdate()
    {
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
        transform.rotation = Quaternion.Euler(_pitch, _baseYaw + _yaw, _roll);
    }
}
