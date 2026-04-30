using UnityEngine;

public class ExplosionRay : MonoBehaviour
{
    public float duration = 0.5f;
    public AudioClip explosionSound;

    void Start()
    {
        Destroy(gameObject, duration);

        if (explosionSound != null)
            AudioSource.PlayClipAtPoint(
                explosionSound, transform.position);
    }

    void OnTriggerEnter(Collider other)
    {
        // Daña a Aurora y a las tres IAs por tag
        if (other.CompareTag("Player") ||
            other.CompareTag("Lysara") ||
            other.CompareTag("Noctra") ||
            other.CompareTag("Overbyte"))
        {
            PlayerHealth player = other.GetComponent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage();
                return;
            }
        }

        // Reacción en cadena entre bombas
        Bomb bomb = other.GetComponent<Bomb>();
        if (bomb != null)
        {
            bomb.StopAllCoroutines();
            bomb.Explode();
            return;
        }

        // Bloque destructible
        DestructibleBlock block = other.GetComponent<DestructibleBlock>();
        if (block != null)
            block.Destroy();
    }
}