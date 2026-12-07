/*
 * FloorMapScaler.cs
 * 메뉴 Yggdrasil/층 맵 크기 조절 (창)
 * 2층 맵이 플레이어에 비해 너무 커서 맵 전체를 줄이는 도구 (다른 층에도 쓸 수 있음)
 *  - 기준점(던전 시작 위치 Spawn_DungeonStart)을 중심으로 Map 을 배율만큼 줄이거나 키운다
 *  - 줄기(Stem 아래 각 줄기), 스폰 포인트(SpawnPoint 아래 각 포인트), 포탈 등 게임 오브젝트 위치도 같은 비율로 옮긴다
 *    (오브젝트 자체 크기는 그대로, 자리만 옮김)
 *  - 플레이어, 매니저류, UI 는 건드리지 않는다
 * 실행 후 길찾기(NavMesh) 다시 굽기, 플레이로 확인, Ctrl+S. 되돌리려면 Ctrl+Z (여러 번 실행하면 배율이 곱해짐)
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FloorMapScaler : EditorWindow
{
    private const string UNDO_NAME = "층 맵 크기 조절";
    private float _fScale = 0.6f;

    // 옮기지 않을 루트 이름 (앞부분 일치)
    private static readonly string[] SKIP_ROOTS =
    {
        "Map", "Canvas", "Player", "GameCore", "DungeonCore", "StemManager", "InteractionHintManager",
        "NavMeshBaker", "EventSystem", "Directional Light", "Global Volume", "Main Camera"
    };

    // 자식 하나하나를 옮길 루트 (루트 크기가 들어 있어 자식 기준으로 옮김)
    private static readonly string[] MOVE_CHILDREN_ROOTS = { "SpawnPoint", "Stem" };

    [MenuItem("Yggdrasil/층 맵 크기 조절 (창)")]
    private static void Open()
    {
        FloorMapScaler win = GetWindow<FloorMapScaler>("층 맵 크기 조절");
        win.minSize = new Vector2(320f, 150f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("지금 씬: " + SceneManager.GetActiveScene().name);
        _fScale = EditorGUILayout.Slider("배율", _fScale, 0.2f, 2f);
        EditorGUILayout.HelpBox("1 보다 작으면 줄어들고, 크면 커집니다. 기준점은 Spawn_DungeonStart 입니다.\n다시 누르면 지금 크기에서 또 곱해집니다. 마음에 안 들면 Ctrl+Z.", MessageType.Info);
        if (GUILayout.Button("적용") == true)
        {
            Apply(_fScale);
        }
    }

    private static void Apply(float factor)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject map = FindRoot(scene, "Map");
        GameObject start = FindRoot(scene, "Spawn_DungeonStart");
        if (map == null)
        {
            Debug.LogError("[맵크기] Map 을 못 찾음");
            return;
        }
        Vector3 pivot = start != null ? start.transform.position : map.transform.position;

        List<string> report = new List<string>();

        // 1. Map 크기와 위치
        Undo.RecordObject(map.transform, UNDO_NAME);
        map.transform.position = pivot + (map.transform.position - pivot) * factor;
        map.transform.localScale = map.transform.localScale * factor;
        report.Add("Map x" + factor.ToString("0.00"));

        // 2. 게임 오브젝트 자리 옮기기
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == map || go == start || IsSkipped(go.name) == true)
            {
                continue;
            }
            if (System.Array.IndexOf(MOVE_CHILDREN_ROOTS, go.name) >= 0)
            {
                for (int c = 0; c < go.transform.childCount; c++)
                {
                    MoveAbout(go.transform.GetChild(c), pivot, factor);
                }
                report.Add(go.name + " 자식 " + go.transform.childCount + "개 옮김");
                continue;
            }
            MoveAbout(go.transform, pivot, factor);
            report.Add(go.name + " 옮김");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        string msg = "[맵크기] 완료 (기준점 " + pivot.ToString("F1") + ")";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: 길찾기(NavMesh) 다시 굽기, 플레이로 확인 후 Ctrl+S";
        Debug.Log(msg);
    }

    private static void MoveAbout(Transform t, Vector3 pivot, float factor)
    {
        Undo.RecordObject(t, UNDO_NAME);
        t.position = pivot + (t.position - pivot) * factor;
    }

    private static bool IsSkipped(string name)
    {
        for (int i = 0; i < SKIP_ROOTS.Length; i++)
        {
            if (name.StartsWith(SKIP_ROOTS[i]) == true)
            {
                return true;
            }
        }
        return false;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }
        return null;
    }
}
