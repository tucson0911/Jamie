using UnityEngine;

namespace Jamie.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ItemPickup : WorldInteractable
    {
        [SerializeField] private ItemId item =
            ItemId.ReceptionKey;

        [SerializeField] private string displayName =
            "reception key";

        [SerializeField] private bool requireFlashlight;
        [SerializeField] private JournalEntry journalEntry;

        private GameSession session;

        public override string Prompt =>
            $"E - Pick up {displayName}";

        public override bool RequiresFlashlight =>
            requireFlashlight;

        public override bool HighlightWithoutFlashlight =>
            !RequiresFlashlight;

        private void OnEnable()
        {
            session = GameSession.GetOrCreate();
            if (session.HasItem(item))
            {
                gameObject.SetActive(false);
                return;
            }

            session.ItemCollected += OnItemCollected;
        }

        private void OnDisable()
        {
            if (session != null)
                session.ItemCollected -= OnItemCollected;
        }

        private void OnItemCollected(ItemId collected)
        {
            if (collected == item)
                gameObject.SetActive(false);
        }

        public override bool CanInteract(WorldInteractor interactor)
        {
            return isActiveAndEnabled && interactor != null &&
                !GameSession.GetOrCreate().HasItem(item);
        }

        public override void Interact(WorldInteractor interactor)
        {
            if (!CanInteract(interactor))
                return;

            ItemInventory inventory =
                interactor.Player.GetComponent<ItemInventory>();

            if (inventory == null)
            {
                Debug.LogError(
                    "Add ItemInventory to the Player.", this);
                return;
            }

            inventory.Add(item);
            GameSession.GetOrCreate().AddJournalEntry(journalEntry);

            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}