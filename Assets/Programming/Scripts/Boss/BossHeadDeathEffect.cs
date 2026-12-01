
using System.Collections.Generic;
using UnityEngine;

public class BossHeadDeathEffect : MonoBehaviour
{
    private enum EffectStep
    {
        None,
        Delay,
        Petrify,
        Hold,
        Dissolve,
        Done
    }

    [System.Serializable]
    private class PetrifyMaterialOverride
    {
        public Material originalMaterial;
        public Material stoneMaterial;
    }

    [Tooltip("기본 석화 머티리얼")]
    [SerializeField] private Material petrifyMaterial;

    [Tooltip("원본 머티리얼별 석화 머티리얼 매핑")]
    [SerializeField]
    private PetrifyMaterialOverride[] petrifyMaterialOverrides =
        new PetrifyMaterialOverride[0];

    [Tooltip("디졸브 머티리얼")]
    [SerializeField] private Material dissolveMaterial;

    [SerializeField] private float startDelay = 0f;
    [SerializeField] private float petrifyDuration = 1.5f;
    [SerializeField] private float holdDuration = 0.5f;
    [SerializeField] private float dissolveDuration = 1.5f;

    // Shader Graph Properties
    private static readonly int ID_CUTOFF_HEIGHT =
        Shader.PropertyToID("_Cutoff_Height");

    private static readonly int ID_BASE_TEXTURE =
        Shader.PropertyToID("_Base_Texture");

    private static readonly int ID_ALBEDO =
        Shader.PropertyToID("_Albedo");

    private static readonly int ID_NOISE_STRENGTH =
        Shader.PropertyToID("_Noise_Strength");

    private static readonly int ID_EDGE_WIDTH =
        Shader.PropertyToID("_Edge_Width");

    private static readonly int ID_STONE_TEXTURE =
        Shader.PropertyToID("_Stone_Texture");

    private static readonly int ID_BASE_NORMAL =
        Shader.PropertyToID("_Base_Normal");

    private static readonly int ID_BASE_METALLIC_SMOOTHNESS =
        Shader.PropertyToID("_Base_MetallicSmoothness");

    // URP Lit Properties
    private static readonly int ID_BASE_MAP =
        Shader.PropertyToID("_BaseMap");

    private static readonly int ID_BASE_COLOR =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ID_BUMP_MAP =
        Shader.PropertyToID("_BumpMap");

    private static readonly int ID_METALLIC_GLOSS_MAP =
        Shader.PropertyToID("_MetallicGlossMap");

    private readonly List<Renderer> _renderers =
        new List<Renderer>();

    private readonly List<Material> _instances =
        new List<Material>();

    private EffectStep _step = EffectStep.None;

    private float _fElapsed;
    private float _fStartY;
    private float _fEndY;

    public void Play()
    {
        if (_step != EffectStep.None)
            return;

        if (petrifyMaterial == null ||
            dissolveMaterial == null)
        {
            Debug.LogWarning(
                "[BossHeadDeathEffect] 머티리얼이 연결되지 않았습니다.");

            _step = EffectStep.Done;
            return;
        }

        CollectRenderers();

        _fElapsed = 0f;
        _step = EffectStep.Delay;
    }

    private void Update()
    {
        if (_step == EffectStep.None ||
            _step == EffectStep.Done)
            return;

        _fElapsed += Time.deltaTime;

        if (_step == EffectStep.Delay)
        {
            if (_fElapsed >= startDelay)
                StartPetrify();
        }
        else if (_step == EffectStep.Petrify)
        {
            if (UpdateSweep(petrifyDuration))
            {
                _fElapsed = 0f;
                _step = EffectStep.Hold;
            }
        }
        else if (_step == EffectStep.Hold)
        {
            if (_fElapsed >= holdDuration)
                StartDissolve();
        }
        else if (_step == EffectStep.Dissolve)
        {
            if (UpdateSweep(dissolveDuration))
                _step = EffectStep.Done;
        }
    }

    private void CollectRenderers()
    {
        _renderers.Clear();

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        foreach (Renderer rend in renderers)
        {
            if (!(rend is SkinnedMeshRenderer) &&
                !(rend is MeshRenderer))
                continue;

            if (!rend.enabled)
                continue;

            _renderers.Add(rend);
        }
    }

    // 석화 시작
    private void StartPetrify()
    {
        Animator[] animators =
            GetComponentsInChildren<Animator>();

        foreach (Animator anim in animators)
            anim.speed = 0f;

        foreach (Renderer rend in _renderers)
        {
            if (rend == null)
                continue;

            Material[] originals = rend.sharedMaterials;
            Material[] replaced =
                new Material[originals.Length];

            for (int i = 0; i < originals.Length; i++)
            {
                replaced[i] =
                    CreatePetrifyInstance(originals[i]);
            }

            rend.sharedMaterials = replaced;
        }

        BeginSweep();

        // 석화 방향 반전
        // 아래에서 위로 진행
        float temp = _fStartY;
        _fStartY = _fEndY;
        _fEndY = temp;

        SetCutoff(_fStartY);

        _step = EffectStep.Petrify;
    }

