using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 기획 테이블(JSON) 보관소
///
/// - 게임 중: ItemDataRegistry.Awake 가 Load 로 넘겨준 JSON 을 쓴다
/// - 에디터: 아직 불러오지 않았으면 Assets/Planning 에서 직접 읽는다 (GameCore 없는 테스트 씬, 인스펙터)
/// - 조회 키는 SO 에셋 이름 (WeaponData.name 등)
/// </summary>
public static class GameTables
{
    public const string WEAPON_JSON_PATH = "Assets/Planning/Weapon.json";
    public const string ARMOR_JSON_PATH = "Assets/Planning/Armor.json";
    public const string ENHANCE_JSON_PATH = "Assets/Planning/Enhance.json";
    public const string SET_BONUS_JSON_PATH = "Assets/Planning/SetBonus.json";
    public const string SET_EFFECT_JSON_PATH = "Assets/Planning/SetEffect.json";
    public const string CONSUMABLE_JSON_PATH = "Assets/Planning/Consumable.json";
    public const string RELIC_JSON_PATH = "Assets/Planning/Relic.json";
    public const string RESOURCE_JSON_PATH = "Assets/Planning/Resource.json";
    public const string FLOOR_KEY_JSON_PATH = "Assets/Planning/FloorKey.json";
    public const string ENHANCE_MATERIAL_JSON_PATH = "Assets/Planning/EnhanceMaterial.json";
    public const string SELLABLE_JSON_PATH = "Assets/Planning/Sellable.json";
    public const string LOCALIZATION_JSON_PATH = "Assets/Planning/Localization.json";
    public const string PLAYER_JSON_PATH = "Assets/Planning/Player.json";
    public const string MONSTER_JSON_PATH = "Assets/Planning/Monster.json";
    public const string DROP_JSON_PATH = "Assets/Planning/Drop.json";
    public const string BOSS_JSON_PATH = "Assets/Planning/Boss.json";

    private static Dictionary<string, WeaponRow> weaponRows = null;
    private static Dictionary<string, ArmorRow> armorRows = null;
    private static float[] successRates = null;
    private static float[] attackMultipliers = null;
    private static float[] speedMultipliers = null;
    private static SetBonusRow[] setBonusRows = null;
    private static Dictionary<string, float> setEffectValues = null;
    private static Dictionary<string, ConsumableRow> consumableRows = null;
    private static Dictionary<string, RelicRow> relicRows = null;
    private static Dictionary<string, ResourceRow> resourceRows = null;
    private static Dictionary<string, FloorKeyRow> floorKeyRows = null;
    private static Dictionary<string, EnhanceMaterialRow> enhanceMaterialRows = null;
    private static Dictionary<string, SellableRow> sellableRows = null;
    private static Dictionary<string, LocalizationRow> localizationRows = null;   // 한글 이름과 설명
    private static Dictionary<string, float> playerValues = null;   // 플레이어 기본 스탯
    private static Dictionary<string, MonsterRow> monsterRows = null;   // 몬스터 행동 수치
    private static Dictionary<string, List<DropRow>> dropGroups = null;   // 드롭 그룹별 항목
    private static Dictionary<string, float> bossValues = null;   // 보스전 수치
    private static bool bLoadAttempted = false;   // 실패 시 매 조회마다 재시도 방지

    // 테이블을 다시 읽을 때마다 증가 (아이템 에셋의 행 캐시 갱신용)
    public static int TableVersion { get; private set; } = 0;

    // 없는 ID 경고는 ID 마다 1번만
    private static readonly HashSet<string> reportedMissing = new HashSet<string>();

