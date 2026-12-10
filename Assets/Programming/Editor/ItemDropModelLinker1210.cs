/*
 * ItemDropModelLinker1210.cs
 * 메뉴 Yggdrasil/아이템 드롭 모델 연결 (12.10)
 * 아트팀이 보낸 재료 아이템 모델 9개로 프리팹을 만들고, 각 아이템 데이터의 바닥 드롭 모델(_prefab3D)에 넣는다
 *  - 텍스처가 있는 모델은 URP Lit 재질을 새로 만들어 입히고, 없는 모델은 FBX 안의 색을 그대로 쓴다
 *  - 등껍질은 텍스처(2st)가 프로젝트에 있으면 찾아서 입힌다
 *  - 마지막으로 빛나는 구체 프리팹(RelicOrb.prefab, 구체 모델 + 재질 + 작은 빛)을 만들어 모든 유물 데이터의 바닥 드롭 모델로 넣는다
 * 크기와 높이는 DroppedItemModelFitter 가 알아서 맞춘다. 다시 실행하면 프리팹을 새로 만들어 덮어쓴다
 * 유물 구체 프리팹(RelicOrb.prefab)이 아직 없으면 유니티가 스크립트를 읽을 때 한 번 자동으로 실행한다 (메뉴를 안 눌러도 됨)
 * 담당: 김보민
 */

