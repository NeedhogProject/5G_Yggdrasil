// DebugBossHealthBar.cs
// 보스 체력바(BossHealthBarUI) 확인용 테스트 도구 (임시). 확인이 끝나면 이 파일을 지워도 된다.
// 메뉴 (3층 씬을 플레이 중일 때만 동작)
//   Yggdrasil > 테스트 > 보스 체력바 > 1. 보스 앞으로 이동       : 플레이어를 가운데 머리 앞으로 옮겨 체력바가 뜨게 함
//   Yggdrasil > 테스트 > 보스 체력바 > 2. 서브 머리 체력 30% 깎기 : 왼쪽, 오른쪽 머리 체력을 최대의 30% 만큼 줄임 (죽지는 않음)
//   Yggdrasil > 테스트 > 보스 체력바 > 3. 서브 머리 둘 다 처치   : 서브 머리 2개를 죽여 메인 체력바로 바뀌는지 확인
//   Yggdrasil > 테스트 > 보스 체력바 > 4. 메인 머리 체력 30% 깎기 : 가운데 머리 체력을 30% 줄임 (죽지는 않음)
//   Yggdrasil > 테스트 > 보스 체력바 > 미리보기: 서브 바 2개 / 메인 바 / 끄기 : 보스 없이 아무 씬에서나 모양만 확인 (가짜 체력이 1초마다 깎임)
// 위험: 메인 머리를 0 으로 만들면 엔딩으로 넘어가므로 깎기는 최소 1 을 남김
// 담당: 김보민 (12.09)

using UnityEditor;
using UnityEngine;

public static class DebugBossHealthBar
{
    private const float CUT_RATIO = 0.3f;   // 한 번에 깎는 비율

    [MenuItem("Yggdrasil/테스트/보스 체력바/1. 보스 앞으로 이동")]
    private static void MoveToBoss()
    {
        BossHead center = FindHead(BossHead.HeadRole.Center);
        if (center == null || PlayerController.Instance == null)
        {
            return;
        }

        // 가운데 머리에서 화면 아래쪽(-X)으로 12m 떨어진 곳 (카메라 yaw 90 기준 화면 위가 +X)
        Vector3 vTarget = center.transform.position + new Vector3(-12f, 0f, 0f);
        UnityEngine.AI.NavMeshHit hit;
        if (UnityEngine.AI.NavMesh.SamplePosition(vTarget, out hit, 15f, UnityEngine.AI.NavMesh.AllAreas) == true)
        {
            vTarget = hit.position;
        }

        Rigidbody rb = PlayerController.Instance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
        }
        PlayerController.Instance.transform.position = vTarget + Vector3.up * 0.1f;

        CameraFollow cam = Object.FindFirstObjectByType<CameraFollow>();
        if (cam != null)
        {
            cam.SnapToTarget();
        }
        Debug.Log("[보스체력바테스트] 보스 앞으로 이동: " + vTarget);
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/2. 서브 머리 체력 30% 깎기")]
    private static void CutSubHeads()
    {
        CutHealth(FindHead(BossHead.HeadRole.Left));
        CutHealth(FindHead(BossHead.HeadRole.Right));
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/3. 서브 머리 둘 다 처치")]
    private static void KillSubHeads()
    {
        KillHead(FindHead(BossHead.HeadRole.Left));
        KillHead(FindHead(BossHead.HeadRole.Right));
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/4. 메인 머리 체력 30% 깎기")]
    private static void CutMainHead()
    {
        CutHealth(FindHead(BossHead.HeadRole.Center));
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/미리보기: 서브 바 2개")]
    private static void PreviewSub()
    {
        Preview(1);
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/미리보기: 메인 바")]
    private static void PreviewMain()
    {
        Preview(2);
    }

    [MenuItem("Yggdrasil/테스트/보스 체력바/미리보기 끄기")]
    private static void PreviewOff()
    {
        Preview(0);
    }

    // 보스 없이 체력바 모양만 보기
    private static void Preview(int _nMode)
    {
        if (EditorApplication.isPlaying == false)
        {
            Debug.LogWarning("[보스체력바테스트] 플레이 중에만 동작");
            return;
        }
        BossHealthBarUI.SetPreview(_nMode);
        Debug.Log("[보스체력바테스트] 미리보기 " + _nMode + " (0 끄기, 1 서브, 2 메인)");
    }

    // 체력을 최대의 30% 만큼 줄임 (최소 1 은 남김, 체력바 이벤트도 같이 보냄)
    private static void CutHealth(BossHead _head)
    {
        if (_head == null || _head.IsDead == true)
        {
            return;
        }
        float fNext = Mathf.Max(1f, _head.Health - _head.MaxHealth * CUT_RATIO);
        _head.ApplyNetworkHealth(fNext, _head.MaxHealth, true);
        Debug.Log("[보스체력바테스트] " + _head.Role + " 머리 체력: " + fNext + " / " + _head.MaxHealth);
    }

    // 아주 큰 피해로 처치 (보스 진행 단계도 실제처럼 넘어감)
    private static void KillHead(BossHead _head)
    {
        if (_head == null || _head.IsDead == true)
        {
            return;
        }
        _head.TakeDamage(9999999f);
        Debug.Log("[보스체력바테스트] " + _head.Role + " 머리 처치 시도, 죽음=" + _head.IsDead);
    }

    // 플레이 중이고 3층 보스가 있을 때 해당 머리 찾기
    private static BossHead FindHead(BossHead.HeadRole _role)
    {
        if (EditorApplication.isPlaying == false)
        {
            Debug.LogWarning("[보스체력바테스트] 플레이 중에만 동작");
            return null;
        }
        BossHead[] heads = Object.FindObjectsByType<BossHead>(FindObjectsSortMode.None);
        for (int i = 0; i < heads.Length; i++)
        {
            if (heads[i].Role == _role)
            {
                return heads[i];
            }
        }
        Debug.LogWarning("[보스체력바테스트] 보스 머리를 찾지 못함 (3층 씬에서 실행)");
        return null;
    }
}
