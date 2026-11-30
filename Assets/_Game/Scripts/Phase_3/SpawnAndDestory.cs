using System.Collections.Generic;
using UnityEngine;

public class EnableAndDestroyList : MonoBehaviour
{
    [Header("Lists")]
    [SerializeField] private List<GameObject> objectsToEnable = new List<GameObject>();
    [SerializeField] private List<GameObject> objectsToDestroy = new List<GameObject>();

    /// <summary>
    /// Enables every object in objectsToEnable and destroys every object in objectsToDestroy.
    /// </summary>
    public void EnableAndDestroy()
    {
        Debug.Log("Attempting destroy");
        for (int i = 0; i < objectsToEnable.Count; i++)
        {
            GameObject obj = objectsToEnable[i];
            if (obj != null)
            {
                obj.SetActive(true);
            }
        }

        for (int i = objectsToDestroy.Count - 1; i >= 0; i--)
        {
            GameObject obj = objectsToDestroy[i];
            if (obj != null)
            {
                Destroy(obj);
            }
        }

        objectsToDestroy.Clear();
    }
}
