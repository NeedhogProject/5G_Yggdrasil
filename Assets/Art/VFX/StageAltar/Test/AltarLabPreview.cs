using UnityEngine;

namespace VFXLab.StageAltar
{
    public sealed class AltarLabPreview : MonoBehaviour
    {
        public StageAltarAnchor altar;
        public bool autoPlay = true;
        public float idleDuration = 1.5f;

        private float timer;

        private void Update()
        {
            if (!autoPlay || !altar)
                return;

            timer += Time.deltaTime;
            if (timer >= idleDuration)
                Activate();
        }

        public void Activate()
        {
            autoPlay = false;
            if (altar)
                altar.ActivateVisuals();
        }

        public void LeaveArea()
        {
            autoPlay = false;
            if (altar)
                altar.DeactivateVisuals();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 360, 125), GUI.skin.box);
            GUILayout.Label("STAGE ALTAR / VFX LAB");
            string status = "Idle: no rune stones";
            var current = altar ? altar.ActivationVFX : null;
            if (current && current.isActiveAndEnabled)
                status = current.IsDeactivating ? "Returning to idle..." : $"Activation: {current.Elapsed:F2} s";
            GUILayout.Label(status);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Activate / Replay"))
                Activate();
            if (GUILayout.Button("Leave Area"))
                LeaveArea();
            GUILayout.EndHorizontal();
            GUILayout.Label("Leave Area previews the return to Idle.");
            GUILayout.EndArea();
        }
    }
}
