using UnityEngine;
using System.Collections;
using UnityEngine.Events;
using FMODUnity;

public class RemoveHallway : MonoBehaviour
{
    [SerializeField] private Transform hallway;
    [SerializeField] private Transform part_1;
    [SerializeField] private string triggerTag = "Player";
    [SerializeField] private float move_y = 160;
    [SerializeField] private Transform jamie_crawler;
    [SerializeField] private UnityEvent onMapShifted = new UnityEvent();
    [SerializeField] private GameObject musicPlayer;
    private StudioEventEmitter musicEmitter;

    private bool hasTriggered = false;


    private void Start()
    {
        if (musicPlayer != null)
        {
            musicEmitter = musicPlayer.GetComponent<StudioEventEmitter>();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("Triggered");
        if (hasTriggered || (!string.IsNullOrEmpty(triggerTag) && !other.CompareTag(triggerTag)))
        {
            return;
        }

        ExecuteRemoveHallway();
        EnableJamie();
        PlayMusic();
    }

    private void PlayMusic()
    {
        if (musicEmitter != null)
        {
            musicEmitter.Play();
        }
    }
    private void EnableJamie()
    {
        if (jamie_crawler != null)
        {
            jamie_crawler.gameObject.SetActive(true);
        }
    }

    public void ExecuteRemoveHallway()
    {
        if (hasTriggered)
            return;

        hasTriggered = true;
        Debug.Log("Removeing hallway");
        if (hallway != null)
        {
            Destroy(hallway.gameObject);
        }
        Debug.Log("Moving map transform");
        if (part_1 != null)
        {
            part_1.position = new Vector2(0, move_y);
        }

        onMapShifted.Invoke();
    }
}
