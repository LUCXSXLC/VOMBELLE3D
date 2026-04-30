using UnityEngine;

public class PowerUps : MonoBehaviour
{
    public enum PowerUpType
    {
        BombaExtra,
        RadioExplosion,
        Velocidad,
    }

    public PowerUpType type;
    public float rotacionVelocidad = 90f;

    private void Update()
    {
        // En 3D rotamos en el eje Y para que se vea bien desde la cámara
        transform.Rotate(0f, rotacionVelocidad * Time.deltaTime, 0f);
    }

    public void OnItemPickup(GameObject player)
    {
        switch (type)
        {
            case PowerUpType.BombaExtra:
                BombPlacer bomba = player.GetComponent<BombPlacer>();
                if (bomba != null) bomba.maxBombs++;
                break;

            case PowerUpType.RadioExplosion:
                BombPlacer bombaRadio = player.GetComponent<BombPlacer>();
                if (bombaRadio != null)
                {
                    // Busca la bomba activa y aumenta su radio
                    bombaRadio.blastRadius++;
                }
                break;

            case PowerUpType.Velocidad:
                // Aurora (jugador humano)
                PlayerMovement movAurora = player.GetComponent<PlayerMovement>();
                if (movAurora != null && movAurora.moveSpeed < 8f)
                    movAurora.moveSpeed++;

                // Lysara
                LysaraIA movLysara = player.GetComponent<LysaraIA>();
                if (movLysara != null && movLysara.speed < 8f)
                    movLysara.speed++;

                // Noctra
                NoctraIA movNoctra = player.GetComponent<NoctraIA>();
                if (movNoctra != null && movNoctra.speed < 8f)
                    movNoctra.speed++;

                // Overbyte
                OverbyteIA movOverbyte = player.GetComponent<OverbyteIA>();
                if (movOverbyte != null && movOverbyte.speed < 8f)
                    movOverbyte.speed++;
                break;
        }

        Destroy(gameObject);
    }

    // En 3D usamos OnTriggerEnter en lugar de OnTriggerEnter2D
    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[POWERUP] Tocado por: {other.name} | tag: {other.tag} | layer: {LayerMask.LayerToName(other.gameObject.layer)}");

        if (other.CompareTag("Explosion") || other.CompareTag("Bomb"))
            return;

        if (other.CompareTag("Player") ||
            other.CompareTag("Lysara") ||
            other.CompareTag("Noctra") ||
            other.CompareTag("Overbyte"))
        {
            OnItemPickup(other.gameObject);
        }
    }
}