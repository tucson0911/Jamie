using FMODUnity;
using UnityEngine;
using UnityEngine.Events;

namespace Jamie.Gameplay
{
    [RequireComponent(typeof(DoorMechanism))]
    [DisallowMultipleComponent]
    public sealed class KeyDoorInteractable : WorldInteractable
    {
        private float lockedParam = 0f;
        [SerializeField] private string doorName = "reception door";
        [SerializeField] private GameObject soundPlayer;
        private StudioEventEmitter soundEmitter;
        [SerializeField] private bool needsKey = true;
        [SerializeField, Tooltip("Keep this door locked in every phase.")]
        
        private bool permanentlyLocked;

        [SerializeField]
        private ItemId requiredItem =
            ItemId.ReceptionKey;

        [SerializeField] private bool requireFlashlight;

        private DoorMechanism door;
        private PhaseDoorLock phaseLock;
        private bool unlocked;

        [Header("Temporary Lock")]
        [SerializeField] private UnityEvent onTemporaryLockedAttempt = new UnityEvent();
        private bool temporarilyLocked;

        public void SetTemporarilyLocked(bool locked)
        {
            temporarilyLocked = locked;
            if (locked && door != null)
                door.SetOpen(false);
        }

        public override bool RequiresFlashlight =>
            requireFlashlight;
        public override bool HighlightWithoutFlashlight =>
            !RequiresFlashlight;

        public override string Prompt
        {
            get
            {
                if (permanentlyLocked || temporarilyLocked)
                    return $"E - Examine {doorName} (locked)";

                if (phaseLock != null && phaseLock.IsLocked)
                {
                    return $"E - Examine {doorName} " +
                        $"(marked {phaseLock.DoorNumber})";
                }
                if (needsKey && !unlocked)
                    return $"E - Unlock {doorName} (key needed)";

                string action = door.IsOpen ? "Close" : "Open";
                return $"E - {action} {doorName}";
            }
        }

        private void Awake()
        {
            door = GetComponent<DoorMechanism>();
            phaseLock = GetComponent<PhaseDoorLock>();
        }

        public override bool CanInteract(WorldInteractor interactor)
        {
            return door != null && door.isActiveAndEnabled;
        }

        public override void Interact(WorldInteractor interactor)
        {
            if (!CanInteract(interactor))
                return;

            if (temporarilyLocked)
            {
                PlayDoorState(0f);
                LockedFeedback();
                onTemporaryLockedAttempt.Invoke();
                return;
            }

            if (permanentlyLocked)
            {
                PlayDoorState(0f);
                LockedFeedback();
                Debug.Log($"[Door] The {doorName} is locked.", this);
                return;
            }

            if (phaseLock != null && !phaseLock.TryAccess())
            {
                PlayDoorState(0f);
                LockedFeedback();
                return;
            }

            if (needsKey && !unlocked)
            {
                ItemInventory inventory =
                    interactor.Player.GetComponent<ItemInventory>();

                if (inventory == null || !inventory.Has(requiredItem))
                {
                    PlayDoorState(0f);
                    LockedFeedback();
                    Debug.Log(
                        $"[Door] The {doorName} is locked. Find its key.",
                        this);
                    return;
                }

                unlocked = true;
            }

            door.SetOpen(!door.IsOpen);
        }

        private void Start()
        {
            if (soundPlayer != null)
            {
                soundEmitter = soundPlayer.GetComponent<StudioEventEmitter>();
            }
        }

        private void PlayDoorState(float stateValue)
        {
            if (soundEmitter == null)
                return;

            Debug.Log($"Requested stateValue: {stateValue} | Inspector param: '{"DoorState"}'");
            soundEmitter.Play();
            soundEmitter.SetParameter("DoorState", stateValue);

            if (soundEmitter.EventInstance.isValid())
            {
                soundEmitter.EventInstance.getParameterByName("DoorState", out float currentValue);
                Debug.Log($"Door param '{"DoorState"}' is now: {currentValue}");
            }
        }

        private static void LockedFeedback()
        {
            Camera camera = Camera.main;
            if (camera != null && camera.TryGetComponent<CameraShake>(out var shake))
                shake.Shake();
        }
    }
}
