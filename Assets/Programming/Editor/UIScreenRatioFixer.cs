/*
 * UIScreenRatioFixer.cs
 * 메뉴 Yggdrasil/UI 화면 비율 맞추기 (지금 씬), Yggdrasil/UI 화면 비율 맞추기 (모든 게임 씬)
 * 화면 비율이나 해상도(QHD, WXGA 등)가 바뀌면 UI 위치가 크게 어긋나거나 안 보이던 문제 수정
 *  - 맨 위 캔버스(Root Canvas)의 Canvas Scaler 를 화면 크기에 맞춰 늘고 줄게 설정
 *    Scale With Screen Size, 기준 1920 x 1080, 가로/세로 반반(0.5) 맞춤
 *  - 1920 x 1080 크기로 왼쪽 아래에 고정돼 있던 기준 캔버스(HUD_Canvas, Canvas, Inventory_Canvas 등)를
 *    화면 전체에 꽉 차게(stretch, 여백 0) 바꾼다
 *  - 그 안의 각 UI 는 건드리지 않는다
 * 실행 후 Game 창 해상도를 바꿔 보며 확인, Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class UIScreenRatioFixer
{
    private const string UNDO_NAME = "UI 화면 비율 맞추기";
    private static readonly Vector2 REFERENCE = new Vector2(1920f, 1080f);
    private const float MATCH = 0.5f;          // 0 이면 가로 기준, 1 이면 세로 기준, 0.5 는 반반
    private const float SIZE_TOLERANCE = 2f;    // 1920 x 1080 으로 볼 오차

    // 바꿀 게임 씬 (Title 은 정건희가 이미 맞춰서 제외)
    private static readonly string[] GAME_SCENES = { "Town", "Floor_1", "Floor_2", "Floor_3", "Ending" };

    [MenuItem("Yggdrasil/UI 화면 비율 맞추기 (지금 씬)")]
    private static void FixCurrent()
    {
        Scene scene = SceneManager.GetActiveScene();
        List<string> report = new List<string>();
        FixScene(scene, report);
        EditorSceneManager.MarkSceneDirty(scene);
        Print(scene.name, report);
    }

    [MenuItem("Yggdrasil/UI 화면 비율 맞추기 (모든 게임 씬)")]
    private static void FixAll()
    {
        bool ok = EditorUtility.DisplayDialog(UNDO_NAME,
            "Town, Floor_1~3, Ending 씬을 차례로 열어 UI 기준 캔버스를 고치고 저장합니다.\n\n시작 전에 커밋해 두는 걸 추천합니다.\n진행할까요?",
            "진행", "취소");
        if (ok == false)
        {
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Scene", new string[] { "Assets/Scenes" });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (System.Array.IndexOf(GAME_SCENES, name) < 0)
            {
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            List<string> report = new List<string>();
            FixScene(scene, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Print(name, report);
        }
    }

    // 씬 하나 고치기
    private static void FixScene(Scene scene, List<string> report)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Canvas[] canvases = roots[i].GetComponentsInChildren<Canvas>(true);
            for (int c = 0; c < canvases.Length; c++)
            {
                Canvas canvas = canvases[c];
                if (IsRoot(canvas) == false || canvas.renderMode == RenderMode.WorldSpace)
                {
                    continue;
                }
                FixScaler(canvas, report);
                StretchContainers(canvas.transform as RectTransform, report);
            }
        }
    }

    // 꺼진 오브젝트 안에서도 맨 위 캔버스인지 (부모 쪽에 다른 캔버스가 없음)
    private static bool IsRoot(Canvas canvas)
    {
        Transform cur = canvas.transform.parent;
        while (cur != null)
        {
            if (cur.GetComponent<Canvas>() != null)
            {
                return false;
            }
            cur = cur.parent;
        }
        return true;
    }

    // 맨 위 캔버스의 Canvas Scaler 를 화면 크기에 맞춰 늘고 줄게
    private static void FixScaler(Canvas canvas, List<string> report)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
        }
        Undo.RecordObject(scaler, UNDO_NAME);
        string before = scaler.uiScaleMode.ToString();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = REFERENCE;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = MATCH;
        EditorUtility.SetDirty(scaler);
        report.Add("Scaler: " + Path(canvas.transform) + " (" + before + " 에서 화면 크기 맞춤으로)");
    }

    // 1920 x 1080 고정 크기 기준 캔버스를 화면 전체로 (안쪽으로 이어진 것도 같은 조건이면)
    private static void StretchContainers(RectTransform parent, List<string> report)
    {
        if (parent == null)
        {
            return;
        }
        for (int i = 0; i < parent.childCount; i++)
        {
            RectTransform child = parent.GetChild(i) as RectTransform;
            if (child == null)
            {
                continue;
            }
            if (IsFixedFullScreen(child) == false)
            {
                continue;
            }
            Undo.RecordObject(child, UNDO_NAME);
            child.anchorMin = Vector2.zero;
            child.anchorMax = Vector2.one;
            child.pivot = new Vector2(0.5f, 0.5f);
            child.offsetMin = Vector2.zero;
            child.offsetMax = Vector2.zero;
            child.localScale = Vector3.one;
            EditorUtility.SetDirty(child);
            report.Add("화면 전체로: " + Path(child));

            // 그 안에 또 고정 크기 기준 캔버스가 있으면 같이
            StretchContainers(child, report);
        }
    }

    // 한 점에 고정(stretch 아님)이고 크기가 1920 x 1080 인지
    private static bool IsFixedFullScreen(RectTransform rt)
    {
        if (rt.anchorMin != rt.anchorMax)
        {
            return false;
        }
        Vector2 size = rt.sizeDelta;
        if (Mathf.Abs(size.x - REFERENCE.x) > SIZE_TOLERANCE)
        {
            return false;
        }
        if (Mathf.Abs(size.y - REFERENCE.y) > SIZE_TOLERANCE)
        {
            return false;
        }
        return true;
    }

    private static void Print(string sceneName, List<string> report)
    {
        string msg = "[UI 비율] " + sceneName + " 완료";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        Debug.Log(msg);
    }

    private static string Path(Transform t)
    {
        string p = t.name;
        Transform cur = t.parent;
        while (cur != null)
        {
            p = cur.name + "/" + p;
            cur = cur.parent;
        }
        return p;
    }
}
