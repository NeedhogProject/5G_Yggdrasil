using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 기획 테이블 변환 메뉴 (Tools > 테이블 변환, Tools > 테이블 폴더 열기)
///
/// 레포 루트 Tables/*.xlsx 를 읽어 Assets/Planning/*.json 으로 저장한다
/// - 오류가 하나라도 있으면 어떤 JSON 도 바꾸지 않고 오류 목록을 보여준다
/// - 아이템 테이블은 테이블 ID 와 SO 에셋 이름이 1:1 인지 대조한다
/// - enum, bool 번호는 Define.xlsx 로 바꾸고, Define 이 코드 enum 과 맞는지 먼저 대조한다
/// - 아이템 nIndex 는 분류별 구간 안에 있고 전체 테이블에서 겹치지 않아야 한다
/// - 모든 아이템 ID 는 Localization.xlsx(한글)에 행이 있어야 한다
/// - Drop 의 ItemId 와 Monster 의 DropGroup 이 실제로 있는지 대조한다
/// - 변환 후 엑셀과 JSON 을 같이 커밋해야 한다
/// </summary>
public static class TableConverterMenu
{
    private const int MAX_ERRORS_IN_DIALOG = 15;

    private class TableDef
    {
        public string Name;         // 엑셀/JSON 파일 이름
        public Type RowType;
        public string KeyField;
        public string JsonPath;
        public Type AssetType;      // ID 를 대조할 SO 타입 (없으면 null)
        public int IndexBase;       // nIndex 구간 시작 (구간은 IndexBase+1 ~ IndexBase+999, 0 이면 검사 안 함)
    }

    private const string DEFINE_FILE = "Define";
    private const string LOCALIZATION_TABLE = "Localization";
    private const string MONSTER_TABLE = "Monster";
    private const string DROP_TABLE = "Drop";

    private static readonly TableDef[] TABLES =
    {
        new TableDef { Name = "Weapon", RowType = typeof(WeaponRow), KeyField = "Id", JsonPath = GameTables.WEAPON_JSON_PATH, AssetType = typeof(WeaponData), IndexBase = 1000 },
        new TableDef { Name = "Armor", RowType = typeof(ArmorRow), KeyField = "Id", JsonPath = GameTables.ARMOR_JSON_PATH, AssetType = typeof(ArmorData), IndexBase = 2000 },
        new TableDef { Name = "Enhance", RowType = typeof(EnhanceRow), KeyField = "nLevel", JsonPath = GameTables.ENHANCE_JSON_PATH, AssetType = null },
        new TableDef { Name = "SetBonus", RowType = typeof(SetBonusRow), KeyField = "Id", JsonPath = GameTables.SET_BONUS_JSON_PATH, AssetType = null },
        new TableDef { Name = "SetEffect", RowType = typeof(SetEffectRow), KeyField = "Id", JsonPath = GameTables.SET_EFFECT_JSON_PATH, AssetType = null },
        new TableDef { Name = "Consumable", RowType = typeof(ConsumableRow), KeyField = "Id", JsonPath = GameTables.CONSUMABLE_JSON_PATH, AssetType = typeof(ConsumableData), IndexBase = 3000 },
        new TableDef { Name = "Relic", RowType = typeof(RelicRow), KeyField = "Id", JsonPath = GameTables.RELIC_JSON_PATH, AssetType = typeof(RelicData), IndexBase = 4000 },
        new TableDef { Name = "Resource", RowType = typeof(ResourceRow), KeyField = "Id", JsonPath = GameTables.RESOURCE_JSON_PATH, AssetType = typeof(ResourceData), IndexBase = 5000 },
        new TableDef { Name = "FloorKey", RowType = typeof(FloorKeyRow), KeyField = "Id", JsonPath = GameTables.FLOOR_KEY_JSON_PATH, AssetType = typeof(FloorKeyData), IndexBase = 6000 },
        new TableDef { Name = "EnhanceMaterial", RowType = typeof(EnhanceMaterialRow), KeyField = "Id", JsonPath = GameTables.ENHANCE_MATERIAL_JSON_PATH, AssetType = typeof(EnhanceMaterialData), IndexBase = 7000 },
        new TableDef { Name = "Sellable", RowType = typeof(SellableRow), KeyField = "Id", JsonPath = GameTables.SELLABLE_JSON_PATH, AssetType = typeof(SellableData), IndexBase = 8000 },
        new TableDef { Name = "Player", RowType = typeof(PlayerRow), KeyField = "Id", JsonPath = GameTables.PLAYER_JSON_PATH, AssetType = null },
        new TableDef { Name = MONSTER_TABLE, RowType = typeof(MonsterRow), KeyField = "Id", JsonPath = GameTables.MONSTER_JSON_PATH, AssetType = null },
        new TableDef { Name = DROP_TABLE, RowType = typeof(DropRow), KeyField = "Id", JsonPath = GameTables.DROP_JSON_PATH, AssetType = null },
        new TableDef { Name = "Boss", RowType = typeof(BossRow), KeyField = "Id", JsonPath = GameTables.BOSS_JSON_PATH, AssetType = null },
        new TableDef { Name = LOCALIZATION_TABLE, RowType = typeof(LocalizationRow), KeyField = "Id", JsonPath = GameTables.LOCALIZATION_JSON_PATH, AssetType = null },
    };

