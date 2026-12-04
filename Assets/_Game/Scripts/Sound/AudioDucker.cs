using FMODUnity;
using UnityEngine;

public class FMODProximityDuckingNode : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The FMOD StudioEventEmitter whose volume will be turned down.")]
    [SerializeField] private StudioEventEmitter targetEmitter;

    [Tooltip("Leave empty to automatically use the Main Camera transform.")]
    [SerializeField] private Transform targetTransform;

    [Header("Proximity Range (World Units)")]
    [Tooltip("Distance at which volume starts dropping from full (1.0) down toward 0 (-inf dB).")]
    [SerializeField] private float startDuckDistance = 10f;

    [Tooltip("Distance at or inside which volume reaches 0 (-inf dB).")]
    [SerializeField] private float muteDistance = 2f;

    [Header("Curve")]
    [Tooltip("X = normalized distance (0 = muteDistance, 1 = startDuckDistance). Y = volume multiplier (0 to 1).")]
    [SerializeField] private AnimationCurve volumeCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    private void Awake()
    {
        if (targetEmitter == null)
            targetEmitter = GetComponent<StudioEventEmitter>();

        if (targetTransform == null && Camera.main != null)
            targetTransform = Camera.main.transform;
    }

    private void Update()
    {
        if (targetEmitter == null || targetTransform == null)
            return;

        if (!targetEmitter.EventInstance.isValid())
            return;

        float distance = Vector2.Distance(transform.position, targetTransform.position);
        float targetVolume = CalculateVolume(distance);

        targetEmitter.EventInstance.setVolume(targetVolume);
    }

    private float CalculateVolume(float distance)
    {
        if (distance <= muteDistance)
            return 0f;

        if (distance >= startDuckDistance)
            return 1f;

        float range = Mathf.Max(0.0001f, startDuckDistance - muteDistance);
        float t = Mathf.Clamp01((distance - muteDistance) / range);
        float curvedVolume = volumeCurve.Evaluate(t);

        return Mathf.Clamp01(curvedVolume);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.65f, 0f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, startDuckDistance);

        Gizmos.color = new Color(1f, 0.15f, 0.15f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, muteDistance);
    }
}