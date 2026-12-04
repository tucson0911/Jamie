using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using FMODUnity;

namespace Jamie.Gameplay
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class JournalController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup journalPanel;

        [Header("Events")]
        [SerializeField] private UnityEvent onClosed = new UnityEvent();
        [SerializeField] private GameObject soundPlayer;
        private StudioEventEmitter soundEmitter;

        private float previousTimeScale = 1f;

        public bool IsOpen { get; private set; }


        private void Start()
        {
            if (soundPlayer != null)
            {
                soundEmitter = soundPlayer.GetComponent<StudioEventEmitter>();
            }
        }
        private void Awake()
        {
            if (journalPanel == null)
            {
                Debug.LogError(
                    "Assign Journal Panel on JournalController.", this);

                enabled = false;
                return;
            }

            SetVisible(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null ||
                !keyboard.tabKey.wasPressedThisFrame)
            {
                return;
            }

            if (IsOpen)
            {
                CloseJournal();
            }
            else
            {
                OpenJournal();
            }
        }

        private void PlayJournalState(float stateValue)
        {
            if (soundEmitter == null)
                return;

            Debug.Log($"Requested stateValue: {stateValue} | Inspector param: '{"JournalState"}'");
            soundEmitter.Play();
            soundEmitter.SetParameter("JournalState", stateValue);

            if (soundEmitter.EventInstance.isValid())
            {
                soundEmitter.EventInstance.getParameterByName("JournalState", out float currentValue);
                Debug.Log($"Door param '{"JournalState"}' is now: {currentValue}");
            }
        }

        public void OpenJournal()
        {
            // Notes, death transitions and other paused screens
            // already set the time scale to zero.
            if (!isActiveAndEnabled ||
                IsOpen ||
                journalPanel == null ||
                !GameSession.GetOrCreate().HasItem(ItemId.Journal) ||
                Time.timeScale <= 0f)
            {
                return;
            }

            PlayJournalState(0f);         

            previousTimeScale = Time.timeScale;
            IsOpen = true;

            SetVisible(true);
            Time.timeScale = 0f;
        }

        public void CloseJournal()
        {
            if (!IsOpen)
                return;

            PlayJournalState(1f);           
            IsOpen = false;
            SetVisible(false);

            Time.timeScale = previousTimeScale;

            if (isActiveAndEnabled)
                onClosed.Invoke();
        }

        private void SetVisible(bool visible)
        {
            if (journalPanel == null)
                return;

            journalPanel.alpha = visible ? 1f : 0f;
            journalPanel.interactable = visible;
            journalPanel.blocksRaycasts = visible;
        }

        private void OnDisable()
        {
            CloseJournal();
        }
    }
}
