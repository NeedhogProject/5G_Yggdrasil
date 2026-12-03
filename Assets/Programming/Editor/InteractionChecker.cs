/*
 * InteractionChecker.cs
 * 메뉴 Yggdrasil/상호작용 점검
 * 지금 씬의 집 문(HouseDoorInteractable)과 창고(StorageInteractable)가 제대로 동작할 상태인지 Console 에 적는다
 *  - 켜져 있는지, 위치, 트리거 콜라이더 상태와 실제 크기, 레이어, 강조 대상, 도착 지점
 *  - 플레이 중에 누르면 플레이어와의 거리도 적는다
 * 씬은 바꾸지 않는다
 * 담당: 김보민
 */

using UnityEditor;
using UnityEngine;

public static class InteractionChecker
{
    [MenuItem("Yggdrasil/상호작용 점검")]
    private static void Check()
    {
        GameObject player = null;
        if (Application.isPlaying == true)
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }

        string msg = "[상호작용 점검]";
        HouseDoorInteractable[] doors = Object.FindObjectsByType<HouseDoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < doors.Length; i++)
        {
            msg += "\n" + Describe(doors[i], player);
        }
        StorageInteractable[] storages = Object.FindObjectsByType<StorageInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < storages.Length; i++)
        {
            msg += "\n" + Describe(storages[i], player);
        }
        if (player != null)
        {
            Collider pc = player.GetComponent<Collider>();
            Rigidbody rb = player.GetComponent<Rigidbody>();
            msg += "\n플레이어: 위치 " + player.transform.position.ToString("F2") + ", 레이어 " + LayerMask.LayerToName(player.layer) + ", 콜라이더 " + (pc != null) + ", 리지드바디 " + (rb != null);
        }
        Debug.Log(msg);
    }

    private static string Describe(MonoBehaviour mb, GameObject player)
    {
        string s = "- " + mb.GetType().Name + " @ " + Path(mb.transform);
        s += "\n    켜짐 " + mb.gameObject.activeInHierarchy + "/" + mb.enabled + ", 위치 " + mb.transform.position.ToString("F2") + ", 레이어 " + LayerMask.LayerToName(mb.gameObject.layer);

        Collider col = mb.GetComponent<Collider>();
        if (col == null)
        {
            s += "\n    콜라이더 없음";
        }
        else
        {
            s += "\n    콜라이더 " + col.GetType().Name + " 켜짐 " + col.enabled + " 트리거 " + col.isTrigger + " 월드 중심 " + col.bounds.center.ToString("F2") + " 크기 " + col.bounds.size.ToString("F2");
        }

        SerializedObject so = new SerializedObject(mb);
        SerializedProperty list = so.FindProperty("highlightObjects");
        if (list != null && list.isArray == true)
        {
            s += "\n    강조 대상 " + list.arraySize + "개:";
            for (int i = 0; i < list.arraySize; i++)
            {
                Object o = list.GetArrayElementAtIndex(i).objectReferenceValue;
                GameObject go = o as GameObject;
                if (go == null)
                {
                    s += " (빈칸)";
                }
                else
                {
                    s += " " + Path(go.transform) + (go.activeInHierarchy == true ? "" : "(꺼짐)");
                }
            }
        }
        SerializedProperty target = so.FindProperty("targetPoint");
        if (target != null)
        {
            Transform t = target.objectReferenceValue as Transform;
            if (t == null)
            {
                s += "\n    도착 지점 비어 있음";
            }
            else
            {
                s += "\n    도착 지점 " + Path(t) + " " + t.position.ToString("F2");
            }
        }
        SerializedProperty range = so.FindProperty("interactRange");
        if (range != null)
        {
            s += "\n    범위 " + range.floatValue.ToString("0.0");
        }
        if (player != null)
        {
            s += "\n    플레이어까지 " + Vector3.Distance(player.transform.position, mb.transform.position).ToString("0.00") + "m";
        }
        return s;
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
