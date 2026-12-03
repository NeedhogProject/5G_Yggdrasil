/*
 * GroundUnderPlayerChecker.cs
 * 메뉴 Yggdrasil/플레이어 발밑 확인
 * 플레이 중 플레이어 바로 아래에 어떤 콜라이더가 있는지 Console 에 적고, 그 오브젝트를 선택한다
 * 허공을 걷는 자리에서 일시정지 후 누르면, 보이지 않는 바닥이 무엇인지 바로 알 수 있다
 * 메뉴 Yggdrasil/플레이어 주변 막힘 확인
 * 플레이 중 플레이어 주변(반경 AROUND_RADIUS)에 있는 막는 콜라이더를 적고 모두 선택한다
 * 길이 막히는 자리에서 일시정지 후 누르면, 보이지 않는 벽이 무엇인지 알 수 있다
 * 씬은 바꾸지 않는다
 * 담당: 김보민
 */

using UnityEditor;
using UnityEngine;

public static class GroundUnderPlayerChecker
{
    private const float RAY_UP = 2f;       // 플레이어 위에서부터 쏨
    private const float RAY_LENGTH = 10f;
    private const float AROUND_RADIUS = 1.5f;   // 주변 확인 반경

    [MenuItem("Yggdrasil/플레이어 주변 막힘 확인")]
    private static void CheckAround()
    {
        if (Application.isPlaying == false)
        {
            Debug.LogWarning("[주변 확인] 플레이 중에 눌러야 함");
            return;
        }
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[주변 확인] Player 태그 오브젝트 없음");
            return;
        }

        Vector3 center = player.transform.position + Vector3.up * 1f;
        Collider[] cols = Physics.OverlapSphere(center, AROUND_RADIUS, ~0, QueryTriggerInteraction.Ignore);
        string msg = "[주변 확인] 플레이어 위치 " + player.transform.position.ToString("F2") + ", 반경 " + AROUND_RADIUS + "m";
        System.Collections.Generic.List<Object> picked = new System.Collections.Generic.List<Object>();
        for (int i = 0; i < cols.Length; i++)
        {
            Collider c = cols[i];
            if (c.transform.IsChildOf(player.transform) == true)
            {
                continue;
            }
            Renderer r = c.GetComponent<Renderer>();
            Vector3 closest = c.ClosestPoint(center);
            msg += "\n- " + Path(c.transform) + " | " + c.GetType().Name + " | 거리 " + Vector3.Distance(center, closest).ToString("0.00") + " | 크기 " + c.bounds.size.ToString("F1") + " | 레이어 " + LayerMask.LayerToName(c.gameObject.layer) + " | 모델 " + (r != null && r.enabled == true ? "보임" : "없음");
            picked.Add(c.gameObject);
        }
        if (picked.Count == 0)
        {
            msg += "\n주변에 막는 콜라이더 없음 (콜라이더 말고 다른 이유로 멈춘 것)";
        }
        else
        {
            Selection.objects = picked.ToArray();
            msg += "\n찾은 것을 모두 선택해 둠 (Scene 에서 초록 선으로 보임)";
        }
        Debug.Log(msg);
    }

    [MenuItem("Yggdrasil/플레이어 발밑 확인")]
    private static void Check()
    {
        if (Application.isPlaying == false)
        {
            Debug.LogWarning("[발밑 확인] 플레이 중에 눌러야 함");
            return;
        }
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[발밑 확인] Player 태그 오브젝트 없음");
            return;
        }

        Vector3 origin = player.transform.position + Vector3.up * RAY_UP;
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, RAY_LENGTH, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, delegate (RaycastHit a, RaycastHit b) { return a.distance.CompareTo(b.distance); });

        string msg = "[발밑 확인] 플레이어 위치 " + player.transform.position.ToString("F2");
        GameObject first = null;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c.transform.IsChildOf(player.transform) == true)
            {
                continue;
            }
            Renderer r = c.GetComponent<Renderer>();
            msg += "\n- " + Path(c.transform) + " | " + c.GetType().Name + " | 맞은 높이 " + hits[i].point.y.ToString("F2") + " | 레이어 " + LayerMask.LayerToName(c.gameObject.layer) + " | 크기 " + c.bounds.size.ToString("F1") + " | 모델 " + (r != null && r.enabled == true ? "보임" : "없음");
            if (first == null)
            {
                first = c.gameObject;
            }
        }
        if (first == null)
        {
            msg += "\n발밑에 콜라이더 없음";
        }
        else
        {
            Selection.activeGameObject = first;
            EditorGUIUtility.PingObject(first);
            msg += "\n맨 위 콜라이더를 선택해 둠 (Scene 에서 F 키로 확인)";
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
