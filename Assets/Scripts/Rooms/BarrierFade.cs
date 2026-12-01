using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BarrierFade : MonoBehaviour
{
    [SerializeField, Min(0.01f)]
    private float fadeDuration = 0.5f;

    private SpriteRenderer spriteRenderer;
    private bool isFading;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void FadeAndDisable()
    {
        if (isFading)
        {
            return;
        }

        isFading = true;
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        Color startColor = spriteRenderer.color;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;

            Color color = startColor;

            color.a = Mathf.Lerp(
                startColor.a,
                0f,
                elapsedTime / fadeDuration
            );

            spriteRenderer.color = color;

            yield return null;
        }

        gameObject.SetActive(false);
    }
}