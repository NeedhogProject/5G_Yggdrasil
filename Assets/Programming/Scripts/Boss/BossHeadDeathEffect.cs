// BossHeadDeathEffect.cs
// 니드호그 보스 머리 사망 연출 (왼쪽/오른쪽/가운데 공용)
// 석화 머티리얼(MT_Petrification)로 위에서 아래로 돌이 된 뒤, 디졸브 머티리얼로 위에서 아래로 사라진다.
// 셰이더 Position 노드는 World 기준이라 Cutoff Height 를 렌더러 월드 높이로 내린다.
// Update 로 진행하므로 BossHead.StopAll 의 StopAllCoroutines 에 끊기지 않는다.
// 멀티: BossHead.ProcessDeath 가 모든 PC 에서 호출되므로 연출도 각 PC 에서 재생된다.
// 담당: 정건희
//
// [설정]
// 1. 각 BossHead 와 같은 오브젝트에 부착
// 2. petrifyMaterial 에 MT_Petrification, dissolveMaterial 에 Shader Graphs_Dissolve_Nomarl 연결
// 3. 가운데 머리는 startDelay 에 Die 애니메이션 길이 입력, BossNidhogg 의 endingDelay 는 전체 연출 시간보다 길게

using System.Collections.Generic;
using UnityEngine;

public class BossHeadDeathEffect : MonoBehaviour
{
    private enum EffectStep
    {
        None,
        Delay,      // 시작 대기 (Die 애니메이션)
        Petrify,    // 돌로 변하는 중
        Hold,       // 돌 상태 유지
        Dissolve,   // 사라지는 중
        Done
    }

    [Tooltip("석화 머티리얼 (MT_Petrification)")]
    [SerializeField] private Material petrifyMaterial;

    [Tooltip("디졸브 머티리얼 (Shader Graphs_Dissolve_Nomarl)")]
    [SerializeField] private Material dissolveMaterial;

    [Tooltip("사망 후 석화 시작까지 대기 (초, 가운데 머리는 Die 애니메이션 길이)")]
    [SerializeField] private float startDelay = 0f;

    [Tooltip("돌로 변하는 데 걸리는 시간 (초)")]
    [SerializeField] private float petrifyDuration = 1.5f;

    [Tooltip("돌 상태로 유지하는 시간 (초)")]
    [SerializeField] private float holdDuration = 0.5f;

    [Tooltip("사라지는 데 걸리는 시간 (초)")]
    [SerializeField] private float dissolveDuration = 1.5f;

    // 석화, 디졸브 셰이더 공용 프로퍼티
    private static readonly int ID_CUTOFF_HEIGHT  = Shader.PropertyToID("_Cutoff_Height");
    private static readonly int ID_BASE_TEXTURE   = Shader.PropertyToID("_Base_Texture");
    private static readonly int ID_ALBEDO         = Shader.PropertyToID("_Albedo");
    private static readonly int ID_NOISE_STRENGTH = Shader.PropertyToID("_Noise_Strength");
    private static readonly int ID_EDGE_WIDTH     = Shader.PropertyToID("_Edge_Width");
    private static readonly int ID_STONE_TEXTURE  = Shader.PropertyToID("_Stone_Texture");

    // URP Lit 원본 프로퍼티
    private static readonly int ID_BASE_MAP   = Shader.PropertyToID("_BaseMap");
    private static readonly int ID_BASE_COLOR = Shader.PropertyToID("_BaseColor");

    private readonly List<Renderer> _renderers = new List<Renderer>();
    private readonly List<Material> _instances = new List<Material>();

    private EffectStep _step = EffectStep.None;
    private float _fElapsed = 0f;
    private float _fStartY = 0f;
    private float _fEndY = 0f;

    // 사망 연출 시작 (BossHead.ProcessDeath 에서 호출, 두 번째 호출은 무시)
    public void Play()
    {
        if (_step != EffectStep.None)
        {
            return;
        }
        if (petrifyMaterial == null || dissolveMaterial == null)
        {
            Debug.LogWarning("[BossHeadDeathEffect] " + name + " 에 석화 또는 디졸브 머티리얼이 연결되지 않아 연출을 생략합니다.");
            _step = EffectStep.Done;
            return;
        }

        CollectRenderers();
        _fElapsed = 0f;
        _step = EffectStep.Delay;
    }

    private void Update()
    {
        if (_step == EffectStep.None || _step == EffectStep.Done)
        {
            return;
        }

        _fElapsed += Time.deltaTime;

        if (_step == EffectStep.Delay)
        {
            if (_fElapsed >= startDelay)
            {
                StartPetrify();
            }
        }
        else if (_step == EffectStep.Petrify)
        {
            if (UpdateSweep(petrifyDuration) == true)
            {
                _fElapsed = 0f;
                _step = EffectStep.Hold;
            }
        }
        else if (_step == EffectStep.Hold)
        {
            if (_fElapsed >= holdDuration)
            {
                StartDissolve();
            }
        }
        else if (_step == EffectStep.Dissolve)
        {
            if (UpdateSweep(dissolveDuration) == true)
            {
                _step = EffectStep.Done;
            }
        }
    }

