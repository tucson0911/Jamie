using Jamie.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Jamie
{
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class DamageFlashDisplay : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Image overlay;
        [SerializeField] private Color hitColor = new Color(0.7f, 0.02f, 0.01f, 0.38f);
        [SerializeField, Min(0.01f)] private float fadeOutSeconds = 0.7f;

        private float previousHealth;

        private void Awake()
        {
            if (overlay == null)
                overlay = GetComponent<Image>();
            if (health == null)
                health = FindFirstObjectByType<PlayerHealth>();

            overlay.raycastTarget = false;
            Clear();
        }

        private void OnEnable()
        {
            if (health == null || overlay == null)
            {
                Debug.LogError("Assign Player Health and Overlay on DamageFlashDisplay.", this);
                enabled = false;
                return;
            }

            previousHealth = health.CurrentHealth;
            health.HealthChanged += OnHealthChanged;
        }

        private void OnHealthChanged()
        {
            float current = health.CurrentHealth;
            if (current < previousHealth)
                overlay.color = hitColor;
            else if (current > previousHealth)
                Clear();

            previousHealth = current;
        }

        private void Update()
        {
            Color color = overlay.color;
            color.a = Mathf.MoveTowards(color.a, 0f,
                Time.unscaledDeltaTime * hitColor.a / Mathf.Max(0.01f, fadeOutSeconds));
            overlay.color = color;
        }

        private void Clear()
        {
            if (overlay != null)
                overlay.color = new Color(hitColor.r, hitColor.g, hitColor.b, 0f);
        }

        private void OnDisable()
        {
            if (health != null)
                health.HealthChanged -= OnHealthChanged;
            Clear();
        }
    }
}
