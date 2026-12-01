using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

/// <summary>
/// 시트 행을 JsonUtility 가 읽는 JSON 으로 변환
///
/// 시트 형식: 1행 키(행 클래스 필드 이름), 2행 설명(무시), 3행부터 데이터
/// - 키가 빈 열은 무시 (A열을 비워 둬도 됨)
/// - 키 열이 빈 행은 건너뜀
/// - 오류가 하나라도 있으면 null 을 반환하고 오류는 _errors 에 쌓는다
/// - enum, bool 열은 번호로 입력하고 Define 표(종류 이름, 번호, 값 이름)로 바꾼다. bool 의 종류 이름은 Bool
/// </summary>
public static class TableJsonBuilder
{
    private const int KEY_ROW = 0;
    private const int DATA_START_ROW = 2;
    public const string BOOL_DEFINE_TYPE = "Bool";

    public static string Build(string _tableName, List<List<string>> _rows, Type _rowType, string _keyField,
                               Dictionary<string, Dictionary<int, string>> _defines,
                               List<string> _outKeys, List<string> _errors)
    {
        int nErrorCountBefore = _errors.Count;
        if (_rows.Count <= KEY_ROW)
        {
            _errors.Add(_tableName + ": 시트가 비어 있습니다.");
            return null;
        }

        // 열 번호와 필드 대응
        Dictionary<int, FieldInfo> columns = new Dictionary<int, FieldInfo>();
        HashSet<string> foundKeys = new HashSet<string>();
        List<string> keyRow = _rows[KEY_ROW];
        for (int nCol = 0; nCol < keyRow.Count; nCol++)
        {
            string key = keyRow[nCol].Trim();
            if (key == "")
            {
                continue;
            }

            FieldInfo field = _rowType.GetField(key, BindingFlags.Public | BindingFlags.Instance);
            if (field == null)
            {
                _errors.Add(_tableName + ": 알 수 없는 열 '" + key + "' (" + ColumnName(nCol) + "열)");
                continue;
            }
            if (foundKeys.Add(key) == false)
            {
                _errors.Add(_tableName + ": 열 '" + key + "' 가 두 번 있습니다.");
                continue;
            }
            columns.Add(nCol, field);
        }

        foreach (FieldInfo field in _rowType.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (foundKeys.Contains(field.Name) == false)
            {
                _errors.Add(_tableName + ": 열 '" + field.Name + "' 가 없습니다.");
            }
        }

        int nKeyCol = -1;
        foreach (KeyValuePair<int, FieldInfo> pair in columns)
        {
            if (pair.Value.Name == _keyField)
            {
                nKeyCol = pair.Key;
            }
        }
        if (_errors.Count > nErrorCountBefore || nKeyCol < 0)
        {
            return null;
        }

        StringBuilder json = new StringBuilder();
        json.Append("{\"rows\":[\n");
        bool bFirstRow = true;
        for (int nRow = DATA_START_ROW; nRow < _rows.Count; nRow++)
        {
            List<string> row = _rows[nRow];
            string keyValue = CellAt(row, nKeyCol).Trim();
            if (keyValue == "")
            {
                continue;
            }

            string where = _tableName + " " + (nRow + 1) + "행";
            if (_outKeys.Contains(keyValue) == true)
            {
                _errors.Add(where + ": " + _keyField + " '" + keyValue + "' 가 중복됩니다.");
                continue;
            }
            _outKeys.Add(keyValue);

            if (bFirstRow == false)
            {
                json.Append(",\n");
            }
            bFirstRow = false;

            json.Append("{");
            bool bFirstField = true;
            foreach (KeyValuePair<int, FieldInfo> pair in columns)
            {
                string literal = ToJsonLiteral(CellAt(row, pair.Key).Trim(), pair.Value.FieldType, _defines, where + " " + pair.Value.Name, _errors);
                if (bFirstField == false)
                {
                    json.Append(",");
                }
                bFirstField = false;
                json.Append("\"").Append(pair.Value.Name).Append("\":").Append(literal);
            }
            json.Append("}");
        }
        json.Append("\n]}\n");

        if (_errors.Count > nErrorCountBefore)
        {
            return null;
        }
        return json.ToString();
    }

