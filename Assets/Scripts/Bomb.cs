using UnityEngine;
using System.Collections;
using System;

public class Bomb : MonoBehaviour
{
    public GameObject explosionPrefab;
    public int blastRadius = 2;
    public float fuseDelay { get; private set; }  // ← AÑADIR ESTA LÍNEA

    private BombPlacer owner;
    private Renderer bombRenderer;
    private Color originalColor;

    public void Init(float delay, BombPlacer placer)
    {
        owner = placer;
        fuseDelay = delay;
        bombRenderer = GetComponent<Renderer>();
        if (bombRenderer != null)
            originalColor = bombRenderer.material.color;

        StartCoroutine(Countdown(delay));
    }

    IEnumerator Countdown(float delay)
    {
        // Parpadeo lento al inicio
        float timer = 0f;
        float blinkSpeed = 2f;

        while (timer < delay)
        {
            // Acelera el parpadeo al final
            if (timer > delay - 1f)
                blinkSpeed = 8f;
            else if (timer > delay - 2f)
                blinkSpeed = 4f;

            if (bombRenderer != null)
            {
                float t = Mathf.PingPong(Time.time * blinkSpeed, 1f);
                bombRenderer.material.color = Color.Lerp(
                    originalColor, Color.red, t);
            }

            timer += Time.deltaTime;
            yield return null;
        }

        Explode();
    }

    public void Explode()
    {
        owner?.OnBombExploded();
        SpawnExplosions();
        Destroy(gameObject);
    }

    void SpawnExplosions()
    {
        Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        Vector3[] dirs = {
            Vector3.forward, Vector3.back,
            Vector3.left, Vector3.right
        };

        foreach (var dir in dirs)
            CastExplosion(dir);
    }

    void CastExplosion(Vector3 dir)
    {
        for (int i = 1; i <= blastRadius; i++)
        {
            Vector3 pos = transform.position + dir * i;
            Vector3 origen = new Vector3(pos.x, 5f, pos.z);
            Ray ray = new Ray(origen, Vector3.down);

            if (Physics.Raycast(ray, out RaycastHit hit, 10f))
            {
                if (hit.collider.CompareTag("SolidBlock"))
                    break;

                if (hit.collider.CompareTag("DestructibleBlock"))
                {
                    hit.collider.GetComponent<DestructibleBlock>()?.Destroy();
                    Instantiate(explosionPrefab, pos, Quaternion.identity);
                    break;
                }
            }

            Instantiate(explosionPrefab, pos, Quaternion.identity);
        }
    }


}