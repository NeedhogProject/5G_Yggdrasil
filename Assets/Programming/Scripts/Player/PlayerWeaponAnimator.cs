// PlayerWeaponAnimator.cs
// 장착 무기 종류(단검/장검/창)에 맞는 Animator Override Controller 로 교체해 자세와 공격 모션을 바꾼다.
// Override 는 Player.controller 를 바탕으로 Idle, Walk, Run, Attack 클립만 무기별로 바꾸고 피격, 사망은 공통.
// 상태 이름은 그대로라 PlayerCombat 의 Attack 상태 판정은 바뀌지 않는다.
// 플레이어: PlayerEquipment.OnEquipmentChanged 로 교체 / 분신: NetworkPlayerAvatar 가 WeaponId 로 교체.
// 무기를 벗은 상태(사망으로 아이템을 잃은 순간 등)는 교체하지 않는다 (사망 모션이 끊기지 않게).
// 사용법: Player 프리팹 루트와 분신(PlayerAvatar) 프리팹 루트에 붙이고 무기별 Override 3개 연결.
// 담당: 정건희

using UnityEngine;

public class PlayerWeaponAnimator : MonoBehaviour
{
    [Header("무기별 Override (비우면 기본 Player.controller 사용)")]
    [SerializeField] private AnimatorOverrideController daggerOverride;
    [SerializeField] private AnimatorOverrideController swordOverride;
    [SerializeField] private AnimatorOverrideController spearOverride;

    private Animator _animator = null;
    private RuntimeAnimatorController _baseController = null;
    private PlayerEquipment _equipment = null;

    private void Awake()
    {
        // 분신은 모델이 꺼져 있을 수 있어 비활성 자식까지 찾음
        _animator = GetComponentInChildren<Animator>(true);
        if (_animator != null)
        {
            _baseController = _animator.runtimeAnimatorController;
        }
    }

    private void Start()
    {
        // 씬 Player 만 장비 변경을 듣는다 (분신은 PlayerEquipment 가 없음)
        _equipment = GetComponent<PlayerEquipment>();
        if (_equipment != null)
        {
            _equipment.OnEquipmentChanged += OnEquipmentChanged;
            OnEquipmentChanged();
        }
    }

    private void OnDestroy()
    {
        if (_equipment != null)
        {
            _equipment.OnEquipmentChanged -= OnEquipmentChanged;
        }
    }

    private void OnEquipmentChanged()
    {
        if (_equipment.EquippedWeapon == null)
        {
            return;
        }
        Apply(_equipment.EquippedWeapon.ResolvedWeaponType);
    }

    /// <summary>무기 종류에 맞는 컨트롤러로 교체 (같으면 그대로 둠)</summary>
    public void Apply(WeaponType _type)
    {
        if (_animator == null)
        {
            return;
        }

        RuntimeAnimatorController controller = GetOverride(_type);
        if (controller == null)
        {
            controller = _baseController;
        }

        // 위험: 교체하면 애니메이터 상태가 처음으로 돌아가므로 같은 컨트롤러면 건너뜀 (방어구 교체 시에도 이벤트가 옴)
        if (_animator.runtimeAnimatorController == controller)
        {
            return;
        }
        _animator.runtimeAnimatorController = controller;
    }

    private AnimatorOverrideController GetOverride(WeaponType _type)
    {
        if (_type == WeaponType.Dagger)
        {
            return daggerOverride;
        }
        if (_type == WeaponType.Spear)
        {
            return spearOverride;
        }
        return swordOverride;
    }
}
