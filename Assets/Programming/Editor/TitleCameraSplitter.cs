/*
 * TitleCameraSplitter.cs
 * 메뉴 Yggdrasil/타이틀 카메라 따로 만들기 (마을 카메라와 분리)
 * 문제: 타이틀 씬 GameCore 의 Main Camera 에 타이틀 화면 값을 직접 넣으면, GameCore 가 마을까지 넘어가서 마을 카메라도 바뀜
 * 하는 일
 *  - 타이틀 씬에 타이틀 전용 카메라(TitleCamera)를 새로 만들고 지금 타이틀 화면 값(위치, 각도, 시야각, 설정)을 옮긴다
 *  - GameCore 의 Main Camera 는 마을과 같은 값으로 되돌린다 (각도 60, 90, 0 / 위치와 시야각은 프리팹 값 / 멀리 보기 1000)
 *  - 예전에 붙였던 TitleCameraRotator 는 지운다 (도는 시간은 TitleCamera 로 옮김)
 * 앞으로 타이틀 화면은 TitleCamera 오브젝트만 고치면 된다. 마을 카메라에는 영향 없음
 * Title 씬을 열어 실행, 확인 후 Ctrl+S
 * 담당: 김보민 (씬 데이터만 수정)
 */

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TitleCameraSplitter
{
    private const string NEW_NAME = "TitleCamera";
    private static readonly Vector3 GAME_EULER = new Vector3(60f, 90f, 0f);
    private const float GAME_FAR = 1000f;

    [MenuItem("Yggdrasil/타이틀 카메라 따로 만들기 (마을 카메라와 분리)")]
    private static void Split()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "Title")
        {
            Debug.LogError("[타이틀카메라] Title 씬을 열고 실행");
            return;
        }
        if (FindRoot(scene, NEW_NAME) != null)
        {
            Debug.LogWarning("[타이틀카메라] 이미 TitleCamera 가 있음. 타이틀 화면은 그 오브젝트를 고치면 됨");
            return;
        }
        GameObject camGo = GameObject.FindWithTag("MainCamera");
        Camera cam = camGo != null ? camGo.GetComponent<Camera>() : null;
        if (cam == null)
        {
            Debug.LogError("[타이틀카메라] Main Camera 를 못 찾음");
            return;
        }

        // 1. 타이틀 화면 값 (예전 TitleCameraRotator 가 있으면 그 값이 타이틀 값)
        Vector3 titlePos = cam.transform.position;
        Vector3 titleEuler = cam.transform.eulerAngles;
        float titleFov = cam.fieldOfView;
        float turn = 0f;
        TitleCameraRotator[] olds = Object.FindObjectsByType<TitleCameraRotator>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < olds.Length; i++)
        {
            SerializedObject so = new SerializedObject(olds[i]);
            if (so.FindProperty("useStartRotation").boolValue == true)
            {
                titlePos = so.FindProperty("startPosition").vector3Value;
                titleEuler = so.FindProperty("startEuler").vector3Value;
                float fov = so.FindProperty("startFov").floatValue;
                if (fov > 0f)
                {
                    titleFov = fov;
                }
            }
            turn = so.FindProperty("secondsPerTurn").floatValue;
            Undo.DestroyObjectImmediate(olds[i]);
        }

        // 2. 타이틀 전용 카메라 만들기 (지금 카메라 설정 복사)
        GameObject go = new GameObject(NEW_NAME);
        Undo.RegisterCreatedObjectUndo(go, "타이틀 카메라 만들기");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = titlePos;
        go.transform.rotation = Quaternion.Euler(titleEuler);
        Camera titleCam = go.AddComponent<Camera>();
        EditorUtility.CopySerialized(cam, titleCam);
        titleCam.fieldOfView = titleFov;
        CopyUrpData(camGo, go);
        TitleCamera tc = go.AddComponent<TitleCamera>();
        SerializedObject tso = new SerializedObject(tc);
        tso.FindProperty("secondsPerTurn").floatValue = turn;
        tso.ApplyModifiedPropertiesWithoutUndo();

        // 3. 게임 카메라는 마을과 같은 값으로
        if (PrefabUtility.IsPartOfPrefabInstance(cam) == true)
        {
            PrefabUtility.RevertObjectOverride(cam.transform, InteractionMode.UserAction);
            PrefabUtility.RevertObjectOverride(cam, InteractionMode.UserAction);
        }
        Undo.RecordObject(cam.transform, "타이틀 카메라 만들기");
        Undo.RecordObject(cam, "타이틀 카메라 만들기");
        cam.transform.localRotation = Quaternion.Euler(GAME_EULER);
        cam.farClipPlane = GAME_FAR;

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = go;
        Debug.Log("[타이틀카메라] 완료: TitleCamera 만듦 (위치 " + titlePos.ToString("F2") + ", 각도 " + titleEuler.ToString("F2") + ", 시야각 " + titleFov.ToString("0") + ")\n앞으로 타이틀 화면은 TitleCamera 만 고치면 됨. GameCore 의 Main Camera 는 건드리지 말 것. 확인 후 Ctrl+S");
    }

    // URP 카메라 추가 설정(후처리 등) 복사 (패키지 타입 직접 참조 안 하려고 이름으로)
    private static void CopyUrpData(GameObject from, GameObject to)
    {
        Component[] comps = from.GetComponents<Component>();
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i] == null || comps[i].GetType().Name != "UniversalAdditionalCameraData")
            {
                continue;
            }
            Component dst = to.GetComponent(comps[i].GetType());
            if (dst == null)
            {
                dst = to.AddComponent(comps[i].GetType());
            }
            EditorUtility.CopySerialized(comps[i], dst);
        }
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
