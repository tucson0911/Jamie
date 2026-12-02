using System;
using UnityEngine;
using UnityEngine.Events;

namespace Jamie.Gameplay
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class KeyLockedContainer : WorldInteractable
    {
        [SerializeField] private string containerName = "medicine case";
        [SerializeField] private ItemId requiredKey = ItemId.MedicineCaseKey;
        [SerializeField] private WorldInteractable[] contents = Array.Empty<WorldInteractable>();
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private GameObject closedLid;
        [SerializeField] private GameObject openLid;
        [SerializeField] private UnityEvent onUnlocked = new UnityEvent();

        public bool IsUnlocked { get; private set; }
        public override bool RequiresFlashlight => false;
        public override bool HighlightWithoutFlashlight => true;
        public override string Prompt => GameSession.GetOrCreate().HasItem(requiredKey)
            ? $"E - Unlock {containerName}"
            : $"E - {containerName} (locked - examination key needed)";

        private void Awake()
        {
            foreach (WorldInteractable content in contents)
                if (content != null && content != this) content.enabled = false;
            if (closedLid != null) closedLid.SetActive(true);
            if (openLid != null) openLid.SetActive(false);
        }

        public override Vector2 GetInteractionPoint(Vector2 origin) =>
            blockingCollider != null && blockingCollider.enabled ?
                blockingCollider.ClosestPoint(origin) : base.GetInteractionPoint(origin);

        public override bool CanInteract(WorldInteractor interactor) =>
            isActiveAndEnabled && !IsUnlocked && interactor != null;

        public override void Interact(WorldInteractor interactor)
        {
            if (Time.timeScale <= 0f || !CanInteract(interactor))
                return;
            if (!GameSession.GetOrCreate().HasItem(requiredKey))
            {
                if (Camera.main != null && Camera.main.TryGetComponent<CameraShake>(out var shake))
                    shake.Shake();
                return;
            }

            IsUnlocked = true;
            if (blockingCollider != null) blockingCollider.enabled = false;
            if (closedLid != null) closedLid.SetActive(false);
            if (openLid != null) openLid.SetActive(true);
            foreach (WorldInteractable content in contents)
                if (content != null && content != this) content.enabled = true;
            onUnlocked.Invoke();
        }
    }
}
