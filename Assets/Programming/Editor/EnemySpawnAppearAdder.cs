/*
 * EnemySpawnAppearAdder.cs
 * 메뉴 Yggdrasil/몬스터 등장 연출 붙이기
 * 일반 몬스터와 자원 몬스터 프리팹 루트에 EnemySpawnAppear 를 붙인다 (이미 있으면 건너뜀)
 * 이펙트를 넣고 싶으면 프리팹을 열어 EnemySpawnAppear 의 Appear Effect 칸에 끌어다 놓으면 된다
 * 담당: 김보민 (프리팹에 컴포넌트만 추가)
 */

using UnityEditor;
using UnityEngine;

public static class EnemySpawnAppearAdder
{
    private const string ROOT = "Assets/Programming/Prefabs/Dungeon/Enemy";

    [MenuItem("Yggdrasil/몬스터 등장 연출 붙이기")]
    private static void AddAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new string[] { ROOT });
        string msg = "[등장연출]";
        int added = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            if (contents.GetComponent<EnemySpawnAppear>() == null)
            {
                contents.AddComponent<EnemySpawnAppear>();
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                msg += "\n- " + contents.name + " 추가";
                added++;
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }
        AssetDatabase.SaveAssets();
        Debug.Log(msg + "\n완료: " + added + "개에 붙임 (전체 " + guids.Length + "개)");
    }
}
