/*
 * BrokenMeshNavExcluder.cs
 * 메뉴 Yggdrasil/깨진 메쉬 길찾기에서 빼기
 * 새 마을 집 모델(HOUSE_2_q, HOUSE_3_q)의 Cube.033 은 점 데이터가 깨져 있어
 * NavMesh 를 구울 때마다 "invalid vertex data" 경고가 뜬다
 *  - 지금 씬에서 점 데이터가 깨진 메쉬(점 0개, 숫자가 아닌 좌표)와 새 집의 Cube.033 을 찾는다
 *  - 찾은 오브젝트에 NavMeshModifier(Ignore From Build) 를 붙여 길찾기 굽기에서 뺀다
 *  - 같은 오브젝트의 메쉬 콜라이더도 뗀다 (깨진 메쉬는 충돌 계산도 못 함)
 * 실행 후 NavMeshSurface 다시 Bake, Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BrokenMeshNavExcluder
{
    private const string UNDO_NAME = "깨진 메쉬 길찾기에서 빼기";
    private const string KNOWN_BROKEN = "Cube.033";

    [MenuItem("Yggdrasil/깨진 메쉬 길찾기에서 빼기")]
    private static void Exclude()
    {
        System.Type modifierType = System.Type.GetType("Unity.AI.Navigation.NavMeshModifier, Unity.AI.Navigation");
        if (modifierType == null)
        {
            Debug.LogError("[깨진메쉬] NavMeshModifier 형식을 못 찾음 (AI Navigation 패키지 확인)");
            return;
        }

        List<string> report = new List<string>();
        MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter mf = filters[i];
            if (IsBroken(mf) == false)
            {
                continue;
            }

            GameObject go = mf.gameObject;
            Component mod = go.GetComponent(modifierType);
            if (mod == null)
            {
                mod = Undo.AddComponent(go, modifierType);
            }
            SerializedObject so = new SerializedObject(mod);
            SerializedProperty ignore = so.FindProperty("m_IgnoreFromBuild");
            if (ignore != null)
            {
                ignore.boolValue = true;
                so.ApplyModifiedProperties();
            }

            MeshCollider mc = go.GetComponent<MeshCollider>();
            if (mc != null)
            {
                Undo.DestroyObjectImmediate(mc);
            }
            report.Add(Path(go.transform));
        }

        if (report.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(filters[0].gameObject.scene);
        }
        string msg = "[깨진메쉬] " + report.Count + "개 길찾기에서 뺌";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: NavMeshSurface 다시 Bake, Ctrl+S";
        Debug.Log(msg);
    }

    // 점 데이터가 깨졌거나, 새 집의 Cube.033 인지
    private static bool IsBroken(MeshFilter mf)
    {
        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            return false;
        }
        if (mf.name == KNOWN_BROKEN && IsUnderNewHouse(mf.transform) == true)
        {
            return true;
        }
        if (mesh.vertexCount == 0)
        {
            return true;
        }
        Vector3[] verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            if (float.IsNaN(verts[i].x) == true || float.IsNaN(verts[i].y) == true || float.IsNaN(verts[i].z) == true)
            {
                return true;
            }
            if (float.IsInfinity(verts[i].x) == true || float.IsInfinity(verts[i].y) == true || float.IsInfinity(verts[i].z) == true)
            {
                return true;
            }
        }
        return false;
    }

    // 새 마을 집(HOUSE_*_q) 안인지
    private static bool IsUnderNewHouse(Transform t)
    {
        Transform cur = t;
        while (cur != null)
        {
            if (cur.name.StartsWith("HOUSE_") == true && cur.name.EndsWith("_q") == true)
            {
                return true;
            }
            cur = cur.parent;
        }
        return false;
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
