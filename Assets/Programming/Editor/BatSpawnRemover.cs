/*
 * BatSpawnRemover.cs
 * 메뉴 Yggdrasil/3층 박쥐 스폰을 거미로 (임시)
 * 박쥐 Enemy_Normal(3_2) 는 Monster 표에 줄이 없어 AI 가 꺼지므로, 표가 생길 때까지 3층에서는 거미 Enemy_Normal(3_1) 만 나오게 한다
 *  - 지금 열린 씬의 모든 컴포넌트에서 박쥐 프리팹을 가리키는 칸을 거미 프리팹으로 바꾼다 (스폰 포인트, 스포너 목록 등)
 *  - 박쥐 프리팹 자체는 지우지 않음. 나중에 표가 생기면 '3층 스폰 포인트를 3층 몬스터로' 로 다시 넣으면 됨
 * Floor_3 씬을 열어 실행, 확인 후 Ctrl+S
 * 담당: 김보민 (씬 데이터만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BatSpawnRemover
{
    private const string BAT = "Assets/Programming/Prefabs/Dungeon/Enemy/Floor_3/Enemy_Normal(3_2).prefab";
    private const string SPIDER = "Assets/Programming/Prefabs/Dungeon/Enemy/Floor_3/Enemy_Normal(3_1).prefab";

    [MenuItem("Yggdrasil/3층 박쥐 스폰을 거미로 (임시)")]
    private static void Swap()
    {
        GameObject bat = AssetDatabase.LoadAssetAtPath<GameObject>(BAT);
        GameObject spider = AssetDatabase.LoadAssetAtPath<GameObject>(SPIDER);
        if (bat == null || spider == null)
        {
            Debug.LogError("[박쥐빼기] 박쥐 또는 거미 프리팹을 못 찾음 (" + BAT + ", " + SPIDER + ")");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        int count = 0;
        string msg = "[박쥐빼기] " + scene.name;
        GameObject[] roots = scene.GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            MonoBehaviour[] comps = roots[r].GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null)
                {
                    continue;
                }
                SerializedObject so = new SerializedObject(comps[i]);
                SerializedProperty it = so.GetIterator();
                bool changed = false;
                while (it.Next(true) == true)
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference)
                    {
                        continue;
                    }
                    if (it.objectReferenceValue != bat)
                    {
                        continue;
                    }
                    it.objectReferenceValue = spider;
                    changed = true;
                    count++;
                    msg += "\n- " + comps[i].gameObject.name + " (" + comps[i].GetType().Name + ")";
                }
                if (changed == true)
                {
                    Undo.RecordObject(comps[i], "박쥐 스폰을 거미로");
                    so.ApplyModifiedProperties();
                }
            }
        }
        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
        Debug.Log(msg + "\n완료: " + count + "칸을 거미로 바꿈. 확인 후 Ctrl+S");
    }
}
