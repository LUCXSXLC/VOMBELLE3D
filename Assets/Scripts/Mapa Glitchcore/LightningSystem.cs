using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
//  LIGHTNING SPAWNER — Sistema de rayos binarios para Glitchcore
//
//  RESPONSABILIDADES:
//  ► Cada X segundos elige N tiles de piso al azar
//  ► Pone el material del piso en verde fosforescente (telégrafo de aviso)
//  ► Espera 2s, spawnea el rayo binario
//  ► Espera 2s más, restaura el piso
//
//  CÓMO USARLO EN UNITY:
//  1. Crea un GameObject vacío en la escena Glitchcore: "LightningSystem"
//  2. Asigna este script
//  3. En el inspector:
//     - Arrastra el prefab de BinaryLightning a 'rayoPrefab'
//     - Asigna el material verde fosforescente a 'materialAviso'
//     - Asegúrate que tu MapGenerator llene la lista 'tilesPiso' al generar
// ═══════════════════════════════════════════════════════════════════════════════

public class LightningSpawner : MonoBehaviour
{
    [Header("═══ REFERENCIAS ═══")]
    [Tooltip("Prefab del rayo binario (BinaryLightning).")]
    public GameObject rayoPrefab;

    [Tooltip("Lista de Renderers de los pisos. La llena MapGenerator al generar el mapa.")]
    public List<Renderer> tilesPiso = new List<Renderer>();

    [Header("═══ MATERIALES ═══")]
    [Tooltip("Material verde fosforescente (con emission encendida) para el aviso.")]
    public Material materialAviso;

    [Header("═══ TIEMPOS ═══")]
    [Tooltip("Tiempo entre oleadas de rayos.")]
    [Range(2f, 15f)] public float intervaloEntreOleadas = 5f;

    [Tooltip("Tiempo del aviso visual antes de que caiga el rayo.")]
    [Range(0.5f, 5f)] public float tiempoAviso = 2f;

    [Tooltip("Tiempo que tarda el piso en volver a la normalidad después del rayo.")]
    [Range(0.5f, 5f)] public float tiempoRestauracion = 2f;

    [Header("═══ CANTIDAD ═══")]
    [Tooltip("Cuántos rayos caen simultáneamente en cada oleada.")]
    [Range(1, 8)] public int rayosPorOleada = 3;

    [Header("═══ EXCLUSIONES ═══")]
    [Tooltip("Tag del objeto que NUNCA debe ser objetivo del rayo (tu IA).")]
    public string tagProtegido = "Overbyte";

    [Tooltip("Distancia mínima en celdas alrededor del objeto protegido donde NO caerán rayos.")]
    [Range(0f, 5f)] public float radioSeguridadOverbyte = 1.5f;

    [Tooltip("Si está activo, tampoco apunta donde está el jugador (Aurora). Apaga para que sea más letal.")]
    public bool evitarJugador = false;

    [Tooltip("Tag del jugador, usado solo si evitarJugador = true.")]
    public string tagJugador = "Player";

    [Header("═══ DEBUG ═══")]
    public bool spawnAutomatico = true;

    // ─────────────────────────────────────────────────────────────────────────
    // INTERNO
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Materiales originales de cada piso, para restaurar después del rayo.
    /// </summary>
    private readonly Dictionary<Renderer, Material> materialesOriginales =
        new Dictionary<Renderer, Material>();

    /// <summary>
    /// Tiles actualmente "ocupados" por una secuencia activa,
    /// para no spawnear dos rayos sobre el mismo tile a la vez.
    /// </summary>
    private readonly HashSet<Renderer> tilesOcupados = new HashSet<Renderer>();

    void Start()
    {
        // Guardar los materiales originales de cada tile
        foreach (var r in tilesPiso)
            if (r != null && !materialesOriginales.ContainsKey(r))
                materialesOriginales[r] = r.sharedMaterial;

        if (spawnAutomatico)
            StartCoroutine(BucleSpawn());
    }

    /// <summary>
    /// API pública: registra un tile de piso desde el MapGenerator.
    /// </summary>
    public void RegistrarTilePiso(Renderer r)
    {
        if (r == null) return;
        if (!tilesPiso.Contains(r)) tilesPiso.Add(r);
        if (!materialesOriginales.ContainsKey(r))
            materialesOriginales[r] = r.sharedMaterial;
    }

    IEnumerator BucleSpawn()
    {
        // Espera inicial para que el mapa termine de generarse
        yield return new WaitForSeconds(1.5f);

        while (true)
        {
            yield return new WaitForSeconds(intervaloEntreOleadas);
            LanzarOleada();
        }
    }

    /// <summary>
    /// Llamada pública: dispara una oleada manualmente.
    /// </summary>
    public void LanzarOleada()
    {
        for (int i = 0; i < rayosPorOleada; i++)
        {
            Renderer objetivo = ElegirTileObjetivo();
            if (objetivo != null)
                StartCoroutine(SecuenciaRayo(objetivo));
        }
    }

