using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Jamie.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialoguePlayer dialoguePlayer;
        [SerializeField] private DialogueSequence[] sequences = new DialogueSequence[0];
        [SerializeField] private bool playOnSceneStart;
        [SerializeField] private bool playOnPlayerEntry;
        [SerializeField, Tooltip("When assigned, player entry only plays while this door is open.")]
        private DoorMechanism entryDoor;

        [Header("Available Phases")]
        [SerializeField] private HospitalPhase firstPhase = HospitalPhase.First;
        [SerializeField] private HospitalPhase lastPhase = HospitalPhase.Third;

        [Header("After the final dialogue finishes")]
        [SerializeField] private UnityEvent onFinished = new UnityEvent();
        private DialogueSequence awaitingCompletion;

        private void Awake()
        {
            if (dialoguePlayer == null)
                dialoguePlayer = FindFirstObjectByType<DialoguePlayer>();
        }

        private void OnEnable()
        {
            if (dialoguePlayer != null)
                dialoguePlayer.SequenceCompleted += OnSequenceCompleted;
        }

        private void OnDisable()
        {
            if (dialoguePlayer != null)
                dialoguePlayer.SequenceCompleted -= OnSequenceCompleted;
            awaitingCompletion = null;
        }

        private IEnumerator Start()
        {
            if (!playOnSceneStart)
                yield break;

            var deathLoop = FindFirstObjectByType<DeathLoopController>();
            while (Time.timeScale <= 0f ||
                (deathLoop != null && deathLoop.IsTransitioning))
                yield return null;

            Play();
        }

        public void Play()
        {
            if (!isActiveAndEnabled || dialoguePlayer == null || !IsPhaseAvailable())
                return;

            foreach (DialogueSequence sequence in sequences)
                if (dialoguePlayer.TryPlay(sequence))
                    awaitingCompletion = sequence;
        }

        private bool IsPhaseAvailable()
        {
            if (firstPhase != HospitalPhase.First || lastPhase != HospitalPhase.Third)
            {
                var phases = FindFirstObjectByType<PhaseController>();
                if (phases == null || (int)phases.CurrentPhase < (int)firstPhase ||
                    (int)phases.CurrentPhase > (int)lastPhase)
                    return false;
            }

            return true;
        }

        private void OnSequenceCompleted(DialogueSequence sequence)
        {
            if (sequence != awaitingCompletion)
                return;

            awaitingCompletion = null;
            if (isActiveAndEnabled && IsPhaseAvailable())
                onFinished.Invoke();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (playOnPlayerEntry && (entryDoor == null || entryDoor.IsOpen) &&
                other != null &&
                other.GetComponentInParent<PlayerController>() != null)
                Play();
        }
    }
}
