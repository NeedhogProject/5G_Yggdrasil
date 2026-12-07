/*
 * TownColliderRebuilder.cs
 * 메뉴 Yggdrasil/마을 콜라이더 다시 배치
 * 새 마을 배경으로 바꾼 뒤 콜라이더가 모델과 안 맞거나(예전 마을 값 복사), 낮은 장식 위로 올라가 허공을 걷던 문제 정리
 *  - Map 아래 장애물(집, 나무, 돌, 통, 울타리, 가로등 등)의 기존 콜라이더(트리거 아닌 것)를 모두 뗀다
 *  - 부품마다 "땅에서 무릎 높이까지" 부분만 보고 바닥 모양(밑동)을 잰다
 *    나무는 줄기, 가로등은 기둥, 집은 벽 아래쪽만 잡히고 지붕/가지처럼 위로 뻗은 부분은 무시
 *  - 그 바닥 모양으로 키 큰 상자 콜라이더를 세운다 (위에 올라설 수 없게 WALL_HEIGHT 높이)
 *  - 너무 낮거나(풀, 디딤돌) 작은 부품, 낮고 넓은 바닥판(광장, 길, 받침)은 콜라이더 없이 둔다 (지형 위를 그냥 걸음)
 *  - 바닥 폭이 6m 넘는 상자는 결과에 따로 적어 확인하기 쉽게 한다
 *  - 지형, 풀, 데칼, 파티클, 조명, 예전 집(HOUSE_player), 집 안(P_HOUSE_q, house-p) 은 건드리지 않는다
 *  - 상자는 각 장애물 아래 "AutoCollider" 묶음에 만든다. 다시 실행하면 이전 묶음을 지우고 새로 만든다
 * 실행 후 Terrain (1) NavMeshSurface Bake, 플레이로 확인, Ctrl+S. 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TownColliderRebuilder
{
    private const string UNDO_NAME = "마을 콜라이더 다시 배치";
    private const string GROUP_NAME = "AutoCollider";

    private const float SLICE_BOTTOM = 0.2f;    // 땅보다 이만큼 아래부터
    private const float SLICE_TOP = 1.2f;       // 땅보다 이만큼 위까지만 본다 (무릎~허리 높이)
    private const float MIN_HEIGHT = 0.35f;     // 이보다 낮은 부품은 밟고 지나가도록 콜라이더 없음
    private const float MIN_SIZE = 0.12f;       // 바닥 모양이 이보다 작으면 콜라이더 없음
    private const float WALL_HEIGHT = 3f;       // 세울 상자 높이 (위에 못 올라가게)
    private const float FLAT_HEIGHT = 1.5f;     // 이보다 낮으면서
    private const float FLAT_RATIO = 0.3f;      // 높이가 바닥 폭의 이 비율보다 작으면 바닥판(광장, 길, 받침)으로 보고 콜라이더 없음
    private const float MAX_SIZE = 15f;         // 바닥 폭이 이보다 크면 지형 조각으로 보고 콜라이더 없음
    private const float BIG_SIZE = 6f;          // 이보다 큰 상자는 결과에 따로 적음 (확인용)

    // 큰 상자 목록 (확인용)
    private static List<string> s_bigBoxes = new List<string>();

    // 건드리지 않을 이름 (앞부분 일치)
    private static readonly string[] SKIP_PREFIX =
    {
        "Terrain", "GRASS", "grass", "decal", "VillageLights", "Whitish Fog", "Lava Particles",
        "HOUSE_player", "P_HOUSE_q", "house-p", "Plane.001"
    };

    [MenuItem("Yggdrasil/마을 콜라이더 다시 배치")]
    private static void Rebuild()
    {
        GameObject map = GameObject.Find("Map");
        if (map == null)
        {
            Debug.LogError("[마을콜라이더] Map 을 못 찾음 (Town 씬에서 실행)");
            return;
        }
        Terrain terrain = map.GetComponentInChildren<Terrain>();
        if (terrain == null)
        {
            Debug.LogError("[마을콜라이더] 지형(Terrain)을 못 찾음");
            return;
        }

        s_bigBoxes.Clear();
        int removed = 0;
        int boxes = 0;
        List<string> report = new List<string>();
        for (int i = 0; i < map.transform.childCount; i++)
        {
            Transform root = map.transform.GetChild(i);
            if (IsSkipped(root.name) == true)
            {
                continue;
            }
            if (root.GetComponentInChildren<MeshFilter>(true) == null)
            {
                continue;
            }

            removed += RemoveSolidColliders(root);

            Transform group = MakeGroup(root);
            int made = 0;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < filters.Length; f++)
            {
                if (filters[f].sharedMesh == null || filters[f].transform.IsChildOf(group) == true)
                {
                    continue;
                }
                if (filters[f].GetComponent<ParticleSystem>() != null)
                {
                    continue;
                }
                if (AddFootprintBox(filters[f], root, group, terrain) == true)
                {
                    made++;
                }
            }
            if (made == 0)
            {
                Undo.DestroyObjectImmediate(group.gameObject);
            }
            boxes += made;
            report.Add(root.name + ": 상자 " + made + "개");
        }

        EditorSceneManager.MarkSceneDirty(map.scene);
        string msg = "[마을콜라이더] 완료: 예전 콜라이더 " + removed + "개 뗌, 새 상자 " + boxes + "개";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        if (s_bigBoxes.Count > 0)
        {
            msg += "\n큰 상자 (길을 막으면 이것부터 확인):";
            for (int i = 0; i < s_bigBoxes.Count; i++)
            {
                msg += "\n  " + s_bigBoxes[i];
            }
        }
        msg += "\n다음: Terrain (1) NavMeshSurface Bake, 플레이로 확인 후 Ctrl+S";
        Debug.Log(msg);
    }

    private static bool IsSkipped(string name)
    {
        for (int i = 0; i < SKIP_PREFIX.Length; i++)
        {
            if (name.StartsWith(SKIP_PREFIX[i]) == true)
            {
                return true;
            }
        }
        return false;
    }

    // 트리거가 아닌 콜라이더를 모두 뗌 (이전에 만든 AutoCollider 묶음도 지움)
    private static int RemoveSolidColliders(Transform root)
    {
        int count = 0;
        Transform oldGroup = root.Find(GROUP_NAME);
        if (oldGroup != null)
        {
            Undo.DestroyObjectImmediate(oldGroup.gameObject);
        }
        Collider[] cols = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null || cols[i].isTrigger == true)
            {
                continue;
            }
            Undo.DestroyObjectImmediate(cols[i]);
            count++;
        }
        return count;
    }

    private static Transform MakeGroup(Transform root)
    {
        GameObject go = new GameObject(GROUP_NAME);
        Undo.RegisterCreatedObjectUndo(go, UNDO_NAME);
        go.transform.SetParent(root, false);
        go.layer = 0;
        return go.transform;
    }

    // 부품 하나의 밑동 모양으로 키 큰 상자를 세움 (방향은 장애물의 좌우 회전을 따름)
    private static bool AddFootprintBox(MeshFilter mf, Transform root, Transform group, Terrain terrain)
    {
        Vector3[] verts = mf.sharedMesh.vertices;
        if (verts.Length == 0)
        {
            return false;
        }

        Transform t = mf.transform;
        Vector3 partCenter = t.TransformPoint(mf.sharedMesh.bounds.center);
        float ground = terrain.SampleHeight(partCenter) + terrain.transform.position.y;

        // 부품 전체 높이 확인 (너무 낮으면 밟고 지나가게)
        float minY = float.MaxValue;
        float maxY = float.MinValue;
        for (int i = 0; i < verts.Length; i++)
        {
            float y = t.TransformPoint(verts[i]).y;
            if (y < minY)
            {
                minY = y;
            }
            if (y > maxY)
            {
                maxY = y;
            }
        }
        if (maxY - ground < MIN_HEIGHT)
        {
            return false;
        }
        if (minY > ground + SLICE_TOP)
        {
            return false;   // 공중에 떠 있는 부품 (지붕, 가지)
        }

        // 장애물의 좌우 회전 기준으로 밑동 범위 재기
        Quaternion yaw = Quaternion.Euler(0f, root.eulerAngles.y, 0f);
        Quaternion inv = Quaternion.Inverse(yaw);
        bool any = false;
        Vector2 lo = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 hi = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 w = t.TransformPoint(verts[i]);
            if (w.y < ground - SLICE_BOTTOM || w.y > ground + SLICE_TOP)
            {
                continue;
            }
            Vector3 l = inv * w;
            lo.x = Mathf.Min(lo.x, l.x);
            lo.y = Mathf.Min(lo.y, l.z);
            hi.x = Mathf.Max(hi.x, l.x);
            hi.y = Mathf.Max(hi.y, l.z);
            any = true;
        }
        if (any == false)
        {
            return false;
        }
        Vector2 size = hi - lo;
        if (size.x < MIN_SIZE && size.y < MIN_SIZE)
        {
            return false;
        }
        // 바닥판(낮고 넓은 것)이나 지형 조각은 밟고 지나가게
        float footprint = Mathf.Max(size.x, size.y);
        float partHeight = maxY - minY;
        if (partHeight < FLAT_HEIGHT && partHeight < footprint * FLAT_RATIO)
        {
            return false;
        }
        if (footprint > MAX_SIZE)
        {
            return false;
        }
        size.x = Mathf.Max(size.x, MIN_SIZE);
        size.y = Mathf.Max(size.y, MIN_SIZE);
        if (footprint > BIG_SIZE)
        {
            s_bigBoxes.Add(root.name + "/" + mf.name + " (" + size.x.ToString("0.0") + " x " + size.y.ToString("0.0") + "m)");
        }

        Vector3 centerLocal = new Vector3((lo.x + hi.x) * 0.5f, 0f, (lo.y + hi.y) * 0.5f);
        Vector3 centerWorld = yaw * centerLocal;
        centerWorld.y = ground + WALL_HEIGHT * 0.5f - SLICE_BOTTOM;

        GameObject go = new GameObject(mf.name);
        Undo.RegisterCreatedObjectUndo(go, UNDO_NAME);
        go.layer = 0;
        go.transform.SetParent(group, false);
        go.transform.position = centerWorld;
        go.transform.rotation = yaw;
        Vector3 ls = go.transform.lossyScale;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = Vector3.zero;
        box.size = new Vector3(size.x / SafeScale(ls.x), WALL_HEIGHT / SafeScale(ls.y), size.y / SafeScale(ls.z));
        return true;
    }

    private static float SafeScale(float s)
    {
        if (Mathf.Abs(s) < 0.0001f)
        {
            return 1f;
        }
        return Mathf.Abs(s);
    }
}
