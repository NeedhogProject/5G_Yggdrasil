// FloorColliderCleaner.cs
// 2층 맵에 한꺼번에 붙인 Mesh Collider 중 걷기를 막는 것을 정리하는 에디터 도구.
// 메뉴: Yggdrasil > 2층 Collider 정리 (Floor_2 씬을 연 상태, 플레이 중이 아닐 때 실행)
// 하는 일: Map 안에서 씬에서 새로 붙인(프리팹 원본에 없던) Mesh Collider 만 대상으로
//          1. 풀, 파티클, 안개처럼 밟거나 막으면 안 되는 오브젝트의 것은 지운다
//          2. 원래 Collider 가 있던 오브젝트에 하나 더 붙은 것(중복)은 지운다
// 바닥(base-s1), 바위, 나무, 다리 등에 새로 붙인 것은 그대로 둔다.
// 실행 후 Ctrl+Z 로 되돌릴 수 있고, 씬 저장(Ctrl+S)은 직접 한다.
// 담당: 김보민

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FloorColliderCleaner
{
    private const string MENU_PATH = "Yggdrasil/2층 Collider 정리";
    private const string MAP_NAME = "Map";

    // 이 이름으로 시작하는 오브젝트는 Collider 가 있으면 안 됨 (걷기 방해)
    private static readonly string[] NO_COLLIDER_PREFIXES = new string[]
    {
        "grass5",
        "grass_s3",
        "Lava Particles",
        "Whitish Fog"
    };

    [MenuItem(MENU_PATH)]
    private static void Clean()
    {
        if (EditorApplication.isPlaying == true)
        {
            EditorUtility.DisplayDialog("Collider 정리", "플레이를 멈춘 뒤 실행해 주세요.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject map = FindRoot(scene, MAP_NAME);
        if (map == null)
        {
            EditorUtility.DisplayDialog("Collider 정리", "열린 씬에서 Map 오브젝트를 찾지 못했어요. Floor_2 씬을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        MeshCollider[] colliders = map.GetComponentsInChildren<MeshCollider>(true);
        List<MeshCollider> removeList = new List<MeshCollider>();
        int blockCount = 0;
        int duplicateCount = 0;

        for (int i = 0; i < colliders.Length; i++)
        {
            MeshCollider collider = colliders[i];

            // 프리팹 원본에 있던 Collider 는 건드리지 않는다
            if (PrefabUtility.IsAddedComponentOverride(collider) == false)
            {
                continue;
            }

            if (IsNoColliderObject(collider.transform, map.transform) == true)
            {
                removeList.Add(collider);
                blockCount = blockCount + 1;
                continue;
            }

            if (HasOtherCollider(collider) == true)
            {
                removeList.Add(collider);
                duplicateCount = duplicateCount + 1;
            }
        }

        for (int i = 0; i < removeList.Count; i++)
        {
            Undo.DestroyObjectImmediate(removeList[i]);
        }

        if (removeList.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }

        string message = "풀/파티클/안개 " + blockCount + "개, 중복 " + duplicateCount + "개, 총 " + removeList.Count + "개 Collider 를 지웠어요.\nCtrl+S 로 저장해 주세요.";
        EditorUtility.DisplayDialog("Collider 정리", message, "확인");
        Debug.Log("[FloorColliderCleaner] " + message);
    }

    // 자기 또는 Map 아래 조상 중 하나라도 금지 이름이면 true
    private static bool IsNoColliderObject(Transform target, Transform mapRoot)
    {
        Transform current = target;
        while (current != null && current != mapRoot)
        {
            for (int i = 0; i < NO_COLLIDER_PREFIXES.Length; i++)
            {
                if (current.name.StartsWith(NO_COLLIDER_PREFIXES[i]) == true)
                {
                    return true;
                }
            }
            current = current.parent;
        }
        return false;
    }

    // 같은 오브젝트에 다른 Collider 가 이미 있는지 (프리팹 원본 것, 또는 이 컴포넌트보다 앞에 붙은 것)
    private static bool HasOtherCollider(MeshCollider target)
    {
        Collider[] all = target.GetComponents<Collider>();
        if (all.Length == 0)
        {
            return false;
        }

        // 첫 번째 Collider 가 자기 자신이면 남기고, 아니면 중복이라 지운다
        return all[0] != target;
    }

    private static GameObject FindRoot(Scene scene, string rootName)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == rootName)
            {
                return roots[i];
            }
        }
        return null;
    }
}
