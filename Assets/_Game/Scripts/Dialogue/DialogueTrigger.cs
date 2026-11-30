using System.Collections;
using UnityEngine;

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

        private void Awake()
        {
            if (dialoguePlayer == null)
                dialoguePlayer = FindFirstObjectByType<DialoguePlayer>();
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
            if (!isActiveAndEnabled || dialoguePlayer == null)
                return;

            if (firstPhase != HospitalPhase.First || lastPhase != HospitalPhase.Third)
            {
                var phases = FindFirstObjectByType<PhaseController>();
                if (phases == null || (int)phases.CurrentPhase < (int)firstPhase ||
                    (int)phases.CurrentPhase > (int)lastPhase)
                    return;
            }

            foreach (DialogueSequence sequence in sequences)
                dialoguePlayer.Play(sequence);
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