    public static void Load(TextAsset _weaponJson, TextAsset _armorJson, TextAsset _enhanceJson,
                            TextAsset _setBonusJson, TextAsset _setEffectJson,
                            TextAsset _consumableJson, TextAsset _relicJson,
                            TextAsset _resourceJson,
                            TextAsset _floorKeyJson,
                            TextAsset _enhanceMaterialJson,
                            TextAsset _sellableJson)
    {
        bLoadAttempted = true;
        if (_weaponJson == null || _armorJson == null || _enhanceJson == null
            || _setBonusJson == null || _setEffectJson == null
            || _consumableJson == null || _relicJson == null
            || _resourceJson == null
            || _floorKeyJson == null
            || _enhanceMaterialJson == null
            || _sellableJson == null)
        {
            Debug.LogError("[GameTables] 테이블 JSON 이 연결되지 않았습니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        weaponRows = new Dictionary<string, WeaponRow>();
        foreach (WeaponRow row in JsonUtility.FromJson<WeaponTable>(_weaponJson.text).rows)
        {
            weaponRows[row.Id] = row;
        }

        armorRows = new Dictionary<string, ArmorRow>();
        foreach (ArmorRow row in JsonUtility.FromJson<ArmorTable>(_armorJson.text).rows)
        {
            armorRows[row.Id] = row;
        }

        // 강화 표는 단계 순서대로 배열로 둔다 (인덱스가 곧 강화 단계)
        EnhanceRow[] enhanceRows = JsonUtility.FromJson<EnhanceTable>(_enhanceJson.text).rows;
        System.Array.Sort(enhanceRows, (a, b) => a.nLevel.CompareTo(b.nLevel));
        successRates = new float[enhanceRows.Length];
        attackMultipliers = new float[enhanceRows.Length];
        speedMultipliers = new float[enhanceRows.Length];
        for (int i = 0; i < enhanceRows.Length; i++)
        {
            successRates[i] = enhanceRows[i].fSuccessRate;
            attackMultipliers[i] = enhanceRows[i].fAttackMultiplier;
            speedMultipliers[i] = enhanceRows[i].fSpeedMultiplier;
        }

        setBonusRows = JsonUtility.FromJson<SetBonusTable>(_setBonusJson.text).rows;

        setEffectValues = new Dictionary<string, float>();
        foreach (SetEffectRow row in JsonUtility.FromJson<SetEffectTable>(_setEffectJson.text).rows)
        {
            setEffectValues[row.Id] = row.fValue;
        }

        consumableRows = new Dictionary<string, ConsumableRow>();
        foreach (ConsumableRow row in JsonUtility.FromJson<ConsumableTable>(_consumableJson.text).rows)
        {
            consumableRows[row.Id] = row;
        }

        relicRows = new Dictionary<string, RelicRow>();
        foreach (RelicRow row in JsonUtility.FromJson<RelicTable>(_relicJson.text).rows)
        {
            relicRows[row.Id] = row;
        }

        resourceRows = new Dictionary<string, ResourceRow>();
        foreach (ResourceRow row in JsonUtility.FromJson<ResourceTable>(_resourceJson.text).rows)
        {
            resourceRows[row.Id] = row;
        }

        floorKeyRows = new Dictionary<string, FloorKeyRow>();
        foreach (FloorKeyRow row in JsonUtility.FromJson<FloorKeyTable>(_floorKeyJson.text).rows)
        {
            floorKeyRows[row.Id] = row;
        }

        enhanceMaterialRows = new Dictionary<string, EnhanceMaterialRow>();
        foreach (EnhanceMaterialRow row in JsonUtility.FromJson<EnhanceMaterialTable>(_enhanceMaterialJson.text).rows)
        {
            enhanceMaterialRows[row.Id] = row;
        }

        sellableRows = new Dictionary<string, SellableRow>();
        foreach (SellableRow row in JsonUtility.FromJson<SellableTable>(_sellableJson.text).rows)
        {
            sellableRows[row.Id] = row;
        }

        reportedMissing.Clear();
        TableVersion++;
    }

    // 에디터에서 변환 직후 다시 읽게 한다
    public static void Unload()
    {
        weaponRows = null;
        armorRows = null;
        successRates = null;
        attackMultipliers = null;
        speedMultipliers = null;
        setBonusRows = null;
        setEffectValues = null;
        consumableRows = null;
        relicRows = null;
        resourceRows = null;
        floorKeyRows = null;
        enhanceMaterialRows = null;
        sellableRows = null;
        localizationRows = null;
        playerValues = null;
        monsterRows = null;
        dropGroups = null;
        bLoadAttempted = false;
        TableVersion++;
    }

    public static WeaponRow GetWeapon(string _id)
    {
        EnsureLoaded();
        WeaponRow row = null;
        if (weaponRows != null && weaponRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Weapon", _id);
        return null;
    }

    public static ArmorRow GetArmor(string _id)
    {
        EnsureLoaded();
        ArmorRow row = null;
        if (armorRows != null && armorRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Armor", _id);
        return null;
    }

    public static ConsumableRow GetConsumable(string _id)
    {
        EnsureLoaded();
        ConsumableRow row = null;
        if (consumableRows != null && consumableRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Consumable", _id);
        return null;
    }

    public static RelicRow GetRelic(string _id)
    {
        EnsureLoaded();
        RelicRow row = null;
        if (relicRows != null && relicRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Relic", _id);
        return null;
    }

    public static ResourceRow GetResource(string _id)
    {
        EnsureLoaded();
        ResourceRow row = null;
        if (resourceRows != null && resourceRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Resource", _id);
        return null;
    }

    public static FloorKeyRow GetFloorKey(string _id)
    {
        EnsureLoaded();
        FloorKeyRow row = null;
        if (floorKeyRows != null && floorKeyRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("FloorKey", _id);
        return null;
    }

    public static EnhanceMaterialRow GetEnhanceMaterial(string _id)
    {
        EnsureLoaded();
        EnhanceMaterialRow row = null;
        if (enhanceMaterialRows != null && enhanceMaterialRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("EnhanceMaterial", _id);
        return null;
    }

    public static SellableRow GetSellable(string _id)
    {
        EnsureLoaded();
        SellableRow row = null;
        if (sellableRows != null && sellableRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Sellable", _id);
        return null;
    }

    // 아이템 한글 테이블 (ItemDataRegistry.Awake 에서 Load 다음에 호출)
    public static void LoadLocalization(TextAsset _localizationJson)
    {
        if (_localizationJson == null)
        {
            Debug.LogError("[GameTables] Localization JSON 이 연결되지 않아 아이템 이름이 영문으로 나옵니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        localizationRows = new Dictionary<string, LocalizationRow>();
        foreach (LocalizationRow row in JsonUtility.FromJson<LocalizationTable>(_localizationJson.text).rows)
        {
            localizationRows[row.Id] = row;
        }
    }

    // 플레이어 기본 스탯 테이블 (ItemDataRegistry.Awake 에서 Load 다음에 호출)
    public static void LoadPlayer(TextAsset _playerJson)
    {
        if (_playerJson == null)
        {
            Debug.LogError("[GameTables] Player JSON 이 연결되지 않아 플레이어 스탯이 0 으로 나옵니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        playerValues = new Dictionary<string, float>();
        foreach (PlayerRow row in JsonUtility.FromJson<PlayerTable>(_playerJson.text).rows)
        {
            playerValues[row.Id] = row.fValue;
        }
    }

    // 플레이어 기본 스탯 수치 (없으면 0)
    public static float GetPlayerValue(string _id)
    {
#if UNITY_EDITOR
        // 에디터는 GameCore 에 연결 안 됐어도 파일에서 직접 읽음 (테스트 씬)
        if (playerValues == null)
        {
            LoadPlayer(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(PLAYER_JSON_PATH));
        }
#endif
        float fValue = 0f;
        if (playerValues != null && playerValues.TryGetValue(_id, out fValue) == true)
        {
            return fValue;
        }
        ReportMissing("Player", _id);
        return 0f;
    }

    // 보스전 수치 테이블 (ItemDataRegistry.Awake 에서 호출)
    public static void LoadBoss(TextAsset _bossJson)
    {
        if (_bossJson == null)
        {
            Debug.LogWarning("[GameTables] Boss JSON 이 연결되지 않아 보스는 인스펙터 값을 씁니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        bossValues = new Dictionary<string, float>();
        foreach (BossRow row in JsonUtility.FromJson<BossTable>(_bossJson.text).rows)
        {
            bossValues[row.Id] = row.fValue;
        }
    }

    // 보스전 수치 (행이 없으면 _fDefault, 보통 인스펙터 값)
    public static float GetBossValue(string _id, float _fDefault)
    {
#if UNITY_EDITOR
        // 에디터는 GameCore 에 연결 안 됐어도 파일에서 직접 읽음 (테스트 씬)
        if (bossValues == null)
        {
            LoadBoss(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(BOSS_JSON_PATH));
        }
#endif
        float fValue = 0f;
        if (bossValues != null && bossValues.TryGetValue(_id, out fValue) == true)
        {
            return fValue;
        }
        if (bossValues != null)
        {
            ReportMissing("Boss", _id);
        }
        return _fDefault;
    }

    // 몬스터 행동 수치 테이블 (ItemDataRegistry.Awake 에서 Load 다음에 호출)
    public static void LoadMonster(TextAsset _monsterJson)
    {
        if (_monsterJson == null)
        {
            Debug.LogError("[GameTables] Monster JSON 이 연결되지 않아 몬스터가 움직이지 않습니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        monsterRows = new Dictionary<string, MonsterRow>();
        foreach (MonsterRow row in JsonUtility.FromJson<MonsterTable>(_monsterJson.text).rows)
        {
            monsterRows[row.Id] = row;
        }
    }

    // 몬스터 행동 수치 (없으면 null)
    public static MonsterRow GetMonster(string _id)
    {
#if UNITY_EDITOR
        // 에디터는 GameCore 에 연결 안 됐어도 파일에서 직접 읽음 (테스트 씬)
        if (monsterRows == null)
        {
            LoadMonster(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(MONSTER_JSON_PATH));
        }
#endif
        MonsterRow row = null;
        if (monsterRows != null && monsterRows.TryGetValue(_id, out row) == true)
        {
            return row;
        }
        ReportMissing("Monster", _id);
        return null;
    }

    // 오브젝트 이름에서 몬스터 Id 추출 ("(Clone)" 과 씬 복제 번호 " (1)" 제거)
    public static string ToMonsterId(string _strObjectName)
    {
        string strId = _strObjectName.Replace("(Clone)", "").Trim();
        int nOpen = strId.LastIndexOf(" (");
        if (nOpen > 0 && strId.EndsWith(")") == true)
        {
            int nNumber = 0;
            if (int.TryParse(strId.Substring(nOpen + 2, strId.Length - nOpen - 3), out nNumber) == true)
            {
                strId = strId.Substring(0, nOpen).Trim();
            }
        }
        return strId;
    }

    // 드롭 테이블 (ItemDataRegistry.Awake 에서 LoadMonster 다음에 호출)
    public static void LoadDrop(TextAsset _dropJson)
    {
        if (_dropJson == null)
        {
            Debug.LogError("[GameTables] Drop JSON 이 연결되지 않아 몬스터가 아이템을 떨어뜨리지 않습니다. GameCore 의 ItemDataRegistry 를 확인하세요.");
            return;
        }

        dropGroups = new Dictionary<string, List<DropRow>>();
        foreach (DropRow row in JsonUtility.FromJson<DropTable>(_dropJson.text).rows)
        {
            if (dropGroups.ContainsKey(row.DropGroup) == false)
            {
                dropGroups[row.DropGroup] = new List<DropRow>();
            }
            dropGroups[row.DropGroup].Add(row);
        }
    }

    // 드롭 그룹 항목 목록 (없으면 null)
    public static List<DropRow> GetDropGroup(string _group)
    {
#if UNITY_EDITOR
        // 에디터는 GameCore 에 연결 안 됐어도 파일에서 직접 읽음 (테스트 씬)
        if (dropGroups == null)
        {
            LoadDrop(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(DROP_JSON_PATH));
        }
#endif
        List<DropRow> rows = null;
        if (dropGroups != null && dropGroups.TryGetValue(_group, out rows) == true)
        {
            return rows;
        }
        ReportMissing("Drop", _group);
        return null;
    }

    // 표시용 이름 (한글 행이 없으면 기본 테이블의 영문)
    public static string GetLocalizedName(ItemRow _row)
    {
        EnsureLoaded();
        LocalizationRow loc = null;
        if (localizationRows != null && localizationRows.TryGetValue(_row.Id, out loc) == true)
        {
            return loc.Name;
        }
        return _row.Name;
    }

    // 표시용 설명 (한글 행이 없으면 기본 테이블의 영문)
    public static string GetLocalizedDescription(ItemRow _row)
    {
        EnsureLoaded();
        LocalizationRow loc = null;
        if (localizationRows != null && localizationRows.TryGetValue(_row.Id, out loc) == true)
        {
            return loc.Description;
        }
        return _row.Description;
    }

    public static float[] EnhanceSuccessRates
    {
        get
        {
            EnsureLoaded();
            return successRates ?? new float[0];
        }
    }

    public static float[] AttackMultipliers
    {
        get
        {
            EnsureLoaded();
            return attackMultipliers ?? new float[] { 1f };
        }
    }

    public static float[] SpeedMultipliers
    {
        get
        {
            EnsureLoaded();
            return speedMultipliers ?? new float[] { 1f };
        }
    }

    // 세트 단계별 보너스 전체 (원소와 단계는 행에서 확인)
    public static SetBonusRow[] SetBonusRows
    {
        get
        {
            EnsureLoaded();
            return setBonusRows ?? new SetBonusRow[0];
        }
    }

    // 세트 특수 효과 수치 (없으면 0)
    public static float GetSetEffectValue(string _id)
    {
        EnsureLoaded();
        float fValue = 0f;
        if (setEffectValues != null && setEffectValues.TryGetValue(_id, out fValue) == true)
        {
            return fValue;
        }
        ReportMissing("SetEffect", _id);
        return 0f;
    }

    private static void EnsureLoaded()
    {
        if (weaponRows != null || bLoadAttempted == true)
        {
            return;
        }
        bLoadAttempted = true;
#if UNITY_EDITOR
        Load(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(WEAPON_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(ARMOR_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(ENHANCE_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(SET_BONUS_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(SET_EFFECT_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(CONSUMABLE_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(RELIC_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(RESOURCE_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(FLOOR_KEY_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(ENHANCE_MATERIAL_JSON_PATH),
             UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(SELLABLE_JSON_PATH));
        LoadLocalization(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(LOCALIZATION_JSON_PATH));
#endif
    }

    private static void ReportMissing(string _table, string _id)
    {
        if (reportedMissing.Add(_table + "/" + _id) == true)
        {
            Debug.LogError("[GameTables] " + _table + " 테이블에 '" + _id + "' 행이 없습니다. Tables/" + _table + ".xlsx 를 확인하고 다시 변환하세요.");
        }
    }
}
