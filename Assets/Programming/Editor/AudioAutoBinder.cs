/*
 * AudioAutoBinder.cs
 * 메뉴 Yggdrasil/사운드 파일 자동 연결 (Planning/SFX)
 * Assets/Planning/SFX 폴더의 소리 파일을 이름으로 찾아 AudioManager(GameCore 프리팹)에 연결한다 (12.09)
 *   BGM_이름.wav 는 배경음 목록에, SFX_이름.wav 는 효과음 목록에 (이름은 BGMTrack, SFXClip 과 같아야 함)
 *  - 이미 연결된 효과음의 볼륨, 음높이 설정은 유지
 *  - 파일이 없는 이름은 건너뛰고 Console 에 목록으로 알려 줌
 *  - 새 소리 파일을 넣을 때마다 다시 누르면 된다
 *  - 위험: 씬의 GameCore 가 소리 목록을 따로 덮어쓰고 있으면 프리팹 목록이 무시됨 (Title, Town 에서 실제로 있었음)
 *    그래서 씬들을 열어 AudioManager 덮어쓰기를 지우고 저장한다
 * 담당: 김보민
 */

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AudioAutoBinder
{
    private const string SOUND_FOLDER = "Assets/Planning/SFX";
    private const string GAMECORE_PREFAB = "Assets/Programming/Prefabs/GameCore.prefab";

    // 찾아볼 확장자 (wav 우선)
    private static readonly string[] EXTENSIONS = { ".wav", ".ogg", ".mp3" };

    [MenuItem("Yggdrasil/사운드 파일 자동 연결 (Planning/SFX)")]
    private static void Bind()
    {
        if (EditorApplication.isPlaying == true)
        {
            Debug.LogWarning("[사운드 연결] 플레이를 멈춘 뒤 실행하세요");
            return;
        }

        AssetDatabase.Refresh();

        GameObject root = PrefabUtility.LoadPrefabContents(GAMECORE_PREFAB);
        if (root == null)
        {
            Debug.LogWarning("[사운드 연결] GameCore 프리팹을 찾지 못함: " + GAMECORE_PREFAB);
            return;
        }

        AudioManager manager = root.GetComponentInChildren<AudioManager>(true);
        if (manager == null)
        {
            Debug.LogWarning("[사운드 연결] GameCore 프리팹에 AudioManager 가 없음");
            PrefabUtility.UnloadPrefabContents(root);
            return;
        }

        SerializedObject so = new SerializedObject(manager);
        List<string> bgmFound = new List<string>();
        List<string> bgmMissing = new List<string>();
        List<string> sfxFound = new List<string>();
        List<string> sfxMissing = new List<string>();

        BindBgm(so.FindProperty("bgmEntries"), bgmFound, bgmMissing);
        BindSfx(so.FindProperty("sfxEntries"), sfxFound, sfxMissing);

        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, GAMECORE_PREFAB);
        PrefabUtility.UnloadPrefabContents(root);

        int nReverted = RevertSceneOverrides();

        string msg = "[사운드 연결] 씬 덮어쓰기 정리 " + nReverted + "곳 / 배경음 " + bgmFound.Count + "개, 효과음 " + sfxFound.Count + "개 연결";
        msg += "\n- 연결된 배경음: " + string.Join(", ", bgmFound);
        msg += "\n- 연결된 효과음: " + string.Join(", ", sfxFound);
        msg += "\n- 파일 없는 배경음: " + string.Join(", ", bgmMissing);
        msg += "\n- 파일 없는 효과음: " + string.Join(", ", sfxMissing);
        Debug.Log(msg);
    }

    // 씬마다 GameCore 의 AudioManager 덮어쓰기(소리 목록)를 지워 프리팹 값을 쓰게 함
    private static int RevertSceneOverrides()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
        {
            return 0;
        }

        string[] scenes = { "Assets/Scenes/Title.unity", "Assets/Scenes/Town.unity", "Assets/Scenes/Floor_1.unity", "Assets/Scenes/Floor_2.unity", "Assets/Scenes/Floor_3.unity" };
        string original = SceneManager.GetActiveScene().path;
        int nCount = 0;

        for (int i = 0; i < scenes.Length; i++)
        {
            Scene scene = EditorSceneManager.OpenScene(scenes[i], OpenSceneMode.Single);
            bool bChanged = false;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                AudioManager[] managers = roots[r].GetComponentsInChildren<AudioManager>(true);
                for (int m = 0; m < managers.Length; m++)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(managers[m]) == false)
                    {
                        continue;
                    }
                    PrefabUtility.RevertObjectOverride(managers[m], InteractionMode.AutomatedAction);
                    bChanged = true;
                    nCount++;
                }
            }
            if (bChanged == true)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        if (string.IsNullOrEmpty(original) == false)
        {
            EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        }
        return nCount;
    }

    // 배경음 목록 다시 채우기
    private static void BindBgm(SerializedProperty list, List<string> found, List<string> missing)
    {
        if (list == null)
        {
            return;
        }
        list.ClearArray();

        Array values = Enum.GetValues(typeof(BGMTrack));
        for (int i = 0; i < values.Length; i++)
        {
            BGMTrack track = (BGMTrack)values.GetValue(i);
            if (track == BGMTrack.None)
            {
                continue;
            }
            AudioClip clip = FindClip("BGM_" + track.ToString());
            if (clip == null)
            {
                missing.Add(track.ToString());
                continue;
            }

            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            SerializedProperty entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("track").enumValueIndex = Array.IndexOf(values, track);
            entry.FindPropertyRelative("clip").objectReferenceValue = clip;
            found.Add(track.ToString());
        }
    }

    // 효과음 목록 다시 채우기 (기존 볼륨, 음높이는 유지)
    private static void BindSfx(SerializedProperty list, List<string> found, List<string> missing)
    {
        if (list == null)
        {
            return;
        }

        // 기존 설정 기억 (enum 번호 기준)
        Dictionary<int, float[]> oldSettings = new Dictionary<int, float[]>();
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty old = list.GetArrayElementAtIndex(i);
            int nKey = old.FindPropertyRelative("sfx").intValue;
            float[] values = new float[3];
            values[0] = old.FindPropertyRelative("volume").floatValue;
            values[1] = old.FindPropertyRelative("pitchMin").floatValue;
            values[2] = old.FindPropertyRelative("pitchMax").floatValue;
            oldSettings[nKey] = values;
        }
        list.ClearArray();

        Array enumValues = Enum.GetValues(typeof(SFXClip));
        for (int i = 0; i < enumValues.Length; i++)
        {
            SFXClip sfx = (SFXClip)enumValues.GetValue(i);
            AudioClip clip = FindClip("SFX_" + sfx.ToString());
            if (clip == null)
            {
                missing.Add(sfx.ToString());
                continue;
            }

            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            SerializedProperty entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("sfx").intValue = (int)sfx;
            entry.FindPropertyRelative("clip").objectReferenceValue = clip;

            float[] kept = null;
            if (oldSettings.TryGetValue((int)sfx, out kept) == true)
            {
                entry.FindPropertyRelative("volume").floatValue = kept[0];
                entry.FindPropertyRelative("pitchMin").floatValue = kept[1];
                entry.FindPropertyRelative("pitchMax").floatValue = kept[2];
            }
            else
            {
                entry.FindPropertyRelative("volume").floatValue = 1f;
                entry.FindPropertyRelative("pitchMin").floatValue = 1f;
                entry.FindPropertyRelative("pitchMax").floatValue = 1f;
            }
            found.Add(sfx.ToString());
        }
    }

    // 폴더에서 이름이 같은 소리 파일 찾기
    private static AudioClip FindClip(string sName)
    {
        for (int i = 0; i < EXTENSIONS.Length; i++)
        {
            string path = SOUND_FOLDER + "/" + sName + EXTENSIONS[i];
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null)
            {
                return clip;
            }
        }
        return null;
    }
}
