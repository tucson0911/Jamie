using UnityEngine;
using System.Collections;
public class TitleScreenFadeIn : MonoBehaviour
{
    [SerializeField] private float fadeInTime = 10.0f;
    [SerializeField] private float startOpacity = 1.0f;
    private CanvasGroup canvasGroup;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    void Start()
    {
        canvasGroup.alpha = startOpacity;
        StartCoroutine("FadeIn");
    }
    IEnumerator FadeIn()
    {
        float time = fadeInTime;
        while (canvasGroup.alpha > 0)
        {
            canvasGroup.alpha -= Time.deltaTime / time;
            yield return null;
        }
    }
}
