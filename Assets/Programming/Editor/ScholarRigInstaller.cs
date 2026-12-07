/*
 * ScholarRigInstaller.cs
 * 메뉴 Yggdrasil/학자 새 모델 적용 (뼈대 + idle)
 * 모델 담당에게 받은 학자_idle.fbx (뼈대와 대기 동작 포함) 를 마을 학자 NPC 에 넣는다
 *  - fbx 설정: Generic, 대기 동작 반복
 *  - Scholar_Idle.controller (Idle 상태 하나) 와 Scholar_Idle.mat (받은 텍스처) 을 만든다
 *  - NPC/NPC_Scholar 아래 예전 모델(ScholarModel)과 같은 자리, 같은 키로 새 모델을 넣고 예전 모델은 끈다
 * Town 씬을 연 상태에서 실행. 실행 후 'NPC 콜라이더 모델에 맞추기' 한 번, Ctrl+S
 * 다시 실행하면 새 모델을 지우고 다시 넣는다. 되돌리려면 Ctrl+Z
 * 담당: 김보민
 */

using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ScholarRigInstaller
{
    private const string FOLDER = "Assets/Art/ModelingRigging/Models/NPC/Scholar/";
    private const string FBX_PATH = FOLDER + "Scholar_Idle.fbx";
    private const string TEX_PATH = FOLDER + "Scholar_Idle_Texture.png";
    private const string MAT_PATH = FOLDER + "Scholar_Idle.mat";
    private const string CTRL_PATH = FOLDER + "Scholar_Idle.controller";
    private const string OLD_NAME = "ScholarModel";
    private const string NEW_NAME = "ScholarModel_Rig";
    private const string UNDO_NAME = "학자 새 모델 적용";

    [MenuItem("Yggdrasil/학자 새 모델 적용 (뼈대 + idle)")]
    private static void Install()
    {
        GameObject scholar = FindScholar();
        if (scholar == null)
        {
            Debug.LogError("[학자모델] NPC/NPC_Scholar 를 못 찾음 (Town 씬을 열고 실행)");
            return;
        }

        SetupImporter();
        AnimationClip clip = FindClip();
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
        if (asset == null || clip == null)
        {
            Debug.LogError("[학자모델] 학자 fbx 또는 동작을 못 찾음: " + FBX_PATH + " (Ctrl+R 후 다시)");
            return;
        }
        Material mat = MakeMaterial();
        AnimatorController ctrl = MakeController(clip);

        // 예전 새 모델이 있으면 지움 (다시 실행용)
        Transform prev = scholar.transform.Find(NEW_NAME);
        if (prev != null)
        {
            Undo.DestroyObjectImmediate(prev.gameObject);
        }

        // 기준이 될 예전 모델
        Transform old = scholar.transform.Find(OLD_NAME);
        Bounds oldBounds = new Bounds();
        bool hasOld = false;
        if (old != null)
        {
            bool wasActive = old.gameObject.activeSelf;
            // 꺼져 있으면 잠깐 켜서 크기 재기
            if (wasActive == false)
            {
                old.gameObject.SetActive(true);
            }
            hasOld = TryGetBounds(old.gameObject, out oldBounds);
            if (wasActive == false)
            {
                old.gameObject.SetActive(false);
            }
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, scholar.scene);
        Undo.RegisterCreatedObjectUndo(model, UNDO_NAME);
        model.name = NEW_NAME;
        model.transform.SetParent(scholar.transform, false);
        if (old != null)
        {
            model.transform.localPosition = old.localPosition;
            model.transform.localRotation = old.localRotation;
        }
        else
        {
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
        }

        // 재질
        Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            Material[] mats = rends[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                mats[m] = mat;
            }
            rends[i].sharedMaterials = mats;
        }

        // 애니메이터
        Animator anim = model.GetComponent<Animator>();
        if (anim == null)
        {
            anim = model.AddComponent<Animator>();
        }
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // 키와 발 높이를 예전 모델에 맞춤
        string sizeMsg = "예전 모델이 없어서 크기는 그대로";
        if (hasOld == true)
        {
            Bounds nb;
            if (TryGetBounds(model, out nb) == true && nb.size.y > 0.01f)
            {
                float ratio = oldBounds.size.y / nb.size.y;
                model.transform.localScale = model.transform.localScale * ratio;
                Bounds after;
                TryGetBounds(model, out after);
                Vector3 p = model.transform.position;
                p.y += oldBounds.min.y - after.min.y;
                model.transform.position = p;
                sizeMsg = "키 " + oldBounds.size.y.ToString("0.00") + "m 로 맞춤 (배율 " + ratio.ToString("0.000") + ")";
            }
        }

        // 가로 위치는 NPC_Scholar 위치 한가운데로 (상호작용 범위와 맞춤)
        Bounds placed;
        if (TryGetBounds(model, out placed) == true)
        {
            Vector3 p = model.transform.position;
            p.x += scholar.transform.position.x - placed.center.x;
            p.z += scholar.transform.position.z - placed.center.z;
            model.transform.position = p;
        }

        // 예전 모델 끄기
        if (old != null && old.gameObject.activeSelf == true)
        {
            Undo.RecordObject(old.gameObject, UNDO_NAME);
            old.gameObject.SetActive(false);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scholar.scene);
        Selection.activeGameObject = model;
        Debug.Log("[학자모델] 완료: " + NEW_NAME + " 넣음, " + sizeMsg + ", 예전 " + OLD_NAME + " 는 꺼 둠\n다음: Yggdrasil/NPC 콜라이더 모델에 맞추기, 플레이로 대기 동작 확인 후 Ctrl+S");
    }

    private static GameObject FindScholar()
    {
        GameObject npc = GameObject.Find("NPC");
        if (npc == null)
        {
            return null;
        }
        // 이름이 NPC_Scholar 또는 Scholar
        Transform t = npc.transform.Find("NPC_Scholar");
        if (t == null)
        {
            t = npc.transform.Find("Scholar");
        }
        if (t == null)
        {
            return null;
        }
        return t.gameObject;
    }

    // fbx 가져오기 설정 (Generic, 대기 반복)
    private static void SetupImporter()
    {
        ModelImporter imp = AssetImporter.GetAtPath(FBX_PATH) as ModelImporter;
        if (imp == null)
        {
            return;
        }
        bool dirty = false;
        if (imp.animationType != ModelImporterAnimationType.Generic)
        {
            imp.animationType = ModelImporterAnimationType.Generic;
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
            if (clips[i].loopTime == false)
            {
                clips[i].loopTime = true;
                dirty = true;
            }
        }
        if (dirty == true)
        {
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
    }

    private static AnimationClip FindClip()
    {
        Object[] all = AssetDatabase.LoadAllAssetsAtPath(FBX_PATH);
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

    // URP Lit 재질 (받은 텍스처)
    private static Material MakeMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_PATH);
        if (mat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, MAT_PATH);
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX_PATH);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
        }
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    // Idle 상태 하나짜리 컨트롤러
    private static AnimatorController MakeController(AnimationClip clip)
    {
        AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CTRL_PATH);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(CTRL_PATH);
        }
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        ChildAnimatorState[] states = sm.states;
        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state.name == "Idle")
            {
                idle = states[i].state;
            }
        }
        if (idle == null)
        {
            idle = sm.AddState("Idle");
        }
        idle.motion = clip;
        sm.defaultState = idle;
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static bool TryGetBounds(GameObject go, out Bounds b)
    {
        b = new Bounds();
        Renderer[] rends = go.GetComponentsInChildren<Renderer>(false);
        bool has = false;
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] is ParticleSystemRenderer)
            {
                continue;
            }
            if (has == false)
            {
                b = rends[i].bounds;
                has = true;
            }
            else
            {
                b.Encapsulate(rends[i].bounds);
            }
        }
        return has;
    }
}
