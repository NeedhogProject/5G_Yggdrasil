using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace VFXLab.StageAltar
{
    [DisallowMultipleComponent]
    public sealed class AltarActivationVFX : MonoBehaviour
    {
        [System.Serializable]
        private struct OrbitVariation
        {
            public float heightOffset;
            public float angleOffset;
            public float bobPhase;
            [Min(0f)] public float bobAmplitudeScale;
            [Min(0f)] public float bobFrequencyScale;
        }

        [Header("Rune stones")]
        [SerializeField] private Transform[] runeStones;
        [SerializeField, Min(0f)] private float riseStart;
        [SerializeField, Min(0f)] private float riseStagger = 0.018f;
        [SerializeField, Min(0.01f)] private float riseDuration = 1.9f;
        [SerializeField] private float hiddenHeight = -0.35f;
        [SerializeField] private float hoverHeight = 1.2f;
        [Tooltip("Rise progress. Values above 1 make the stones overshoot before settling.")]
        [SerializeField] private AnimationCurve riseCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 2.8f, 2.8f),
            new Keyframe(0.72f, 1.06f),
            new Keyframe(1f, 1f));

        [Header("Rune orbit")]
        [FormerlySerializedAs("domeRadius")]
        [Tooltip("Horizontal distance from the altar center. Bobbing does not change it.")]
        [SerializeField, Min(0.01f)] private float orbitRadius = 3.1f;
        [SerializeField, Min(0f)] private float orbitStart = 0.35f;
        [SerializeField] private float orbitDegreesPerSecond = 10.3f;
        [SerializeField, Min(0f)] private float bobAmplitude = 0.09f;
        [SerializeField, Min(0f)] private float bobFrequency = 0.25f;
        [SerializeField, Min(0f)] private float tiltDegrees = 5f;

        [Header("Rune facing")]
        [Tooltip("Maximum left/right turn from the rune's regular facing, in degrees.")]
        [SerializeField, Range(0f, 45f)] private float facingSwayDegrees = 22f;
        [Tooltip("Left/right turn cycles per second.")]
        [SerializeField, Min(0f)] private float facingSwayFrequency = 0.20f;

        [Header("Per-rune variations")]
        [Tooltip("One entry per rune, in the same order as Rune Stones. Offsets are added to the shared values.")]
        [SerializeField] private OrbitVariation[] orbitVariations;

        [Header("Return to idle")]
        [Tooltip("Seconds to fade the light and lower the runes after leaving the area.")]
        [SerializeField, Min(0.1f)] private float deactivationDuration = 1.25f;
        [SerializeField] private Renderer[] sealFadeRenderers;
        [SerializeField] private Renderer[] runeGlyphRenderers;

        public float Elapsed { get; private set; }
        public bool IsDeactivating { get; private set; }

        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
        private readonly List<FadeTarget> fadeTargets = new List<FadeTarget>();
        private MaterialPropertyBlock fadeBlock;
        private RunePose[] exitPoses;
        private ParticleSystem[] systems;
        private bool playing;
        private float exitElapsed;

        private sealed class FadeTarget
        {
            public Renderer renderer;
            public float fadeStart;
            public float fadeEnd;
            public float initialOpacity;
            public MaterialPropertyBlock original;
        }

        private struct RunePose
        {
            public bool visible;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
        }

        private void Awake()
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            exitPoses = new RunePose[runeStones?.Length ?? 0];
            fadeBlock = new MaterialPropertyBlock();
            foreach (ParticleSystem system in systems)
            {
                var renderer = system.GetComponent<Renderer>();
                bool isSeal = sealFadeRenderers != null && System.Array.IndexOf(sealFadeRenderers, renderer) >= 0;
                AddFadeTarget(renderer, isSeal ? 0.30f : 0f, isSeal ? 1f : 0.72f);
            }

            if (runeGlyphRenderers != null)
            {
                foreach (Renderer glyph in runeGlyphRenderers)
                    AddFadeTarget(glyph, 0.2f, 0.8f);
            }
        }

        private void OnEnable()
        {
            Replay();
        }

        [ContextMenu("Replay")]
        public void Replay()
        {
            if (!Application.isPlaying)
                return;

            RestoreFade();
            Elapsed = 0f;
            playing = true;
            SampleRunes();
            foreach (ParticleSystem system in systems)
            {
                if (!system.gameObject.activeInHierarchy)
                    continue;

                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                system.Play(false);
            }
        }

        public void SetPreviewTime(float seconds)
        {
            if (!Application.isPlaying)
                return;

            RestoreFade();
            Elapsed = Mathf.Max(0f, seconds);
            playing = false;
            SampleRunes();
            foreach (ParticleSystem system in systems)
            {
                if (system.gameObject.activeInHierarchy)
                    system.Simulate(GetParticlePreviewAge(system), false, true, false);
            }
        }

        [ContextMenu("Return to Idle")]
        public void Deactivate()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsDeactivating)
                return;

            playing = false;
            IsDeactivating = true;
            exitElapsed = 0f;
            foreach (FadeTarget target in fadeTargets)
            {
                target.renderer.GetPropertyBlock(target.original);
                target.initialOpacity = target.original.HasFloat(Opacity)
                    ? target.original.GetFloat(Opacity)
                    : target.renderer.sharedMaterial.GetFloat(Opacity);
            }

            for (int i = 0; i < exitPoses.Length; i++)
            {
                Transform rune = runeStones[i];
                if (rune)
                {
                    exitPoses[i] = new RunePose
                    {
                        visible = rune.gameObject.activeInHierarchy,
                        position = rune.localPosition,
                        rotation = rune.localRotation,
                        scale = rune.localScale
                    };
                }
            }

            foreach (ParticleSystem system in systems)
            {
                if (system.gameObject.activeInHierarchy)
                    system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void AddFadeTarget(Renderer renderer, float start, float end)
        {
            if (renderer && renderer.sharedMaterial && renderer.sharedMaterial.HasProperty(Opacity))
            {
                fadeTargets.Add(new FadeTarget
                {
                    renderer = renderer,
                    fadeStart = start,
                    fadeEnd = end,
                    original = new MaterialPropertyBlock()
                });
            }
        }

        private void RestoreFade()
        {
            if (!IsDeactivating)
                return;

            foreach (FadeTarget target in fadeTargets)
                target.renderer.SetPropertyBlock(target.original.isEmpty ? null : target.original);

            IsDeactivating = false;
        }

        private void UpdateDeactivation()
        {
            float duration = Mathf.Max(0.1f, deactivationDuration);
            exitElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(exitElapsed / duration);
            foreach (FadeTarget target in fadeTargets)
            {
                float fade = Mathf.SmoothStep(1f, 0f,
                    Mathf.InverseLerp(target.fadeStart, target.fadeEnd, progress));
                target.renderer.GetPropertyBlock(fadeBlock);
                fadeBlock.SetFloat(Opacity, target.initialOpacity * fade);
                target.renderer.SetPropertyBlock(fadeBlock);
            }

            float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.13f, 1f, progress));
            float shrink = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.55f, 1f, progress));
            // Let the orbit coast as the stones settle back down.
            float coast = duration * (progress - 0.5f * progress * progress);
            var turn = Quaternion.AngleAxis(Elapsed >= orbitStart ? -orbitDegreesPerSecond * coast : 0f, Vector3.up);
            for (int i = 0; i < exitPoses.Length; i++)
            {
                RunePose pose = exitPoses[i];
                if (!pose.visible)
                    continue;

                Transform rune = runeStones[i];
                Vector3 position = turn * pose.position;
                position.y = Mathf.Lerp(pose.position.y, hiddenHeight, sink);
                rune.SetLocalPositionAndRotation(position, turn * pose.rotation);
                rune.localScale = pose.scale * Mathf.Max(0.001f, shrink);
            }

            if (progress >= 1f)
            {
                gameObject.SetActive(false);
                RestoreFade();
            }
        }

        private void Update()
        {
            if (IsDeactivating)
            {
                UpdateDeactivation();
                return;
            }

            if (!playing)
                return;

            Elapsed += Time.deltaTime;
            SampleRunes();
        }

        private float RuneStartTime(int index) => riseStart + index * riseStagger;

        private float GetParticlePreviewAge(ParticleSystem system)
        {
            if (runeStones != null)
            {
                for (int i = 0; i < runeStones.Length; i++)
                {
                    Transform rune = runeStones[i];
                    if (rune && system.transform.IsChildOf(rune))
                        return Mathf.Max(0f, Elapsed - RuneStartTime(i));
                }
            }

            return Elapsed;
        }

        private void SampleRunes()
        {
            if (runeStones == null)
                return;

            float orbitTime = Mathf.Max(0f, Elapsed - orbitStart);
            float facingTime = orbitTime * facingSwayFrequency * 2f * Mathf.PI;
            for (int i = 0; i < runeStones.Length; i++)
            {
                Transform rune = runeStones[i];
                if (!rune)
                    continue;

                float age = Elapsed - RuneStartTime(i);
                bool visible = age >= 0f;
                if (rune.gameObject.activeSelf != visible)
                    rune.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                float progress = Mathf.Clamp01(age / riseDuration);
                OrbitVariation variation = orbitVariations != null && i < orbitVariations.Length
                    ? orbitVariations[i]
                    : new OrbitVariation
                    {
                        bobPhase = i * Mathf.Rad2Deg,
                        bobAmplitudeScale = 1f,
                        bobFrequencyScale = 1f
                    };

                float driftBlend = Mathf.SmoothStep(0f, 1f, orbitTime / 0.85f);
                float phase = variation.bobPhase * Mathf.Deg2Rad;
                float bobTime = orbitTime * bobFrequency * variation.bobFrequencyScale * 2f * Mathf.PI;
                float angle = 360f * i / runeStones.Length + variation.angleOffset
                    + orbitTime * orbitDegreesPerSecond;
                float bob = Mathf.Sin(bobTime + phase) * bobAmplitude * variation.bobAmplitudeScale * driftBlend;
                float height = Mathf.LerpUnclamped(hiddenHeight, hoverHeight + variation.heightOffset,
                    riseCurve.Evaluate(progress)) + bob;
                float radians = angle * Mathf.Deg2Rad;
                rune.localPosition = new Vector3(
                    Mathf.Cos(radians) * orbitRadius, height, Mathf.Sin(radians) * orbitRadius);
                float roll = Mathf.Sin(bobTime * 0.72f + phase) * tiltDegrees * driftBlend;
                float pitch = Mathf.Cos(bobTime * 0.55f + phase) * tiltDegrees * 0.55f * driftBlend;
                float facingSway = Mathf.Sin(facingTime + phase) * facingSwayDegrees * driftBlend;
                rune.localRotation = Quaternion.Euler(pitch, -angle + facingSway, roll);
                rune.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, progress);
            }
        }
    }
}
