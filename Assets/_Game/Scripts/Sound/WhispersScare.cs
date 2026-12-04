using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(StudioEventEmitter))]
public class FMODTriggerOnceBox2D : MonoBehaviour
{
    [Tooltip("Leave empty to allow any 2D object with a collider/rigidbody to trigger it.")]
    [SerializeField] private string requiredTag = "Player";

    private StudioEventEmitter eventEmitter;
    private BoxCollider2D boxCollider;
    private bool hasTriggered;

    private void Awake()
    {
        eventEmitter = GetComponent<StudioEventEmitter>();
        boxCollider = GetComponent<BoxCollider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered)
            return;

        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            return;

        hasTriggered = true;
        eventEmitter.Play();
        boxCollider.enabled = false;
    }
}