// ScholarModelPlacer.cs
// 마을 씬의 학자 NPC(NPC/Scholar)에 학자 모델을 넣는 에디터 도구.
// 메뉴: Yggdrasil > 학자 모델 넣기 (Town 씬을 연 상태에서 실행)
// 하는 일: Scholar.fbx 를 NPC/Scholar 아래에 넣고, 대장장이 모델과 키가 비슷하도록 크기를 맞추고,
//          발이 학자 위치의 바닥에 닿게 내린 뒤, 학자 오브젝트에 있던 임시 모양(캡슐 등)은 숨긴다.
// 이미 넣었으면(ScholarModel 이 있으면) 다시 넣지 않는다. 실행 후 Ctrl+Z 로 되돌릴 수 있고, 씬 저장은 직접 한다.
// 재질(Scholar.mat)을 만들어 입힌다. 텍스처(Scholar_Texture.png)가 있으면 Base Map 에 넣고 색은 흰색, 없으면 남색 단색.
// 메뉴: Yggdrasil > 학자 재질 입히기 (이미 넣은 모델에 재질만 다시 입힐 때, 텍스처를 받은 뒤 한 번 누르면 됨)
// 담당: 김보민

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ScholarModelPlacer
{
    private const string MENU_PATH = "Yggdrasil/학자 모델 넣기";
    private const string MODEL_PATH = "Assets/Art/ModelingRigging/Models/NPC/Scholar/Scholar.fbx";
    private const string MODEL_NAME = "ScholarModel";
    private const float DEFAULT_HEIGHT = 2f;
    private const string MATERIAL_PATH = "Assets/Art/ModelingRigging/Models/NPC/Scholar/Scholar.mat";
    private const string MATERIAL_MENU = "Yggdrasil/학자 재질 입히기";
    private const string TEXTURE_PATH = "Assets/Art/ModelingRigging/Models/NPC/Scholar/Scholar_Texture.png";

    // 임시 재질 색 (짙은 남색 로브)
    private static readonly Color ROBE_COLOR = new Color(0.22f, 0.27f, 0.42f, 1f);

    [MenuItem(MENU_PATH)]
    private static void Place()
    {
        GameObject scholar = FindInScene("Scholar", "NPC");
        if (scholar == null)
        {
            EditorUtility.DisplayDialog("학자 모델 넣기", "NPC/Scholar 오브젝트를 찾지 못했어요. Town 씬을 열고 다시 실행해 주세요.", "확인");
            return;
        }

        if (scholar.transform.Find(MODEL_NAME) != null)
        {
            EditorUtility.DisplayDialog("학자 모델 넣기", "이미 학자 모델이 들어가 있어요.", "확인");
            return;
        }

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
        if (asset == null)
        {
            EditorUtility.DisplayDialog("학자 모델 넣기", "Scholar.fbx 를 찾지 못했어요. (Ctrl+R 로 새로고침 후 다시)", "확인");
            return;
        }

        Undo.SetCurrentGroupName("학자 모델 넣기");
        int group = Undo.GetCurrentGroup();

        // 원래 보이던 임시 모양의 바닥 높이를 먼저 기억 (없으면 학자 위치)
        float groundY = scholar.transform.position.y;
        Bounds oldBounds;
        if (TryGetBounds(scholar, out oldBounds) == true)
        {
            groundY = oldBounds.min.y;
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, scholar.transform);
        Undo.RegisterCreatedObjectUndo(model, "학자 모델 넣기");
        model.name = MODEL_NAME;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // 대장장이 모델 키에 맞춰 크기 조절
        float targetHeight = DEFAULT_HEIGHT;
        GameObject smith = FindInScene("NPC_BlackSmith", "NPC");
        Bounds smithBounds;
        if (smith != null && TryGetBounds(smith, out smithBounds) == true && smithBounds.size.y > 0.1f)
        {
            targetHeight = smithBounds.size.y;
        }

        Bounds modelBounds;
        if (TryGetBounds(model, out modelBounds) == true && modelBounds.size.y > 0.0001f)
        {
            float scale = targetHeight / modelBounds.size.y;
            model.transform.localScale = Vector3.one * scale / Mathf.Max(0.0001f, scholar.transform.lossyScale.y);
        }

        // 발이 바닥에 닿게
        if (TryGetBounds(model, out modelBounds) == true)
        {
            model.transform.position = model.transform.position + new Vector3(0f, groundY - modelBounds.min.y, 0f);
        }

        ApplyMaterial(model);

        // 학자 오브젝트 자신에 붙은 임시 모양 숨김 (상호작용 콜라이더는 그대로)
        MeshRenderer placeholder = scholar.GetComponent<MeshRenderer>();
        if (placeholder != null)
        {
            Undo.RecordObject(placeholder, "학자 임시 모양 숨김");
            placeholder.enabled = false;
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scholar.scene);
        Selection.activeGameObject = model;
        EditorUtility.DisplayDialog("학자 모델 넣기",
            "학자 모델을 넣었어요. (키 " + targetHeight.ToString("0.0") + " 로 맞춤)\n방향이 다르면 ScholarModel 의 Rotation Y 를 돌려 주세요.\n씬을 저장(Ctrl+S)해 주세요.", "확인");
    }

    // 이미 넣은 학자 모델에 임시 재질만 다시 입힌다
    [MenuItem(MATERIAL_MENU)]
    private static void ApplyMaterialMenu()
    {
        GameObject scholar = FindInScene("Scholar", "NPC");
        Transform model = scholar != null ? scholar.transform.Find(MODEL_NAME) : null;
        if (model == null)
        {
            EditorUtility.DisplayDialog("학자 임시 재질", "학자 모델(ScholarModel)이 없어요. 먼저 '학자 모델 넣기'를 해 주세요.", "확인");
            return;
        }

        ApplyMaterial(model.gameObject);
        EditorSceneManager.MarkSceneDirty(scholar.scene);
        EditorUtility.DisplayDialog("학자 재질", "학자 재질을 입혔어요. (텍스처가 있으면 텍스처, 없으면 남색 단색)\n씬을 저장(Ctrl+S)해 주세요.", "확인");
    }

    // 임시 재질을 만들거나 불러와서 모델의 모든 재질 칸에 넣는다
    private static void ApplyMaterial(GameObject _model)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            material = new Material(shader);
            material.name = "Scholar";
            if (material.HasProperty("_BaseColor") == true)
            {
                material.SetColor("_BaseColor", ROBE_COLOR);
            }
            if (material.HasProperty("_Color") == true)
            {
                material.SetColor("_Color", ROBE_COLOR);
            }
            if (material.HasProperty("_Smoothness") == true)
            {
                material.SetFloat("_Smoothness", 0.2f);
            }
            AssetDatabase.CreateAsset(material, MATERIAL_PATH);
            AssetDatabase.SaveAssets();
        }

        // 받은 텍스처가 있으면 Base Map 에 넣고 색은 흰색 (단색이 텍스처를 덮지 않게)
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH);
        if (texture != null)
        {
            if (material.HasProperty("_BaseMap") == true)
            {
                material.SetTexture("_BaseMap", texture);
            }
            if (material.HasProperty("_MainTex") == true)
            {
                material.SetTexture("_MainTex", texture);
            }
            if (material.HasProperty("_BaseColor") == true)
            {
                material.SetColor("_BaseColor", Color.white);
            }
            if (material.HasProperty("_Color") == true)
            {
                material.SetColor("_Color", Color.white);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        Renderer[] renderers = _model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Undo.RecordObject(renderers[i], "학자 임시 재질");
            Material[] mats = renderers[i].sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                mats[m] = material;
            }
            if (mats.Length == 0)
            {
                mats = new Material[] { material };
            }
            renderers[i].sharedMaterials = mats;
        }
    }

    // 부모 이름까지 맞는 오브젝트를 열린 씬에서 찾는다 (꺼진 것 포함)
    private static GameObject FindInScene(string _sName, string _sParentName)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != _sName)
            {
                continue;
            }
            if (all[i].parent != null && all[i].parent.name == _sParentName)
            {
                return all[i].gameObject;
            }
        }
        return null;
    }

    private static bool TryGetBounds(GameObject _obj, out Bounds _bounds)
    {
        _bounds = new Bounds();
        bool bHas = false;
        Renderer[] renderers = _obj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] is SkinnedMeshRenderer == false && renderers[i] is MeshRenderer == false)
            {
                continue;
            }
            if (renderers[i].GetComponent<TMPro.TMP_Text>() != null)
            {
                continue;
            }
            if (bHas == false)
            {
                _bounds = renderers[i].bounds;
                bHas = true;
            }
            else
            {
                _bounds.Encapsulate(renderers[i].bounds);
            }
        }
        return bHas;
    }
}