    // 셀 문자열을 필드 타입에 맞는 JSON 값으로
    private static string ToJsonLiteral(string _text, Type _type, Dictionary<string, Dictionary<int, string>> _defines,
                                        string _where, List<string> _errors)
    {
        if (_type == typeof(string))
        {
            return Quote(_text);
        }

        if (_type == typeof(int))
        {
            double dValue = 0;
            if (double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out dValue) == false
                || dValue != Math.Floor(dValue))
            {
                _errors.Add(_where + ": 정수가 아닙니다 ('" + _text + "')");
                return "0";
            }
            return ((int)dValue).ToString(CultureInfo.InvariantCulture);
        }

        if (_type == typeof(float))
        {
            double dValue = 0;
            if (double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out dValue) == false)
            {
                _errors.Add(_where + ": 숫자가 아닙니다 ('" + _text + "')");
                return "0";
            }
            return ((float)dValue).ToString("R", CultureInfo.InvariantCulture);
        }

        if (_type == typeof(bool) || _type.IsEnum == true)
        {
            string defineType = _type == typeof(bool) ? BOOL_DEFINE_TYPE : _type.Name;
            string valueName = DefineName(_text, defineType, _defines, _where, _errors);
            if (valueName == null)
            {
                return _type == typeof(bool) ? "false" : "0";
            }
            if (_type == typeof(bool))
            {
                return valueName == "True" ? "true" : "false";
            }
            // JsonUtility 는 enum 을 숫자로 읽는다 (Define 이름은 변환 전에 enum 과 대조함)
            return Convert.ToInt32(Enum.Parse(_type, valueName)).ToString(CultureInfo.InvariantCulture);
        }

        _errors.Add(_where + ": 지원하지 않는 필드 타입 " + _type.Name);
        return "null";
    }

    // 엑셀 번호를 Define 값 이름으로 (없으면 오류 추가 후 null)
    private static string DefineName(string _text, string _defineType, Dictionary<string, Dictionary<int, string>> _defines,
                                     string _where, List<string> _errors)
    {
        Dictionary<int, string> values = null;
        if (_defines.TryGetValue(_defineType, out values) == false)
        {
            _errors.Add(_where + ": Define 에 종류 '" + _defineType + "' 가 없습니다.");
            return null;
        }

        double dValue = 0;
        string valueName = null;
        if (double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out dValue) == false
            || dValue != Math.Floor(dValue)
            || values.TryGetValue((int)dValue, out valueName) == false)
        {
            List<string> allowed = new List<string>();
            foreach (KeyValuePair<int, string> pair in values)
            {
                allowed.Add(pair.Key + "=" + pair.Value);
            }
            _errors.Add(_where + ": '" + _text + "' 는 Define " + _defineType + " 에 없는 번호입니다 (" + string.Join(", ", allowed) + ")");
            return null;
        }
        return valueName;
    }

    private static string Quote(string _text)
    {
        StringBuilder sb = new StringBuilder("\"");
        foreach (char ch in _text)
        {
            switch (ch)
            {
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                default:
                    if (ch < 0x20)
                    {
                        sb.Append("\\u").Append(((int)ch).ToString("x4"));
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                    break;
            }
        }
        sb.Append("\"");
        return sb.ToString();
    }

    private static string CellAt(List<string> _row, int _nCol)
    {
        return _nCol < _row.Count ? _row[_nCol] : "";
    }

    // 0 에서 A, 26 에서 AA
    private static string ColumnName(int _nCol)
    {
        string name = "";
        int nValue = _nCol + 1;
        while (nValue > 0)
        {
            int nRem = (nValue - 1) % 26;
            name = (char)('A' + nRem) + name;
            nValue = (nValue - 1) / 26;
        }
        return name;
    }
}
