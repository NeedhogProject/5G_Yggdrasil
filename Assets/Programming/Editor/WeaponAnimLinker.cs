/*
 * WeaponAnimLinker.cs
 * 메뉴 Yggdrasil/무기별 플레이어 동작 연결
 * 정건희 요청: 걷기, 뛰기, 공격, 대기(아이들)는 무기별로, 피격과 죽음은 모두 같은 것
 * 동작은 에셋 Kevin Iglesias / Human Melee Animations FREE (남자 동작) 사용
 *   단검: 한손(1H) 공격, 양손 전투 대기 (12.08 대기만 양손으로 변경)
 *   장검: 양손(2H) 공격, 양손 전투 대기
 *   창  : 장병기(Polearm) 공격, 장병기 전투 대기
 *   뛰기: 에셋의 앞으로 달리기를 세 무기 모두 사용 (무료판에는 무기별 달리기가 없음)
 *   걷기: 에셋에 걷기가 없어서 기본 걷기(Walk.fbx) 그대로
 *  - Player_Dagger / Player_Sword / Player_Spear 오버라이드 컨트롤러의 해당 칸에 연결
 *  - Attacked, Death 칸은 비워 둔다 (기본 Player 컨트롤러 동작을 모든 무기가 같이 씀)
 *  - 대기, 뛰기는 반복, 공격은 한 번만 재생되게 설정
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class WeaponAnimLinker
{
    private const string DIR = "Assets/Art/ModelingRigging/Animation/Player/";
    private const string KI = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
    private const string RUN = KI + "Movement/Run/HumanM@Run01_Forward.fbx";

    // 무기, 칸 이름, 동작 파일, 반복 여부
    private static readonly string[,] MAP =
    {
        { "Dagger", "Idle", KI + "Combat/2H/HumanM@CombatIdle2H01.fbx", "loop" },
        { "Dagger", "Attack", KI + "Combat/1H/HumanM@Attack1H01_R.fbx", "once" },
        { "Dagger", "Run", RUN, "loop" },
        { "Sword", "Idle", KI + "Combat/2H/HumanM@CombatIdle2H01.fbx", "loop" },
        { "Sword", "Attack", KI + "Combat/2H/HumanM@Attack2H01.fbx", "once" },
        { "Sword", "Run", RUN, "loop" },
        { "Spear", "Idle", KI + "Combat/Polearm/HumanM@CombatIdlePolearm01.fbx", "loop" },
        { "Spear", "Attack", KI + "Combat/Polearm/HumanM@AttackPolearm01.fbx", "once" },
        { "Spear", "Run", RUN, "loop" }
    };

    [MenuItem("Yggdrasil/무기별 플레이어 동작 연결")]
    private static void Link()
    {
        string msg = "[무기동작]";
        Dictionary<string, AnimatorOverrideController> ocs = new Dictionary<string, AnimatorOverrideController>();
        Dictionary<string, List<KeyValuePair<AnimationClip, AnimationClip>>> lists = new Dictionary<string, List<KeyValuePair<AnimationClip, AnimationClip>>>();

        for (int i = 0; i < MAP.GetLength(0); i++)
        {
            string weapon = MAP[i, 0];
            string slot = MAP[i, 1];
            string fbx = MAP[i, 2];
            bool loop = MAP[i, 3] == "loop";

            if (ocs.ContainsKey(weapon) == false)
            {
                string ocPath = DIR + "Player_" + weapon + ".overrideController";
                AnimatorOverrideController oc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ocPath);
                if (oc == null)
                {
                    msg += "\n- 오버라이드 컨트롤러 없음: " + ocPath;
                    continue;
                }
                List<KeyValuePair<AnimationClip, AnimationClip>> pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(oc.overridesCount);
                oc.GetOverrides(pairs);
                ocs[weapon] = oc;
                lists[weapon] = pairs;
            }

            AnimationClip clip = SetupAndLoad(fbx, loop);
            if (clip == null)
            {
                msg += "\n- " + weapon + " " + slot + ": 파일 없음 (" + fbx + ")";
                continue;
            }
            List<KeyValuePair<AnimationClip, AnimationClip>> list = lists[weapon];
            int idx = FindSlot(list, slot);
            if (idx < 0)
            {
                msg += "\n- " + weapon + " " + slot + ": 컨트롤러에 그 칸이 없음";
                continue;
            }
            list[idx] = new KeyValuePair<AnimationClip, AnimationClip>(list[idx].Key, clip);
            msg += "\n- " + weapon + " " + slot + ": " + System.IO.Path.GetFileNameWithoutExtension(fbx);
        }

        foreach (KeyValuePair<string, AnimatorOverrideController> pair in ocs)
        {
            pair.Value.ApplyOverrides(lists[pair.Key]);
            EditorUtility.SetDirty(pair.Value);
        }
        AssetDatabase.SaveAssets();
        Debug.Log(msg + "\n걷기, 피격(Attacked), 죽음(Death)은 기본 동작을 모든 무기가 같이 씀");
    }

    // 원본 칸 찾기 (기본 컨트롤러 동작 파일 이름 기준, 예: Idle.fbx 의 Idle (1) 은 Idle)
    private static int FindSlot(List<KeyValuePair<AnimationClip, AnimationClip>> pairs, string slot)
    {
        for (int i = 0; i < pairs.Count; i++)
        {
            AnimationClip original = pairs[i].Key;
            if (original == null)
            {
                continue;
            }
            string file = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(original));
            if (file == slot || original.name == slot)
            {
                return i;
            }
        }
        return -1;
    }

    // 휴머노이드 확인, 반복 설정 후 동작 불러오기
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
