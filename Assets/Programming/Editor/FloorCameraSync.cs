/*
 * FloorCameraSync.cs
 * 메뉴 Yggdrasil/모든 층 카메라 값을 마을과 같게
 * 실제 게임에서는 마을의 GameCore(Main Camera)가 층까지 그대로 넘어가므로, 마을 값이 기준
 * 층 씬에서 바로 플레이할 때도 같게 보이도록 Floor_1, Floor_2, Floor_3 의 Main Camera 값을 마을과 똑같이 맞춘다
 *  - 위치, 각도, 시야각, 가까이/멀리 보기, CameraFollow 의 Offset 과 Smooth Speed
 *  - 층에 붙어 있는 SceneCameraAngle 은 지운다 (층마다 각도가 달라지는 원인)
 * 씬을 차례로 열어 저장한다. 실행 전 커밋 권장
 * 담당: 김보민 (씬 데이터만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FloorCameraSync
{
    private const string TOWN = "Assets/Scenes/Town.unity";
    private static readonly string[] FLOORS =
    {
        "Assets/Scenes/Floor_1.unity", "Assets/Scenes/Floor_2.unity", "Assets/Scenes/Floor_3.unity"
    };

    [MenuItem("Yggdrasil/모든 층 카메라 값을 마을과 같게")]
    private static void Sync()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }
        string startScene = SceneManager.GetActiveScene().path;

        // 1. 마을 값 읽기
        EditorSceneManager.OpenScene(TOWN, OpenSceneMode.Single);
        Camera town = FindMainCamera();
        if (town == null)
        {
            Debug.LogError("[카메라맞춤] 마을 Main Camera 를 못 찾음");
            return;
        }
        Vector3 pos = town.transform.localPosition;
        Quaternion rot = town.transform.localRotation;
        float fov = town.fieldOfView;
        float near = town.nearClipPlane;
        float far = town.farClipPlane;
        CameraFollow townFollow = town.GetComponent<CameraFollow>();
        Vector3 offset = Vector3.zero;
        float smooth = 5f;
        if (townFollow != null)
        {
            SerializedObject tso = new SerializedObject(townFollow);
            offset = tso.FindProperty("offset").vector3Value;
            smooth = tso.FindProperty("smoothSpeed").floatValue;
        }
        string msg = "[카메라맞춤] 마을 값: 각도 " + rot.eulerAngles.ToString("F1") + ", 시야각 " + fov.ToString("0") + ", Offset " + offset.ToString("F1");

        // 2. 층에 적용
        for (int i = 0; i < FLOORS.Length; i++)
        {
            Scene scene = EditorSceneManager.OpenScene(FLOORS[i], OpenSceneMode.Single);
            Camera cam = FindMainCamera();
            if (cam == null)
            {
                msg += "\n- " + scene.name + ": Main Camera 없음";
                continue;
            }
            cam.transform.localPosition = pos;
            cam.transform.localRotation = rot;
            cam.fieldOfView = fov;
            cam.nearClipPlane = near;
            cam.farClipPlane = far;
            EditorUtility.SetDirty(cam.transform);
            EditorUtility.SetDirty(cam);
            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow != null)
            {
                SerializedObject so = new SerializedObject(follow);
                so.FindProperty("offset").vector3Value = offset;
                so.FindProperty("smoothSpeed").floatValue = smooth;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 층 전용 각도 스크립트 제거
            int removed = 0;
            SceneCameraAngle[] angles = Object.FindObjectsByType<SceneCameraAngle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int a = 0; a < angles.Length; a++)
            {
                Object.DestroyImmediate(angles[a]);
                removed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            msg += "\n- " + scene.name + ": 마을과 같게 맞춤" + (removed > 0 ? " (SceneCameraAngle " + removed + "개 제거)" : "");
        }

        if (string.IsNullOrEmpty(startScene) == false)
        {
            EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);
        }
        Debug.Log(msg);
    }

    private static Camera FindMainCamera()
    {
        GameObject go = GameObject.FindWithTag("MainCamera");
        if (go == null)
        {
            return null;
        }
        return go.GetComponent<Camera>();
    }
}
