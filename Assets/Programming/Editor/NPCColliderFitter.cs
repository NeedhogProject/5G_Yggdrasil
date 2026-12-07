/*
 * NPCColliderFitter.cs
 * 메뉴 Yggdrasil/NPC 콜라이더 모델에 맞추기
 * NPC 모델을 옮기거나 바꾼 뒤 콜라이더가 모델과 떨어져 있어 플레이어가 NPC 를 뚫고 지나가던 문제 수정 (학자 등)
 *  - NPC 아래 각 NPC 의 막는 콜라이더(Capsule)를 모델 위치/크기에 맞춘다 (없으면 만든다)
 *  - 대화 범위(Sphere 트리거)도 모델 가운데로 옮긴다 (반지름은 그대로)
 * 메뉴 Yggdrasil/학자 크기 다른 NPC 에 맞추기
 *  - 학자 모델 키를 다른 NPC 모델 키의 가운데 값에 맞춰 줄이거나 키우고, 발이 땅에 그대로 닿게 높이를 맞춘다
 *  - 끝나면 NPC 콜라이더도 다시 맞춘다
 * 실행 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NPCColliderFitter
{
    private const string UNDO_NAME = "NPC 콜라이더 맞추기";
    private const float MAX_RADIUS = 0.6f;   // 막는 원통 최대 반지름
    private const float MIN_RADIUS = 0.3f;

    [MenuItem("Yggdrasil/학자 크기 다른 NPC 에 맞추기")]
    private static void FitScholarSize()
    {
        GameObject npcRoot = GameObject.Find("NPC");
        if (npcRoot == null)
        {
            Debug.LogError("[학자크기] NPC 오브젝트를 못 찾음 (Town 씬에서 실행)");
            return;
        }

        Transform scholar = null;
        System.Collections.Generic.List<float> heights = new System.Collections.Generic.List<float>();
        for (int i = 0; i < npcRoot.transform.childCount; i++)
        {
            Transform npc = npcRoot.transform.GetChild(i);
            if (npc.name.Contains("Scholar") == true)
            {
                scholar = npc;
                continue;
            }
            Bounds b;
            if (TryGetBounds(npc, out b) == true)
            {
                heights.Add(b.size.y);
            }
        }
        if (scholar == null || heights.Count == 0)
        {
            Debug.LogError("[학자크기] 학자 또는 비교할 NPC 를 못 찾음");
            return;
        }
        heights.Sort();
        float target = heights[heights.Count / 2];

        // 학자 모델 (렌더러가 들어 있는 첫 자식)
        Transform model = null;
        for (int i = 0; i < scholar.childCount; i++)
        {
            if (scholar.GetChild(i).GetComponentInChildren<Renderer>(true) != null)
            {
                model = scholar.GetChild(i);
                break;
            }
        }
        Bounds before;
        if (model == null || TryGetBounds(model, out before) == false || before.size.y < 0.01f)
        {
            Debug.LogError("[학자크기] 학자 모델을 못 찾음");
            return;
        }

        float factor = target / before.size.y;
        Undo.RecordObject(model, UNDO_NAME);
        model.localScale = model.localScale * factor;
        Bounds after;
        TryGetBounds(model, out after);
        model.position += new Vector3(0f, before.min.y - after.min.y, 0f);

        Debug.Log("[학자크기] 학자 키 " + before.size.y.ToString("0.00") + "m 에서 " + target.ToString("0.00") + "m 로 (x" + factor.ToString("0.00") + ")");
        Fit();
    }

    private static bool TryGetBounds(Transform t, out Bounds b)
    {
        Renderer[] rends = t.GetComponentsInChildren<Renderer>(true);
        b = new Bounds(t.position, Vector3.zero);
        if (rends.Length == 0)
        {
            return false;
        }
        b = rends[0].bounds;
        for (int r = 1; r < rends.Length; r++)
        {
            b.Encapsulate(rends[r].bounds);
        }
        return true;
    }

    [MenuItem("Yggdrasil/NPC 콜라이더 모델에 맞추기")]
    private static void Fit()
    {
        GameObject npcRoot = GameObject.Find("NPC");
        if (npcRoot == null)
        {
            Debug.LogError("[NPC콜라이더] NPC 오브젝트를 못 찾음 (Town 씬에서 실행)");
            return;
        }

        string msg = "[NPC콜라이더] 완료";
        for (int i = 0; i < npcRoot.transform.childCount; i++)
        {
            Transform npc = npcRoot.transform.GetChild(i);
            Renderer[] rends = npc.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
            {
                msg += "\n- " + npc.name + ": 모델 없음, 건너뜀";
                continue;
            }
            Bounds b = rends[0].bounds;
            for (int r = 1; r < rends.Length; r++)
            {
                b.Encapsulate(rends[r].bounds);
            }

            // 막는 원통
            CapsuleCollider cap = null;
            CapsuleCollider[] caps = npc.GetComponents<CapsuleCollider>();
            for (int c = 0; c < caps.Length; c++)
            {
                if (caps[c].isTrigger == false)
                {
                    cap = caps[c];
                    break;
                }
            }
            if (cap == null)
            {
                cap = Undo.AddComponent<CapsuleCollider>(npc.gameObject);
            }
            Undo.RecordObject(cap, UNDO_NAME);
            Vector3 lossy = npc.lossyScale;
            float scaleXZ = Mathf.Max(Mathf.Abs(lossy.x), 0.0001f);
            float scaleY = Mathf.Max(Mathf.Abs(lossy.y), 0.0001f);
            float radiusWorld = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z), MIN_RADIUS, MAX_RADIUS);
            cap.direction = 1;
            cap.center = npc.InverseTransformPoint(b.center);
            cap.radius = radiusWorld / scaleXZ;
            cap.height = Mathf.Max(b.size.y, radiusWorld * 2f) / scaleY;

            // 대화 범위를 모델 가운데로
            SphereCollider[] spheres = npc.GetComponents<SphereCollider>();
            for (int s = 0; s < spheres.Length; s++)
            {
                if (spheres[s].isTrigger == false)
                {
                    continue;
                }
                Undo.RecordObject(spheres[s], UNDO_NAME);
                Vector3 c2 = npc.InverseTransformPoint(new Vector3(b.center.x, npc.position.y, b.center.z));
                spheres[s].center = c2;
            }

            msg += "\n- " + npc.name + ": 원통 중심 " + b.center.ToString("F2") + " 반지름 " + radiusWorld.ToString("0.00") + " 높이 " + b.size.y.ToString("0.0");
        }
        EditorSceneManager.MarkSceneDirty(npcRoot.scene);
        Debug.Log(msg + "\n확인 후 Ctrl+S");
    }
}
