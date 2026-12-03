/*
 * PlayerHouseSwapper.cs
 * 메뉴 Yggdrasil/새 집 안 모델 예전 자리에 놓기
 * 새 마을의 집 안 모델(P_HOUSE_q)을 예전 집 안(house-p (1)) 자리에 놓고, 예전 집의 상호작용과 콜라이더를 전부 옮긴다
 *  - 위치, 회전, 크기를 예전 집과 똑같이 맞춤 (Spawn_House, HouseCameraPoint 는 그대로 사용)
 *  - 마을 교체 때 붙은 통째 박스 콜라이더와 걷기 금지(NavMeshModifier)를 뗀다 (안에 들어가면 갇히므로)
 *  - 예전 부품마다 같은 자리의 새 부품을 찾는다 (거리 + 크기 비교, 같은 종류 이름 우선)
 *    새 모델은 부품 위치가 조금씩 달라서, 예전 부품에서 새 부품까지 어긋난 만큼(차이)을 따라 옮긴다
 *  - 예전 집에 씬에서 붙인 컴포넌트를 전부 복사
 *    메쉬 콜라이더(벽/바닥)는 짝지은 새 부품에 직접 붙이고 모양도 새 메쉬로
 *    나머지(문, 창고, 트리거 박스, NavMeshSurface)는 "예전집_상호작용" 안 빈 오브젝트에 붙임
 *    빈 오브젝트는 예전 부품과 회전/크기가 같고, 위치는 새 부품 쪽으로 차이만큼 옮긴 자리
 *  - 예전 집에 씬에서 넣은 자식 오브젝트도 같은 자리로 옮김
 *  - 씬 전체에서 예전 집을 가리키던 칸을 바꿔 연결
 *    위치 칸(Transform, 예: 마을 문 도착 지점)은 위 빈 오브젝트로
 *    강조 칸(GameObject, 예: 문 반짝임 대상)은 같은 자리의 새 모델 부품으로
 *  - 다 옮긴 뒤 예전 집은 통째로 끈다 (지우지는 않음)
 * 실행 후 Console 결과 확인, Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

public static class PlayerHouseSwapper
{
    private const string NEW_HOUSE = "P_HOUSE_q";
    private const string OLD_HOUSE = "house-p (1)";
    private const string HOLDER_GROUP = "예전집_상호작용";
    private const float MATCH_MAX = 1.5f;   // 새 모델 부품 짝 찾기 거리 (미터)
    private const string UNDO_NAME = "집 모델 교체";

    private static Transform s_oldHouse;
    private static Transform s_newHouse;
    private static Transform s_group;
    private static Transform[] s_newParts;
    private static Dictionary<Transform, Transform> s_holders = new Dictionary<Transform, Transform>();
    private static Dictionary<Transform, Transform> s_matches = new Dictionary<Transform, Transform>();
    private static Dictionary<string, Transform> s_prevHolders = new Dictionary<string, Transform>();
    private static List<string> s_report = new List<string>();

    [MenuItem("Yggdrasil/새 집 안 모델 예전 자리에 놓기")]
    private static void Swap()
    {
        s_newHouse = FindByName(NEW_HOUSE);
        s_oldHouse = FindByName(OLD_HOUSE);
        if (s_newHouse == null || s_oldHouse == null)
        {
            Debug.LogError("[집교체] " + NEW_HOUSE + " 또는 " + OLD_HOUSE + " 를 못 찾음 (Town 씬에서 실행)");
            return;
        }
        s_holders.Clear();
        s_matches.Clear();
        s_prevHolders.Clear();
        s_report.Clear();

        // 1. 자리 맞추기
        Undo.RecordObject(s_newHouse, UNDO_NAME);
        s_newHouse.SetParent(s_oldHouse.parent, true);
        s_newHouse.position = s_oldHouse.position;
        s_newHouse.rotation = s_oldHouse.rotation;
        s_newHouse.localScale = s_oldHouse.localScale;

        // 2. 통째 박스 콜라이더와 걷기 금지 떼기 (루트에 붙은 것만)
        BoxCollider box = s_newHouse.GetComponent<BoxCollider>();
        if (box != null)
        {
            Undo.DestroyObjectImmediate(box);
            s_report.Add("새 집 통째 박스 콜라이더 뗌");
        }
        Component[] rootComps = s_newHouse.GetComponents<Component>();
        for (int i = 0; i < rootComps.Length; i++)
        {
            if (rootComps[i] != null && rootComps[i].GetType().Name == "NavMeshModifier")
            {
                Undo.DestroyObjectImmediate(rootComps[i]);
                s_report.Add("새 집 걷기 금지 표시 뗌");
            }
        }

        // 3. 묶음 오브젝트 준비 (다시 실행하면 이전 묶음은 연결을 옮긴 뒤 지움)
        Transform prevGroup = s_newHouse.Find(HOLDER_GROUP);
        if (prevGroup != null)
        {
            Undo.RecordObject(prevGroup.gameObject, UNDO_NAME);
            prevGroup.gameObject.name = HOLDER_GROUP + "_이전실행";
            for (int i = 0; i < prevGroup.childCount; i++)
            {
                s_prevHolders[prevGroup.GetChild(i).name] = prevGroup.GetChild(i);
            }
        }
        GameObject groupGo = new GameObject(HOLDER_GROUP);
        Undo.RegisterCreatedObjectUndo(groupGo, UNDO_NAME);
        s_group = groupGo.transform;
        s_group.SetParent(s_newHouse, false);
        s_group.localPosition = Vector3.zero;
        s_group.localRotation = Quaternion.identity;
        s_group.localScale = Vector3.one;
        s_newParts = s_newHouse.GetComponentsInChildren<Transform>(true);

        // 부품 짝 짓기
        Transform[] oldParts = s_oldHouse.GetComponentsInChildren<Transform>(true);
        int matched = 0;
        for (int i = 0; i < oldParts.Length; i++)
        {
            if (oldParts[i] == s_oldHouse)
            {
                continue;
            }
            Transform m = FindVisualMatch(oldParts[i]);
            if (m != null)
            {
                s_matches[oldParts[i]] = m;
                matched++;
            }
        }
        s_report.Add("부품 짝 " + matched + "개 찾음 (예전 부품 " + (oldParts.Length - 1) + "개)");

        Dictionary<Object, Object> remap = new Dictionary<Object, Object>();
        List<Component> made = new List<Component>();
        Dictionary<Component, Transform> madeFrom = new Dictionary<Component, Transform>();

        // 4. 씬에서 붙인 컴포넌트 전부 복사
        int copied = 0;
        if (PrefabUtility.IsPartOfPrefabInstance(s_oldHouse.gameObject) == true)
        {
            List<AddedComponent> added = PrefabUtility.GetAddedComponents(s_oldHouse.gameObject);
            for (int i = 0; i < added.Count; i++)
            {
                Component src = added[i].instanceComponent;
                if (src == null)
                {
                    continue;
                }
                Component c = null;
                Transform match;
                if (src is MeshCollider && s_matches.TryGetValue(src.transform, out match) == true)
                {
                    c = CopyTo(src, match.gameObject);
                    MeshCollider mc = c as MeshCollider;
                    MeshFilter mf = match.GetComponent<MeshFilter>();
                    if (mc != null && mf != null && mf.sharedMesh != null)
                    {
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
                else
                {
                    Transform holder = GetHolder(src.transform);
                    c = CopyTo(src, holder.gameObject);
                }
                if (c == null)
                {
                    s_report.Add("복사 실패: " + src.transform.name + " 의 " + src.GetType().Name);
                    continue;
                }
                remap[src] = c;
                made.Add(c);
                madeFrom[c] = src.transform;
                copied++;
                s_report.Add("옮김: " + src.transform.name + " 의 " + src.GetType().Name + " 에서 " + c.gameObject.name + " (차이 " + Delta(src.transform).magnitude.ToString("0.00") + "m)");
            }

            // 씬에서 넣은 자식 오브젝트는 같은 자리로
            List<AddedGameObject> addedGos = PrefabUtility.GetAddedGameObjects(s_oldHouse.gameObject);
            for (int i = 0; i < addedGos.Count; i++)
            {
                GameObject go = addedGos[i].instanceGameObject;
                if (go == null)
                {
                    continue;
                }
                Transform parent = GetHolder(go.transform.parent);
                Undo.SetTransformParent(go.transform, parent, UNDO_NAME);
                s_report.Add("자식 오브젝트 옮김: " + go.name);
            }
        }

        // 5. 씬 전체 연결 바꾸기
        int relinked = Relink(remap);

        // 이전 실행 묶음 지우기 (연결은 위에서 옮김)
        if (prevGroup != null)
        {
            Undo.DestroyObjectImmediate(prevGroup.gameObject);
        }

        // 6. 강조 목록이 비어 있던 상호작용은 새 모델 부품을 강조 대상으로
        for (int i = 0; i < made.Count; i++)
        {
            FillEmptyHighlight(made[i], madeFrom[made[i]]);
        }

        // 7. 예전 집 끄기
        Undo.RecordObject(s_oldHouse.gameObject, UNDO_NAME);
        s_oldHouse.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(s_newHouse.gameObject.scene);
        Selection.activeGameObject = s_group.gameObject;
        EditorGUIUtility.PingObject(s_group.gameObject);

        string msg = "[집교체] 완료: 컴포넌트 " + copied + "개 옮김, 연결 " + relinked + "칸 바꿈, 예전 집 끔";
        for (int i = 0; i < s_report.Count; i++)
        {
            msg += "\n- " + s_report[i];
        }
        msg += "\n플레이해서 들어가기/나가기, 창고, 벽 확인 후 Ctrl+S";
        Debug.Log(msg);
    }

    // 지금 씬에서 이름으로 찾기 (꺼진 것 포함)
    private static Transform FindByName(string name)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name)
            {
                return all[i];
            }
        }
        return null;
    }

    // 예전 부품과 똑같은 위치/회전/크기의 빈 오브젝트 (없으면 만듦)
    private static Transform GetHolder(Transform old)
    {
        if (old == s_oldHouse)
        {
            return s_newHouse;
        }
        Transform holder;
        if (s_holders.TryGetValue(old, out holder) == true)
        {
            return holder;
        }
        GameObject go = new GameObject(old.name);
        Undo.RegisterCreatedObjectUndo(go, UNDO_NAME);
        go.layer = old.gameObject.layer;
        holder = go.transform;
        holder.SetParent(s_group, false);
        holder.localPosition = s_oldHouse.InverseTransformPoint(old.position + Delta(old));
        holder.localRotation = Quaternion.Inverse(s_oldHouse.rotation) * old.rotation;
        Vector3 rootScale = s_oldHouse.lossyScale;
        Vector3 partScale = old.lossyScale;
        holder.localScale = new Vector3(SafeDiv(partScale.x, rootScale.x), SafeDiv(partScale.y, rootScale.y), SafeDiv(partScale.z, rootScale.z));
        s_holders[old] = holder;
        return holder;
    }

    // 예전 부품에서 짝지은 새 부품까지 어긋난 거리 (짝 없으면 0)
    private static Vector3 Delta(Transform old)
    {
        Transform m;
        if (s_matches.TryGetValue(old, out m) == true)
        {
            return Center(m) - Center(old);
        }
        return Vector3.zero;
    }

    // 부품 월드 크기 (메쉬 기준)
    private static Vector3 WorldSize(Transform t)
    {
        MeshFilter mf = t.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
        {
            return Vector3.zero;
        }
        Vector3 s = t.TransformVector(mf.sharedMesh.bounds.size);
        return new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }

    private static float SafeDiv(float a, float b)
    {
        if (Mathf.Abs(b) < 0.000001f)
        {
            return a;
        }
        return a / b;
    }

    // 부품 중심 (메쉬가 있으면 메쉬 중심, 없으면 위치)
    private static Vector3 Center(Transform t)
    {
        MeshFilter mf = t.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            return t.TransformPoint(mf.sharedMesh.bounds.center);
        }
        return t.position;
    }

    // 이름 앞부분 (Plane.082 에서 Plane)
    private static string Prefix(string name)
    {
        int dot = name.IndexOf('.');
        if (dot < 0)
        {
            return name;
        }
        return name.Substring(0, dot);
    }

    // 같은 자리의 새 모델 부품 (렌더러 있는 것, 같은 종류 이름 우선)
    private static Transform FindVisualMatch(Transform old)
    {
        Transform cached;
        if (s_matches.TryGetValue(old, out cached) == true)
        {
            return cached;
        }
        Vector3 c = Center(old);
        Vector3 oldSize = WorldSize(old);
        string prefix = Prefix(old.name);
        Transform best = null;
        float bestDist = float.MaxValue;
        Transform bestAny = null;
        float bestAnyDist = float.MaxValue;
        for (int i = 0; i < s_newParts.Length; i++)
        {
            Transform t = s_newParts[i];
            if (t == s_newHouse || t.IsChildOf(s_group) == true)
            {
                continue;
            }
            if (t.GetComponent<MeshFilter>() == null)
            {
                continue;
            }
            // 새 집 안에 예전 모델(house-p)이 같이 들어 있으면 그건 짝 후보에서 뺀다
            if (IsUnderOldModelCopy(t) == true)
            {
                continue;
            }
            float d = Vector3.Distance(c, Center(t)) + Vector3.Distance(oldSize, WorldSize(t));
            if (Prefix(t.name) == prefix && d < bestDist)
            {
                bestDist = d;
                best = t;
            }
            if (d < bestAnyDist)
            {
                bestAnyDist = d;
                bestAny = t;
            }
        }
        if (best != null && bestDist <= MATCH_MAX)
        {
            return best;
        }
        if (bestAny != null && bestAnyDist <= MATCH_MAX)
        {
            return bestAny;
        }
        return null;
    }

    // 컴포넌트 복사 (메쉬 콜라이더는 예전 메쉬 그대로)
    private static Component CopyTo(Component src, GameObject target)
    {
        if (ComponentUtility.CopyComponent(src) == false)
        {
            return null;
        }
        Component exist = target.GetComponent(src.GetType());
        if (exist != null)
        {
            ComponentUtility.PasteComponentValues(exist);
            return exist;
        }
        if (ComponentUtility.PasteComponentAsNew(target) == false)
        {
            return null;
        }
        Component[] list = target.GetComponents(src.GetType());
        if (list.Length == 0)
        {
            return null;
        }
        return list[list.Length - 1];
    }

    // 씬의 모든 스크립트에서 예전 집을 가리키던 칸 바꾸기
    private static int Relink(Dictionary<Object, Object> remap)
    {
        int count = 0;
        MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null)
            {
                continue;
            }
            // 예전 집 안 스크립트는 끌 것이라 건드리지 않음
            if (all[i].transform.IsChildOf(s_oldHouse) == true)
            {
                continue;
            }
            if (IsInPrevGroup(all[i].transform) == true)
            {
                continue;
            }
            SerializedObject so = new SerializedObject(all[i]);
            SerializedProperty prop = so.GetIterator();
            bool changed = false;
            while (prop.Next(true) == true)
            {
                if (prop.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }
                // 컴포넌트 자체 정보 칸은 건드리지 않음
                if (prop.propertyPath.StartsWith("m_") == true)
                {
                    continue;
                }
                Object val = prop.objectReferenceValue;
                if (val == null)
                {
                    continue;
                }
                Object to = MapReference(val, remap);
                if (to == null)
                {
                    continue;
                }
                prop.objectReferenceValue = to;
                changed = true;
                count++;
                s_report.Add("연결 바꿈: " + all[i].gameObject.name + " 의 " + prop.displayName + " = " + to.name);
            }
            if (changed == true)
            {
                so.ApplyModifiedProperties();
            }
        }
        return count;
    }

    // 예전 집 대상이면 바꿀 대상, 아니면 null
    private static Object MapReference(Object val, Dictionary<Object, Object> remap)
    {
        Object to;
        if (remap.TryGetValue(val, out to) == true)
        {
            return to;
        }

        // 이전 실행에서 만든 빈 오브젝트를 가리키면 같은 이름의 예전 부품으로 보고 다시 연결
        Object prev = PrevToOld(val);
        if (prev != null)
        {
            val = prev;
            if (remap.TryGetValue(val, out to) == true)
            {
                return to;
            }
        }

        Transform tr = val as Transform;
        if (tr != null && tr.IsChildOf(s_oldHouse) == true)
        {
            return GetHolder(tr);
        }

        GameObject go = val as GameObject;
        if (go != null && go.transform.IsChildOf(s_oldHouse) == true)
        {
            Transform visual = FindVisualMatch(go.transform);
            if (visual != null)
            {
                return visual.gameObject;
            }
            s_report.Add("새 모델에서 같은 자리 부품 없음: " + go.name + " (빈 오브젝트로 연결)");
            return GetHolder(go.transform).gameObject;
        }

        Component comp = val as Component;
        if (comp != null && comp.transform.IsChildOf(s_oldHouse) == true)
        {
            s_report.Add("옮기지 않은 컴포넌트를 가리킴, 그대로 둠: " + comp.name + " 의 " + comp.GetType().Name);
        }
        return null;
    }

    // 강조 목록이 비어 있으면 예전엔 자기 모델이 반짝였으므로, 같은 자리 새 부품을 넣어 준다
    private static void FillEmptyHighlight(Component c, Transform oldPart)
    {
        MonoBehaviour mb = c as MonoBehaviour;
        if (mb == null)
        {
            return;
        }
        SerializedObject so = new SerializedObject(mb);
        SerializedProperty list = so.FindProperty("highlightObjects");
        if (list == null || list.isArray == false || list.arraySize > 0)
        {
            return;
        }
        if (oldPart.GetComponent<Renderer>() == null)
        {
            return;
        }
        Transform visual = FindVisualMatch(oldPart);
        if (visual == null)
        {
            return;
        }
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = visual.gameObject;
        so.ApplyModifiedProperties();
        s_report.Add("강조 대상 채움: " + mb.GetType().Name + " = " + visual.name);
    }

    private static bool IsInPrevGroup(Transform t)
    {
        foreach (KeyValuePair<string, Transform> pair in s_prevHolders)
        {
            if (pair.Value != null && t.IsChildOf(pair.Value) == true)
            {
                return true;
            }
        }
        return false;
    }

    // 이전 실행 빈 오브젝트(또는 그 컴포넌트)를 예전 집 부품(또는 그 컴포넌트)으로 바꿈
    private static Object PrevToOld(Object val)
    {
        Transform t = null;
        Component comp = val as Component;
        GameObject go = val as GameObject;
        if (comp != null)
        {
            t = comp.transform;
        }
        else if (go != null)
        {
            t = go.transform;
        }
        if (t == null || IsInPrevGroup(t) == false)
        {
            return null;
        }
        Transform[] olds = s_oldHouse.GetComponentsInChildren<Transform>(true);
        Transform old = null;
        for (int i = 0; i < olds.Length; i++)
        {
            if (olds[i].name == t.name)
            {
                old = olds[i];
                break;
            }
        }
        if (old == null)
        {
            return null;
        }
        if (go != null)
        {
            return old.gameObject;
        }
        if (comp is Transform)
        {
            return old;
        }
        return old.GetComponent(comp.GetType());
    }

    // 새 집 아래 예전 모델 복사본(house-p 로 시작하는 오브젝트) 안인지
    private static bool IsUnderOldModelCopy(Transform t)
    {
        Transform cur = t;
        while (cur != null && cur != s_newHouse)
        {
            if (cur.name.StartsWith("house-p") == true)
            {
                return true;
            }
            cur = cur.parent;
        }
        return false;
    }
}
