using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════════════
//  BombPlacer 3D — Adaptado desde ControlBomba 2D
//  Sistema de powerups:
//    - AddBomb()       → aumenta maxBombs
//    - AddBlastRadius()→ aumenta blastRadius
//    - ResetPowerUps() → vuelve a valores base (2 bombas, radio 1)
//  Compatible con las IAs (Lysara, Noctra, Overbyte) vía TryPlaceBomb()
// ═══════════════════════════════════════════════════════════════════════════════

public class BombPlacer : MonoBehaviour
{
    [Header("═══ BOMBA ═══")]
    public GameObject bombPrefab;
    public float bombDelay = 3f;
    public int maxBombs = 2;              // ← valor BASE (igual que tu 2D)
    public int blastRadius = 1;           // ← valor BASE (igual que tu 2D)

    [Header("═══ CONTROLES ═══")]
    public int playerIndex = 1;
    public bool usarInputTeclado = true;

    [Header("═══ AUDIO ═══")]
    public AudioClip bombSound;

    // ═════════════════════════════════════════════════════════════════════════
    // [ VALORES BASE — se guardan al iniciar para el reset ]
    // ═════════════════════════════════════════════════════════════════════════
    private int maxBombsBase;
    private int blastRadiusBase;

    private int activeBombs = 0;
    private KeyCode bombKey;
    private AudioSource audioSource;

    // ═════════════════════════════════════════════════════════════════════════
    // [ INICIO ]
    // ═════════════════════════════════════════════════════════════════════════

    void Awake()
    {
        // Guardar valores base para poder volver a ellos tras recibir daño
        maxBombsBase = maxBombs;
        blastRadiusBase = blastRadius;
    }

    void Start()
    {
        bombKey = playerIndex == 1 ? KeyCode.Space : KeyCode.Return;
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!usarInputTeclado) return;
        if (playerIndex == 1 && Input.GetKeyDown(bombKey))
            TryPlaceBomb();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ COLOCAR BOMBA ]
    // ═════════════════════════════════════════════════════════════════════════

    public void TryPlaceBomb()
    {
        if (activeBombs >= maxBombs) return;

        Vector3 pos = new Vector3(
            Mathf.Round(transform.position.x),
            1f,
            Mathf.Round(transform.position.z)
        );

        // No colocar si ya hay una bomba ahí
        Collider[] hits = Physics.OverlapSphere(pos, 0.2f);
        foreach (var h in hits)
            if (h.CompareTag("Bomb")) return;

        GameObject bomb = Instantiate(bombPrefab, pos, Quaternion.identity);
        activeBombs++;

        // Pasa el blastRadius ACTUAL (con powerups incluidos) a la bomba
        Bomb bombScript = bomb.GetComponent<Bomb>();
        if (bombScript != null)
        {
            bombScript.blastRadius = this.blastRadius;
            bombScript.Init(bombDelay, this);
        }

        if (audioSource != null && bombSound != null)
            audioSource.PlayOneShot(bombSound);
    }

    // Alias usado por las IAs
    public void ColocarBombaIA()
    {
        TryPlaceBomb();
    }

    public void OnBombExploded()
    {
        activeBombs = Mathf.Max(0, activeBombs - 1);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ POWERUPS ]
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Powerup "Bomba Extra": aumenta el máximo de bombas simultáneas.
    /// Lo llamará el prefab del powerup al ser recogido.
    /// </summary>
    public void AddBomb()
    {
        maxBombs++;
    }

    /// <summary>
    /// Powerup "Radio de Explosión": aumenta el alcance de las bombas.
    /// Lo llamará el prefab del powerup al ser recogido.
    /// </summary>
    public void AddBlastRadius()
    {
        blastRadius++;
    }

    /// <summary>
    /// Resetea powerups a valores BASE — llamado por PlayerHealth
    /// cuando Aurora recibe daño por una explosión.
    /// Replica el comportamiento de ResetPowerUps() de tu 2D.
    /// </summary>
    public void ResetPowerUps()
    {
        maxBombs = maxBombsBase;
        blastRadius = blastRadiusBase;

        // Si tiene más bombas activas que el nuevo máximo, no pasa nada —
        // simplemente no podrá poner más hasta que exploten.
        // Pero limitamos el contador para que no se rompa:
        if (activeBombs > maxBombs) activeBombs = maxBombs;
    }

    /// <summary>
    /// Opcional: devuelve los valores actuales para HUD / UI.
    /// </summary>
    public int GetMaxBombs() => maxBombs;
    public int GetBlastRadius() => blastRadius;
    public int GetActiveBombs() => activeBombs;
}