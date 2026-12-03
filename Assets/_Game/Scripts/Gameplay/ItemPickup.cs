using FMODUnity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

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
        [SerializeField] private GameObject soundPlayer;
        private StudioEventEmitter soundEmitter;
        [Header("After Collection")]
        [SerializeField] private UnityEvent onCollected = new UnityEvent();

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

        private void Start()
        {
            if (soundPlayer != null)
            {
                soundEmitter = soundPlayer.GetComponent<StudioEventEmitter>();
            }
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
            if (soundEmitter != null)
            {
                soundEmitter.Play();
            }
            inventory.Add(item);
            GameSession.GetOrCreate().AddJournalEntry(journalEntry);
            onCollected.Invoke();

            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
