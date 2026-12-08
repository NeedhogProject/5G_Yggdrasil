/*
 * GameOverPanelAdder.cs
 * 메뉴 Yggdrasil/게임 오버 화면 모든 층에 넣기
 * 문제: GameOverPanel 이 Floor_1 씬 Canvas 에만 있어서 2층, 3층에서 죽으면 게임 오버 화면이 안 뜸
 *       (PlayerDeath 는 죽을 때 지금 씬에서 이름 GameOverPanel 을 찾음)
 * 하는 일: Floor_2, Floor_3 씬의 루트 Canvas 아래에 GameOverPanel 프리팹이 없으면 넣고 꺼 둔 채 저장
 *  - Floor_1 에 들어 있는 것과 같은 프리팹, 같은 이름
 * 담당: 김보민 (씬에 UI 프리팹만 추가)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameOverPanelAdder
{
    private const string PREFAB = "Assets/Programming/UI/Prefabs/GameOverPanel.prefab";
    private const string PANEL_NAME = "GameOverPanel";
    private static readonly string[] SCENES = { "Assets/Scenes/Floor_2.unity", "Assets/Scenes/Floor_3.unity" };

    [MenuItem("Yggdrasil/게임 오버 화면 모든 층에 넣기")]
    private static void AddAll()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
        if (prefab == null)
        {
            Debug.LogError("[게임오버] 프리팹 없음: " + PREFAB);
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        string startScene = SceneManager.GetActiveScene().path;
        string msg = "[게임오버]";
        for (int s = 0; s < SCENES.Length; s++)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENES[s], OpenSceneMode.Single);
            if (HasPanel(scene) == true)
            {
                msg += "\n- " + scene.name + ": 이미 있음";
                continue;
            }
            GameObject canvas = FindRoot(scene, "Canvas");
            if (canvas == null)
            {
                msg += "\n- " + scene.name + ": 루트 Canvas 없음, 건너뜀";
                continue;
            }
            GameObject panel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            panel.name = PANEL_NAME;
            panel.transform.SetParent(canvas.transform, false);
            panel.transform.SetAsLastSibling();
            panel.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            msg += "\n- " + scene.name + ": Canvas 아래에 넣음";
        }
        if (string.IsNullOrEmpty(startScene) == false)
        {
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        }
        Debug.Log(msg + "\n확인: 2층, 3층에서 죽었을 때 게임 오버 화면이 뜨는지");
    }

    private static bool HasPanel(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == PANEL_NAME)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name)
            {
                return roots[i];
            }
        }
        return null;
    }
}