    private void OnDestroy()
    {
        ClearInstances();
    }

    // 메쉬 렌더러만 대상 (HP바, 파티클 제외)
    private void CollectRenderers()
    {
        _renderers.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer is SkinnedMeshRenderer == false && renderer is MeshRenderer == false)
            {
                continue;
            }
            if (renderer.enabled == false)
            {
                continue;
            }
            _renderers.Add(renderer);
        }
    }

    // 원본 텍스처와 색을 이어받은 석화 인스턴스로 교체, 애니메이션은 돌이 되는 순간 정지
    private void StartPetrify()
    {
        Animator[] animators = GetComponentsInChildren<Animator>();
        for (int i = 0; i < animators.Length; i++)
        {
            animators[i].speed = 0f;
        }

        for (int i = 0; i < _renderers.Count; i++)
        {
            Material[] originals = _renderers[i].sharedMaterials;
            Material[] replaced = new Material[originals.Length];
            for (int j = 0; j < originals.Length; j++)
            {
                replaced[j] = CreatePetrifyInstance(originals[j]);
            }
            _renderers[i].sharedMaterials = replaced;
        }

        BeginSweep(petrifyMaterial);
        _step = EffectStep.Petrify;
    }

    // 돌 텍스처로 칠한 디졸브 인스턴스로 교체 (석화 인스턴스는 정리)
    private void StartDissolve()
    {
        ClearInstances();

        Texture stoneTexture = petrifyMaterial.GetTexture(ID_STONE_TEXTURE);
        for (int i = 0; i < _renderers.Count; i++)
        {
            int nCount = _renderers[i].sharedMaterials.Length;
            Material[] replaced = new Material[nCount];
            for (int j = 0; j < nCount; j++)
            {
                Material instance = new Material(dissolveMaterial);
                // 위험: 비워두면 디졸브 머티리얼의 기본 텍스처가 보이므로 흰색으로 대체
                instance.SetTexture(ID_BASE_TEXTURE, stoneTexture != null ? stoneTexture : Texture2D.whiteTexture);
                instance.SetColor(ID_ALBEDO, Color.white);
                _instances.Add(instance);
                replaced[j] = instance;
            }
            _renderers[i].sharedMaterials = replaced;
        }

        BeginSweep(dissolveMaterial);
        _step = EffectStep.Dissolve;
    }

    private Material CreatePetrifyInstance(Material _original)
    {
        Material instance = new Material(petrifyMaterial);

        Texture texture = null;
        Color color = Color.white;
        if (_original != null)
        {
            if (_original.HasProperty(ID_BASE_MAP) == true)
            {
                texture = _original.GetTexture(ID_BASE_MAP);
            }
            if (_original.HasProperty(ID_BASE_COLOR) == true)
            {
                color = _original.GetColor(ID_BASE_COLOR);
            }
        }

        // 위험: 비워두면 석화 머티리얼의 기본 텍스처가 보이므로 흰색으로 대체
        instance.SetTexture(ID_BASE_TEXTURE, texture != null ? texture : Texture2D.whiteTexture);
        instance.SetColor(ID_ALBEDO, color);

        _instances.Add(instance);
        return instance;
    }

    // 렌더러 월드 높이 위에서 아래로 내려갈 구간 설정 (노이즈와 경계선 두께만큼 여유)
    private void BeginSweep(Material _source)
    {
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        for (int i = 0; i < _renderers.Count; i++)
        {
            if (i == 0)
            {
                bounds = _renderers[i].bounds;
            }
            else
            {
                bounds.Encapsulate(_renderers[i].bounds);
            }
        }

        float fMargin = _source.GetFloat(ID_NOISE_STRENGTH) + _source.GetFloat(ID_EDGE_WIDTH);
        _fStartY = bounds.max.y + fMargin;
        _fEndY = bounds.min.y - fMargin;
        _fElapsed = 0f;
        SetCutoff(_fStartY);
    }

    // 높이를 내리고 끝났으면 true
    private bool UpdateSweep(float _fDuration)
    {
        float fT = Mathf.Clamp01(_fElapsed / Mathf.Max(0.01f, _fDuration));
        SetCutoff(Mathf.Lerp(_fStartY, _fEndY, fT));
        return fT >= 1f;
    }

    private void SetCutoff(float _fHeight)
    {
        for (int i = 0; i < _instances.Count; i++)
        {
            _instances[i].SetFloat(ID_CUTOFF_HEIGHT, _fHeight);
        }
    }

    private void ClearInstances()
    {
        for (int i = 0; i < _instances.Count; i++)
        {
            Destroy(_instances[i]);
        }
        _instances.Clear();
    }
}
