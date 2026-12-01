
using UnityEngine;
using System.Collections.Generic;

public class PetrificationEffect : MonoBehaviour
{
    [SerializeField] private Material petrificationMaterial;
    [SerializeField] private float duration = 1.5f;

    private readonly List<Material> instances = new();

    private Transform target;
    private float startY;
    private float endY;
    private float elapsed;
    private bool isPlaying;
    private bool started;

    public void Play(Transform head)
    {
        if (started || head == null || petrificationMaterial == null)
            return;

        target = head;
        started = true;

        Renderer[] renderers =
            head.GetComponentsInChildren<Renderer>();

        Bounds bounds = new Bounds();
        bool hasBounds = false;

        foreach (Renderer rend in renderers)
        {
            if (!(rend is MeshRenderer) &&
                !(rend is SkinnedMeshRenderer))
                continue;

            if (!rend.enabled)
                continue;

            Material[] materials = rend.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                Material original = materials[i];

                Material instance =
                    new Material(petrificationMaterial);

                if (original != null)
                {
                    if (original.HasProperty("_BaseMap"))
                        instance.SetTexture("_Base_Texture",
                            original.GetTexture("_BaseMap"));

                    if (original.HasProperty("_BaseColor"))
                        instance.SetColor("_Albedo",
                            original.GetColor("_BaseColor"));
                }

                materials[i] = instance;
                instances.Add(instance);
            }

            rend.sharedMaterials = materials;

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

        if (!hasBounds)
        {
            Destroy(gameObject);
            return;
        }

        float margin =
            Mathf.Abs(petrificationMaterial.GetFloat("_Noise_Strength")) +
            Mathf.Abs(petrificationMaterial.GetFloat("_Edge_Width")) + 0.01f;

        startY = bounds.max.y + margin;
        endY = bounds.min.y - margin;

        elapsed = 0f;
        SetCutoff(startY);
        isPlaying = true;
    }

    private void Update()
    {
        if (started && target == null)
        {
            Destroy(gameObject);
            return;
        }

        if (!isPlaying) return;

        elapsed += Time.deltaTime;

        float t = Mathf.Clamp01(
            elapsed / Mathf.Max(0.01f, duration));

        SetCutoff(Mathf.Lerp(startY, endY, t));

        if (t >= 1f)
            isPlaying = false;
    }

    private void SetCutoff(float height)
    {
        foreach (Material mat in instances)
            mat.SetFloat("_Cutoff_Height", height);
    }

    private void OnDestroy()
    {
        foreach (Material mat in instances)
            Destroy(mat);
    }
}
