using UnityEngine;
using System.Collections;

// ═══════════════════════════════════════════════════════════════════════════════
//  PlayerHealth 3D — Sistema de vidas + invulnerabilidad + reset de powerups
//  Al recibir daño de una explosión:
//    1. Resta una vida
//    2. Resetea powerups de bombas (BombaExtra y RadioExplosion) → base
//    3. Resetea velocidad (PowerupVelocidad) → base
//    4. Notifica a la IA local si existe (NotificarDano)
//    5. Activa invulnerabilidad temporal (parpadeo)
// ═══════════════════════════════════════════════════════════════════════════════

public class PlayerHealth : MonoBehaviour
{
    [Header("═══ VIDAS ═══")]
    public int maxVidas = 3;
    public int vidas;
    public int playerIndex = 1;  // ← NUEVO: 1 = Aurora, 2 = IA

    [Header("═══ INVULNERABILIDAD ═══")]
    [Tooltip("Segundos de invulnerabilidad tras recibir daño")]
    public float tiempoInvulnerable = 1.5f;
    [Tooltip("Velocidad del parpadeo al estar invulnerable")]
    public float velocidadParpadeo = 8f;

    [Header("═══ DETECCIÓN ═══")]
    [Tooltip("Tag de las explosiones que hacen daño")]
    public string tagExplosion = "Explosion";

    [Header("═══ EVENTOS (opcional) ═══")]
    public UnityEngine.Events.UnityEvent onDanoRecibido;
    public UnityEngine.Events.UnityEvent onMuerte;

    // ═════════════════════════════════════════════════════════════════════════
    // [ PRIVADO ]
    // ═════════════════════════════════════════════════════════════════════════

    private bool invulnerable = false;
    private BombPlacer bombPlacer;
    private PlayerMovement playerMovement;
    private Renderer[] renderers;

    // Referencias a las IAs (solo una estará presente, las demás serán null)
    private LysaraIA lysaraIA;
    private NoctraIA noctraIA;
    private OverbyteIA overbyteIA;

    // ═════════════════════════════════════════════════════════════════════════
    // [ INICIO ]
    // ═════════════════════════════════════════════════════════════════════════

    void Awake()
    {
        vidas = maxVidas;
        bombPlacer = GetComponent<BombPlacer>();
        playerMovement = GetComponent<PlayerMovement>();
        renderers = GetComponentsInChildren<Renderer>();

        lysaraIA = GetComponent<LysaraIA>();
        noctraIA = GetComponent<NoctraIA>();
        overbyteIA = GetComponent<OverbyteIA>();

        // ── Auto-detectar si es IA o jugador ──
        bool esIA = lysaraIA != null || noctraIA != null || overbyteIA != null;
        if (esIA) playerIndex = 2;
        else playerIndex = 1;

    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ DETECCIÓN DE DAÑO ]
    // ═════════════════════════════════════════════════════════════════════════

    private void OnTriggerEnter(Collider other)
    {
        if (invulnerable) return;
        if (other.CompareTag(tagExplosion))
            RecibirDano();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (invulnerable) return;
        if (collision.collider.CompareTag(tagExplosion))
            RecibirDano();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ LÓGICA DE DAÑO ]
    // ═════════════════════════════════════════════════════════════════════════

    public void RecibirDano()
    {
        if (invulnerable) return;

        vidas--;
        // ── NUEVO: actualizar UI ──
        GameManager.Instance?.ActualizarVidasUI(playerIndex, vidas);

        // 🔥 RESET DE TODOS LOS POWERUPS (igual que tu 2D)
        // 1. BombaExtra y RadioExplosion
        if (bombPlacer != null)
            bombPlacer.ResetPowerUps();

        // 2. Velocidad (Aurora tiene PlayerMovement)
        if (playerMovement != null)
            playerMovement.ResetSpeed();

        // 3. Velocidad de las IAs (si este GameObject es una IA)
        lysaraIA?.ResetSpeed();
        noctraIA?.ResetSpeed();
        overbyteIA?.ResetSpeed();

        // Notificar a la IA (si la hay) para que entre en modo defensivo
        lysaraIA?.NotificarDano();
        noctraIA?.NotificarDano();
        overbyteIA?.NotificarDano();

        onDanoRecibido?.Invoke();

        if (vidas <= 0)
            Morir();
        else
            StartCoroutine(Invulnerabilidad());
    }

    // Alias en inglés para compatibilidad con scripts 2D antiguos
    public void TakeDamage() => RecibirDano();
    public void TakeDamage(int cantidad)
    {
        for (int i = 0; i < cantidad; i++) RecibirDano();
    }

    private IEnumerator Invulnerabilidad()
    {
        invulnerable = true;
        float timer = 0f;

        while (timer < tiempoInvulnerable)
        {
            timer += Time.deltaTime;
            bool visible = Mathf.PingPong(timer * velocidadParpadeo, 1f) > 0.5f;
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
            yield return null;
        }

        foreach (var r in renderers)
            if (r != null) r.enabled = true;

        invulnerable = false;
    }

    private void Morir()
    {
        onMuerte?.Invoke();
        GameManager.Instance?.PlayerDied(0);
        gameObject.SetActive(false);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ MÉTODOS PÚBLICOS ADICIONALES ]
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Powerup "Corazón": recupera una vida (hasta el máximo).
    /// </summary>
    public void AddLife()
    {
        vidas = Mathf.Min(vidas + 1, maxVidas);
    }

    public bool EstaInvulnerable() => invulnerable;
    public int GetVidas() => vidas;
}