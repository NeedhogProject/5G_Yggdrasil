/*
 * StemDirectionFixer.cs
 * 1, 2층 줄기(StemConnector)의 동서남북을 화면 기준으로 다시 정함
 * 화면 위쪽 줄기는 북, 아래쪽은 남, 오른쪽은 동, 왼쪽은 서
 * 위험: 카메라가 +X 쪽을 보고 있어(회전 Y 90) 월드 기준 동쪽(+X)이 화면 위로 보이던 문제 (12.07)
 * 담당: 김보민
 */

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StemDirectionFixer
{
    // 바꿀 층 씬
    private static readonly string[] SCENE_PATHS =
    {
        "Assets/Scenes/Floor_1.unity",
        "Assets/Scenes/Floor_2.unity"
    };

    // 게임 카메라가 바라보는 방향 (마을 카메라 회전 Y 값)
    private const float CAMERA_YAW = 90f;

    [MenuItem("Yggdrasil/줄기 동서남북을 화면 기준으로 맞추기 (1, 2층)")]
    public static void FixAll()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        string sStartScene = SceneManager.GetActiveScene().path;

        for (int i = 0; i < SCENE_PATHS.Length; i++)
        {
            Scene scene = EditorSceneManager.OpenScene(SCENE_PATHS[i], OpenSceneMode.Single);
            FixScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (string.IsNullOrEmpty(sStartScene) == false)
        {
            EditorSceneManager.OpenScene(sStartScene, OpenSceneMode.Single);
        }
        Debug.Log("[줄기방향] 완료");
    }

    // 씬 안의 줄기를 화면 방향으로 분류해서 방향 값과 이름을 바꿈
    private static void FixScene(Scene _scene)
    {
        StemConnector[] stems = Object.FindObjectsByType<StemConnector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<StemConnector> targets = new List<StemConnector>();
        for (int i = 0; i < stems.Length; i++)
        {
            if (stems[i].gameObject.scene != _scene)
            {
                continue;
            }
            // 3층 올라가기 전용 줄기는 방향 의미 없음
            if (stems[i].Mode == StemMode.UpOnly)
            {
                continue;
            }
            // 꺼져 있는 줄기는 게임에서 안 쓰므로 건너뜀
            if (stems[i].gameObject.activeInHierarchy == false)
            {
                Debug.Log("[줄기방향] " + _scene.name + ": 꺼진 줄기 건너뜀 " + stems[i].gameObject.name);
                continue;
            }
            targets.Add(stems[i]);
        }

        if (targets.Count == 0)
        {
            Debug.LogWarning("[줄기방향] " + _scene.name + ": 줄기 없음");
            return;
        }

        // 줄기들의 가운데
        Vector3 vCenter = Vector3.zero;
        for (int i = 0; i < targets.Count; i++)
        {
            vCenter += targets[i].transform.position;
        }
        vCenter /= targets.Count;

        // 화면 위쪽과 오른쪽이 월드에서 어느 방향인지
        float fRad = CAMERA_YAW * Mathf.Deg2Rad;
        Vector3 vScreenUp = new Vector3(Mathf.Sin(fRad), 0f, Mathf.Cos(fRad));
        Vector3 vScreenRight = new Vector3(Mathf.Cos(fRad), 0f, -Mathf.Sin(fRad));

        Dictionary<StemDirection, int> counts = new Dictionary<StemDirection, int>();

        for (int i = 0; i < targets.Count; i++)
        {
            StemConnector stem = targets[i];
            Vector3 vOffset = stem.transform.position - vCenter;
            vOffset.y = 0f;

            float fUp = Vector3.Dot(vOffset, vScreenUp);
            float fRight = Vector3.Dot(vOffset, vScreenRight);

            StemDirection newDir;
            if (Mathf.Abs(fUp) >= Mathf.Abs(fRight))
            {
                newDir = fUp >= 0f ? StemDirection.North : StemDirection.South;
            }
            else
            {
                newDir = fRight >= 0f ? StemDirection.East : StemDirection.West;
            }

            StemDirection oldDir = stem.Direction;

            SerializedObject so = new SerializedObject(stem);
            SerializedProperty prop = so.FindProperty("direction");
            prop.enumValueIndex = (int)newDir;
            so.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(stem);

            string sOldName = stem.gameObject.name;
            stem.gameObject.name = "Stem_" + newDir.ToString();
            PrefabUtility.RecordPrefabInstancePropertyModifications(stem.gameObject);

            if (counts.ContainsKey(newDir) == false)
            {
                counts[newDir] = 0;
            }
            counts[newDir] = counts[newDir] + 1;

            Debug.Log("[줄기방향] " + _scene.name + ": " + sOldName + " (" + oldDir + ") 에서 " + newDir + " 로 변경, 위치 " + stem.transform.position);
        }

        // 같은 방향이 두 번 나오면 열쇠가 엉킴
        foreach (KeyValuePair<StemDirection, int> pair in counts)
        {
            if (pair.Value > 1)
            {
                Debug.LogWarning("[줄기방향] " + _scene.name + ": " + pair.Key + " 줄기가 " + pair.Value + "개. 확인 필요");
            }
        }
    }
}
#endif