    // 원본 머티리얼에 맞는 석화 머티리얼 선택
    private Material ResolvePetrifyMaterial(
        Material original)
    {
        if (original != null &&
            petrifyMaterialOverrides != null)
        {
            foreach (var entry in petrifyMaterialOverrides)
            {
                if (entry == null ||
                    entry.originalMaterial == null ||
                    entry.stoneMaterial == null)
                    continue;

                if (original == entry.originalMaterial)
                    return entry.stoneMaterial;
            }

            foreach (var entry in petrifyMaterialOverrides)
            {
                if (entry == null ||
                    entry.originalMaterial == null ||
                    entry.stoneMaterial == null)
                    continue;

                Material source = entry.originalMaterial;

                if (original.name ==
                    source.name + " (Instance)" &&
                    original.HasProperty(ID_BASE_MAP) &&
                    source.HasProperty(ID_BASE_MAP) &&
                    original.GetTexture(ID_BASE_MAP) ==
                    source.GetTexture(ID_BASE_MAP))
                {
                    return entry.stoneMaterial;
                }
            }
        }

        return petrifyMaterial;
    }

    // 원본 텍스처 자동 복사
    private Material CreatePetrifyInstance(
        Material original)
    {
        Material instance =
            new Material(ResolvePetrifyMaterial(original));

        Texture texture = null;
        Color color = Color.white;

        if (original != null)
        {
            if (original.HasProperty(ID_BASE_MAP))
                texture = original.GetTexture(ID_BASE_MAP);

            if (original.HasProperty(ID_BASE_COLOR))
                color = original.GetColor(ID_BASE_COLOR);

            CopyTextureIfPresent(
                original,
                ID_BUMP_MAP,
                instance,
                ID_BASE_NORMAL);

            CopyTextureIfPresent(
                original,
                ID_METALLIC_GLOSS_MAP,
                instance,
                ID_BASE_METALLIC_SMOOTHNESS);
        }

        instance.SetTexture(
            ID_BASE_TEXTURE,
            texture != null
                ? texture
                : Texture2D.whiteTexture);

        instance.SetColor(ID_ALBEDO, color);

        _instances.Add(instance);

        return instance;
    }

    private static void CopyTextureIfPresent(
        Material source,
        int sourceProperty,
        Material destination,
        int destinationProperty)
    {
        if (!source.HasProperty(sourceProperty) ||
            !destination.HasProperty(destinationProperty))
            return;

        Texture texture =
            source.GetTexture(sourceProperty);

        if (texture != null)
        {
            destination.SetTexture(
                destinationProperty,
                texture);
        }
    }

    // 디졸브 시작
    private void StartDissolve()
    {
        List<Material> oldInstances =
            new List<Material>(_instances);

        _instances.Clear();

        foreach (Renderer rend in _renderers)
        {
            if (rend == null)
                continue;

            Material[] stones = rend.sharedMaterials;
            Material[] replaced =
                new Material[stones.Length];

            for (int i = 0; i < stones.Length; i++)
            {
                Material stone = stones[i];

                Texture stoneTexture =
                    stone != null &&
                    stone.HasProperty(ID_STONE_TEXTURE)
                    ? stone.GetTexture(ID_STONE_TEXTURE)
                    : null;

                Material instance =
                    new Material(dissolveMaterial);

                instance.SetTexture(
                    ID_BASE_TEXTURE,
                    stoneTexture != null
                        ? stoneTexture
                        : Texture2D.whiteTexture);

                instance.SetColor(
                    ID_ALBEDO,
                    Color.white);

                _instances.Add(instance);
                replaced[i] = instance;
            }

            rend.sharedMaterials = replaced;
        }

        foreach (Material mat in oldInstances)
            Destroy(mat);

        // 디졸브는 기존대로 위에서 아래로
        BeginSweep();

        _step = EffectStep.Dissolve;
    }

    private void BeginSweep()
    {
        Bounds bounds =
            new Bounds(transform.position, Vector3.zero);

        bool hasBounds = false;

        foreach (Renderer rend in _renderers)
        {
            if (rend == null)
                continue;

            if (!hasBounds)
            {
                bounds = rend.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(rend.bounds);
            }
        }

        float margin = 0.01f;

        foreach (Material mat in _instances)
        {
            float noise =
                mat.HasProperty(ID_NOISE_STRENGTH)
                ? Mathf.Abs(
                    mat.GetFloat(ID_NOISE_STRENGTH))
                : 0f;

            float edge =
                mat.HasProperty(ID_EDGE_WIDTH)
                ? Mathf.Abs(
                    mat.GetFloat(ID_EDGE_WIDTH))
                : 0f;

            margin = Mathf.Max(
                margin,
                noise + edge + 0.01f);
        }

        _fStartY = bounds.max.y + margin;
        _fEndY = bounds.min.y - margin;

        _fElapsed = 0f;

        SetCutoff(_fStartY);
    }

    private bool UpdateSweep(float duration)
    {
        float t = Mathf.Clamp01(
            _fElapsed / Mathf.Max(0.01f, duration));

        SetCutoff(
            Mathf.Lerp(_fStartY, _fEndY, t));

        return t >= 1f;
    }

    private void SetCutoff(float height)
    {
        foreach (Material mat in _instances)
        {
            if (mat != null)
                mat.SetFloat(ID_CUTOFF_HEIGHT, height);
        }
    }

    private void OnDestroy()
    {
        foreach (Material mat in _instances)
            Destroy(mat);

        _instances.Clear();
    }
}
