using UnityEngine;

[System.Serializable]
public class PowerUpConProbabilidad
{
    public GameObject powerUp;
    [Range(0f, 1f)]
    public float probabilidad = 0.33f;
}

public class DestructibleBlock : MonoBehaviour
{
    [Range(0f, 1f)]
    public float probabilidadGeneral = 0.3f;
    public PowerUpConProbabilidad[] powerUps;

    public void Destroy()
    {
        SpawnPowerUp();
        Destroy(gameObject);
    }

    private void SpawnPowerUp()
    {
        if (powerUps.Length <= 0) return;
        if (Random.value > probabilidadGeneral) return;

        // Suma total de probabilidades
        float total = 0f;
        foreach (var p in powerUps)
            total += p.probabilidad;

        // Elige powerup según su peso
        float random = Random.Range(0f, total);
        float acumulado = 0f;

        foreach (var p in powerUps)
        {
            acumulado += p.probabilidad;
            if (random <= acumulado)
            {
                // Spawn a Y=1.5 para que el jugador lo pueda tocar
                Vector3 pos = new Vector3(
                    transform.position.x,
                    1f,
                    transform.position.z
                );
                Instantiate(p.powerUp, pos, Quaternion.identity);
                return;
            }
        }
    }
}