/*
 * StemRangeWidener.cs
 * 메뉴 Yggdrasil/줄기 상호작용 범위 넓히기
 * 지금 열린 씬의 줄기(StemConnector) 트리거 구(SphereCollider) 반지름을 TARGET_RADIUS 로 키운다
 * 1층 줄기는 반지름 1.6 이라, 수정 기둥이 커서 옆에 서도 범위에 못 들어가는 경우가 있었음
 * 이미 더 크면 건드리지 않는다. 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (줄기 코드는 정건희, 씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StemRangeWidener
{
    private const float TARGET_RADIUS = 4f;   // StemConnector 의 interactRange 기본값과 같음

    [MenuItem("Yggdrasil/줄기 상호작용 범위 넓히기")]
    private static void Widen()
    {
        StemConnector[] stems = Object.FindObjectsByType<StemConnector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<string> report = new List<string>();
        int changed = 0;

        for (int i = 0; i < stems.Length; i++)
        {
            SphereCollider sphere = stems[i].GetComponent<SphereCollider>();
            if (sphere == null)
            {
                report.Add(stems[i].name + ": 구 범위 아님 (그대로)");
                continue;
            }
            if (sphere.radius >= TARGET_RADIUS)
            {
                report.Add(stems[i].name + ": 이미 " + sphere.radius.ToString("0.#"));
                continue;
            }

            Undo.RecordObject(sphere, "줄기 범위 넓히기");
            report.Add(stems[i].name + ": " + sphere.radius.ToString("0.#") + " 에서 " + TARGET_RADIUS.ToString("0.#"));
            sphere.radius = TARGET_RADIUS;
            sphere.isTrigger = true;
            EditorUtility.SetDirty(sphere);
            changed = changed + 1;
        }

        if (changed > 0)
        {
            EditorSceneManager.MarkAllScenesDirty();
        }

        string message = stems.Length == 0 ? "열린 씬에 줄기가 없어요." : string.Join("\n", report);
        message = message + "\n\nCtrl+S 로 저장해줘";
        EditorUtility.DisplayDialog("줄기 상호작용 범위 넓히기", message, "확인");
    }
}
