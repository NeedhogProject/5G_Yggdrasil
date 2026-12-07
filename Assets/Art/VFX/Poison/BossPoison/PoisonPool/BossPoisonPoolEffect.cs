using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VFXLab.BossPoison
{
    [DisallowMultipleComponent]
    public sealed class BossPoisonPoolEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        [SerializeField, Min(0f)]
        [Tooltip("Seconds the fully spread pool stays active before it starts fading.")]
        private float sustainSeconds = 5.8f;
        [SerializeField, Min(0.05f)] private float spreadSeconds = 1.0f;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 2.2f;

        [SerializeField] private ParticleSystem surfaceBase;
        [SerializeField] private ParticleSystem surfaceSheen;
        [SerializeField] private ParticleSystem[] sustainedEmitters;

        private ParticleSystem[] systems;
        private MaterialPropertyBlock properties;
        private ParticleSystemRenderer baseRenderer;
        private Color baseColor;
        private Vector3 baseScale;
        private Vector3 sheenScale;
        private List<KeyValuePair<ParticleSystemRenderer, float>> opacityTargets;
        private Coroutine playback;

        public float SustainSeconds
        {
            get => sustainSeconds;
            set => sustainSeconds = Mathf.Max(0f, value);
        }

        public bool IsPlaying => playback != null;

        private void Awake()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            properties = new MaterialPropertyBlock();
            baseRenderer = surfaceBase.GetComponent<ParticleSystemRenderer>();
            baseColor = baseRenderer.sharedMaterial.GetColor(BaseColorId);
            baseScale = surfaceBase.transform.localScale;
            sheenScale = surfaceSheen.transform.localScale;
            opacityTargets = new List<KeyValuePair<ParticleSystemRenderer, float>>();

            foreach (var system in systems)
            {
                var renderer = system.GetComponent<ParticleSystemRenderer>();
                var material = renderer.sharedMaterial;
                if (material && material.HasProperty(OpacityId))
                {
                    opacityTargets.Add(new KeyValuePair<ParticleSystemRenderer, float>(
                        renderer, material.GetFloat(OpacityId)));
                }
            }
        }

        private void OnEnable()
        {
            PlayEffect();
        }

        private void OnDisable()
        {
            if (playback != null)
                StopCoroutine(playback);

            playback = null;
            ClearParticles();
        }

        public void PlayEffect()
        {
            if (!isActiveAndEnabled)
                return;

            if (playback != null)
                StopCoroutine(playback);

            ClearParticles();
            playback = StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            SetSurface(0.13f, 0f);
            surfaceBase.Play(false);
            surfaceSheen.Play(false);

            float spread = Mathf.Max(0.05f, spreadSeconds);
            for (float elapsed = 0f; elapsed < spread; elapsed += Time.deltaTime)
            {
                float progress = elapsed / spread;
                SetSurface(Mathf.SmoothStep(0.13f, 1f, progress),
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 1.22f)));
                yield return null;
            }

            SetSurface(1f, 1f);
            foreach (var emitter in sustainedEmitters)
                emitter.Play(false);

            float holdStarted = Time.time;
            while (Time.time - holdStarted < SustainSeconds)
                yield return null;

            foreach (var emitter in sustainedEmitters)
                emitter.Stop(false, ParticleSystemStopBehavior.StopEmitting);

            float fade = Mathf.Max(0.05f, fadeSeconds);
            for (float elapsed = 0f; elapsed < fade; elapsed += Time.deltaTime)
            {
                float progress = elapsed / fade;
                SetSurface(Mathf.Lerp(1f, 0.35f, progress * progress),
                    Mathf.SmoothStep(1f, 0f, progress));
                yield return null;
            }

            SetSurface(0.35f, 0f);
            ClearParticles();
            playback = null;
        }

        private void SetSurface(float scale, float opacity)
        {
            surfaceBase.transform.localScale = baseScale * scale;
            surfaceSheen.transform.localScale = sheenScale * scale;

            baseRenderer.GetPropertyBlock(properties);
            var color = baseColor;
            color.a *= opacity;
            properties.SetColor(BaseColorId, color);
            baseRenderer.SetPropertyBlock(properties);

            foreach (var target in opacityTargets)
            {
                target.Key.GetPropertyBlock(properties);
                properties.SetFloat(OpacityId, target.Value * opacity);
                target.Key.SetPropertyBlock(properties);
            }
        }

        private void ClearParticles()
        {
            if (systems == null)
                return;

            foreach (var system in systems)
            {
                if (system)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