    // 엑셀이 있는 Tables 폴더를 탐색기로 연다
    [MenuItem("Tools/테이블 폴더 열기")]
    public static void OpenTablesFolder()
    {
        EditorUtility.OpenWithDefaultApp(GetTablesDir());
    }

    [MenuItem("Tools/테이블 변환")]
    public static void ConvertAll()
    {
        string tablesDir = GetTablesDir();
        List<string> errors = new List<string>();
        Dictionary<TableDef, string> results = new Dictionary<TableDef, string>();

        Dictionary<string, Dictionary<int, string>> defines = ReadDefines(tablesDir, errors);
        if (errors.Count > 0)
        {
            ShowErrors(errors);
            return;
        }

        Dictionary<int, string> usedIndices = new Dictionary<int, string>();
        HashSet<string> itemIds = new HashSet<string>();
        List<string> localizationIds = new List<string>();

        foreach (TableDef table in TABLES)
        {
            string xlsxPath = Path.Combine(tablesDir, table.Name + ".xlsx");
            if (File.Exists(xlsxPath) == false)
            {
                errors.Add(table.Name + ": 파일이 없습니다 (" + xlsxPath + ")");
                continue;
            }

            List<List<string>> rows = null;
            try
            {
                rows = XlsxReader.ReadFirstSheet(xlsxPath);
            }
            catch (Exception e)
            {
                errors.Add(table.Name + ": 엑셀 파일을 읽지 못했습니다. 다른 이름으로 저장된 파일인지 확인하세요. (" + e.Message + ")");
                continue;
            }

            List<string> keys = new List<string>();
            string json = TableJsonBuilder.Build(table.Name, rows, table.RowType, table.KeyField, defines, keys, errors);
            if (json == null)
            {
                continue;
            }
            if (table.AssetType != null)
            {
                CheckIdsMatchAssets(table, keys, errors);
                itemIds.UnionWith(keys);
            }
            if (table.IndexBase > 0)
            {
                CheckIndices(table, rows, usedIndices, errors);
            }
            if (table.Name == LOCALIZATION_TABLE)
            {
                localizationIds = keys;
            }
            results[table] = json;
        }

        // 위 오류가 없을 때만 대조 (한글 표 변환 실패 시 오류가 아이템 수만큼 쌓이는 것 방지)
        if (errors.Count == 0)
        {
            CheckLocalization(itemIds, localizationIds, errors);
            CheckDropRefs(FindResult(results, DROP_TABLE), FindResult(results, MONSTER_TABLE), itemIds, errors);
        }

        if (errors.Count > 0)
        {
            ShowErrors(errors);
            return;
        }

        foreach (KeyValuePair<TableDef, string> pair in results)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pair.Key.JsonPath)));
            File.WriteAllText(Path.GetFullPath(pair.Key.JsonPath), pair.Value, new System.Text.UTF8Encoding(false));
            AssetDatabase.ImportAsset(pair.Key.JsonPath);
        }
        GameTables.Unload();

        Debug.Log("[테이블 변환] 완료: " + string.Join(", ", Array.ConvertAll(TABLES, t => t.Name)));
        EditorUtility.DisplayDialog("테이블 변환", "변환 완료.\n\nTables 폴더의 엑셀과 Assets/Planning 의 JSON 을 같이 커밋하세요.", "확인");
    }

    // 레포 루트의 Tables 폴더 (Assets 밖)
    private static string GetTablesDir()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tables"));
    }

    // Define.xlsx 를 읽어 종류별 번호와 값 이름 표를 만들고 코드 enum 과 대조
    private static Dictionary<string, Dictionary<int, string>> ReadDefines(string _tablesDir, List<string> _errors)
    {
        Dictionary<string, Dictionary<int, string>> defines = new Dictionary<string, Dictionary<int, string>>();
        string xlsxPath = Path.Combine(_tablesDir, DEFINE_FILE + ".xlsx");
        if (File.Exists(xlsxPath) == false)
        {
            _errors.Add(DEFINE_FILE + ": 파일이 없습니다 (" + xlsxPath + ")");
            return defines;
        }

        List<List<string>> rows = null;
        try
        {
            rows = XlsxReader.ReadFirstSheet(xlsxPath);
        }
        catch (Exception e)
        {
            _errors.Add(DEFINE_FILE + ": 엑셀 파일을 읽지 못했습니다. (" + e.Message + ")");
            return defines;
        }

        int nTypeCol = rows.Count > 0 ? rows[0].IndexOf("Type") : -1;
        int nValueCol = rows.Count > 0 ? rows[0].IndexOf("nValue") : -1;
        int nNameCol = rows.Count > 0 ? rows[0].IndexOf("Name") : -1;
        if (nTypeCol < 0 || nValueCol < 0 || nNameCol < 0)
        {
            _errors.Add(DEFINE_FILE + ": 1행에 Type, nValue, Name 열이 있어야 합니다.");
            return defines;
        }

        for (int nRow = 2; nRow < rows.Count; nRow++)
        {
            List<string> row = rows[nRow];
            string typeName = nTypeCol < row.Count ? row[nTypeCol].Trim() : "";
            if (typeName == "")
            {
                continue;
            }
            string valueText = nValueCol < row.Count ? row[nValueCol].Trim() : "";
            string valueName = nNameCol < row.Count ? row[nNameCol].Trim() : "";
            string where = DEFINE_FILE + " " + (nRow + 1) + "행";

            int nValue = 0;
            if (int.TryParse(valueText, out nValue) == false)
            {
                _errors.Add(where + ": nValue 가 정수가 아닙니다 ('" + valueText + "')");
                continue;
            }
            if (defines.ContainsKey(typeName) == false)
            {
                defines[typeName] = new Dictionary<int, string>();
            }
            if (defines[typeName].ContainsKey(nValue) == true)
            {
                _errors.Add(where + ": " + typeName + " 의 번호 " + nValue + " 가 중복됩니다.");
                continue;
            }
            if (defines[typeName].ContainsValue(valueName) == true)
            {
                _errors.Add(where + ": " + typeName + " 의 이름 '" + valueName + "' 가 중복됩니다.");
                continue;
            }
            defines[typeName].Add(nValue, valueName);
        }

        // 테이블 열에 쓰이는 enum 과 bool 이 Define 과 빠짐없이 맞는지
        Dictionary<string, string[]> required = new Dictionary<string, string[]>();
        foreach (TableDef table in TABLES)
        {
            foreach (FieldInfo field in table.RowType.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType.IsEnum == true)
                {
                    required[field.FieldType.Name] = Enum.GetNames(field.FieldType);
                }
                else if (field.FieldType == typeof(bool))
                {
                    required[TableJsonBuilder.BOOL_DEFINE_TYPE] = new string[] { "False", "True" };
                }
            }
        }
        foreach (KeyValuePair<string, string[]> pair in required)
        {
            Dictionary<int, string> values = null;
            if (defines.TryGetValue(pair.Key, out values) == false)
            {
                _errors.Add(DEFINE_FILE + ": 종류 '" + pair.Key + "' 가 없습니다.");
                continue;
            }
            foreach (string name in pair.Value)
            {
                if (values.ContainsValue(name) == false)
                {
                    _errors.Add(DEFINE_FILE + ": " + pair.Key + " 에 '" + name + "' 의 번호가 없습니다.");
                }
            }
            foreach (string name in values.Values)
            {
                if (Array.IndexOf(pair.Value, name) < 0)
                {
                    _errors.Add(DEFINE_FILE + ": " + pair.Key + " 에 코드에 없는 이름 '" + name + "' 가 있습니다 (" + string.Join(", ", pair.Value) + ")");
                }
            }
        }
        return defines;
    }

    // nIndex 가 분류 구간 안에 있고 다른 테이블과도 겹치지 않는지
    private static void CheckIndices(TableDef _table, List<List<string>> _rows, Dictionary<int, string> _usedIndices, List<string> _errors)
    {
        int nKeyCol = _rows[0].IndexOf(_table.KeyField);
        int nIndexCol = _rows[0].IndexOf("nIndex");
        for (int nRow = 2; nRow < _rows.Count; nRow++)
        {
            List<string> row = _rows[nRow];
            string key = nKeyCol < row.Count ? row[nKeyCol].Trim() : "";
            if (key == "")
            {
                continue;
            }

            // 정수 검사는 Build 에서 끝났으므로 여기서는 값만 읽음
            double dIndex = 0;
            double.TryParse(nIndexCol < row.Count ? row[nIndexCol] : "", System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out dIndex);
            int nIndex = (int)dIndex;
            string where = _table.Name + " " + (nRow + 1) + "행 nIndex";
            if (nIndex <= _table.IndexBase || nIndex > _table.IndexBase + 999)
            {
                _errors.Add(where + ": " + nIndex + " 는 구간 " + (_table.IndexBase + 1) + "~" + (_table.IndexBase + 999) + " 밖입니다.");
                continue;
            }
            string owner = null;
            if (_usedIndices.TryGetValue(nIndex, out owner) == true)
            {
                _errors.Add(where + ": " + nIndex + " 가 " + owner + " 와 겹칩니다.");
                continue;
            }
            _usedIndices.Add(nIndex, _table.Name + " " + key);
        }
    }

    // 모든 아이템 ID 에 한글 행이 있고, 한글 표에 없는 ID 가 없는지
    private static void CheckLocalization(HashSet<string> _itemIds, List<string> _localizationIds, List<string> _errors)
    {
        foreach (string id in _itemIds)
        {
            if (_localizationIds.Contains(id) == false)
            {
                _errors.Add(LOCALIZATION_TABLE + ": 아이템 '" + id + "' 의 한글 행이 없습니다.");
            }
        }
        foreach (string id in _localizationIds)
        {
            if (_itemIds.Contains(id) == false)
            {
                _errors.Add(LOCALIZATION_TABLE + ": '" + id + "' 는 아이템 테이블에 없는 ID 입니다.");
            }
        }
    }

    // 변환 결과에서 이름으로 JSON 찾기
    private static string FindResult(Dictionary<TableDef, string> _results, string _name)
    {
        foreach (KeyValuePair<TableDef, string> pair in _results)
        {
            if (pair.Key.Name == _name)
            {
                return pair.Value;
            }
        }
        return null;
    }

    // 드롭 항목의 아이템과 몬스터의 드롭 그룹이 실제로 있는지
    private static void CheckDropRefs(string _dropJson, string _monsterJson, HashSet<string> _itemIds, List<string> _errors)
    {
        HashSet<string> groups = new HashSet<string>();
        foreach (DropRow row in JsonUtility.FromJson<DropTable>(_dropJson).rows)
        {
            groups.Add(row.DropGroup);
            if (_itemIds.Contains(row.ItemId) == false)
            {
                _errors.Add(DROP_TABLE + ": " + row.Id + " 의 아이템 '" + row.ItemId + "' 가 아이템 테이블에 없습니다.");
            }
            if (row.nMinCount > row.nMaxCount)
            {
                _errors.Add(DROP_TABLE + ": " + row.Id + " 의 nMinCount 가 nMaxCount 보다 큽니다.");
            }
        }
        foreach (MonsterRow row in JsonUtility.FromJson<MonsterTable>(_monsterJson).rows)
        {
            if (row.DropGroup != "" && groups.Contains(row.DropGroup) == false)
            {
                _errors.Add(MONSTER_TABLE + ": " + row.Id + " 의 DropGroup '" + row.DropGroup + "' 가 Drop 테이블에 없습니다.");
            }
            if (row.nMinDrop > row.nMaxDrop || row.nGoldMin > row.nGoldMax)
            {
                _errors.Add(MONSTER_TABLE + ": " + row.Id + " 의 최소값이 최대값보다 큽니다 (드롭 횟수 또는 달란).");
            }
        }
    }

    // 테이블 ID 와 SO 에셋 이름이 서로 빠짐없이 대응하는지
    private static void CheckIdsMatchAssets(TableDef _table, List<string> _keys, List<string> _errors)
    {
        HashSet<string> assetNames = new HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:" + _table.AssetType.Name))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetDatabase.GetMainAssetTypeAtPath(path) == _table.AssetType)
            {
                assetNames.Add(Path.GetFileNameWithoutExtension(path));
            }
        }

        foreach (string key in _keys)
        {
            if (assetNames.Contains(key) == false)
            {
                _errors.Add(_table.Name + ": ID '" + key + "' 에 해당하는 " + _table.AssetType.Name + " 에셋이 없습니다.");
            }
        }
        foreach (string assetName in assetNames)
        {
            if (_keys.Contains(assetName) == false)
            {
                _errors.Add(_table.Name + ": 에셋 '" + assetName + "' 의 행이 테이블에 없습니다.");
            }
        }
    }

    private static void ShowErrors(List<string> _errors)
    {
        foreach (string error in _errors)
        {
            Debug.LogError("[테이블 변환] " + error);
        }

        List<string> shown = _errors.Count > MAX_ERRORS_IN_DIALOG ? _errors.GetRange(0, MAX_ERRORS_IN_DIALOG) : _errors;
        string message = string.Join("\n", shown);
        if (_errors.Count > MAX_ERRORS_IN_DIALOG)
        {
            message += "\n\n외 " + (_errors.Count - MAX_ERRORS_IN_DIALOG) + "개 (Console 창 참고)";
        }
        EditorUtility.DisplayDialog("테이블 변환 실패 (파일은 바뀌지 않았습니다)", message, "확인");
    }
}
