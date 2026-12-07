/// <summary>
/// 기획 테이블 행 정의
///
/// Tables/*.xlsx 의 1행 키와 필드 이름이 같아야 한다 (TableConverterMenu 가 이름으로 대조)
/// 변환된 JSON 은 Assets/Planning 에 있고 GameTables 가 불러온다
/// enum, bool 열은 엑셀에 번호로 입력하고 번호의 뜻은 Tables/Define.xlsx 에 둔다 (변환기가 이름으로 바꿈)
/// 아이템 Name, Description 은 영문이고 한글은 Tables/Localization.xlsx 에 둔다
/// </summary>

// 아이템 공통 열
[System.Serializable]
public class ItemRow
{
    public string     Id = "";
    public int        nIndex = 0;     // 분류별 구간 번호 (무기 1001~)
    public string     Name = "";
    public string     Description = "";
    public ItemRarity Rarity = ItemRarity.Common;
    public int        nWidth = 1;
    public int        nHeight = 1;
    public int        nPrice = 0;
    public bool       bDroppable = true;
    public bool       bStackable = false;
    public int        nMaxStack = 1;
}

// Weapon.xlsx
[System.Serializable]
public class WeaponRow : ItemRow
{
    public WeaponType   WeaponType = WeaponType.Sword;
    public WeaponRarity WeaponRarity = WeaponRarity.Common;
    public float        fBaseDamage = 0f;
    public float        fAttackSpeed = 1f;
    public float        fReach = 1f;
    public float        fAttackWidth = 0.5f;
    public float        fAttackLockTime = 0f;
}

// Armor.xlsx
[System.Serializable]
public class ArmorRow : ItemRow
{
    public ArmorSlot   ArmorSlot = ArmorSlot.Chest;
    public float       fDefenseBonus = 0f;
    public float       fMaxHealthBonus = 0f;
    public RuneElement RuneSlot1 = RuneElement.None;
}

// Enhance.xlsx (강화 단계별 1행)
[System.Serializable]
public class EnhanceRow
{
    public int   nLevel = 0;
    public float fSuccessRate = 0f;
    public float fAttackMultiplier = 1f;
    public float fSpeedMultiplier = 1f;
}

// SetBonus.xlsx (원소별 세트 단계 1행, 값은 그 단계에서 추가되는 양으로 하위 단계와 합산)
[System.Serializable]
public class SetBonusRow
{
    public string      Id = "";
    public RuneElement Element = RuneElement.None;
    public int         nTier = 0;
    public float       fAttackDamage = 0f;      // %
    public float       fDefense = 0f;           // %
    public float       fHealth = 0f;            // %
    public float       fMental = 0f;            // 포인트
    public float       fAttackSpeed = 0f;       // %
    public float       fMoveSpeed = 0f;         // %
    public float       fLifeSteal = 0f;         // %
    public float       fDamageReduction = 0f;   // %
}

// SetEffect.xlsx (세트 특수 효과 수치 1개당 1행, Id 로 조회)
[System.Serializable]
public class SetEffectRow
{
    public string Id = "";
    public string Description = "";
    public float  fValue = 0f;
}

// Player.xlsx (플레이어 기본 스탯 1개당 1행, Id 로 조회)
[System.Serializable]
public class PlayerRow
{
    public string Id = "";
    public string Description = "";
    public float  fValue = 0f;
}

// Boss.xlsx (보스전 수치 1개당 1행, Id 로 조회. 비율은 %, 켜기/끄기는 0 또는 1)
[System.Serializable]
public class BossRow
{
    public string Id = "";
    public string Description = "";
    public float  fValue = 0f;
}

// 몬스터 공격 판정 모양 (Define MonsterAttackShape)
public enum MonsterAttackShape
{
    Fan,      // 부채꼴: 판정 반경 + 공격 각도
    Circle,   // 원형: 판정 반경 360도
    Line      // 직선형: 앞으로 판정 반경 길이, 직선 판정 너비
}

