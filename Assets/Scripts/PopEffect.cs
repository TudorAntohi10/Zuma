using System.Collections;
using UnityEngine;

public class PopEffect : MonoBehaviour
{
    public static void Spawn(Vector3 position, Color color)
    {
        GameObject go = new GameObject("PopEffect");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BallChain.CreateCircleSprite();
        sr.color = color;
        sr.sortingOrder = 15;

        go.AddComponent<PopEffect>().StartCoroutine(Animate(go.transform, sr, color));
    }

    private static IEnumerator Animate(Transform t, SpriteRenderer sr, Color baseColor)
    {
        float elapsed = 0f;
        float duration = 0.28f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float frac = elapsed / duration;

            // Scale up while fading out
            t.localScale = Vector3.one * Mathf.Lerp(1f, 2.0f, frac);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - frac);

            yield return null;
        }

        Destroy(t.gameObject);
    }
}
