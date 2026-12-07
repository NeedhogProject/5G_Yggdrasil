/*
 * MonsterSizeWindow.cs
 * 메뉴 Yggdrasil/몬스터 크기 조절 (창)
 * 일반 몬스터 프리팹(Floor_1, Floor_2, Floor_3) 크기를 한 번에 보고 바꾸는 창
 *  - 프리팹 루트 크기를 바꾸므로 모델, 콜라이더, 길찾기 몸 크기가 같이 바뀐다
 *  - 칸에 원하는 크기(1 = 지금 원본 기준 1배)를 넣고 저장을 누르면 프리팹에 저장된다
 *  - 이미 씬에 놓인 몬스터도 프리팹을 따라 바뀐다 (씬에서 따로 크기를 바꾼 것은 제외)
 * 되돌리려면 원래 숫자를 다시 넣고 저장
 * 담당: 김보민 (프리팹 크기만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class MonsterSizeWindow : EditorWindow
{
    private const string ROOT = "Assets/Programming/Prefabs/Dungeon/Enemy/";
    private static readonly string[] FOLDERS = { "Floor_1", "Floor_2", "Floor_3" };

    private class Row
    {
        public string path;     // 프리팹 경로
        public string name;     // 표시 이름
        public float saved;     // 지금 저장된 크기
        public float edit;      // 입력한 크기
    }

    private List<Row> _rows = new List<Row>();
    private float _all = 0.7f;  // 한꺼번에 곱할 배율
    private Vector2 _scroll = Vector2.zero;

    [MenuItem("Yggdrasil/몬스터 크기 조절 (창)")]
    private static void Open()
    {
        MonsterSizeWindow win = GetWindow<MonsterSizeWindow>("몬스터 크기");
        win.minSize = new Vector2(360f, 260f);
        win.Reload();
    }

    private void OnEnable()
    {
        Reload();
    }

    // 프리팹 목록 다시 읽기
    private void Reload()
    {
        _rows.Clear();
        for (int f = 0; f < FOLDERS.Length; f++)
        {
            string folder = ROOT + FOLDERS[f];
            if (AssetDatabase.IsValidFolder(folder) == false)
            {
                continue;
            }
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new string[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null)
                {
                    continue;
                }
                Row row = new Row();
                row.path = path;
                row.name = go.name;
                row.saved = go.transform.localScale.x;
                row.edit = row.saved;
                _rows.Add(row);
            }
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("숫자 = 프리팹 크기 (지금 값이 기준). 바꾼 뒤 저장을 눌러야 적용됩니다.\n모델, 콜라이더, 길찾기 몸 크기가 같이 바뀝니다.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        _all = EditorGUILayout.FloatField("전체 배율", _all);
        if (GUILayout.Button("모두 곱하기", GUILayout.Width(90f)) == true)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].edit = _rows[i].saved * _all;
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        for (int i = 0; i < _rows.Count; i++)
        {
            Row row = _rows[i];
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(row.name, GUILayout.Width(170f));
            EditorGUILayout.LabelField("지금 " + row.saved.ToString("0.###"), GUILayout.Width(70f));
            row.edit = EditorGUILayout.FloatField(row.edit);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("다시 읽기") == true)
        {
            Reload();
        }
        if (GUILayout.Button("저장") == true)
        {
            Save();
        }
        EditorGUILayout.EndHorizontal();
    }

    // 바뀐 프리팹만 저장
    private void Save()
    {
        string msg = "[몬스터크기] 저장";
        int count = 0;
        for (int i = 0; i < _rows.Count; i++)
        {
            Row row = _rows[i];
            if (row.edit <= 0f)
            {
                continue;
            }
            if (Mathf.Abs(row.edit - row.saved) < 0.0001f)
            {
                continue;
            }
            GameObject contents = PrefabUtility.LoadPrefabContents(row.path);
            Vector3 s = contents.transform.localScale;
            // 가로세로 비율 유지 (x 기준 배율로 세 축 모두)
            float ratio = row.edit / row.saved;
            contents.transform.localScale = s * ratio;
            PrefabUtility.SaveAsPrefabAsset(contents, row.path);
            PrefabUtility.UnloadPrefabContents(contents);
            msg += "\n- " + row.name + " " + row.saved.ToString("0.###") + " 에서 " + row.edit.ToString("0.###");
            count++;
        }
        AssetDatabase.SaveAssets();
        Reload();
        if (count == 0)
        {
            msg += ": 바뀐 것 없음";
        }
        Debug.Log(msg);
    }
}