using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ItemDropModelLinker1210
{
    private const string RELIC_ORB_PREFAB = "Assets/Art/ModelingRigging/Models/Item/RelicOrb/RelicOrb.prefab";
    private const string RELIC_ORB_MODEL = "Assets/Art/ModelingRigging/Models/Item/RelicOrb/RelicOrb.fbx";

    static ItemDropModelLinker1210()
    {
        EditorApplication.delayCall += AutoRunOnce;
    }

    // 구체 프리팹이 없고 모델은 있으면 한 번 자동 실행 (플레이 중에는 안 함)
    private static void AutoRunOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode == true || EditorApplication.isCompiling == true || EditorApplication.isUpdating == true)
        {
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RELIC_ORB_PREFAB) != null)
        {
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(RELIC_ORB_MODEL) == null)
        {
            return;
        }
        Debug.Log("[아이템드롭모델] 유물 구체 프리팹이 없어서 자동으로 연결을 실행해요");
        Run();
    }

    private const string FOLDER = "Assets/Art/ModelingRigging/Models/Item/Drop";
    private const string RELIC_ORB_MAT = "Assets/Art/ModelingRigging/Models/Item/RelicOrb/RelicOrb.mat";
    private const float ORB_LIGHT_RANGE = 2.5f;       // 구체 빛이 닿는 거리
    private const float ORB_LIGHT_INTENSITY = 0.6f;   // 구체 빛 세기 (블룸이 과해 낮춤, 12.10)
    private const string URP_LIT = "Universal Render Pipeline/Lit";

    // 모델 폴더 이름, 아이템 데이터 파일 이름, 프로젝트에서 찾을 텍스처 이름 (없으면 빈 칸)
    private static readonly string[,] ENTRIES = new string[,]
    {
        { "Fang",    "EH_Norm_Fang-01",    "" },   // 날카로운 독니
        { "Horn",    "EH_Norm_Hrom-01",    "" },   // 날카로운 뿔
        { "Jelly",   "EH_Norm_Jelly-01",   "" },   // 슬라임 젤리
        { "Scarf",   "EH_Norm_Scarf-01",   "" },   // 머슈룸의 목도리
        { "Shell",   "EH_Norm_Shell-01",   "2st" },   // 단단한 등껍질
        { "Rock",    "Se_Ear_Rook-01",     "" },   // 암석 파편
        { "Scale",   "Se_Wat_Scale-01",    "" },   // 촉촉한 비늘
        { "Fluff",   "Se_Fir_Fluff-01",    "" },   // 화염 털뭉치
        { "Feather", "Se_Win_Feather-01",  "" },   // 돌풍의 날개깃
    };

    [MenuItem("Yggdrasil/아이템 드롭 모델 연결 (12.10)")]
    private static void Run()
    {
        int nLinked = 0;
        string log = "";
        for (int i = 0; i < ENTRIES.GetLength(0); i++)
        {
            string key = ENTRIES[i, 0];
            string dataName = ENTRIES[i, 1];
            string findTex = ENTRIES[i, 2];

            GameObject prefab = BuildPrefab(key, findTex);
            if (prefab == null)
            {
                log += "\n  " + key + ": 모델 없음 (Ctrl+R 로 새로고침 했는지 확인)";
                continue;
            }
            ItemData data = FindItemData(dataName);
            if (data == null)
            {
                log += "\n  " + key + ": 아이템 데이터 " + dataName + " 를 못 찾음";
                continue;
            }
            SerializedObject so = new SerializedObject(data);
            SerializedProperty prop = so.FindProperty("_prefab3D");
            if (prop == null)
            {
                continue;
            }
            prop.objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            nLinked++;
            log += "\n  " + data.name + " 에 " + key + " 연결";
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[아이템드롭모델] 재료 " + nLinked + "개 연결" + log);

        // 유물은 모두 빛나는 구체로
        LinkRelicOrb();
    }

    // 빛나는 구체 프리팹을 만들고 모든 유물 데이터에 넣음
    private static void LinkRelicOrb()
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(RELIC_ORB_MODEL);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RELIC_ORB_MAT);
        if (model == null)
        {
            Debug.LogError("[아이템드롭모델] 구체 모델이 없음: " + RELIC_ORB_MODEL);
            return;
        }

        GameObject root = new GameObject("RelicOrb");
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        inst.transform.SetParent(root.transform, false);
        Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (mat != null)
            {
                Material[] mats = rends[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    mats[m] = mat;
                }
                rends[i].sharedMaterials = mats;
            }
            rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // 작은 빛은 모델 가운데에
        Vector3 vCenter = Vector3.zero;
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
            {
                b.Encapsulate(rends[i].bounds);
            }
            vCenter = root.transform.InverseTransformPoint(b.center);
        }
        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = vCenter;
        Light glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = ORB_LIGHT_RANGE;
        glow.intensity = ORB_LIGHT_INTENSITY;
        glow.color = new Color(0.85f, 0.8f, 1f);
        glow.shadows = LightShadows.None;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RELIC_ORB_PREFAB);
        Object.DestroyImmediate(root);
        if (prefab == null)
        {
            Debug.LogError("[아이템드롭모델] 구체 프리팹 저장 실패: " + RELIC_ORB_PREFAB);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:RelicData");
        int nLinked = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            RelicData relic = AssetDatabase.LoadAssetAtPath<RelicData>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (relic == null)
            {
                continue;
            }
            SerializedObject so = new SerializedObject(relic);
            SerializedProperty prop = so.FindProperty("_prefab3D");
            if (prop == null)
            {
                continue;
            }
            prop.objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(relic);
            nLinked++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[아이템드롭모델] 유물 " + nLinked + "개의 바닥 드롭 모델을 빛나는 구체로 통일");
    }

    // 모델 하나로 프리팹 만들기 (텍스처가 있으면 재질도 만듦)
    private static GameObject BuildPrefab(string _key, string _findTex)
    {
        string dir = FOLDER + "/" + _key;
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + _key + ".fbx");
        if (model == null)
        {
            return null;
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/" + _key + "_tx.png");
        if (tex == null && string.IsNullOrEmpty(_findTex) == false)
        {
            tex = FindTexture(_findTex);
        }
        Material mat = null;
        if (tex != null)
        {
            mat = MakeMaterial(dir + "/" + _key + ".mat", tex);
        }

        GameObject root = new GameObject(_key);
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        inst.transform.SetParent(root.transform, false);
        Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rends.Length; i++)
        {
            if (mat != null)
            {
                Material[] mats = rends[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    mats[m] = mat;
                }
                rends[i].sharedMaterials = mats;
            }
            rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // 모델에 딸려온 카메라, 빛은 지움
        Camera[] cams = inst.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cams.Length; i++)
        {
            Object.DestroyImmediate(cams[i].gameObject);
        }
        Light[] lights = inst.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            Object.DestroyImmediate(lights[i].gameObject);
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, dir + "/" + _key + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // 텍스처를 입힌 URP Lit 재질 (있으면 덮어씀)
    private static Material MakeMaterial(string _path, Texture2D _tex)
    {
        Shader shader = Shader.Find(URP_LIT);
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(_path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, _path);
        }
        else
        {
            mat.shader = shader;
        }
        mat.SetTexture("_BaseMap", _tex);
        mat.SetTexture("_MainTex", _tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // 이름이 정확히 같은 텍스처를 프로젝트에서 찾기
    private static Texture2D FindTexture(string _name)
    {
        string[] guids = AssetDatabase.FindAssets(_name + " t:Texture2D");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == _name)
            {
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
        }
        return null;
    }

    // 파일 이름으로 아이템 데이터 찾기
    private static ItemData FindItemData(string _fileName)
    {
        string[] guids = AssetDatabase.FindAssets(_fileName);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == _fileName)
            {
                ItemData data = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (data != null)
                {
                    return data;
                }
            }
        }
        return null;
    }
}
