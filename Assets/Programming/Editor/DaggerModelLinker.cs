// DaggerModelLinker.cs
// 받은 숏소드 모델을 단검 무기 8종에 연결하는 에디터 도구.
// 메뉴: Yggdrasil > 단검 모델 연결
// 하는 일: 숏소드 모델로 손에 쥐는 용 프리팹(WeaponShortsword.prefab)을 만들고,
//          단검 데이터(W-001-*)의 손 모델(weaponModelPrefab)과 바닥 드롭 모델(_prefab3D)에 넣는다.
// 손에 쥐는 위치와 방향은 장검 프리팹(WeaponSword)에 맞췄다. 칼날 끝이 같은 쪽을 보고, 손잡이가 같은 자리에 온다.
// 쥔 모양이 어색하면 WeaponShortsword.prefab 의 자식(shortsword) 위치/회전/크기를 직접 고치면 된다.
// 다시 실행하면 프리팹을 새로 만들어 덮어쓴다.
// 담당: 김보민

using UnityEditor;
using UnityEngine;

public static class DaggerModelLinker
{
    private const string MENU_PATH = "Yggdrasil/단검 모델 연결";
    private const string SOURCE_PREFAB_PATH = "Assets/Art/ModelingRigging/Models/Weapon/Shortsword/shortsword.prefab";
    private const string HAND_PREFAB_PATH = "Assets/Art/ModelingRigging/Models/Weapon/Shortsword/WeaponShortsword.prefab";
    private const string DAGGER_FOLDER = "Assets/Programming/Data/Weapons/Dagger";

    // 장검 손잡이 자리에 숏소드 손잡이가 오도록 맞춘 값
    // 장검은 칼끝이 아래(0), 손잡이가 위쪽이라 숏소드를 위아래로 뒤집는다
    private static readonly Vector3 MODEL_POSITION = new Vector3(0f, 1.845f, 0f);
    private static readonly Vector3 MODEL_ROTATION = new Vector3(180f, 0f, 0f);
    private const float MODEL_SCALE = 0.5f;   // 장검보다 조금 짧게 (장검 길이의 약 65%)

    [MenuItem(MENU_PATH)]
    private static void Link()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SOURCE_PREFAB_PATH);
        if (source == null)
        {
            EditorUtility.DisplayDialog("단검 모델 연결", "숏소드 프리팹을 찾지 못했어요.\n" + SOURCE_PREFAB_PATH + "\nCtrl+R 로 새로고침한 뒤 다시 실행해 주세요.", "확인");
            return;
        }

        GameObject handPrefab = BuildHandPrefab(source);
        if (handPrefab == null)
        {
            EditorUtility.DisplayDialog("단검 모델 연결", "손에 쥘 프리팹을 만들지 못했어요. Console 을 확인해 주세요.", "확인");
            return;
        }

        int count = AssignToDaggers(handPrefab);

        AssetDatabase.SaveAssets();
        Selection.activeObject = handPrefab;
        EditorUtility.DisplayDialog("단검 모델 연결", "단검 " + count + "개에 숏소드 모델을 넣었어요.", "확인");
        Debug.Log("[DaggerModelLinker] 단검 " + count + "개 연결 완료: " + HAND_PREFAB_PATH);
    }

    // 손에 쥐는 용 프리팹 만들기 (빈 루트 아래에 숏소드를 뒤집고 크기 맞춰 넣는다)
    private static GameObject BuildHandPrefab(GameObject source)
    {
        GameObject root = new GameObject("WeaponShortsword");

        GameObject model = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (model == null)
        {
            Object.DestroyImmediate(root);
            return null;
        }

        model.name = "shortsword";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = MODEL_POSITION;
        model.transform.localRotation = Quaternion.Euler(MODEL_ROTATION);
        model.transform.localScale = new Vector3(MODEL_SCALE, MODEL_SCALE, MODEL_SCALE);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, HAND_PREFAB_PATH);
        Object.DestroyImmediate(root);
        return saved;
    }

    // 단검 데이터 전부에 손 모델과 드롭 모델 넣기
    private static int AssignToDaggers(GameObject handPrefab)
    {
        string[] guids = AssetDatabase.FindAssets("t:WeaponData", new string[] { DAGGER_FOLDER });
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
