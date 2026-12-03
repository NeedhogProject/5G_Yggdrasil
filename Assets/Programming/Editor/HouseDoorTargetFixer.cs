/*
 * HouseDoorTargetFixer.cs
 * 메뉴 Yggdrasil/집 문 도착 지점 채우기
 * 도착 지점(targetPoint)이 비어 있는 집 문(HouseDoorInteractable)에 도착 지점을 넣는다
 *  - 들어가는 문(bEntersHouse 켜짐): 집 안 시작 위치 Spawn_House
 *  - 나오는 문(bEntersHouse 꺼짐): 마을 쪽 들어가는 문 앞에 "HouseFrontPoint" 를 만들어 연결
 *    위치는 집 모델 중심에서 문 쪽으로 FRONT_DISTANCE 만큼 바깥, 길찾기 바닥(NavMesh) 위로 맞춤
 *  - 이미 연결된 문은 건드리지 않는다
 * 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정, HouseDoorInteractable 코드는 그대로)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class HouseDoorTargetFixer
{
    private const string UNDO_NAME = "집 문 도착 지점 채우기";
    private const string FRONT_NAME = "HouseFrontPoint";
    private const float FRONT_DISTANCE = 1.8f;   // 문에서 바깥으로 떨어진 거리 (미터)

    [MenuItem("Yggdrasil/집 문 도착 지점 채우기")]
    private static void Fix()
    {
        HouseDoorInteractable[] doors = Object.FindObjectsByType<HouseDoorInteractable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (doors.Length == 0)
        {
            Debug.LogWarning("[문도착] 켜진 집 문이 없음 (Town 씬에서 실행)");
            return;
        }

        // 마을 쪽 들어가는 문 찾기
        HouseDoorInteractable townDoor = null;
        for (int i = 0; i < doors.Length; i++)
        {
            SerializedObject so = new SerializedObject(doors[i]);
            if (so.FindProperty("bEntersHouse").boolValue == true)
            {
                townDoor = doors[i];
                break;
            }
        }

        List<string> report = new List<string>();
        for (int i = 0; i < doors.Length; i++)
        {
            SerializedObject so = new SerializedObject(doors[i]);
            SerializedProperty target = so.FindProperty("targetPoint");
            bool enters = so.FindProperty("bEntersHouse").boolValue;
            if (target.objectReferenceValue != null)
            {
                report.Add(doors[i].name + ": 이미 연결됨 (" + target.objectReferenceValue.name + ")");
                continue;
            }

            Transform point = null;
            if (enters == true)
            {
                GameObject spawn = GameObject.Find("Spawn_House");
                if (spawn != null)
                {
                    point = spawn.transform;
                }
            }
            else if (townDoor != null)
            {
                point = GetOrMakeFrontPoint(townDoor.transform);
            }

            if (point == null)
            {
                report.Add(doors[i].name + ": 넣을 지점을 못 찾음");
                continue;
            }
            target.objectReferenceValue = point;
            so.ApplyModifiedProperties();
            report.Add(doors[i].name + ": " + (enters == true ? "들어가는 문" : "나오는 문") + ", 도착 지점 = " + point.name + " " + point.position.ToString("F2"));
        }

        EditorSceneManager.MarkSceneDirty(doors[0].gameObject.scene);
        string msg = "[문도착] 완료";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n플레이해서 들어가기/나오기 확인 후 Ctrl+S";
        Debug.Log(msg);
    }

    // 마을 쪽 문 앞 도착 지점 (없으면 만듦)
    private static Transform GetOrMakeFrontPoint(Transform door)
    {
        GameObject exist = GameObject.Find(FRONT_NAME);
        if (exist != null)
        {
            return exist.transform;
        }

        // 집 모델 중심에서 문 쪽 방향 (높이는 무시)
        Transform house = door;
        while (house.parent != null && house.parent.name != "Map")
        {
            house = house.parent;
        }
        Vector3 houseCenter = house.position;
        Renderer[] rends = house.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                b.Encapsulate(rends[i].bounds);
            }
            houseCenter = b.center;
        }
        Vector3 doorPos = door.position;
        Collider col = door.GetComponent<Collider>();
        if (col != null)
        {
            doorPos = col.bounds.center;
        }
        Vector3 dir = doorPos - houseCenter;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = Vector3.forward;
        }
        dir.Normalize();
        Vector3 pos = doorPos + dir * FRONT_DISTANCE;

        // 길찾기 바닥 위로 맞춤
        NavMeshHit hit;
        if (NavMesh.SamplePosition(pos, out hit, 3f, NavMesh.AllAreas) == true)
        {
            pos = hit.position;
        }

        GameObject go = new GameObject(FRONT_NAME);
        Undo.RegisterCreatedObjectUndo(go, UNDO_NAME);
        MoveToScene(go, door.gameObject.scene);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        return go.transform;
    }

    private static void MoveToScene(GameObject go, UnityEngine.SceneManagement.Scene scene)
    {
        if (go.scene != scene)
        {
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        }
    }
}
