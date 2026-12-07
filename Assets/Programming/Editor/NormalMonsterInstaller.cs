/*
 * NormalMonsterInstaller.cs
 * 메뉴 Yggdrasil/일반 몬스터 새 모델 적용 (2층 공룡, 거북이 / 3층 거미, 박쥐)
 * 아트에서 받은 일반 몬스터(대기/달리기/공격 fbx)를 몬스터 프리팹에 연결한다
 *  - Dragon       에서 Enemy_Normal(2_1) (공룡)
 *  - StoneTurtle  에서 Enemy_Normal(2_2) (거북이)
 *  - Spider       에서 Enemy_Normal(3_1) (거미, 없으면 2_1 을 복사해 새로 만듦)
 *  - Bat          에서 Enemy_Normal(3_2) (박쥐, 없으면 2_1 을 복사해 새로 만듦. Monster 테이블에 행이 있어야 AI 가 움직임)
 * 하는 일
 *  1. fbx 가져오기 설정: Generic 리그, 대기 모델의 아바타를 달리기/공격이 같이 씀, 대기/달리기는 반복
 *  2. 몬스터마다 컨트롤러(Idle, Run, Attack / IsWalking, IsAttacking) 생성
 *  3. 프리팹 안 예전 모델을 새 대기 모델로 바꿈 (위치/회전 유지, 키는 예전 모델에 맞춤), 재질 연결
 * 메뉴 Yggdrasil/3층 스폰 포인트를 3층 몬스터로 (Floor_3 씬을 연 상태에서)
 *  - 스폰 포인트의 2층 몬스터 칸을 3층 몬스터로 바꾼다 (2_1 은 거미, 2_2 는 박쥐)
 * 담당: 김보민
 */

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NormalMonsterInstaller
{
    private const string MODEL_ROOT = "Assets/Art/ModelingRigging/Models/Monster/Normal/";
    private const string PREFAB_ROOT = "Assets/Programming/Prefabs/Dungeon/Enemy/";
    private const string MONSTER_MAT_ROOT = "Assets/Art/ModelingRigging/Models/Monster/";

    private class Entry
    {
        public string folder;
        public string idle;
        public string run;
        public string attack;
        public string prefab;
        public string material;   // 비우면 fbx 안 재질 그대로
    }

    private static List<Entry> Entries()
    {
        List<Entry> list = new List<Entry>();
        list.Add(Make("Dragon", "Dragon_Idle", "Dragon_run", "Dragon_Attack", "Floor_2/Enemy_Normal(2_1).prefab", MONSTER_MAT_ROOT + "2nd Floor Monster 1.mat"));
        list.Add(Make("StoneTurtle", "stone_turtle_Idle", "stone_turtle_run", "stone_turtle_Attack", "Floor_2/Enemy_Normal(2_2).prefab", MONSTER_MAT_ROOT + "2nd Floor Monster 2.mat"));
        list.Add(Make("Spider", "spider_Idle", "spider_Run", "spider_Attack", "Floor_3/Enemy_Normal(3_1).prefab", MODEL_ROOT + "Spider/Spider.mat"));
        list.Add(Make("Bat", "Bat_Idle", "Bat_run", "Bat_Attack", "Floor_3/Enemy_Normal(3_2).prefab", ""));
        return list;
    }

    private static Entry Make(string folder, string idle, string run, string attack, string prefab, string material)
    {
        Entry e = new Entry();
        e.folder = folder;
        e.idle = idle;
        e.run = run;
        e.attack = attack;
        e.prefab = prefab;
        e.material = material;
        return e;
    }

    [MenuItem("Yggdrasil/일반 몬스터 새 모델 적용 (2층 공룡, 거북이 / 3층 거미, 박쥐)")]
    private static void Install()
    {
        EnsureSpiderMaterial();
        string msg = "[일반몬스터]";
        List<Entry> list = Entries();
        for (int i = 0; i < list.Count; i++)
        {
            msg += "\n- " + InstallOne(list[i]);
        }
        AssetDatabase.SaveAssets();
        Debug.Log(msg + "\n다음: 던전에서 몬스터 동작 확인. Floor_3 는 '3층 스폰 포인트를 3층 몬스터로' 메뉴도 실행");
    }

    // 거미 재질 (받은 텍스처로)
    private static void EnsureSpiderMaterial()
    {
        string matPath = MODEL_ROOT + "Spider/Spider.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null)
        {
            return;
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MODEL_ROOT + "Spider/Spider_Texture.png");
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            return;
        }
        Material mat = new Material(lit);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
        }
        mat.SetFloat("_Smoothness", 0.1f);
        AssetDatabase.CreateAsset(mat, matPath);
    }

    private static string InstallOne(Entry e)
    {
        string dir = MODEL_ROOT + e.folder + "/";
        string idlePath = dir + e.idle + ".fbx";
        string runPath = dir + e.run + ".fbx";
        string attackPath = dir + e.attack + ".fbx";

        // 1. 가져오기 설정
        Avatar avatar = SetupImporter(idlePath, null, true);
        if (avatar == null)
        {
            return e.folder + ": 대기 fbx 를 못 찾음 (" + idlePath + ")";
        }
        SetupImporter(runPath, avatar, true);
        SetupImporter(attackPath, avatar, false);

        AnimationClip idleClip = FirstClip(idlePath);
        AnimationClip runClip = FirstClip(runPath);
        AnimationClip attackClip = FirstClip(attackPath);
        if (idleClip == null)
        {
            return e.folder + ": 대기 동작을 못 찾음";
        }

        // 2. 컨트롤러
        string ctrlPath = dir + e.folder + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle", new Vector3(300f, 100f, 0f));
        idle.motion = idleClip;
        sm.defaultState = idle;
        AnimatorState run = sm.AddState("Run", new Vector3(550f, 100f, 0f));
        run.motion = runClip != null ? runClip : idleClip;
        AnimatorState attack = sm.AddState("Attack", new Vector3(425f, 250f, 0f));
        attack.motion = attackClip != null ? attackClip : idleClip;

        AddTransition(idle, run, "IsWalking", true);
        AddTransition(run, idle, "IsWalking", false);
        AddTransition(idle, attack, "IsAttacking", true);
        AddTransition(run, attack, "IsAttacking", true);
        AddTransition(attack, idle, "IsAttacking", false);

        // 3. 프리팹
        string prefabPath = PREFAB_ROOT + e.prefab;
        bool created = false;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
        {
            string folder = System.IO.Path.GetDirectoryName(prefabPath).Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder) == false)
            {
                AssetDatabase.CreateFolder(PREFAB_ROOT.TrimEnd('/'), System.IO.Path.GetFileName(folder));
            }
            AssetDatabase.CopyAsset(PREFAB_ROOT + "Floor_2/Enemy_Normal(2_1).prefab", prefabPath);
            created = true;
        }

        GameObject idleModel = AssetDatabase.LoadAssetAtPath<GameObject>(idlePath);
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        root.name = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
        Animator oldAnim = root.GetComponentInChildren<Animator>(true);
        Transform oldModel = oldAnim != null ? DirectChild(root.transform, oldAnim.transform) : null;

        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;
        float oldHeight = 0f;
        if (oldModel != null)
        {
            pos = oldModel.localPosition;
            rot = oldModel.localRotation;
            oldHeight = Height(oldModel);
        }

        GameObject newModel = (GameObject)PrefabUtility.InstantiatePrefab(idleModel, root.transform);
        newModel.transform.localPosition = pos;
        newModel.transform.localRotation = rot;
        float newHeight = Height(newModel.transform);
        if (oldHeight > 0.01f && newHeight > 0.01f)
        {
            newModel.transform.localScale = newModel.transform.localScale * (oldHeight / newHeight);
        }
        if (oldModel != null)
        {
            Object.DestroyImmediate(oldModel.gameObject);
        }

        Animator anim = newModel.GetComponent<Animator>();
        if (anim == null)
        {
            anim = newModel.AddComponent<Animator>();
        }
        anim.runtimeAnimatorController = ctrl;
        anim.avatar = avatar;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (string.IsNullOrEmpty(e.material) == false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(e.material);
            if (mat != null)
            {
                Renderer[] rends = newModel.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    Material[] mats = rends[r].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        mats[m] = mat;
                    }
                    rends[r].sharedMaterials = mats;
                }
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        return e.folder + ": " + System.IO.Path.GetFileNameWithoutExtension(prefabPath) + (created == true ? " (새로 만듦)" : "") + " 에 연결";
    }

    // fbx 가져오기 설정. sourceAvatar 가 없으면 이 모델로 아바타를 만들고 돌려줌
    private static Avatar SetupImporter(string path, Avatar sourceAvatar, bool loop)
    {
        ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null)
        {
            return null;
        }
        imp.animationType = ModelImporterAnimationType.Generic;
        if (sourceAvatar == null)
        {
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
        else
        {
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = sourceAvatar;
        }
        imp.importAnimation = true;
        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = loop;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < all.Length; i++)
        {
            Avatar a = all[i] as Avatar;
            if (a != null)
            {
                return a;
            }
        }
        return sourceAvatar;
    }

    private static AnimationClip FirstClip(string path)
    {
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

    private static void AddTransition(AnimatorState from, AnimatorState to, string param, bool value)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.1f;
        t.AddCondition(value == true ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
    }

    private static Transform DirectChild(Transform root, Transform t)
    {
        Transform cur = t;
        while (cur.parent != null && cur.parent != root)
        {
            cur = cur.parent;
        }
        return cur == root ? null : cur;
    }

    private static float Height(Transform t)
    {
        Renderer[] rends = t.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0)
        {
            return 0f;
        }
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
        {
            b.Encapsulate(rends[i].bounds);
        }
        return b.size.y;
    }

    [MenuItem("Yggdrasil/3층 스폰 포인트를 3층 몬스터로")]
    private static void SwapFloor3Spawns()
    {
        GameObject p21 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_2/Enemy_Normal(2_1).prefab");
        GameObject p22 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_2/Enemy_Normal(2_2).prefab");
        GameObject p31 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_3/Enemy_Normal(3_1).prefab");
        GameObject p32 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_3/Enemy_Normal(3_2).prefab");
        if (p31 == null)
        {
            // 아직 새 모델 적용을 안 했으면 먼저 자동 실행
            Debug.Log("[3층스폰] 3층 몬스터 프리팹이 없어서 '일반 몬스터 새 모델 적용' 을 먼저 실행");
            Install();
            AssetDatabase.Refresh();
            p31 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_3/Enemy_Normal(3_1).prefab");
            p32 = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_ROOT + "Floor_3/Enemy_Normal(3_2).prefab");
        }
        if (p31 == null)
        {
            Debug.LogError("[3층스폰] 새 모델 적용 후에도 3층 몬스터 프리팹이 없음. 위쪽 [일반몬스터] 로그 확인");
            return;
        }
        if (p32 == null)
        {
            p32 = p31;
        }
        SpawnPoint[] points = Object.FindObjectsByType<SpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int changed = 0;
        for (int i = 0; i < points.Length; i++)
        {
            SerializedObject so = new SerializedObject(points[i]);
            SerializedProperty list = so.FindProperty("enemyEntries");
            for (int k = 0; k < list.arraySize; k++)
            {
                SerializedProperty prefab = list.GetArrayElementAtIndex(k).FindPropertyRelative("prefab");
                if (prefab.objectReferenceValue == p21)
                {
                    prefab.objectReferenceValue = p31;
                    changed++;
                }
                else if (prefab.objectReferenceValue == p22)
                {
                    prefab.objectReferenceValue = p32;
                    changed++;
                }
            }
            so.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[3층스폰] 스폰 포인트 " + points.Length + "개에서 " + changed + "칸을 3층 몬스터로 바꿈. 확인 후 Ctrl+S");
    }
}
