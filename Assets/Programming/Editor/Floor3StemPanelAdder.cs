/*
 * Floor3StemPanelAdder.cs
 * 메뉴 Yggdrasil/3층 줄기에 윗층으로, 마을로 선택창 넣기
 * 2층의 줄기 위/아래 선택창을 3층 Canvas 에 복사하고 3층 줄기(올라가기 전용)에 연결
 * 3층에서는 창이 열릴 때 버튼 글자가 윗층으로/마을로 로 바뀜 (StemChoicePanelUI)
 * 다시 실행하면 이전에 복사한 창을 지우고 새로 넣음
 * 담당: 김보민 (12.08)
 */

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Floor3StemPanelAdder
{
    private const string FLOOR2_PATH = "Assets/Scenes/Floor_2.unity";
    private const string FLOOR3_PATH = "Assets/Scenes/Floor_3.unity";
    private const string COPY_NAME = "StemChoicePanel_Floor3";

    [MenuItem("Yggdrasil/3층 줄기에 윗층으로, 마을로 선택창 넣기")]
    public static void Run()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return;
        }

        Scene floor3 = EditorSceneManager.OpenScene(FLOOR3_PATH, OpenSceneMode.Single);
        Scene floor2 = EditorSceneManager.OpenScene(FLOOR2_PATH, OpenSceneMode.Additive);

        // 2층 선택창 찾기
        StemChoicePanelUI source = FindInScene<StemChoicePanelUI>(floor2);
        if (source == null)
        {
            Debug.LogError("[3층선택창] 2층에서 StemChoicePanelUI 를 못 찾음");
            EditorSceneManager.CloseScene(floor2, true);
            return;
        }

        // 3층 루트 Canvas 찾기
        Canvas canvas = FindRootCanvas(floor3);
        if (canvas == null)
        {
            Debug.LogError("[3층선택창] 3층에서 Canvas 를 못 찾음");
            EditorSceneManager.CloseScene(floor2, true);
            return;
        }

        // 이전 복사본 지우기
        Transform old = canvas.transform.Find(COPY_NAME);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        // 복사해서 3층 Canvas 아래에 넣기 (위치, 크기 그대로)
        GameObject copy = Object.Instantiate(source.gameObject, canvas.transform, false);
        copy.name = COPY_NAME;
        RectTransform srcRect = source.GetComponent<RectTransform>();
        RectTransform dstRect = copy.GetComponent<RectTransform>();
        if (srcRect != null && dstRect != null)
        {
            dstRect.anchorMin = srcRect.anchorMin;
            dstRect.anchorMax = srcRect.anchorMax;
            dstRect.pivot = srcRect.pivot;
            dstRect.anchoredPosition = srcRect.anchoredPosition;
            dstRect.sizeDelta = srcRect.sizeDelta;
            dstRect.localScale = srcRect.localScale;
        }
        copy.transform.SetAsLastSibling();

        // 2층 오브젝트를 가리키던 버튼 연결은 지움 (버튼 동작은 StemChoicePanelUI 가 코드로 연결)
        Button[] buttons = copy.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            SerializedObject soButton = new SerializedObject(buttons[i]);
            SerializedProperty calls = soButton.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                calls.arraySize = 0;
                soButton.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        copy.SetActive(false);

        // 3층 줄기에 연결
        int nLinked = 0;
        StemConnector[] stems = Object.FindObjectsByType<StemConnector>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < stems.Length; i++)
        {
            if (stems[i].gameObject.scene != floor3)
            {
                continue;
            }
            SerializedObject soStem = new SerializedObject(stems[i]);
            SerializedProperty panel = soStem.FindProperty("directionChoicePanel");
            panel.objectReferenceValue = copy;
            soStem.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(stems[i]);
            nLinked++;
            Debug.Log("[3층선택창] 줄기 연결: " + stems[i].gameObject.name + " (" + stems[i].Mode + ")");
        }

        EditorSceneManager.CloseScene(floor2, true);
        EditorSceneManager.MarkSceneDirty(floor3);
        EditorSceneManager.SaveScene(floor3);
        Debug.Log("[3층선택창] 완료: 줄기 " + nLinked + "개 연결, Floor_3 저장");
    }

    // 씬 안에서 컴포넌트 찾기 (꺼진 것 포함)
    private static T FindInScene<T>(Scene _scene) where T : Component
    {
        GameObject[] roots = _scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            T found = roots[i].GetComponentInChildren<T>(true);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    // 씬의 루트 Canvas (이름이 Canvas 인 것 우선)
    private static Canvas FindRootCanvas(Scene _scene)
    {
        GameObject[] roots = _scene.GetRootGameObjects();
        Canvas fallback = null;
        for (int i = 0; i < roots.Length; i++)
        {
            Canvas c = roots[i].GetComponent<Canvas>();
            if (c == null)
            {
                continue;
            }
            if (roots[i].name == "Canvas")
            {
                return c;
            }
            if (fallback == null)
            {
                fallback = c;
            }
        }
        return fallback;
    }
}
#endif
