using FMODUnity;
using UnityEngine;

namespace Jamie.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class DoorMechanism : MonoBehaviour
    {
        [SerializeField] private string doorStateParam = "DoorState";
        [SerializeField] private float lockedValue = 0f;
        [SerializeField] private float openValue = 1f;
        [SerializeField] private float closeValue = 2f;
        [SerializeField] private Transform doorVisual;
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private Transform openDoorVisual;
        [SerializeField] private GameObject soundPlayer;
        private StudioEventEmitter soundEmitter;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (doorVisual == null || blockingCollider == null ||
                doorVisual == transform ||
                !doorVisual.IsChildOf(transform))
            {
                Debug.LogError(
                    "Assign a child DoorPanel and its blocking collider.",
                    this);
                enabled = false;
                return;
            }

            SetOpen(false, playSound: false);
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

            soundEmitter.Play();
            soundEmitter.SetParameter(doorStateParam, stateValue);

            if (soundEmitter.EventInstance.isValid())
            {
                soundEmitter.EventInstance.getParameterByName(doorStateParam, out float currentValue);
                Debug.Log($"Door param '{doorStateParam}' is now: {currentValue}");
            }
        }

        public void SetOpen(bool open, bool playSound = true)
        {
            if (!isActiveAndEnabled ||
                doorVisual == null || blockingCollider == null)
            {
                return;
            }

            bool stateChanged = IsOpen != open;

            if (playSound && stateChanged && soundEmitter != null)
            {
                PlayDoorState(open ? openValue : closeValue);
            }

            IsOpen = open;
            blockingCollider.enabled = !open;
            doorVisual.gameObject.SetActive(!open);
            if (openDoorVisual != null)
            {
                openDoorVisual.gameObject.SetActive(open);
            }


        }
    }
}