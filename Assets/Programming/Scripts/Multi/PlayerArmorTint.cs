using UnityEngine;

/// <summary>
/// 플레이어 갑옷 색 변경 (멀티 참가자 구분용)
///
/// - 머티리얼 이름이 "Player Armor" 인 칸에만 _BaseColor 를 덮어쓴다
/// - 머티리얼 파일은 바꾸지 않고 렌더러별 MaterialPropertyBlock 으로 적용한다 (다른 플레이어 색은 그대로)
/// - 사망 디졸브로 머티리얼이 바뀌어도 칸별 색은 남아 디졸브 중에도 같은 색으로 보인다
///
/// [주의]
/// - 갑옷 머티리얼 이름을 바꾸면 색이 적용되지 않으므로 ARMOR_MATERIAL_NAME 도 같이 바꿀 것
/// </summary>
public static class PlayerArmorTint
{
    private const string ARMOR_MATERIAL_NAME = "Player Armor";
    private static readonly int ID_BASE_COLOR = Shader.PropertyToID("_BaseColor");

    // 대상 아래 모든 렌더러의 갑옷 머티리얼 칸에 색 적용, 적용한 칸 수 반환
    public static int Apply(GameObject _objRoot, Color _color)
    {
        if (_objRoot == null)
        {
            return 0;
        }

        int nApplied = 0;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        Renderer[] arrRenderer = _objRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < arrRenderer.Length; i++)
        {
            Material[] arrMaterial = arrRenderer[i].sharedMaterials;
            for (int j = 0; j < arrMaterial.Length; j++)
            {
                if (arrMaterial[j] == null || arrMaterial[j].name != ARMOR_MATERIAL_NAME)
                {
                    continue;
                }
                arrRenderer[i].GetPropertyBlock(block, j);
                block.SetColor(ID_BASE_COLOR, _color);
                arrRenderer[i].SetPropertyBlock(block, j);
                nApplied++;
            }
        }
        return nApplied;
    }
}
