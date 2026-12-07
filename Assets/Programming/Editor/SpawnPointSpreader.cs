/*
 * SpawnPointSpreader.cs
 * 메뉴 Yggdrasil/스폰 포인트 맵에 고르게 다시 깔기
 * 맵을 바꾸거나 크기를 바꾼 뒤 몬스터 스폰 포인트가 엉뚱한 곳(허공, 벽 속)에 남는 문제 정리
 *  - 지금 씬의 길찾기 바닥(NavMesh) 위에서 서로 최대한 멀리 떨어진 자리들을 고른다
 *  - 던전 시작 위치(Spawn_DungeonStart)와 줄기(Stem) 근처는 피한다 (도착하자마자 몬스터가 붙지 않게)
 *  - 씬에 있는 SpawnPoint 들을 그 자리로 옮긴다 (몬스터 종류, 마리 수, 범위 설정은 그대로)
 * 먼저 길찾기(NavMesh)를 구워 둔 상태에서 실행. 끝나면 Scene 에서 자리 확인 후 Ctrl+S, 되돌리려면 Ctrl+Z
 * 담당: 김보민 (씬 데이터만 수정)
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class SpawnPointSpreader
{
    private const string UNDO_NAME = "스폰 포인트 다시 깔기";
    private const float AVOID_START = 15f;     // 시작 위치에서 이만큼은 비움
    private const float AVOID_STEM = 8f;       // 줄기에서 이만큼은 비움
    private const float MIN_AREA = 0.5f;       // 이보다 작은 바닥 조각은 후보에서 뺌
    private const int CANDIDATE_LIMIT = 4000;  // 후보 자리 최대 개수

    [MenuItem("Yggdrasil/스폰 포인트 맵에 고르게 다시 깔기")]
    private static void Spread()
    {
        Scene scene = SceneManager.GetActiveScene();
        SpawnPoint[] points = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (points.Length == 0)
        {
            Debug.LogError("[스폰포인트] 씬에 SpawnPoint 가 없음");
            return;
        }

        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        if (tri.vertices.Length == 0)
        {
            Debug.LogError("[스폰포인트] 길찾기 바닥(NavMesh)이 없음. 먼저 Bake 하세요");
            return;
        }

        // 피할 자리
        List<Vector3> avoid = new List<Vector3>();
        List<float> avoidRange = new List<float>();
        GameObject start = GameObject.Find("Spawn_DungeonStart");
        if (start != null)
        {
            avoid.Add(start.transform.position);
            avoidRange.Add(AVOID_START);
        }
        StemConnector[] stems = Object.FindObjectsByType<StemConnector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            avoid.Add(stems[i].transform.position);
            avoidRange.Add(AVOID_STEM);
        }

        // 후보: 바닥 삼각형 가운데
        List<Vector3> candidates = new List<Vector3>();
        int step = Mathf.Max(1, (tri.indices.Length / 3) / CANDIDATE_LIMIT);
        for (int i = 0; i + 2 < tri.indices.Length; i += 3 * step)
        {
            Vector3 a = tri.vertices[tri.indices[i]];
            Vector3 b = tri.vertices[tri.indices[i + 1]];
            Vector3 c = tri.vertices[tri.indices[i + 2]];
            float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            if (area < MIN_AREA)
            {
                continue;
            }
            Vector3 center = (a + b + c) / 3f;
            if (IsAvoided(center, avoid, avoidRange) == true)
            {
                continue;
            }
            candidates.Add(center);
        }
        if (candidates.Count < points.Length)
        {
            Debug.LogError("[스폰포인트] 후보 자리가 부족함 (" + candidates.Count + "개)");
            return;
        }

        // 가장 멀리 떨어진 자리부터 하나씩 고르기
        List<Vector3> chosen = new List<Vector3>();
        Vector3 first = start != null ? start.transform.position : candidates[0];
        float[] minDist = new float[candidates.Count];
        for (int i = 0; i < candidates.Count; i++)
        {
            minDist[i] = (candidates[i] - first).sqrMagnitude;
        }
        for (int n = 0; n < points.Length; n++)
        {
            int best = 0;
            for (int i = 1; i < candidates.Count; i++)
            {
                if (minDist[i] > minDist[best])
                {
                    best = i;
                }
            }
            Vector3 pick = candidates[best];
            chosen.Add(pick);
            for (int i = 0; i < candidates.Count; i++)
            {
                float d = (candidates[i] - pick).sqrMagnitude;
                if (d < minDist[i])
                {
                    minDist[i] = d;
                }
            }
        }

        // 옮기기
        float nearest = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            Undo.RecordObject(points[i].transform, UNDO_NAME);
            points[i].transform.position = chosen[i] + Vector3.up * 0.2f;
            for (int j = 0; j < i; j++)
            {
                float d = Vector3.Distance(chosen[i], chosen[j]);
                if (d < nearest)
                {
                    nearest = d;
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[스폰포인트] " + scene.name + ": " + points.Length + "개를 고르게 다시 깔았음 (서로 가장 가까운 간격 " + nearest.ToString("0.0") + "m, 후보 " + candidates.Count + "곳)\nScene 에서 자리 확인 후 Ctrl+S");
    }

    private static bool IsAvoided(Vector3 p, List<Vector3> avoid, List<float> range)
    {
        for (int i = 0; i < avoid.Count; i++)
        {
            if ((p - avoid[i]).sqrMagnitude < range[i] * range[i])
            {
                return true;
            }
        }
        return false;
    }
}
