using UnityEngine;
using System.Collections;

public class RemoveHallway : MonoBehaviour
{
    [SerializeField] private Transform hallway;
    [SerializeField] private Transform part_1;
    [SerializeField] private string triggerTag = "Player";
    [SerializeField] private float move_y = 160;
    private bool hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D other) {
        Debug.Log("Triggered");
        if (!string.IsNullOrEmpty(triggerTag) && !other.CompareTag(triggerTag))
        {
            return;
        }

        hasTriggered = true;
        ExecuteRemoveHallway();
    }

    public void ExecuteRemoveHallway() {
        Debug.Log("Removeing hallway");
        if (hallway != null) {
            Destroy(hallway.gameObject);
        }
        Debug.Log("Moving map transform");
        if (part_1 != null) {
            part_1.position = new Vector2(0, move_y);
        }
    }
}
