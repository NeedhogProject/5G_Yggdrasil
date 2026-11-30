// FloorColliderAdder.cs
// 2층 리뉴얼 맵 바닥에 밟을 수 있는 판(Mesh Collider)을 붙이는 에디터 도구.
// 메뉴: Yggdrasil > 2층 바닥 Collider 붙이기 (Floor_2 씬을 연 상태, 플레이 중이 아닐 때 실행)
// 하는 일: Map 안에서 이름이 base-s1 으로 시작하는 오브젝트와 그 자식 중
//          메시가 있고 Collider 가 없는 것에 Mesh Collider 를 붙인다.
// 이미 Collider 가 있으면 건너뛴다. 실행 후 Ctrl+Z 로 되돌릴 수 있고, 씬 저장(Ctrl+S)은 직접 한다.
// 담당: 김보민

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FloorColliderAdder
{
    private const string MENU_PATH = "Yggdrasil/2층 바닥 Collider 붙이기";
    private const string MAP_NAME = "Map";

    // 바닥으로 볼 오브젝트 이름 시작 부분
    private static readonly string[] FLOOR_NAME_PREFIXES = new string[] { "base-s1" };

    [MenuItem(MENU_PATH)]
    private static void AddColliders()
    {
        if (EditorApplication.isPlaying == true)
        {
            EditorUtility.DisplayDialog("바닥 Collider", "플레이를 멈춘 뒤 실행해 주세요. 플레이 중에 바꾼 것은 저장되지 않아요.", "확인");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject map = FindRoot(scene, MAP_NAME);
        if (map == null)
        {
            EditorUtility.DisplayDialog("바닥 Collider", "열린 씬에서 Map 오브젝트를 찾지 못했어요. Floor_2 씬을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        int floorCount = 0;
        int addedCount = 0;

        Transform[] all = map.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].parent != map.transform)
            {
                continue;
            }
            if (IsFloorName(all[i].name) == false)
            {
                continue;
            }

            floorCount = floorCount + 1;
            addedCount = addedCount + AddToMeshes(all[i].gameObject);
        }

        if (addedCount > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }

        string message = "바닥 오브젝트 " + floorCount + "개에서 Mesh Collider " + addedCount + "개를 붙였어요.\nCtrl+S 로 저장해 주세요.";
        if (floorCount == 0)
        {
            message = "Map 안에서 base-s1 로 시작하는 오브젝트를 찾지 못했어요.";
        }
        EditorUtility.DisplayDialog("바닥 Collider", message, "확인");
        Debug.Log("[FloorColliderAdder] " + message);
    }

    // 메시가 있고 Collider 가 없는 오브젝트에 Mesh Collider 추가 (자식 포함)
    private static int AddToMeshes(GameObject root)
    {
        int added = 0;
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);

        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter filter = filters[i];
            if (filter.sharedMesh == null)
            {
                continue;
            }
            if (filter.GetComponent<Collider>() != null)
            {
                continue;
            }

            MeshCollider collider = Undo.AddComponent<MeshCollider>(filter.gameObject);
            collider.sharedMesh = filter.sharedMesh;
            added = added + 1;
        }

        return added;
    }

    private static bool IsFloorName(string objName)
    {
        for (int i = 0; i < FLOOR_NAME_PREFIXES.Length; i++)
        {
            if (objName.StartsWith(FLOOR_NAME_PREFIXES[i]) == true)
            {
                return true;
            }
        }
        return false;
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
