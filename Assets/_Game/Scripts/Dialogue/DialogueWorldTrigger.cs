using UnityEngine;

namespace Jamie.Gameplay
{
    [RequireComponent(typeof(DialogueTrigger))]
    [DisallowMultipleComponent]
    public sealed class DialogueWorldTrigger : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float distance = 3f;
        [SerializeField] private bool requireLooking;
        [SerializeField] private bool requireVisibleRenderer;
        [SerializeField, Min(0f)] private float confirmationSeconds = 0.15f;

        private DialogueTrigger dialogue;
        private PlayerVision vision;
        private Camera viewCamera;
        private Renderer[] visuals;
        private float confirmedTime;
        private bool requested;

        private void Awake()
        {
            dialogue = GetComponent<DialogueTrigger>();
            vision = FindFirstObjectByType<PlayerVision>();
            viewCamera = Camera.main;
            visuals = target != null ? target.GetComponentsInChildren<Renderer>(true) :
                new Renderer[0];
        }

        private void Update()
        {
            if (requested || Time.timeScale <= 0f)
                return;

            if (!CanTrigger())
            {
                confirmedTime = 0f;
                return;
            }

            confirmedTime += Time.deltaTime;
            if (confirmedTime >= confirmationSeconds)
            {
                requested = true;
                dialogue.Play();
            }
        }

        private bool CanTrigger()
        {
            if (target == null || !target.gameObject.activeInHierarchy ||
                vision == null || !vision.isActiveAndEnabled ||
                dialogue == null || !dialogue.isActiveAndEnabled ||
                ((Vector2)target.position - vision.Origin).sqrMagnitude > distance * distance ||
                !vision.HasClearLineTo(target))
                return false;

            if (requireLooking)
            {
                if (viewCamera == null || !vision.CanSeeTarget(target))
                    return false;

                Vector3 point = viewCamera.WorldToViewportPoint(target.position);
                if (point.z <= 0f || point.x < 0f || point.x > 1f ||
                    point.y < 0f || point.y > 1f)
                    return false;
            }

            if (requireVisibleRenderer)
            {
                foreach (Renderer visual in visuals)
                    if (visual != null && visual.enabled && visual.gameObject.activeInHierarchy)
                        return true;

                return false;
            }

            return true;
        }
    }
}
