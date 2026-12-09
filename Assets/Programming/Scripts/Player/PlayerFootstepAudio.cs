/*
 * PlayerFootstepAudio.cs
 * 내 플레이어가 움직이는 동안 발소리를 반복 재생 (12.09)
 *  - 걸을 때 SFX_FootstepWalk, 달릴 때는 같은 걷는 소리를 빠르게(runPlaybackSpeed 배속) 재생 (PlayerController.IsSprinting 기준)
 *  - 멈추거나, 창을 열어 시간이 멈추면 소리도 멈춤
 *  - AudioManager 가 내 플레이어에 자동으로 붙인다 (플레이어 스크립트는 건드리지 않음)
 *  - 볼륨은 효과음 볼륨 x 사운드 목록 볼륨 x footstepVolume
 * 담당: 김보민
 */

using UnityEngine;

public class PlayerFootstepAudio : MonoBehaviour
{
    [SerializeField] private float footstepVolume = 0.6f;     // 발소리만 따로 줄이는 값
    [SerializeField] private float moveThreshold = 0.4f;      // 이 속도보다 빠르면 걷는 중으로 봄
    [SerializeField] private float stopDelay = 0.12f;         // 잠깐 멈칫할 때 끊기지 않게 기다리는 시간
    [SerializeField] private float runPlaybackSpeed = 1.5f;   // 달릴 때 걷는 소리 재생 배속

    private AudioSource _source;
    private Rigidbody _rb;
    private PlayerController _controller;
    private bool _bCurrentRun = false;
    private float _fStillTime = 0f;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _controller = GetComponent<PlayerController>();

        _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = true;
        _source.spatialBlend = 0f;
    }

    private void Update()
    {
        if (AudioManager.Instance == null || _rb == null)
        {
            return;
        }

        bool bMoving = IsMoving();
        if (bMoving == false)
        {
            _fStillTime = _fStillTime + Time.unscaledDeltaTime;
            if (_fStillTime >= stopDelay && _source.isPlaying == true)
            {
                _source.Stop();
            }
            return;
        }
        _fStillTime = 0f;

        bool bRun = _controller != null && _controller.IsSprinting == true;

        // 달릴 때도 걷는 소리를 쓰고 속도만 올림
        float fEntryVolume = 1f;
        AudioClip clip = AudioManager.Instance.GetSFXClip(SFXClip.FootstepWalk, out fEntryVolume);
        if (clip == null)
        {
            return;
        }

        _source.volume = AudioManager.Instance.SFXVolume * fEntryVolume * footstepVolume;

        // 걷기, 달리기 전환은 끊지 않고 배속만 바꿈
        _bCurrentRun = bRun;
        _source.pitch = _bCurrentRun == true ? runPlaybackSpeed : 1f;

        // 멈춰 있었거나 소리가 바뀌었으면 새로 재생
        if (_source.isPlaying == false || _source.clip != clip)
        {
            _source.clip = clip;
            _source.Play();
        }
    }

    // 실제로 땅 위를 움직이는 중인지 (창을 열어 시간이 멈추면 멈춘 것으로)
    private bool IsMoving()
    {
        if (Time.timeScale <= 0f)
        {
            return false;
        }
        Vector3 vFlat = _rb.linearVelocity;
        vFlat.y = 0f;
        return vFlat.magnitude > moveThreshold;
    }

    private void OnDisable()
    {
        if (_source != null)
        {
            _source.Stop();
        }
    }
}
