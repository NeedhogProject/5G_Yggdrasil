// BedInteractable.cs
// 마을 플레이어 집 침대. 범위 안에서 상호작용 키(E)를 누르면 체력과 정신력을 최대치까지 회복한다.
// 회복 처리는 같은 씬의 HouseSystem.RecoverAll 이 담당하고, 이 컴포넌트는 감지와 입력, 안내만 한다.
// 사용법: 침대 위치에 빈 오브젝트를 만들고 이 컴포넌트와 Collider(isTrigger=true)를 붙인다.
// 멀티: 각자 자기 캐릭터만 회복 (집은 개인 공간)
// 담당: 정건희

using UnityEngine;

public class BedInteractable : MonoBehaviour
{
    [Header("UI 힌트")]
    [Tooltip("범위에 들어오면 켜질 안내 오브젝트. 없으면 비워둠")]
    [SerializeField] private GameObject objHint;

    [Header("강조 표시")]
    [Tooltip("범위에 들어오면 색이 깜빡일 오브젝트들(침대 모델). 비우면 이 오브젝트 자신")]
    [SerializeField] private GameObject[] objHighlights;

    [Header("안내 문구")]
    [SerializeField] private string sRestedText = "푹 쉬었습니다. 체력과 정신력이 모두 회복됐습니다.";
    [SerializeField] private string sFullText = "이미 충분히 쉬었습니다.";
    [SerializeField] private float fNoticeTime = 2f;

    private HouseSystem _houseSystem = null;
    private bool _bPlayerInRange = false;

    private void Start()
    {
        _houseSystem = FindFirstObjectByType<HouseSystem>();
        SetHintVisible(false);
    }

    private void OnDisable()
    {
        _bPlayerInRange = false;
        SetHintVisible(false);
    }

    private void OnTriggerEnter(Collider _other)
    {
        if (IsLocalPlayer(_other) == false)
        {
            return;
        }
        _bPlayerInRange = true;
        SetHintVisible(true);
    }

    private void OnTriggerExit(Collider _other)
    {
        if (IsLocalPlayer(_other) == false)
        {
            return;
        }
        _bPlayerInRange = false;
        SetHintVisible(false);
    }

    private void Update()
    {
        if (_bPlayerInRange == false)
        {
            return;
        }
        if (InputReader.Instance == null || InputReader.Instance.InteractPressed == false)
        {
            return;
        }

        // 주울 수 있는 아이템이 가까이 있으면 줍기를 우선
        if (DroppedItem.AnyInRange == true)
        {
            return;
        }

        Rest();
    }

    // 체력과 정신력 회복 후 안내
    private void Rest()
    {
        if (_houseSystem == null)
        {
            _houseSystem = FindFirstObjectByType<HouseSystem>();
        }
        if (_houseSystem == null)
        {
            Debug.LogWarning("[BedInteractable] 씬에 HouseSystem 이 없어 회복할 수 없습니다.");
            return;
        }

        bool bRested = _houseSystem.RecoverAll();
        if (bRested == true)
        {
            AudioManager.Instance?.PlaySFX(SFXClip.InscribeApply);
        }
        else
        {
            AudioManager.Instance?.PlaySFX(SFXClip.UIError);
        }
        NetworkPlayerAvatar.ShowNotice(bRested == true ? sRestedText : sFullText, fNoticeTime);
    }

    // 내 캐릭터인지 (멀티에서 상대 플레이어 분신은 Player 태그여도 제외)
    private bool IsLocalPlayer(Collider _other)
    {
        if (PlayerController.Instance == null)
        {
            return _other.CompareTag("Player");
        }
        return _other.transform == PlayerController.Instance.transform || _other.transform.IsChildOf(PlayerController.Instance.transform) == true;
    }

    // 힌트와 강조 표시
    private void SetHintVisible(bool _bVisible)
    {
        if (_bVisible == true)
        {
            InteractOutlineEffect.Show(transform, objHighlights);
        }
        else
        {
            InteractOutlineEffect.Hide(transform);
        }

        if (objHint == null || objHint.activeSelf == _bVisible)
        {
            return;
        }
        objHint.SetActive(_bVisible);
    }
}
