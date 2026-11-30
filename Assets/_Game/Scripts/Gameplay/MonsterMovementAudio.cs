using FMODUnity;
using UnityEngine;
using UnityEngine.AI;

namespace Jamie.Gameplay
{
    [RequireComponent(typeof(NavMeshAgent))]
    [DisallowMultipleComponent]
    public sealed class MonsterMovementAudio : MonoBehaviour
    {
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private StudioEventEmitter walkEmitter;
        [SerializeField, Min(0f)] private float minimumSpeed = 0.1f;

        private StudioEventEmitter[] emitters;
        private bool[] emitterEnabled;
        private bool[] resumeEmitter;
        private EmitterGameEvent[] originalPlayTrigger;
        private bool muted;

        public bool IsMuted => muted;

        public void SetMuted(bool value)
        {
            if (muted == value)
                return;

            if (emitters == null)
            {
                emitters = GetComponentsInChildren<StudioEventEmitter>(true);
                emitterEnabled = new bool[emitters.Length];
                resumeEmitter = new bool[emitters.Length];
                originalPlayTrigger = new EmitterGameEvent[emitters.Length];
                for (int i = 0; i < emitters.Length; i++)
                {
                    emitterEnabled[i] = emitters[i].enabled;
                    originalPlayTrigger[i] = emitters[i].EventPlayTrigger;
                }
            }

            muted = value;
            for (int i = 0; i < emitters.Length; i++)
            {
                StudioEventEmitter emitter = emitters[i];
                if (emitter == null)
                    continue;

                if (muted)
                {
                    resumeEmitter[i] = emitter.IsActive ||
                        originalPlayTrigger[i] == EmitterGameEvent.ObjectStart ||
                        originalPlayTrigger[i] == EmitterGameEvent.ObjectEnable;
                    emitter.Stop();
                    emitter.enabled = false;
                }
                else
                {
                    bool resume = emitterEnabled[i] && resumeEmitter[i] &&
                        emitter.gameObject.activeInHierarchy;
                    if (resume &&
                        (originalPlayTrigger[i] == EmitterGameEvent.ObjectStart ||
                         originalPlayTrigger[i] == EmitterGameEvent.ObjectEnable))
                        emitter.EventPlayTrigger = EmitterGameEvent.None;

                    emitter.enabled = emitterEnabled[i];
                    if (resume)
                        emitter.Play();
                }
            }
        }

        private void Awake()
        {
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            if (walkEmitter == null)
            {
                Debug.LogError("Assign the Walk emitter.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            bool moving =
                !muted && Time.timeScale > 0f &&
                agent.isActiveAndEnabled &&
                agent.isOnNavMesh &&
                !agent.isStopped &&
                walkEmitter.isActiveAndEnabled &&
                agent.velocity.sqrMagnitude >
                    minimumSpeed * minimumSpeed;

            if (moving == walkEmitter.IsActive)
                return;

            if (moving)
                walkEmitter.Play();
            else
                walkEmitter.Stop();
        }

        private void OnDisable()
        {
            if (walkEmitter != null)
                walkEmitter.Stop();
        }
    }
}
