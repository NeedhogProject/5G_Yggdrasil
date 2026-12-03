using UnityEngine;

namespace VFXLab.StageAltar
{
    [DisallowMultipleComponent]
    public sealed class StageAltarAnchor : MonoBehaviour
    {
        [Tooltip("Replace the stone model under this object when using a different altar model.")]
        public Transform altarModel;
        [Tooltip("Place the altar's activation child under this point.")]
        public Transform vfxOrigin;
        [SerializeField] private AltarActivationVFX activationVFX;

        public AltarActivationVFX ActivationVFX => activationVFX;

        public void ActivateVisuals()
        {
            if (!activationVFX)
                return;

            if (activationVFX.gameObject.activeSelf)
                activationVFX.Replay();
            else
                activationVFX.gameObject.SetActive(true);
        }

        public void DeactivateVisuals()
        {
            if (activationVFX)
                activationVFX.Deactivate();
        }
    }
}
