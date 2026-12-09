// HouseDoorInteractable.cs
// 마을과 플레이어 집 내부를 같은 씬 안에서 오가는 이동 지점
// 집 입구(마을 쪽)와 집 안 문(실내 쪽)에 각각 부착하고, 상대편 도착 지점을 targetPoint 로 연결한다.
// 씬 전환이 아니라 플레이어 오브젝트의 위치만 옮긴다. Collider(isTrigger=true) 필수.

using UnityEngine;

public class HouseDoorInteractable : MonoBehaviour
{
    [Header("이동 도착 지점")]
    [Tooltip("상호작용 시 플레이어가 이동할 위치. 집 입구면 실내 지점, 실내 문이면 집 앞 지점을 연결")]
    [SerializeField] private Transform targetPoint;

    [Header("화면 고정")]
    [Tooltip("집으로 들어가는 문이면 체크. 들어갈 때 카메라 추적을 멈춰 화면을 고정하고, 끄면(나오는 문) 추적을 재개")]
    [SerializeField] private bool bEntersHouse = false;

    [Header("UI 힌트")]
    [Tooltip("범위에 들어오면 켜질 안내 오브젝트. 없으면 비워둠")]
    [SerializeField] private GameObject hintObject;

    [Header("강조 표시")]
    [Tooltip("범위에 들어오면 색이 깜빡일 오브젝트들(여러 개 가능, 자식 포함). 비우면 이 오브젝트 자신")]
    [SerializeField] private GameObject[] highlightObjects;

    private bool _playerInRange = false;
    private GameObject _playerObj = null;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") == false)
        {
            return;
        }
        _playerInRange = true;
        _playerObj = other.gameObject;

        SetHintVisible(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") == false)
        {
            return;
        }
        _playerInRange = false;
        _playerObj = null;

        SetHintVisible(false);
    }

    private void Update()
    {
        if (_playerInRange == false)
        {
            return;
        }
        if (InputReader.Instance == null || InputReader.Instance.InteractPressed == false)
        {
            return;
        }

        // 주울 수 있는 아이템이 가까이 있으면 줍기를 우선 (12.08)
        if (DroppedItem.AnyInRange == true)
        {
            return;
        }

        Teleport();
    }

    // 페이드를 거쳐 플레이어를 도착 지점으로 이동
    private void Teleport()
    {
        if (targetPoint == null)
        {
            Debug.LogWarning("[HouseDoorInteractable] 도착 지점(targetPoint)이 연결되지 않음");
            return;
        }
        if (_playerObj == null)
        {
            return;
        }
        // 페이드 진행 중 E 연타로 중복 이동 방지
        if (ScreenFader.Instance != null && ScreenFader.Instance.IsFading == true)
        {
            return;
        }

        SetHintVisible(false);

        // 문 소리는 E 를 누른 순간 (예전엔 화면이 다 어두워진 뒤라 한 박자 늦게 들렸음, 12.09)
        AudioManager.Instance?.PlaySFX(SFXClip.DoorOpen);

        // 페이드 도중 트리거 이탈로 _playerObj 가 비워져도 안전하도록 참조를 미리 캡처
        GameObject objPlayer = _playerObj;

        if (ScreenFader.Instance != null)
        {
            ScreenFader.Instance.FadeOutIn(() => MovePlayer(objPlayer));
        }
        else
        {
            // 페이더 미배치 씬에서는 기존처럼 즉시 이동
            MovePlayer(objPlayer);
        }
    }

    // 실제 이동 처리 (페이드가 가장 어두운 시점에 호출됨)
    private void MovePlayer(GameObject _objPlayer)
    {
        if (_objPlayer == null)
        {
            return;
        }

        // Rigidbody 가 있으면 관성으로 미끄러지지 않도록 속도를 먼저 제거
        Rigidbody playerRb = _objPlayer.GetComponent<Rigidbody>();
        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

        _objPlayer.transform.position = targetPoint.position;

        // 암전 동안 카메라를 도착 위치로 즉시 스냅 (Lerp 로 마을을 가로지르는 화면 방지)
        CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
        if (camFollow != null)
        {
            // 집으로 들어가는 문이면 카메라를 집 고정 위치로, 나오는 문이면 추적 재개
            if (bEntersHouse == true)
            {
                // 집 카메라 고정 위치로 이동 (새 게임 시작과 동일한 구도)
                GameObject objCamPoint = GameObject.Find("HouseCameraPoint");
                if (objCamPoint != null)
                {
                    camFollow.MoveToFixedPoint(objCamPoint.transform);
                }
                else
                {
                    // 고정 위치가 없으면 플레이어 기준으로 고정 (폴백)
                    camFollow.SnapToTarget();
                    camFollow.SetFollowEnabled(false);
                }
            }
            else
            {
                camFollow.SetFollowEnabled(true);
                camFollow.SnapToTarget();
            }
        }
    }

    // 힌트 표시 또는 숨김 (중복 호출 방지)
    private void SetHintVisible(bool visible)
    {
        // 힌트와 함께 문 색도 깜빡이게 (힌트 오브젝트가 없어도 동작)
        if (visible == true)
        {
            InteractOutlineEffect.Show(transform, highlightObjects);
        }
        else
        {
            InteractOutlineEffect.Hide(transform);
        }

        if (hintObject == null)
        {
            return;
        }
        if (hintObject.activeSelf == visible)
        {
            return;
        }
        hintObject.SetActive(visible);
    }

    private void OnDisable()
    {
        // 문이 꺼질 때 테두리가 남지 않도록 정리
        InteractOutlineEffect.Hide(transform);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // 상호작용 범위
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, 2f);

        // 도착 지점 연결선
        if (targetPoint != null)
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.7f);
            Gizmos.DrawLine(transform.position, targetPoint.position);
            Gizmos.DrawWireSphere(targetPoint.position, 0.4f);
        }
    }
#endif
}
