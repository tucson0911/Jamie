using UnityEngine;

namespace Jamie
{
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.18f;
        [SerializeField, Min(0f)] private float strength = 0.055f;
        [SerializeField, Min(1f)] private float frequency = 28f;

        private Vector3 appliedOffset;
        private float elapsed;
        private bool shaking;

        public void Shake()
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f)
                return;

            // Repeated attempts restart the nudge without stacking its strength.
            elapsed = 0f;
            shaking = true;
        }

        private void Update() => RemoveOffset();

        private void LateUpdate()
        {
            if (!shaking || Time.timeScale <= 0f)
                return;

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                shaking = false;
                return;
            }

            float envelope = 1f - elapsed / duration;
            appliedOffset = new Vector3(Mathf.Sin(elapsed * frequency * 6.283185f),
                Mathf.Sin(elapsed * frequency * 4.1f) * 0.35f, 0f) * (strength * envelope);
            transform.position += appliedOffset;
        }

        private void RemoveOffset()
        {
            transform.position -= appliedOffset;
            appliedOffset = Vector3.zero;
        }

        private void OnDisable()
        {
            RemoveOffset();
            shaking = false;
        }
    }
}
