// SpearModelLinker.cs
// 받은 창 모델을 창 무기 데이터에 연결하는 에디터 도구.
// 메뉴: Yggdrasil > 창 모델 연결
// 하는 일: 창 모델로 손에 쥐는 용 프리팹(WeaponSpear.prefab)을 만들고,
//          창 데이터(Weapons/Spear 폴더)의 손 모델(weaponModelPrefab)과 바닥 드롭 모델(_prefab3D)에 넣는다.
// 손 위치는 장검 프리팹(WeaponSword)에 맞춘다. 창의 긴 쪽을 장검 칼날 방향에 맞추고,
// 창날(굵은 쪽)을 장검 칼끝 쪽에 두며, 길이는 장검의 SPEAR_LENGTH_RATIO 배로 한다.
// 창날 방향이 반대로 보이면 WeaponSpear.prefab 의 자식(Spear) Rotation X 에 180 을 더하면 된다.
// 다시 실행하면 프리팹을 새로 만들어 덮어쓴다.
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class SpearModelLinker
{
    private const string MENU_PATH = "Yggdrasil/창 모델 연결";
    private const string SOURCE_PREFAB_PATH = "Assets/Art/ModelingRigging/Models/Weapon/Spear/Spear.prefab";
    private const string HAND_PREFAB_PATH = "Assets/Art/ModelingRigging/Models/Weapon/Spear/WeaponSpear.prefab";
    private const string SWORD_PREFAB_PATH = "Assets/Art/ModelingRigging/Models/Weapon/WeaponSword.prefab";
    private const string SPEAR_FOLDER = "Assets/Programming/Data/Weapons/Spear";
    private const float SPEAR_LENGTH_RATIO = 1.6f;   // 장검 길이 대비 창 길이

    [MenuItem(MENU_PATH)]
    private static void Link()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SOURCE_PREFAB_PATH);
        GameObject sword = AssetDatabase.LoadAssetAtPath<GameObject>(SWORD_PREFAB_PATH);
        if (source == null || sword == null)
        {
            EditorUtility.DisplayDialog("창 모델 연결", "창 또는 장검 프리팹을 찾지 못했어요.\n" + SOURCE_PREFAB_PATH + "\n" + SWORD_PREFAB_PATH + "\nCtrl+R 로 새로고침한 뒤 다시 실행해 주세요.", "확인");
            return;
        }

        GameObject handPrefab = BuildHandPrefab(source, sword);
        if (handPrefab == null)
        {
            EditorUtility.DisplayDialog("창 모델 연결", "손에 쥘 프리팹을 만들지 못했어요. Console 을 확인해 주세요.", "확인");
            return;
        }

        int count = AssignToSpears(handPrefab);

        AssetDatabase.SaveAssets();
        Selection.activeObject = handPrefab;
        EditorUtility.DisplayDialog("창 모델 연결", "창 " + count + "개에 창 모델을 넣었어요.\n창날 방향이 반대면 WeaponSpear 의 자식 Spear 를 X 축으로 180 돌려 주세요.", "확인");
        Debug.Log("[SpearModelLinker] 창 " + count + "개 연결 완료: " + HAND_PREFAB_PATH);
    }

    // 장검 기준에 맞춰 창을 세우고 크기와 위치를 맞춘 손 프리팹 생성
    private static GameObject BuildHandPrefab(GameObject source, GameObject sword)
    {
        // 장검 칼날 범위 (프리팹 루트 기준, 칼끝이 아래쪽)
        GameObject swordTemp = PrefabUtility.InstantiatePrefab(sword) as GameObject;
        Bounds swordBounds;
        bool hasSword = TryGetLocalBounds(swordTemp, out swordBounds);
        Object.DestroyImmediate(swordTemp);
        if (hasSword == false)
        {
            Debug.LogWarning("[SpearModelLinker] 장검 크기를 재지 못해 기본값 사용");
            swordBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(0.2f, 2f, 0.2f));
        }

        GameObject root = new GameObject("WeaponSpear");
        GameObject model = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (model == null)
        {
            Object.DestroyImmediate(root);
            return null;
        }
        model.name = "Spear";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // 1. 창의 긴 축을 위(Y)로 세운다
        Bounds spearBounds;
        TryGetLocalBounds(model, out spearBounds);
        Vector3 longAxis = Vector3.up;
        if (spearBounds.size.x >= spearBounds.size.y && spearBounds.size.x >= spearBounds.size.z)
        {
            longAxis = Vector3.right;
        }
        else if (spearBounds.size.z >= spearBounds.size.y && spearBounds.size.z >= spearBounds.size.x)
        {
            longAxis = Vector3.forward;
        }
        model.transform.localRotation = Quaternion.FromToRotation(longAxis, Vector3.up);

        // 2. 창날(단면이 넓은 쪽)이 아래로 가게 (장검 칼끝과 같은 쪽)
        if (IsWideEndUp(model) == true)
        {
            model.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.right) * model.transform.localRotation;
        }

        // 3. 길이를 장검의 몇 배로
        TryGetLocalBounds(model, out spearBounds);
        float swordLength = Mathf.Max(0.01f, swordBounds.size.y);
        float spearLength = Mathf.Max(0.01f, spearBounds.size.y);
        float scale = swordLength * SPEAR_LENGTH_RATIO / spearLength;
        model.transform.localScale = new Vector3(scale, scale, scale);

        // 4. 창날 끝을 장검 칼끝 높이에, 가로 중심을 장검 중심에 맞춘다
        TryGetLocalBounds(model, out spearBounds);
        Vector3 offset = new Vector3(
            swordBounds.center.x - spearBounds.center.x,
            swordBounds.min.y - spearBounds.min.y,
            swordBounds.center.z - spearBounds.center.z);
        model.transform.localPosition = model.transform.localPosition + offset;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, HAND_PREFAB_PATH);
        Object.DestroyImmediate(root);
        return saved;
    }

    // 위쪽 끝 10% 의 단면이 아래쪽 끝 10% 보다 넓으면 true (창날이 위에 있음)
    private static bool IsWideEndUp(GameObject model)
    {
        Bounds b;
        if (TryGetLocalBounds(model, out b) == false)
        {
            return false;
        }
        float slice = b.size.y * 0.1f;
        float topWidth = 0f;
        float bottomWidth = 0f;

        Transform root = model.transform.parent;
        MeshFilter[] filters = model.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            Mesh mesh = filters[i].sharedMesh;
            if (mesh == null)
            {
                continue;
            }
            Vector3[] verts = mesh.vertices;
            for (int v = 0; v < verts.Length; v++)
            {
                Vector3 p = root.InverseTransformPoint(filters[i].transform.TransformPoint(verts[v]));
                float width = Mathf.Max(Mathf.Abs(p.x - b.center.x), Mathf.Abs(p.z - b.center.z));
                if (p.y >= b.max.y - slice && width > topWidth)
                {
                    topWidth = width;
                }
                if (p.y <= b.min.y + slice && width > bottomWidth)
                {
                    bottomWidth = width;
                }
            }
        }
        return topWidth > bottomWidth;
    }

    // 루트 부모 기준 렌더러 범위
    private static bool TryGetLocalBounds(GameObject obj, out Bounds bounds)
    {
        bounds = new Bounds();
        bool has = false;
        Transform root = obj.transform.parent != null ? obj.transform.parent : obj.transform;
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds wb = renderers[i].bounds;
            Vector3 min = wb.min;
            Vector3 max = wb.max;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3((c & 1) == 0 ? min.x : max.x, (c & 2) == 0 ? min.y : max.y, (c & 4) == 0 ? min.z : max.z);
                Vector3 local = root.InverseTransformPoint(corner);
                if (has == false)
                {
                    bounds = new Bounds(local, Vector3.zero);
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(local);
                }
            }
        }
        return has;
    }

    // 창 데이터 전부에 손 모델과 드롭 모델 넣기
    private static int AssignToSpears(GameObject handPrefab)
    {
        string[] guids = AssetDatabase.FindAssets("t:WeaponData", new string[] { SPEAR_FOLDER });
        int count = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            WeaponData data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (data == null)
            {
                continue;
            }

            SerializedObject so = new SerializedObject(data);
            SerializedProperty handProp = so.FindProperty("weaponModelPrefab");
            SerializedProperty dropProp = so.FindProperty("_prefab3D");
            if (handProp != null)
            {
                handProp.objectReferenceValue = handPrefab;
            }
            if (dropProp != null)
            {
                dropProp.objectReferenceValue = handPrefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            count = count + 1;
        }
        return count;
    }
}