// Monster.xlsx (몬스터 종류별 1행, Id 는 프리팹 이름, 거리 단위는 칸 = Unity 1)
[System.Serializable]
public class MonsterRow
{
    public string Id = "";
    public string Name = "";
    public float  fDetectRange = 0f;        // 인식 범위 (현재 위치 기준)
    public float  fLoseRange = 0f;          // 인식 상실 거리 (현재 위치 기준)
    public float  fMaxChaseDistance = 0f;   // 최대 추적 거리 (스폰 위치 기준)
    public float  fPatrolRadius = 0f;       // 배회 반경 (스폰 위치 기준)
    public float  fPatrolWait = 0f;         // 배회 후 대기 (초)
    public float  fSpawnInvincible = 0f;    // 생성 무적 (초)
    public float  fHitTime = 0f;            // 피격 경직 (초)
    public float  fHitImmune = 0f;          // 경직 종료 후 경직 면역 (초)
    public float  fStunImmune = 0f;         // 기절 종료 후 기절 면역 (초)
    public float  fAttackRange = 0f;        // 공격 시작 거리
    public float  fAttackCooldown = 0f;     // 공격 쿨타임 (초, 실제 공격 시작부터)
    public float  fAttackReady = 0f;        // 공격 준비 (초)
    public float  fAttackTime = 0f;         // 공격 상태 유지 (초)
    public float  fRecovery = 0f;           // 후딜레이 (초)
    public MonsterAttackShape AttackShape = MonsterAttackShape.Fan;
    public float  fHitRadius = 0f;          // 판정 반경 (직선형은 길이)
    public float  fAttackAngle = 0f;        // 공격 각도 (부채꼴만 사용)
    public float  fLineWidth = 0f;          // 직선 판정 너비 (직선형만 사용)
    public string DropGroup = "";           // Drop.xlsx 그룹 (비우면 아이템 드롭 없음)
    public int    nMinDrop = 0;             // 드롭 횟수 최소
    public int    nMaxDrop = 0;             // 드롭 횟수 최대
    public int    nGoldMin = 0;             // 달란 최소 (포함)
    public int    nGoldMax = 0;             // 달란 최대 (포함, 0 이면 없음)
    public float  fGoldChance = 0f;         // 달란 지급 확률 %
}

// Drop.xlsx (드롭 항목 1개당 1행, 같은 DropGroup 끼리 한 목록)
[System.Serializable]
public class DropRow
{
    public string Id = "";
    public string DropGroup = "";
    public string ItemId = "";      // 아이템 테이블 Id (에셋 이름)
    public int    nWeight = 0;      // 그룹 안 가중치
    public int    nMinCount = 1;    // 수량 최소 (겹치기 가능 아이템만)
    public int    nMaxCount = 1;    // 수량 최대
}

// Consumable.xlsx
[System.Serializable]
public class ConsumableRow : ItemRow
{
    public ConsumableType ConsumableType = ConsumableType.HealthPotion;
    public float          fEffectAmount = 0f;   // 체력 물약 %, 정신력 물약 포인트
}

// Relic.xlsx
[System.Serializable]
public class RelicRow : ItemRow
{
    public RelicOptionType OptionType = RelicOptionType.None;
    public float           fOptionValue = 0f;   // 달란 획득량만 %
}

[System.Serializable]
public class ResourceRow : ItemRow
{
    public ResourceType Element = ResourceType.Fire;
}

[System.Serializable]
public class FloorKeyRow : ItemRow
{
    public KeyDirection KeyDirection = KeyDirection.North;
}

// 강화 재료, 판매 아이템은 공통 열만 사용
[System.Serializable]
public class EnhanceMaterialRow : ItemRow
{
}

[System.Serializable]
public class SellableRow : ItemRow
{
}

// Localization.xlsx (아이템 한글 이름과 설명, Id 는 아이템 테이블과 같음)
[System.Serializable]
public class LocalizationRow
{
    public string Id = "";
    public string Name = "";
    public string Description = "";
}

// JsonUtility 용 감싸기 (최상위 배열을 직접 읽지 못함)
[System.Serializable]
public class WeaponTable
{
    public WeaponRow[] rows = new WeaponRow[0];
}

[System.Serializable]
public class ArmorTable
{
    public ArmorRow[] rows = new ArmorRow[0];
}

[System.Serializable]
public class EnhanceTable
{
    public EnhanceRow[] rows = new EnhanceRow[0];
}

[System.Serializable]
public class SetBonusTable
{
    public SetBonusRow[] rows = new SetBonusRow[0];
}

[System.Serializable]
public class SetEffectTable
{
    public SetEffectRow[] rows = new SetEffectRow[0];
}

[System.Serializable]
public class PlayerTable
{
    public PlayerRow[] rows = new PlayerRow[0];
}

[System.Serializable]
public class BossTable
{
    public BossRow[] rows = new BossRow[0];
}

[System.Serializable]
public class MonsterTable
{
    public MonsterRow[] rows = new MonsterRow[0];
}

[System.Serializable]
public class DropTable
{
    public DropRow[] rows = new DropRow[0];
}

[System.Serializable]
public class ConsumableTable
{
    public ConsumableRow[] rows = new ConsumableRow[0];
}

[System.Serializable]
public class RelicTable
{
    public RelicRow[] rows = new RelicRow[0];
}

[System.Serializable]
public class ResourceTable
{
    public ResourceRow[] rows = new ResourceRow[0];
}

[System.Serializable]
public class FloorKeyTable
{
    public FloorKeyRow[] rows = new FloorKeyRow[0];
}

[System.Serializable]
public class EnhanceMaterialTable
{
    public EnhanceMaterialRow[] rows = new EnhanceMaterialRow[0];
}

[System.Serializable]
public class SellableTable
{
    public SellableRow[] rows = new SellableRow[0];
}

[System.Serializable]
public class LocalizationTable
{
    public LocalizationRow[] rows = new LocalizationRow[0];
}