    /// <summary>
    /// Elige un tile de piso al azar que NO esté ocupado y que NO esté
    /// cerca del objeto con tag protegido (Overbyte).
    /// </summary>
    private Renderer ElegirTileObjetivo()
    {
        // Posición del objeto a proteger (Overbyte)
        Vector3 posProtegido = ObtenerPosicionTag(tagProtegido);
        bool hayProtegido = posProtegido != Vector3.positiveInfinity;

        // Posición del jugador (opcional)
        Vector3 posJugador = evitarJugador ? ObtenerPosicionTag(tagJugador) : Vector3.positiveInfinity;
        bool hayJugador = posJugador != Vector3.positiveInfinity;

        // Filtrar candidatos válidos
        List<Renderer> candidatos = new List<Renderer>();
        foreach (var r in tilesPiso)
        {
            if (r == null) continue;
            if (tilesOcupados.Contains(r)) continue;

            Vector3 p = r.transform.position;

            // ► Excluir tiles cerca de Overbyte
            if (hayProtegido)
            {
                float dist = Vector2.Distance(
                    new Vector2(p.x, p.z),
                    new Vector2(posProtegido.x, posProtegido.z));
                if (dist <= radioSeguridadOverbyte) continue;
            }

            // ► Opcionalmente excluir tiles cerca del jugador
            if (hayJugador)
            {
                float dist = Vector2.Distance(
                    new Vector2(p.x, p.z),
                    new Vector2(posJugador.x, posJugador.z));
                if (dist <= radioSeguridadOverbyte) continue;
            }

            // ► Excluir tiles que tengan algo encima (bloque sólido o destructible)
            if (HayBloqueEncima(p)) continue;

            candidatos.Add(r);
        }

        if (candidatos.Count == 0) return null;
        return candidatos[Random.Range(0, candidatos.Count)];
    }

    private Vector3 ObtenerPosicionTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return Vector3.positiveInfinity;
        GameObject obj;
        try { obj = GameObject.FindGameObjectWithTag(tag); }
        catch { return Vector3.positiveInfinity; }
        if (obj == null) return Vector3.positiveInfinity;
        return obj.transform.position;
    }

    private bool HayBloqueEncima(Vector3 posPiso)
    {
        Vector3 origen = new Vector3(posPiso.x, 5f, posPiso.z);
        RaycastHit[] hits = Physics.RaycastAll(new Ray(origen, Vector3.down), 10f);
        for (int i = 0; i < hits.Length; i++)
        {
            string tag = hits[i].collider.tag;
            if (tag == "SolidBlock" || tag == "DestructibleBlock") return true;
        }
        return false;
    }

    /// <summary>
    /// Secuencia completa: aviso verde → rayo → restauración.
    /// </summary>
    IEnumerator SecuenciaRayo(Renderer tile)
    {
        if (tile == null) yield break;
        tilesOcupados.Add(tile);

        // ── FASE 1: Aviso visual (telégrafo verde fosforescente) ─────────
        Material original = materialesOriginales.ContainsKey(tile)
            ? materialesOriginales[tile] : tile.sharedMaterial;

        if (materialAviso != null)
            tile.material = materialAviso;

        yield return new WaitForSeconds(tiempoAviso);

        // ── FASE 2: Spawn del rayo binario ───────────────────────────────
        // Verificar de nuevo que Overbyte no se haya metido al tile durante el aviso
        Vector3 posTile = tile.transform.position;
        bool overbyteEnTile = OverbyteEnTile(posTile);

        GameObject rayoInstancia = null;
        if (rayoPrefab != null && !overbyteEnTile)
        {
            // El rayo aparece centrado sobre el tile
            Vector3 spawnPos = new Vector3(posTile.x, posTile.y, posTile.z);
            rayoInstancia = Instantiate(rayoPrefab, spawnPos, Quaternion.identity);
        }
        else if (overbyteEnTile)
        {
            // Si Overbyte está justo ahí, cancelamos el rayo (margen de seguridad extra)
            // y restauramos el tile inmediatamente
            tile.material = original;
            tilesOcupados.Remove(tile);
            yield break;
        }

        // ── FASE 3: Esperar y restaurar el piso ──────────────────────────
        yield return new WaitForSeconds(tiempoRestauracion);

        if (tile != null)
            tile.material = original;

        tilesOcupados.Remove(tile);
    }

    /// <summary>
    /// Verifica con margen de tolerancia si Overbyte está en/cerca del tile.
    /// </summary>
    private bool OverbyteEnTile(Vector3 posTile)
    {
        Vector3 posOver = ObtenerPosicionTag(tagProtegido);
        if (posOver == Vector3.positiveInfinity) return false;
        float dist = Vector2.Distance(
            new Vector2(posTile.x, posTile.z),
            new Vector2(posOver.x, posOver.z));
        return dist < 0.6f;
    }
}