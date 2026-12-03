using UnityEngine;
using UnityEngine.Events;

namespace Jamie.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class GeneratorInteractable : WorldInteractable
    {
        [SerializeField] private PhaseController phases;
        [SerializeField] private HospitalPowerOutage hospitalPower;

        [Header("Inspection")]
        [SerializeField] private bool inspectionOnly;
        [SerializeField] private DialoguePlayer dialoguePlayer;
        [SerializeField] private DialogueSequence beforeOutageDialogue;
        [SerializeField] private DialogueSequence duringOutageDialogue;

        [Header("Trigger Settings")]
        [Tooltip("The trigger zone GameObject to enable once the generator is started.")]
        [SerializeField] private GameObject triggerZoneToEnable;

        [SerializeField]
        private UnityEvent onStarted = new UnityEvent();

        private bool ready;

        public bool IsPowered { get; private set; }

        public override string Prompt => inspectionOnly
            ? "E - Inspect generator"
            : hospitalPower != null && hospitalPower.IsOutage
                ? "E - Put battery into generator"
                : "E - Inspect battery";

        public override bool RequiresFlashlight => false;

        public override bool HighlightWithoutFlashlight => true;

        private void Awake()
        {
            if (phases == null)
                phases = FindFirstObjectByType<PhaseController>();

            if (hospitalPower == null)
                hospitalPower = FindFirstObjectByType<HospitalPowerOutage>();

            if (dialoguePlayer == null)
                dialoguePlayer = FindFirstObjectByType<DialoguePlayer>();

            if (phases == null || hospitalPower == null)
            {
                Debug.LogError(
                    "Assign Phases and Hospital Power " +
                    "on GeneratorInteractable.", this);

                enabled = false;
                return;
            }

            ready = true;
        }

        public override bool CanInteract(WorldInteractor interactor)
        {
            return ready &&
                isActiveAndEnabled &&
                Time.timeScale > 0f &&
                !IsPowered &&
                phases.CurrentPhase == HospitalPhase.First &&
                (dialoguePlayer == null || !dialoguePlayer.IsPlaying);
        }

        public override void Interact(WorldInteractor interactor)
        {
            if (!CanInteract(interactor))
                return;

            if (inspectionOnly || !hospitalPower.IsOutage)
            {
                if (dialoguePlayer != null)
                    dialoguePlayer.Play(hospitalPower.IsOutage
                        ? duringOutageDialogue : beforeOutageDialogue);
                return;
            }

            IsPowered = true;

            Debug.Log("[Generator] Started.", this);

            // Enable the trigger zone directly via code
            if (triggerZoneToEnable != null)
            {
                triggerZoneToEnable.SetActive(true);
            }

            onStarted.Invoke();
        }
    }
}
