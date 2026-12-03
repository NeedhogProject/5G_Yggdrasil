/*
 * VillageHouseColliderFixer.cs
 * 메뉴 Yggdrasil/새 집 콜라이더 모양대로 바꾸기
 * 마을 교체 때 새 집에 붙인 통째 박스 콜라이더는 모델 전체 범위라서 집보다 커지고,
 * 집 옆 길까지 보이지 않는 벽이 되어 길을 막았다
 *  - Map 아래 새 집(HOUSE_*_q, P_HOUSE_2_q, village_*)의 루트 박스 콜라이더(트리거 아닌 것)를 뗀다
 *  - 대신 메쉬가 있는 자식마다 메쉬 콜라이더를 붙여 실제 모양대로 막는다
 *  - village_* 는 길이나 바닥 조각이 섞인 묶음이라 걷기 금지(NavMeshModifier)도 뗀다
 *  - 예전 집(HOUSE_player)과 집 안(P_HOUSE_q)은 건드리지 않는다
 * 실행 후 Terrain (1) NavMeshSurface 다시 Bake, Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageHouseColliderFixer
{
    private const string UNDO_NAME = "새 집 콜라이더 교체";

    [MenuItem("Yggdrasil/새 집 콜라이더 모양대로 바꾸기")]
    private static void Fix()
    {
        GameObject map = GameObject.Find("Map");
        if (map == null)
        {
            Debug.LogError("[집콜라이더] Map 을 못 찾음 (Town 씬에서 실행)");
            return;
        }

        List<string> report = new List<string>();
        for (int i = 0; i < map.transform.childCount; i++)
        {
            Transform house = map.transform.GetChild(i);
            if (IsTarget(house.name) == false)
            {
                continue;
            }

            string line = house.name + ":";
            BoxCollider[] boxes = house.GetComponents<BoxCollider>();
            for (int b = 0; b < boxes.Length; b++)
            {
                if (boxes[b].isTrigger == true)
                {
                    continue;
                }
                line += " 박스(" + boxes[b].bounds.size.ToString("F1") + ") 뗌";
                Undo.DestroyObjectImmediate(boxes[b]);
            }

            if (house.name.StartsWith("village_") == true)
            {
                Component[] comps = house.GetComponents<Component>();
                for (int c = 0; c < comps.Length; c++)
                {
                    if (comps[c] != null && comps[c].GetType().Name == "NavMeshModifier")
                    {
                        Undo.DestroyObjectImmediate(comps[c]);
                        line += " 걷기금지 뗌";
                    }
                }
            }

            int added = 0;
            MeshFilter[] filters = house.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                if (filters[f].sharedMesh == null)
                {
                    continue;
                }
                if (filters[f].GetComponent<Collider>() != null)
                {
                    continue;
                }
                MeshCollider mc = Undo.AddComponent<MeshCollider>(filters[f].gameObject);
                mc.sharedMesh = filters[f].sharedMesh;
                added++;
            }
            line += " 메쉬 콜라이더 " + added + "개";
            report.Add(line);
        }

        EditorSceneManager.MarkSceneDirty(map.scene);
        string msg = "[집콜라이더] 완료";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: Terrain (1) 의 NavMeshSurface 에서 Bake, Ctrl+S";
        Debug.Log(msg);
    }

    // 새 마을 집인지 (예전 집, 집 안 모델 제외)
    private static bool IsTarget(string name)
    {
        if (name == "P_HOUSE_q")
        {
            return false;
        }
        if (name.StartsWith("HOUSE_") == true && name.EndsWith("_q") == true)
        {
            return true;
        }
        if (name.StartsWith("P_HOUSE_2") == true)
        {
            return true;
        }
        if (name.StartsWith("village_") == true)
        {
            return true;
        }
        return false;
    }
}
