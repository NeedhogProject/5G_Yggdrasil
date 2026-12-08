/*
 * WeaponGripSetup.cs
 * 메뉴 Yggdrasil/무기 잡는 위치 조절 붙이기
 * 단검, 장검, 창 모델 프리팹 루트에 WeaponGripOffset 을 붙인다 (이미 있으면 그대로)
 * 창은 자루 가운데쯤을 잡도록 처음 값 0.3 을 넣음 (반대로 가면 인스펙터에서 -0.3)
 * 담당: 김보민 (12.08)
 */

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class WeaponGripSetup
{
    private const string DAGGER = "Assets/Art/ModelingRigging/Models/Weapon/Shortsword/WeaponShortsword.prefab";
    private const string SWORD = "Assets/Art/ModelingRigging/Models/Weapon/WeaponSword.prefab";
    private const string SPEAR = "Assets/Art/ModelingRigging/Models/Weapon/Spear/WeaponSpear.prefab";

    private const float SPEAR_SLIDE = 0.3f;

    [MenuItem("Yggdrasil/무기 잡는 위치 조절 붙이기")]
    public static void Run()
    {
        AddTo(DAGGER, 0f);
        AddTo(SWORD, 0f);
        AddTo(SPEAR, SPEAR_SLIDE);
        AssetDatabase.SaveAssets();
        Debug.Log("[무기잡기] 완료. 플레이 중 손에 든 무기의 WeaponGripOffset 값을 바꿔 맞춘 뒤, 같은 값을 프리팹에 입력");
    }

    private static void AddTo(string _sPath, float _fSlide)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(_sPath);
        if (root == null)
        {
            Debug.LogWarning("[무기잡기] 프리팹 없음: " + _sPath);
            return;
        }

        WeaponGripOffset grip = root.GetComponent<WeaponGripOffset>();
        if (grip == null)
        {
            grip = root.AddComponent<WeaponGripOffset>();
            SerializedObject so = new SerializedObject(grip);
            so.FindProperty("slideAlongLength").floatValue = _fSlide;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[무기잡기] 붙임: " + _sPath + " (미끄러뜨리기 " + _fSlide + ")");
        }
        else
        {
            Debug.Log("[무기잡기] 이미 있음: " + _sPath);
        }

        PrefabUtility.SaveAsPrefabAsset(root, _sPath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
#endif
