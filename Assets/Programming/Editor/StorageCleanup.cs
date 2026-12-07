/*
 * StorageCleanup.cs
 * 메뉴 Yggdrasil/저장소 용량 정리 (12.07 정건희 요청)
 * 정건희 용량 점검 결과대로 정리한다. Unity 안에서 지우므로 .meta 도 같이 정리된다
 *  1. UI_인벤창 배경.png 삭제 (EquipmentPanel.png 와 같은 내용, 연결 없음)
 *  2. 창고 배경.png 를 쓰던 곳을 InventoryPanel.png 로 바꾸고 창고 배경.png 삭제 (같은 내용)
 *  3. 마을 지형: Town 은 Scenes/Town/Town/New Terrain.asset 을 실제로 씀
 *     Terrain (1) 프리팹의 지형 충돌 칸도 New Terrain 으로 맞추고 Village Terrain.asset 삭제
 *  4. 빌드에 안 들어가는 stage2 씬, 그 씬 전용 지형 New Terrain 4.asset, TestScenes/SampleScene 삭제
 *  5. TextMesh Pro 예제 폴더에서 실제로 쓰는 것(을유1945, 문막별반체 폰트와 거기 딸린 것)만 Programming/UI/Fonts 로 옮기고 나머지 삭제
 *     옮길 때 Unity 이동이라 연결은 유지됨
 *  - 지우기 전에 다른 씬, 프리팹, 에셋이 아직 쓰고 있으면 그 파일은 지우지 않고 Console 에 알려 준다
 * 실행 전 커밋 권장. 실행 후 Title, Town, 각 층, 상점 UI 글자 확인
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class StorageCleanup
{
    private const string UI_DIR = "Assets/Programming/UI/Images/UI/";
    private const string DUP_INVEN = UI_DIR + "UI_인벤창 배경.png";
    private const string STORAGE_BG = UI_DIR + "창고 배경.png";
    private const string INVEN_PANEL = UI_DIR + "InventoryPanel.png";

    private const string TOWN_TERRAIN = "Assets/Scenes/Town/Town/New Terrain.asset";
    private const string VILLAGE_TERRAIN = "Assets/Art/ModelingRigging/Environment/Village/Village Terrain.asset";
    private const string TERRAIN_PREFAB = "Assets/Scenes/Town/Town/Terrain (1).prefab";

    private static readonly string[] UNUSED =
    {
        "Assets/Scenes/stage2/stage2.unity",
        "Assets/Art/ModelingRigging/Environment/Terrain/New Terrain 4.asset",
        "Assets/Programming/TestScenes/SampleScene.unity"
    };
    private static readonly string[] UNUSED_FOLDERS =
    {
        "Assets/Scenes/stage2",
        "Assets/Programming/TestScenes/SampleScene"
    };

    private const string TMP_EXAMPLES = "Assets/TextMesh Pro/Examples & Extras";
    private const string FONT_DIR = "Assets/Programming/UI/Fonts";
    private static readonly string[] KEEP_FONT_FILES =
    {
        TMP_EXAMPLES + "/Fonts/Eulyoo1945-Regular SDF.asset",
        TMP_EXAMPLES + "/Fonts/Eulyoo1945-Regular.otf",
        TMP_EXAMPLES + "/Fonts/MUNMAK_BYEOLBANCHE SDF.asset",
        TMP_EXAMPLES + "/Fonts/MUNMAK_BYEOLBANCHE.ttf"
    };

    [MenuItem("Yggdrasil/저장소 용량 정리 (12.07 정건희 요청)")]
    private static void Run()
    {
        bool ok = EditorUtility.DisplayDialog("저장소 용량 정리",
            "정건희 요청대로 중복 이미지, 안 쓰는 지형과 씬, TextMesh Pro 예제 폴더를 정리합니다.\n" +
            "씬 몇 개를 열고 저장하며, 파일을 지웁니다.\n먼저 커밋해 두세요.\n진행할까요?", "진행", "취소");
        if (ok == false)
        {
            return;
        }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        string startScene = SceneManager.GetActiveScene().path;
        List<string> report = new List<string>();

        // 2. 창고 배경 연결을 InventoryPanel 로
        Sprite storage = AssetDatabase.LoadAssetAtPath<Sprite>(STORAGE_BG);
        Sprite panel = AssetDatabase.LoadAssetAtPath<Sprite>(INVEN_PANEL);
        if (storage != null && panel != null)
        {
            SwapSpriteEverywhere(storage, panel, report);
        }

        // 3. 지형 충돌 칸 맞추기
        FixTerrainPrefab(report);

        // 4. 안 쓰는 씬, 지형 (씬부터 지워야 지형 사용처가 사라짐)
        for (int i = 0; i < UNUSED.Length; i++)
        {
            DeleteIfUnused(UNUSED[i], report);
        }
        for (int i = 0; i < UNUSED_FOLDERS.Length; i++)
        {
            DeleteFolderIfEmptyOfUsed(UNUSED_FOLDERS[i], report);
        }

        // 1, 2, 3 지우기
        DeleteIfUnused(DUP_INVEN, report);
        DeleteIfUnused(STORAGE_BG, report);
        DeleteIfUnused(VILLAGE_TERRAIN, report);

        // 5. 폰트
        CleanTmpExamples(report);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (string.IsNullOrEmpty(startScene) == false && AssetDatabase.LoadAssetAtPath<SceneAsset>(startScene) != null)
        {
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        }

        string msg = "[용량정리] 완료";
        for (int i = 0; i < report.Count; i++)
        {
            msg += "\n- " + report[i];
        }
        msg += "\n다음: Title, Town, 각 층, 상점/대장장이/각인 UI 글자와 인벤, 창고 배경 확인 후 커밋";
        Debug.Log(msg);
    }

    // 모든 씬과 프리팹에서 Image 스프라이트 교체
    private static void SwapSpriteEverywhere(Sprite from, Sprite to, List<string> report)
    {
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new string[] { "Assets/Scenes", "Assets/Programming" });
        for (int s = 0; s < sceneGuids.Length; s++)
        {
            string path = AssetDatabase.GUIDToAssetPath(sceneGuids[s]);
            if (UsesAsset(path, AssetDatabase.GetAssetPath(from)) == false)
            {
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int n = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                n += SwapIn(roots[r], from, to);
            }
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            report.Add(scene.name + ": 창고 배경에서 InventoryPanel 로 " + n + "곳");
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new string[] { "Assets" });
        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (UsesAsset(path, AssetDatabase.GetAssetPath(from)) == false)
            {
                continue;
            }
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            int n = SwapIn(contents, from, to);
            if (n > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                report.Add(System.IO.Path.GetFileName(path) + ": 창고 배경에서 InventoryPanel 로 " + n + "곳");
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static int SwapIn(GameObject root, Sprite from, Sprite to)
    {
        int count = 0;
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].sprite != from)
            {
                continue;
            }
            images[i].sprite = to;
            EditorUtility.SetDirty(images[i]);
            count++;
        }
        return count;
    }

    // Terrain (1) 프리팹의 지형 충돌 칸을 실제로 쓰는 New Terrain 으로
    private static void FixTerrainPrefab(List<string> report)
    {
        TerrainData town = AssetDatabase.LoadAssetAtPath<TerrainData>(TOWN_TERRAIN);
        if (town == null || AssetDatabase.LoadAssetAtPath<GameObject>(TERRAIN_PREFAB) == null)
        {
            report.Add("지형 프리팹 또는 New Terrain 없음, 지형 정리 건너뜀");
            return;
        }
        GameObject contents = PrefabUtility.LoadPrefabContents(TERRAIN_PREFAB);
        Terrain t = contents.GetComponent<Terrain>();
        TerrainCollider c = contents.GetComponent<TerrainCollider>();
        if (t != null)
        {
            t.terrainData = town;
        }
        if (c != null)
        {
            c.terrainData = town;
        }
        PrefabUtility.SaveAsPrefabAsset(contents, TERRAIN_PREFAB);
        PrefabUtility.UnloadPrefabContents(contents);
        report.Add("Terrain (1) 프리팹 지형, 지형 충돌 모두 New Terrain 으로");
    }

    // 다른 에셋이 쓰고 있지 않으면 삭제
    private static void DeleteIfUnused(string path, List<string> report)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path) == null)
        {
            report.Add("이미 없음: " + path);
            return;
        }
        List<string> users = FindUsers(path);
        if (users.Count > 0)
        {
            report.Add("안 지움 (아직 씀): " + path + " 사용처 " + string.Join(", ", users.ToArray()));
            return;
        }
        if (AssetDatabase.DeleteAsset(path) == true)
        {
            report.Add("삭제: " + path);
        }
    }

    // 폴더 안 에셋을 다른 곳에서 안 쓰면 폴더째 삭제
    private static void DeleteFolderIfEmptyOfUsed(string folder, List<string> report)
    {
        if (AssetDatabase.IsValidFolder(folder) == false)
        {
            return;
        }
        string[] guids = AssetDatabase.FindAssets("", new string[] { folder });
        for (int i = 0; i < guids.Length; i++)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (AssetDatabase.IsValidFolder(p) == true)
            {
                continue;
            }
            List<string> users = FindUsers(p);
            if (users.Count > 0)
            {
                report.Add("폴더 안 지움 (아직 씀): " + p);
                return;
            }
        }
        if (AssetDatabase.DeleteAsset(folder) == true)
        {
            report.Add("폴더 삭제: " + folder);
        }
    }

    // TMP 예제에서 쓰는 것만 옮기고 나머지 삭제
    private static void CleanTmpExamples(List<string> report)
    {
        if (AssetDatabase.IsValidFolder(TMP_EXAMPLES) == false)
        {
            report.Add("TMP 예제 폴더 없음");
            return;
        }
        // 예제 폴더 밖 에셋들이 쓰는 예제 폴더 안 파일 모으기
        HashSet<string> used = new HashSet<string>();
        string[] all = AssetDatabase.GetAllAssetPaths();
        List<string> roots = new List<string>();
        for (int i = 0; i < all.Length; i++)
        {
            string p = all[i];
            if (p.StartsWith("Assets/") == false || p.StartsWith(TMP_EXAMPLES) == true)
            {
                continue;
            }
            if (IsRootType(p) == true)
            {
                roots.Add(p);
            }
        }
        string[] deps = AssetDatabase.GetDependencies(roots.ToArray(), true);
        for (int i = 0; i < deps.Length; i++)
        {
            if (deps[i].StartsWith(TMP_EXAMPLES) == true)
            {
                used.Add(deps[i]);
            }
        }
        for (int i = 0; i < KEEP_FONT_FILES.Length; i++)
        {
            if (AssetDatabase.LoadMainAssetAtPath(KEEP_FONT_FILES[i]) != null)
            {
                used.Add(KEEP_FONT_FILES[i]);
            }
        }

        // 옮기기
        if (AssetDatabase.IsValidFolder(FONT_DIR) == false)
        {
            AssetDatabase.CreateFolder("Assets/Programming/UI", "Fonts");
        }
        foreach (string p in used)
        {
            string dst = AssetDatabase.GenerateUniqueAssetPath(FONT_DIR + "/" + System.IO.Path.GetFileName(p));
            string err = AssetDatabase.MoveAsset(p, dst);
            if (string.IsNullOrEmpty(err) == true)
            {
                report.Add("폰트 옮김: " + System.IO.Path.GetFileName(p));
            }
            else
            {
                report.Add("옮기기 실패: " + p + " (" + err + ")");
                return;
            }
        }

        // 나머지 삭제
        if (AssetDatabase.DeleteAsset(TMP_EXAMPLES) == true)
        {
            report.Add("삭제: " + TMP_EXAMPLES + " (쓰는 " + used.Count + "개는 " + FONT_DIR + " 로 옮김)");
        }
    }

    private static bool IsRootType(string p)
    {
        string ext = System.IO.Path.GetExtension(p).ToLowerInvariant();
        return ext == ".unity" || ext == ".prefab" || ext == ".asset" || ext == ".mat" || ext == ".controller" || ext == ".overridecontroller";
    }

    // 이 에셋을 쓰는 다른 에셋 (자기 자신, 지울 예정인 씬 제외)
    private static List<string> FindUsers(string target)
    {
        List<string> users = new List<string>();
        string[] all = AssetDatabase.GetAllAssetPaths();
        for (int i = 0; i < all.Length; i++)
        {
            string p = all[i];
            if (p == target || p.StartsWith("Assets/") == false || IsRootType(p) == false)
            {
                continue;
            }
            if (UsesAsset(p, target) == true)
            {
                users.Add(p);
            }
        }
        return users;
    }

    private static bool UsesAsset(string user, string target)
    {
        string[] deps = AssetDatabase.GetDependencies(user, false);
        for (int i = 0; i < deps.Length; i++)
        {
            if (deps[i] == target)
            {
                return true;
            }
        }
        return false;
    }
}
