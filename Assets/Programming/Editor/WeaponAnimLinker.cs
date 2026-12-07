/*
 * WeaponAnimLinker.cs
 * 메뉴 Yggdrasil/무기별 플레이어 동작 연결
 * 정건희 요청: 걷기, 뛰기, 공격은 무기별로 다르게, 피격과 죽음은 모두 같은 것
 * 폴더 규칙 (Animation/Player 아래)
 *   Dagger/Walk.fbx, Dagger/Run.fbx, Dagger/Attack.fbx   단검
 *   Sword/Walk.fbx,  Sword/Run.fbx,  Sword/Attack.fbx    장검
 *   Spear/Walk.fbx,  Spear/Run.fbx,  Spear/Attack.fbx    창
 *  - 동작 fbx 를 휴머노이드로, 걷기와 뛰기는 반복으로 설정
 *  - Player_Dagger / Player_Sword / Player_Spear 오버라이드 컨트롤러의 Walk, Run, Attack 칸에 연결
 *  - Idle, Attacked, Death 칸은 비워 둔다 (기본 Player 컨트롤러 동작을 모든 무기가 같이 씀)
 *  - 없는 파일은 건너뛰고 Console 에 알려 준다
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class WeaponAnimLinker
{
    private const string DIR = "Assets/Art/ModelingRigging/Animation/Player/";
    private static readonly string[] WEAPONS = { "Dagger", "Sword", "Spear" };
    private static readonly string[] SLOTS = { "Walk", "Run", "Attack" };

    [MenuItem("Yggdrasil/무기별 플레이어 동작 연결")]
    private static void Link()
    {
        string msg = "[무기동작]";
        for (int w = 0; w < WEAPONS.Length; w++)
        {
            string ocPath = DIR + "Player_" + WEAPONS[w] + ".overrideController";
            AnimatorOverrideController oc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ocPath);
            if (oc == null)
            {
                msg += "\n- 오버라이드 컨트롤러 없음: " + ocPath;
                continue;
            }
            List<KeyValuePair<AnimationClip, AnimationClip>> pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(oc.overridesCount);
            oc.GetOverrides(pairs);
            for (int s = 0; s < SLOTS.Length; s++)
            {
                string fbx = DIR + WEAPONS[w] + "/" + SLOTS[s] + ".fbx";
                bool loop = SLOTS[s] != "Attack";
                AnimationClip clip = SetupAndLoad(fbx, loop);
                if (clip == null)
                {
                    msg += "\n- " + WEAPONS[w] + " " + SLOTS[s] + ": 파일 없음 (" + fbx + ")";
                    continue;
                }
                int idx = FindSlot(pairs, SLOTS[s]);
                if (idx < 0)
                {
                    msg += "\n- " + WEAPONS[w] + " " + SLOTS[s] + ": 컨트롤러에 그 칸이 없음";
                    continue;
                }
                pairs[idx] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[idx].Key, clip);
                msg += "\n- " + WEAPONS[w] + " " + SLOTS[s] + " 연결";
            }
            oc.ApplyOverrides(pairs);
            EditorUtility.SetDirty(oc);
        }
        AssetDatabase.SaveAssets();
        Debug.Log(msg + "\n피격(Attacked), 죽음(Death), 대기(Idle)는 기본 동작을 모든 무기가 같이 씀");
    }

    // 원본 칸 찾기 (기본 컨트롤러 동작 이름 또는 상태 이름 기준)
    private static int FindSlot(List<KeyValuePair<AnimationClip, AnimationClip>> pairs, string slot)
    {
        for (int i = 0; i < pairs.Count; i++)
        {
            AnimationClip original = pairs[i].Key;
            if (original == null)
            {
                continue;
            }
            string path = AssetDatabase.GetAssetPath(original);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            if (file == slot || original.name == slot)
            {
                return i;
            }
        }
        return -1;
    }

    // 휴머노이드, 반복 설정 후 동작 불러오기
    private static AnimationClip SetupAndLoad(string path, bool loop)
    {
        ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null)
        {
            return null;
        }
        bool dirty = false;
        if (imp.animationType != ModelImporterAnimationType.Human)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            dirty = true;
        }
        ModelImporterClipAnimation[] clips = imp.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = imp.defaultClipAnimations;
        }
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i].loopTime != loop)
            {
                clips[i].loopTime = loop;
                dirty = true;
            }
        }
        if (dirty == true)
        {
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            AnimationClip c = all[i] as AnimationClip;
            if (c != null && c.name.StartsWith("__preview__") == false)
            {
                return c;
            }
        }
        return null;
    }
}
