using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
//  NOCTRA — IA v6.1 3D  |  Con sistema de evasión de celdas dañinas (m/M)
//
//  CAMBIOS v6.1 RESPECTO A v6.0:
//  ► Sistema de celdas peligrosas estáticas pre-calculadas desde el layout
//  ► Detección por física (tag "Hazard") como capa redundante de seguridad
//  ► Margen de seguridad configurable alrededor de hazards (anillo de evitación)
//  ► EsCaminable retorna false si la celda contiene m/M
//  ► Verificación adicional en MoverATile (anti-pisado por desincronización)
//  ► API pública para registrar/eliminar hazards en runtime
//  ► Penalización fuerte en scoring de huida si una celda está cerca de hazard
// ═══════════════════════════════════════════════════════════════════════════════

public class NoctraIA : MonoBehaviour
{
    // ═════════════════════════════════════════════════════════════════════════
    // REFERENCIAS
    // ═════════════════════════════════════════════════════════════════════════

    [Header("═══ REFERENCIAS ═══")]
    public Transform aurora;

    [Header("═══ NIVEL DE INTELIGENCIA ═══")]
    public NivelInteligencia nivelInteligencia = NivelInteligencia.Dificil;
    public bool forzarPresetAlIniciar = true;

    [Header("═══ ESTILO DE JUEGO ═══")]
    [Range(0f, 1f)] public float intensidadEscape = 0.55f;
    [Range(0f, 1f)] public float nivelAgresividad = 1f;

    [Header("═══ CAPACIDADES ═══")]
    public bool puedeColocarBombas = true;
    public bool usarPrediccionAurora = true;
    public bool puedeAcorralar = true;
    public bool puedeRomperBloques = true;
    public bool huirPreventivamente = true;
    public bool recogerPowerups = true;
    [Range(0f, 0.5f)] public float probabilidadError = 0f;

    [Header("═══ MOVIMIENTO ═══")]
    [Range(1f, 10f)] public float speed = 5f;
    [Range(0.06f, 0.4f)] public float timeBetweenMoves = 0.10f;
    [Range(0f, 0.1f)] public float timingJitter = 0.03f;
    [Range(0f, 10f)] public float delayInicio = 3f;

    [Header("═══ COMBATE ═══")]
    [Range(0f, 1f)] public float bombChance = 1f;
    [Range(0f, 0.3f)] public float wanderChance = 0.02f;

    [Header("═══ SUPERVIVENCIA ═══")]
    [Range(1.5f, 5f)] public float distanciaEscapeMinima = 2f;
    [Range(0.2f, 2f)] public float margenSeguridadEscape = 0.3f;
    [Range(0.3f, 2f)] public float umbralAbortoBomba = 0.4f;
    [Range(0.5f, 3f)] public float umbralBombaInminente = 2f;
    [Range(0f, 10f)] public float modoDefensivoTrasDano = 0.5f;

    [Header("═══ PERSECUCIÓN ═══")]
    [Range(0f, 1f)] public float tiempoPrediccionAurora = 0.6f;
    [Range(2f, 8f)] public float distanciaDefensiva = 1.2f;
    [Range(1f, 5f)] public float distanciaPersecucionIdeal = 1f;
    public bool perseguirSiempre = true;

    [Header("═══ ACORRALAMIENTO ═══")]
    [Range(1, 5)] public int maxSalidasAuroraParaAcorralar = 3;
    [Range(2f, 40f)] public float distanciaMaxAcorralar = 25f;

    [Header("═══ POWERUPS ═══")]
    [Range(1f, 20f)] public float distanciaMaxPowerup = 12f;
    [Range(0f, 1f)] public float prioridadPowerupVsBomba = 0.4f;

    [Header("═══ HAZARDS (m/M) ═══ ► NUEVO")]
    [Tooltip("Tags de objetos que dañan al contacto. Detectados por física como respaldo.")]
    public string[] tagsHazard = new string[] { "Hazard", "Damage", "Trap" };
    [Tooltip("Radio en celdas alrededor de un hazard que también se evita. 0 = solo la celda exacta. 1 = celda + 4 vecinas inmediatas.")]
    [Range(0, 2)] public int radioEvitacionHazard = 0;
    [Tooltip("Penalización aplicada en scoring si la celda está adyacente a hazard (no la celda misma, que está bloqueada).")]
    [Range(0f, 500f)] public float penalizacionAdyacenteHazard = 200f;
    [Tooltip("Cada cuántos segundos se reescanean hazards dinámicos por física.")]
    [Range(0.2f, 5f)] public float intervaloReescaneoHazards = 1f;

    [Header("═══ HAZARDS — POSICIONES MANUALES ═══")]
    [Tooltip("Si tu mapa NO genera hazards con tag, puedes registrarlos aquí manualmente. " +
             "Cada Vector3 es la posición en celdas (x,z). La Y se ignora.")]
    public Vector3[] hazardsManuales;

    [Header("═══ BFS ═══")]
    [Range(100, 1200)] public int limiteBFS = 600;
    [Range(0.05f, 0.3f)] public float intervaloRefrescoCache = 0.07f;

    [Header("═══ DEBUG ═══")]
    public EstadoIA estado = EstadoIA.Idle;
    [Tooltip("Si está activo, dibuja gizmos rojos sobre las celdas hazard detectadas.")]
    public bool debugMostrarHazards = true;

    // ─────────────────────────────────────────────────────────────────────────
    // ENUMS
    // ─────────────────────────────────────────────────────────────────────────

    public enum EstadoIA
    {
        Idle, Perseguir, Acorralar, Huir, Bomba,
        Defensivo, Trampa, RecogerPowerup
    }
    public enum NivelInteligencia { Principiante, Facil, Normal, Dificil, Experto, Personalizado }

    // ─────────────────────────────────────────────────────────────────────────
    // PRESETS
    // ─────────────────────────────────────────────────────────────────────────

    private void AplicarPreset()
    {
        switch (nivelInteligencia)
        {
            case NivelInteligencia.Principiante:
                Set(0.20f, 0.20f, 0.32f, 0.35f, 0.30f, 0.35f,
                    1.5f, 0.4f, 0.5f, 0.8f, 5f, 0f, 3f, 2f, true,
                    1, 5f, false, false, false, true, 0.6f);
                break;
            case NivelInteligencia.Facil:
                Set(0.30f, 0.55f, 0.20f, 0.80f, 0.10f, 0.15f,
                    1.6f, 0.35f, 0.40f, 1.3f, 2.5f, 0.2f, 2f, 1.2f, true,
                    2, 8f, true, true, true, true, 0.5f);
                break;
            case NivelInteligencia.Normal:
                Set(0.40f, 0.85f, 0.13f, 0.95f, 0.04f, 0.04f,
                    1.8f, 0.35f, 0.45f, 1.7f, 1.8f, 0.35f, 1.5f, 1f, true,
                    3, 15f, true, true, true, true, 0.45f);
                break;
            case NivelInteligencia.Dificil:
                Set(0.55f, 1f, 0.08f, 1f, 0f, 0f,
                    2.0f, 0.28f, 0.35f, 2.5f, 0.5f, 0.6f, 1f, 1f, true,
                    4, 25f, true, true, true, true, 0.35f);
                break;
            case NivelInteligencia.Experto:
                Set(0.70f, 1f, 0.06f, 1f, 0f, 0f,
                    2.3f, 0.22f, 0.28f, 2.9f, 0.1f, 0.8f, 1f, 1f, true,
                    4, 40f, true, true, true, true, 0.25f);
                break;
        }
    }

    private void Set(float ie, float na, float tbm, float bc, float wc, float pe,
        float dem, float mse, float uab, float ubi, float mdd,
        float tpa, float dd, float dpi, bool ps,
        int msa, float dma,
        bool upa, bool paca, bool hrp, bool rpu, float ppvb)
    {
        intensidadEscape = ie; nivelAgresividad = na; timeBetweenMoves = tbm;
        bombChance = bc; wanderChance = wc; probabilidadError = pe;
        distanciaEscapeMinima = dem; margenSeguridadEscape = mse;
        umbralAbortoBomba = uab; umbralBombaInminente = ubi;
        modoDefensivoTrasDano = mdd; tiempoPrediccionAurora = tpa;
        distanciaDefensiva = dd; distanciaPersecucionIdeal = dpi;
        perseguirSiempre = ps; maxSalidasAuroraParaAcorralar = msa;
        distanciaMaxAcorralar = dma; usarPrediccionAurora = upa;
        puedeAcorralar = paca; huirPreventivamente = hrp;
        recogerPowerups = rpu; prioridadPowerupVsBomba = ppvb;
        puedeRomperBloques = true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // PROPIEDADES DERIVADAS
    // ─────────────────────────────────────────────────────────────────────────

    private float DistanciaEscapeEfectiva =>
        distanciaEscapeMinima * Mathf.Lerp(0.75f, 1.25f, intensidadEscape);
    private float BombChanceEfectiva =>
        Mathf.Clamp01(bombChance * Mathf.Lerp(0.3f, 1.2f, nivelAgresividad));
    private float MultiplicadorPresion =>
        Mathf.Lerp(0.4f, 1.6f, nivelAgresividad);

    // ─────────────────────────────────────────────────────────────────────────
    // CAMPOS PRIVADOS CORE
    // ─────────────────────────────────────────────────────────────────────────

    private Rigidbody rb;
    private BombPlacer bombPlacer;
    private PlayerHealth playerHealth;

    private bool iaActiva = false;
    private bool bombaPuesta = false;
    private float tiempoFinModoDefensivo = 0f;
    private bool EnModoDefensivo => Time.time < tiempoFinModoDefensivo;

    private Vector3 posicionAnterior;
    private float tiempoAtasco = 0f;
    private const float LIM_ATASCO = 0.75f;

    private const int MEMORIA_SIZE = 12;
    private readonly Queue<Vector3> memoriaCeldas = new Queue<Vector3>(MEMORIA_SIZE);

    private readonly Dictionary<Vector3, float> memoriaCalor = new Dictionary<Vector3, float>(128);
    private readonly List<Vector3> _bufLimpCalor = new List<Vector3>(64);

    // ─────────────────────────────────────────────────────────────────────────
    // ► SISTEMA DE HAZARDS (NUEVO)
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Conjunto de celdas con hazards activos. Estática + dinámica combinada.
    /// Una celda en este set es tratada como NO caminable y descartada
    /// automáticamente por TODOS los algoritmos (BFS, huida, persecución, etc.).
    /// </summary>
    private readonly HashSet<Vector3> celdasHazard = new HashSet<Vector3>(32);

    /// <summary>
    /// Celdas adyacentes a hazards (anillo de evitación opcional).
    /// No son intransitables, pero reciben penalización fuerte en scoring.
    /// </summary>
    private readonly HashSet<Vector3> celdasAdyacenteHazard = new HashSet<Vector3>(64);

    private float proximoReescaneoHazards = 0f;

    // ─────────────────────────────────────────────────────────────────────────
    // PREDICCIÓN DE AURORA
    // ─────────────────────────────────────────────────────────────────────────

    private Vector3 auroraVelocidad = Vector3.zero;
    private Vector3 auroraPosAnterior;
    private float auroraTiempoAnterior;

    private Vector3 auroraDireccionActual = Vector3.zero;
    private Vector3 auroraDireccionPrevia = Vector3.zero;
    private int contadorDirRepetida = 0;
    private Vector3 zonaPreferidaAurora = Vector3.zero;
    private float tiempoUltimoAnalisis = 0f;

    // ─────────────────────────────────────────────────────────────────────────
    // RASTREO DE BOMBAS
    // ─────────────────────────────────────────────────────────────────────────

    private struct BombaRastreada
    {
        public Vector3 pos;
        public float tiempoColocacion;
        public float fuseTime;
        public bool esPropia;
        public GameObject objeto;
    }
    private readonly Dictionary<GameObject, BombaRastreada> bombasRastreadas =
        new Dictionary<GameObject, BombaRastreada>(16);
    private float proximaActCache = 0f;
    private readonly List<GameObject> _bufLimpieza = new List<GameObject>(16);

    // ─────────────────────────────────────────────────────────────────────────
    // POWERUPS
    // ─────────────────────────────────────────────────────────────────────────

    private struct PowerupInfo
    {
        public Vector3 pos;
        public GameObject objeto;
        public string tipo;
        public float valor;
    }
    private readonly List<PowerupInfo> powerupsDetectados = new List<PowerupInfo>(16);
    private GameObject powerupObjetivo = null;
    private float proximaActPowerups = 0f;

    private int rangoExplosionActual = 2;
    private int maxBombasActual = 1;
    private float velocidadBase;

    // ─────────────────────────────────────────────────────────────────────────
    // BUFFERS REUTILIZABLES
    // ─────────────────────────────────────────────────────────────────────────

    private readonly Queue<Vector3> _bfsCola = new Queue<Vector3>(256);
    private readonly HashSet<Vector3> _bfsVisitadas = new HashSet<Vector3>();

    private readonly Dictionary<Vector3, bool> cacheWalkable =
        new Dictionary<Vector3, bool>(512);
    private float proximaLimpiezaCache = 0f;

    // ─────────────────────────────────────────────────────────────────────────
    // MISC
    // ─────────────────────────────────────────────────────────────────────────

    private int _radioExplosion = 2;
    private bool abortarMov = false;
    private float alturaMovimiento = 1f;

    private float CalorDuracion =>
        bombPlacer != null ? bombPlacer.bombDelay + 1.8f : 5f;
    private float FuseTime =>
        bombPlacer != null ? bombPlacer.bombDelay : 3f;

    // ─────────────────────────────────────────────────────────────────────────
    // MODO TRAMPA
    // ─────────────────────────────────────────────────────────────────────────

    private bool modoTrampaActivo = false;
    private float tiempoFinTrampa = 0f;
    private Vector3 celdaTrampa = Vector3.zero;

    // ═════════════════════════════════════════════════════════════════════════
    // AWAKE / START
    // ═════════════════════════════════════════════════════════════════════════

    private void Awake()
    {
        if (forzarPresetAlIniciar && nivelInteligencia != NivelInteligencia.Personalizado)
            AplicarPreset();

        rb = GetComponent<Rigidbody>();
        bombPlacer = GetComponent<BombPlacer>();
        playerHealth = GetComponent<PlayerHealth>();
        velocidadBase = speed;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotationX
                            | RigidbodyConstraints.FreezeRotationY
                            | RigidbodyConstraints.FreezeRotationZ
                            | RigidbodyConstraints.FreezePositionY;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void Start()
    {
        alturaMovimiento = transform.position.y;

        // ► NUEVO: Cargar hazards manuales y escanear los dinámicos por primera vez
        CargarHazardsManuales();
        ReescanearHazardsPorFisica();
        RecalcularAdyacentesHazard();

        StartCoroutine(Iniciar());
    }

    private IEnumerator Iniciar()
    {
        alturaMovimiento = transform.position.y;
        Vector3 posInicial = Snap(rb.position);

        // ► Si la posición inicial cae en un hazard, intentar reubicar
        if (!EsCaminable(posInicial))
        {
            Vector3 valida = BuscarCeldaCaminableCercana(posInicial, 5);
            if (valida != Vector3.zero) posInicial = valida;
        }
        rb.position = posInicial;

        yield return new WaitForSeconds(delayInicio);

        posicionAnterior = rb.position;
        if (aurora != null)
        {
            auroraPosAnterior = aurora.position;
            auroraTiempoAnterior = Time.time;
        }

        iaActiva = true;
        StartCoroutine(BuclePrincipal());
        StartCoroutine(BucleActualizacionPowerups());
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ► SISTEMA DE HAZARDS — IMPLEMENTACIÓN
    // ═════════════════════════════════════════════════════════════════════════

    private void CargarHazardsManuales()
    {
        if (hazardsManuales == null) return;
        for (int i = 0; i < hazardsManuales.Length; i++)
        {
            Vector3 c = new Vector3(
                Mathf.Round(hazardsManuales[i].x),
                alturaMovimiento,
                Mathf.Round(hazardsManuales[i].z));
            celdasHazard.Add(c);
        }
    }

    /// <summary>
    /// Escanea la escena buscando objetos con tags de hazard (m, M, Trap, etc.)
    /// y registra sus celdas. Se llama periódicamente para captar hazards
    /// que aparezcan o desaparezcan en runtime.
    /// </summary>
    private void ReescanearHazardsPorFisica()
    {
        if (tagsHazard == null || tagsHazard.Length == 0) return;

        // Conservamos los hazards manuales y limpiamos solo los detectados por física
        // Para simplicidad: reconstruimos desde cero combinando manuales + físicos.
        celdasHazard.Clear();
        CargarHazardsManuales();

        for (int t = 0; t < tagsHazard.Length; t++)
        {
            string tag = tagsHazard[t];
            if (string.IsNullOrEmpty(tag)) continue;

            GameObject[] objs;
            try { objs = GameObject.FindGameObjectsWithTag(tag); }
            catch { continue; } // Tag no existe en el proyecto

            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] == null || !objs[i].activeInHierarchy) continue;
                Vector3 celda = Snap(objs[i].transform.position);
                celdasHazard.Add(celda);
            }
        }

        // Invalidar cache de walkability porque cambió el conjunto de hazards
        cacheWalkable.Clear();
    }

    /// <summary>
    /// Calcula las celdas adyacentes a hazards (penalización en scoring,
    /// no bloqueo total) según el radioEvitacionHazard configurado.
    /// </summary>
    private void RecalcularAdyacentesHazard()
    {
        celdasAdyacenteHazard.Clear();
        if (radioEvitacionHazard <= 0) return;

        foreach (var hz in celdasHazard)
        {
            for (int dx = -radioEvitacionHazard; dx <= radioEvitacionHazard; dx++)
                for (int dz = -radioEvitacionHazard; dz <= radioEvitacionHazard; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    Vector3 c = new Vector3(hz.x + dx, alturaMovimiento, hz.z + dz);
                    if (!celdasHazard.Contains(c)) celdasAdyacenteHazard.Add(c);
                }
        }
    }

    private bool EsHazard(Vector3 celda) => celdasHazard.Contains(celda);
    private bool EsAdyacenteHazard(Vector3 celda) => celdasAdyacenteHazard.Contains(celda);

    /// <summary>
    /// API pública: registrar un hazard en runtime (por ejemplo, si en tu
    /// juego aparecen trampas dinámicas durante la partida).
    /// </summary>
    public void RegistrarHazard(Vector3 posicionMundo)
    {
        celdasHazard.Add(Snap(posicionMundo));
        cacheWalkable.Clear();
        RecalcularAdyacentesHazard();
    }

    public void EliminarHazard(Vector3 posicionMundo)
    {
        if (celdasHazard.Remove(Snap(posicionMundo)))
        {
            cacheWalkable.Clear();
            RecalcularAdyacentesHazard();
        }
    }

    private void ActualizarHazardsPeriodico()
    {
        if (Time.time < proximoReescaneoHazards) return;
        proximoReescaneoHazards = Time.time + intervaloReescaneoHazards;
        ReescanearHazardsPorFisica();
        RecalcularAdyacentesHazard();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // BUCLE PRINCIPAL
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator BuclePrincipal()
    {
        while (true)
        {
            float espera = Mathf.Max(0.05f,
                timeBetweenMoves + Random.Range(-timingJitter, timingJitter));
            yield return new WaitForSeconds(espera);
            if (!iaActiva) yield break;

            ActualizarRastreoBombas();
            ActualizarVelocidadAurora();
            AnalizarPatronAurora();
            LimpiarCalor();
            SincronizarEstadisticas();
            LimpiarCacheWalkable();
            ActualizarHazardsPeriodico(); // ► NUEVO

            if (bombPlacer?.bombPrefab != null)
            {
                var bs = bombPlacer.bombPrefab.GetComponent<Bomb>();
                if (bs != null) _radioExplosion = bs.blastRadius;
            }

            Vector3 yo = Snap(transform.position);

            // ── ANTI-ATASCO ──────────────────────────────────────────────
            if (Vector3.Distance(rb.position, posicionAnterior) < 0.08f)
            {
                tiempoAtasco += timeBetweenMoves;
                if (tiempoAtasco >= LIM_ATASCO)
                {
                    tiempoAtasco = 0f;
                    yield return StartCoroutine(Desatascar(yo));
                    posicionAnterior = rb.position;
                    continue;
                }
            }
            else tiempoAtasco = 0f;
            posicionAnterior = rb.position;

            // ── RED DE SEGURIDAD INMEDIATA ────────────────────────────────
            if (ExplosionActivaEn(yo))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── PRIORIDAD 0: SOBREVIVIR ───────────────────────────────────
            if (HayPeligroCritico(yo))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── PRIORIDAD 1: ATAQUE / BOMBA ───────────────────────────────
            bool ataqueRealizado = false;
            if (!EnModoDefensivo && !bombaPuesta && puedeColocarBombas && bombPlacer != null)
            {
                DecisionBomba dec = EvaluarDecisionBomba(yo);

                if (!dec.debeColocar && nivelAgresividad >= 0.8f)
                    dec = EvaluarModeTrampa(yo, dec);

                if (dec.debeColocar && Random.value < BombChanceEfectiva)
                {
                    List<Vector3> rutaEscape = BuscarRutaEscapeValida(yo);
                    if (rutaEscape != null && rutaEscape.Count > 0)
                    {
                        estado = EstadoIA.Bomba;
                        bombaPuesta = true;
                        RegistrarCalor(yo, CalorDuracion);
                        bombPlacer.TryPlaceBomb();
                        proximaActCache = 0f;
                        ActualizarRastreoBombas();
                        yield return new WaitForSeconds(0.02f);
                        yield return StartCoroutine(SeguirRutaEscape(rutaEscape));
                        bombaPuesta = false;
                        ataqueRealizado = true;
                    }
                }
                else if (dec.debeAcorralar && !dec.debeColocar)
                {
                    estado = EstadoIA.Acorralar;
                    Vector3 sig = PrimerPaso(yo, dec.celdaBloqueo);
                    if (sig != Vector3.zero && CeldaSegura(sig))
                    {
                        yield return StartCoroutine(MoverATile(sig));
                        ataqueRealizado = true;
                    }
                }
            }
            if (ataqueRealizado) continue;

            // ── PRIORIDAD 2: HUIDA PREVENTIVA ────────────────────────────
            if (HayPeligro(yo) || (huirPreventivamente && PeligroInminente(yo)))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── PRIORIDAD 3: RECOGER POWERUP ─────────────────────────────
            if (recogerPowerups)
            {
                Vector3 destPowerup = ElegirMejorPowerup(yo);
                if (destPowerup != Vector3.zero)
                {
                    estado = EstadoIA.RecogerPowerup;
                    Vector3 sig = PrimerPasoSeguro(yo, destPowerup);
                    if (sig != Vector3.zero)
                    {
                        yield return StartCoroutine(MoverATile(sig));
                        continue;
                    }
                }
            }

            // ── PRIORIDAD 4: PERSEGUIR ────────────────────────────────────
            if (aurora != null && (perseguirSiempre || nivelAgresividad >= 0.3f))
            {
                estado = EnModoDefensivo ? EstadoIA.Defensivo : EstadoIA.Perseguir;

                Vector3 auroraPredicha = usarPrediccionAurora
                    ? PredecirAuroraAvanzado(tiempoPrediccionAurora)
                    : Snap(aurora.position);

                Vector3 objetivo;
                if (EnModoDefensivo)
                    objetivo = ObjetivoDefensivo(yo, auroraPredicha);
                else
                {
                    float dist = Vector3.Distance(yo, auroraPredicha);
                    objetivo = dist > distanciaPersecucionIdeal + 1.2f
                        ? auroraPredicha
                        : ObjetivoPresion(yo, auroraPredicha);
                }

                Vector3 sig = PrimerPaso(yo, objetivo);
                if (sig == Vector3.zero) sig = PrimerPaso(yo, auroraPredicha);

                if (sig != Vector3.zero && Random.value < probabilidadError)
                {
                    Vector3 alt = CeldaAlternativa(yo, sig);
                    if (alt != Vector3.zero) sig = alt;
                }
                else if (sig != Vector3.zero && Random.value < wanderChance)
                {
                    Vector3 alt = CeldaAlternativa(yo, sig);
                    if (alt != Vector3.zero) sig = alt;
                }

                if (sig != Vector3.zero && !ExplosionActivaEn(sig) && !EsHazard(sig))
                {
                    yield return StartCoroutine(MoverATile(sig));
                    continue;
                }

                Vector3 ac = MejorPasoHaciaAurora(yo, auroraPredicha);
                if (ac != Vector3.zero && !ExplosionActivaEn(ac) && !EsHazard(ac))
                {
                    yield return StartCoroutine(MoverATile(ac));
                    continue;
                }
            }

            // ── PRIORIDAD 5: DEAMBULAR ────────────────────────────────────
            Vector3 libre = CeldaLibreControlMapa(yo);
            if (libre != Vector3.zero && CeldaSegura(libre))
                yield return StartCoroutine(MoverATile(libre));
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // SISTEMA DE POWERUPS
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator BucleActualizacionPowerups()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.4f);
            if (!iaActiva || !recogerPowerups) continue;
            EscanearPowerups();
        }
    }

    private void EscanearPowerups()
    {
        powerupsDetectados.Clear();
        var todos = GameObject.FindGameObjectsWithTag("PowerUp");
        foreach (var pu in todos)
        {
            if (pu == null || !pu.activeInHierarchy) continue;
            Vector3 pos = Snap(pu.transform.position);
            if (!EsCaminable(pos)) continue;
            if (HayPeligro(pos)) continue;

            string tipo = DetectarTipoPowerup(pu);
            float valor = ValorTacticoPowerup(tipo);

            float distNoctra = Vector3.Distance(Snap(transform.position), pos);
            float distAurora = aurora != null
                ? Vector3.Distance(Snap(aurora.position), pos) : 9999f;
            if (distAurora < distNoctra) valor *= 0.5f;

            powerupsDetectados.Add(new PowerupInfo
            { pos = pos, objeto = pu, tipo = tipo, valor = valor });
        }
    }

    private Vector3 ElegirMejorPowerup(Vector3 yo)
    {
        if (powerupsDetectados.Count == 0) return Vector3.zero;
        Vector3 mejorPos = Vector3.zero;
        float mejorScore = float.MinValue;

        foreach (var pu in powerupsDetectados)
        {
            if (pu.objeto == null || !pu.objeto.activeInHierarchy) continue;
            float distManhattan = ManhattanDist(yo, pu.pos);
            if (distManhattan > distanciaMaxPowerup) continue;
            float score = pu.valor / Mathf.Max(1f, distManhattan);
            if (PeligroEnRuta(yo, pu.pos)) score *= 0.3f;
            if (score > mejorScore) { mejorScore = score; mejorPos = pu.pos; }
        }
        return mejorScore > 1f ? mejorPos : Vector3.zero;
    }

    private string DetectarTipoPowerup(GameObject pu)
    {
        string n = pu.name.ToLower();
        if (n.Contains("bomb") || n.Contains("bomba")) return "BombUp";
        if (n.Contains("fire") || n.Contains("fuego") || n.Contains("blast")) return "FireUp";
        if (n.Contains("speed") || n.Contains("velocidad")) return "SpeedUp";
        if (n.Contains("kick") || n.Contains("patada")) return "KickUp";
        if (n.Contains("remote") || n.Contains("control")) return "RemoteUp";
        return "Generico";
    }

    private float ValorTacticoPowerup(string tipo)
    {
        switch (tipo)
        {
            case "FireUp": return 10f + (3 - Mathf.Min(rangoExplosionActual, 3)) * 4f;
            case "BombUp": return 8f + (1 - Mathf.Min(maxBombasActual - 1, 1)) * 3f;
            case "SpeedUp": return 7f;
            case "KickUp": return 6f;
            case "RemoteUp": return 9f;
            default: return 5f;
        }
    }

    private void SincronizarEstadisticas()
    {
        if (bombPlacer == null) return;
        var tipo = bombPlacer.GetType();
        var fBombRange = tipo.GetField("bombRange") ?? tipo.GetField("blastRadius")
                      ?? tipo.GetField("fireRange");
        if (fBombRange != null)
            rangoExplosionActual = (int)fBombRange.GetValue(bombPlacer);
        var fMaxBombs = tipo.GetField("maxBombs") ?? tipo.GetField("bombCount");
        if (fMaxBombs != null)
            maxBombasActual = (int)fMaxBombs.GetValue(bombPlacer);
    }

    private bool PeligroEnRuta(Vector3 desde, Vector3 hasta)
    {
        foreach (var kv in bombasRastreadas)
        {
            Vector3 pb = kv.Value.pos;
            float dDesde = ManhattanDist(desde, pb);
            float dHasta = ManhattanDist(hasta, pb);
            if (dDesde < _radioExplosion + 1.5f || dHasta < _radioExplosion + 1.5f)
                return true;
        }
        return false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MODO TRAMPA
    // ═════════════════════════════════════════════════════════════════════════

    private DecisionBomba EvaluarModeTrampa(Vector3 yo, DecisionBomba actual)
    {
        if (aurora == null) return actual;
        if (!usarPrediccionAurora) return actual;
        Vector3 destAurora = PredecirAuroraAvanzado(FuseTime * 0.5f);
        float distFutura = Vector3.Distance(yo, destAurora);
        if (distFutura >= Vector3.Distance(yo, Snap(aurora.position))) return actual;
        if (AuroraEnLineaDesde(yo, destAurora) && distFutura <= _radioExplosion + 1.5f)
        {
            var trampa = actual;
            trampa.debeColocar = true;
            modoTrampaActivo = true;
            tiempoFinTrampa = Time.time + FuseTime + 1f;
            celdaTrampa = yo;
            estado = EstadoIA.Trampa;
            return trampa;
        }
        return actual;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // RASTREO DE BOMBAS
    // ═════════════════════════════════════════════════════════════════════════

    private void ActualizarRastreoBombas()
    {
        if (Time.time < proximaActCache) return;
        proximaActCache = Time.time + intervaloRefrescoCache;

        var actuales = GameObject.FindGameObjectsWithTag("Bomb");
        float tNow = Time.time;

        for (int i = 0; i < actuales.Length; i++)
        {
            var b = actuales[i];
            if (b == null || !b.activeInHierarchy) continue;
            if (bombasRastreadas.ContainsKey(b)) continue;

            float fuse = FuseTime;
            var bs = b.GetComponent<Bomb>();
            if (bs != null && bs.fuseDelay > 0f) fuse = bs.fuseDelay;

            bool esPropia = bombaPuesta &&
                Vector3.Distance(Snap(b.transform.position), Snap(transform.position)) < 1.5f;

            bombasRastreadas[b] = new BombaRastreada
            {
                pos = Snap(b.transform.position),
                tiempoColocacion = tNow,
                fuseTime = fuse,
                esPropia = esPropia,
                objeto = b
            };
        }

        _bufLimpieza.Clear();
        foreach (var kv in bombasRastreadas)
        {
            bool encontrada = false;
            for (int i = 0; i < actuales.Length; i++)
                if (actuales[i] == kv.Key) { encontrada = true; break; }
            if (!encontrada || kv.Key == null) _bufLimpieza.Add(kv.Key);
        }
        for (int i = 0; i < _bufLimpieza.Count; i++)
            bombasRastreadas.Remove(_bufLimpieza[i]);
    }

    private float TiempoRestanteBomba(BombaRastreada b) =>
        Mathf.Max(0f, b.fuseTime - (Time.time - b.tiempoColocacion));

    // ═════════════════════════════════════════════════════════════════════════
    // PREDICCIÓN DE AURORA
    // ═════════════════════════════════════════════════════════════════════════

    private void ActualizarVelocidadAurora()
    {
        if (aurora == null) return;
        float dt = Time.time - auroraTiempoAnterior;
        if (dt < 0.08f) return;
        auroraVelocidad = (aurora.position - auroraPosAnterior) / dt;
        auroraPosAnterior = aurora.position;
        auroraTiempoAnterior = Time.time;
    }

    private void AnalizarPatronAurora()
    {
        if (aurora == null) return;
        if (Time.time - tiempoUltimoAnalisis < 0.5f) return;
        tiempoUltimoAnalisis = Time.time;

        Vector3 dirActual = Vector3.zero;
        if (auroraVelocidad.sqrMagnitude > 0.1f)
            dirActual = new Vector3(
                Mathf.Round(auroraVelocidad.normalized.x), 0f,
                Mathf.Round(auroraVelocidad.normalized.z));

        if (dirActual == auroraDireccionActual && dirActual != Vector3.zero)
            contadorDirRepetida++;
        else
        {
            auroraDireccionPrevia = auroraDireccionActual;
            auroraDireccionActual = dirActual;
            contadorDirRepetida = 0;
        }

        if (contadorDirRepetida >= 3)
            zonaPreferidaAurora = Snap(aurora.position + auroraDireccionActual * 3f);
    }

    private Vector3 PredecirAurora(float seg)
    {
        if (aurora == null) return Vector3.zero;
        if (auroraVelocidad.sqrMagnitude < 0.5f) return Snap(aurora.position);
        Vector3 pred = aurora.position + auroraVelocidad * seg;
        return EsCaminable(Snap(pred)) ? Snap(pred) : Snap(aurora.position);
    }

    private Vector3 PredecirAuroraAvanzado(float seg)
    {
        if (aurora == null) return Vector3.zero;
        if (contadorDirRepetida >= 3 && zonaPreferidaAurora != Vector3.zero
            && EsCaminable(zonaPreferidaAurora))
            return zonaPreferidaAurora;
        return PredecirAurora(seg);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // EVALUACIÓN DE BOMBA
    // ═════════════════════════════════════════════════════════════════════════

    private struct DecisionBomba
    {
        public bool debeColocar;
        public bool debeAcorralar;
        public Vector3 celdaBloqueo;
    }

    private DecisionBomba EvaluarDecisionBomba(Vector3 yo)
    {
        var d = new DecisionBomba();
        if (aurora == null) return d;

        Vector3 posA = Snap(aurora.position);
        Vector3 posAPredi = usarPrediccionAurora
            ? PredecirAuroraAvanzado(FuseTime * 0.5f) : posA;

        float dist = ManhattanDist(yo, posA);
        int salidasAurora = ContarSalidas(posA);

        if (AuroraEnLinea(yo) || (usarPrediccionAurora && AuroraEnLineaDesde(yo, posAPredi)))
        { d.debeColocar = true; return d; }

        if (dist <= _radioExplosion + 1.5f)
        { d.debeColocar = true; return d; }

        if (salidasAurora <= 2 && dist <= 4f)
        { d.debeColocar = true; return d; }

        if (contadorDirRepetida >= 4 && dist <= 5f)
        {
            Vector3 inter = Snap(aurora.position + auroraDireccionActual * 2f);
            if (EsCaminable(inter) && AuroraEnLineaDesde(yo, inter))
            { d.debeColocar = true; return d; }
        }

        if (nivelAgresividad >= 0.7f && dist <= 3.5f)
        { d.debeColocar = true; return d; }

        if (puedeRomperBloques &&
            (DestructibleQueExpondriaAurora(yo) || DestructibleHaciaAurora(yo)))
        { d.debeColocar = true; return d; }

        if (puedeAcorralar)
        {
            int maxSal = maxSalidasAuroraParaAcorralar + (nivelAgresividad > 0.7f ? 1 : 0);
            float distMax = distanciaMaxAcorralar * Mathf.Lerp(0.6f, 1.4f, nivelAgresividad);
            if (salidasAurora <= maxSal && dist <= distMax)
            {
                Vector3 bloqueo = EncontrarBloqueoOptimo(yo, posA);
                if (bloqueo != yo)
                {
                    d.debeAcorralar = true;
                    d.celdaBloqueo = bloqueo;
                    if (Vector3.Distance(yo, bloqueo) < 0.1f)
                    { d.debeColocar = true; d.debeAcorralar = false; }
                }
            }
        }

        if (!d.debeColocar && rangoExplosionActual >= 3 && dist <= 6f
            && ContarDestructiblesEnRango(yo) >= 2)
        { d.debeColocar = true; return d; }

        return d;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // DETECCIÓN DE PELIGRO
    // ═════════════════════════════════════════════════════════════════════════

    private bool HayPeligroCritico(Vector3 celda)
    {
        if (ExplosionActivaEn(celda)) return true;
        if (EsHazard(celda)) return true; // ► NUEVO: hazard = peligro crítico
        foreach (var kv in bombasRastreadas)
        {
            if (TiempoRestanteBomba(kv.Value) > umbralBombaInminente * 0.5f) continue;
            if (CeldaEnZonaBomba(celda, kv.Value.pos)) return true;
        }
        return false;
    }

    private bool HayPeligro(Vector3 celda)
    {
        if (ExplosionActivaEn(celda)) return true;
        if (EsHazard(celda)) return true; // ► NUEVO
        foreach (var kv in bombasRastreadas)
            if (CeldaEnZonaBomba(celda, kv.Value.pos)) return true;

        Collider[] cols = Physics.OverlapSphere(
            new Vector3(celda.x, alturaMovimiento, celda.z),
            _radioExplosion + 0.6f);
        foreach (var col in cols)
        {
            if (!col.CompareTag("Bomb")) continue;
            if (CeldaEnZonaBomba(celda, Snap(col.transform.position))) return true;
        }
        return false;
    }

    private bool PeligroInminente(Vector3 celda)
    {
        foreach (var kv in bombasRastreadas)
        {
            if (TiempoRestanteBomba(kv.Value) > umbralBombaInminente) continue;
            if (CeldaEnZonaBomba(celda, kv.Value.pos)) return true;
        }
        return false;
    }

    private bool CeldaEnZonaBomba(Vector3 celda, Vector3 centroBomba)
    {
        if (celda == centroBomba) return true;
        bool mismaX = Mathf.Abs(celda.x - centroBomba.x) < 0.1f;
        bool mismaZ = Mathf.Abs(celda.z - centroBomba.z) < 0.1f;
        if (!mismaX && !mismaZ) return false;

        Vector3 dir;
        int distancia;
        if (mismaX)
        {
            distancia = Mathf.Abs(Mathf.RoundToInt(celda.z - centroBomba.z));
            dir = celda.z > centroBomba.z ? Vector3.forward : Vector3.back;
        }
        else
        {
            distancia = Mathf.Abs(Mathf.RoundToInt(celda.x - centroBomba.x));
            dir = celda.x > centroBomba.x ? Vector3.right : Vector3.left;
        }
        if (distancia > _radioExplosion) return false;
        for (int i = 1; i <= distancia; i++)
        {
            Vector3 c = centroBomba + dir * i;
            if (EsSolidBlock(c)) return false;
            if (Snap(c) == celda) return true;
            if (EsDestructible(c)) return false;
        }
        return false;
    }

    private bool ExplosionActivaEn(Vector3 celda)
    {
        Collider[] cols = Physics.OverlapSphere(celda, 0.4f);
        for (int i = 0; i < cols.Length; i++)
            if (cols[i].CompareTag("Explosion")) return true;
        return false;
    }

    private void AgregarZonaBomba(HashSet<Vector3> dest, Vector3 centro)
    {
        dest.Add(centro);
        for (int di = 0; di < _dirs.Length; di++)
        {
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = centro + _dirs[di] * i;
                if (EsSolidBlock(c)) break;
                dest.Add(c);
                if (EsDestructible(c)) break;
            }
        }
    }

    private float DistBomba(Vector3 desde)
    {
        float min = float.MaxValue;
        foreach (var kv in bombasRastreadas)
        {
            float d = Vector3.Distance(desde, kv.Value.pos);
            if (d < min) min = d;
        }
        return min == float.MaxValue ? 999f : min;
    }

    /// <summary>
    /// ► NUEVO: Distancia al hazard más cercano (para scoring).
    /// </summary>
    private float DistHazard(Vector3 desde)
    {
        if (celdasHazard.Count == 0) return 999f;
        float min = float.MaxValue;
        foreach (var hz in celdasHazard)
        {
            float d = Vector3.Distance(desde, hz);
            if (d < min) min = d;
        }
        return min;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // RUTA DE ESCAPE
    // ═════════════════════════════════════════════════════════════════════════

    private List<Vector3> BuscarRutaEscapeValida(Vector3 desde)
    {
        var r = BuscarRutaEscapeInterna(desde, FuseTime,
            DistanciaEscapeEfectiva, margenSeguridadEscape, umbralAbortoBomba);
        if (r != null) return r;
        return BuscarRutaEscapeInterna(desde, FuseTime, 1.5f, 0.2f, 0.25f);
    }

    private List<Vector3> BuscarRutaEscapeInterna(
        Vector3 desde, float fuseTime,
        float distMin, float margen, float umbralAborto)
    {
        float tMax = fuseTime - umbralAborto;
        if (tMax <= 0f) return null;

        var peligro = new HashSet<Vector3>(32);
        AgregarZonaBomba(peligro, desde);
        foreach (var kv in bombasRastreadas)
            AgregarZonaBomba(peligro, kv.Value.pos);

        var cola = new Queue<Vector3>(64);
        var padre = new Dictionary<Vector3, Vector3>(64);
        var dist = new Dictionary<Vector3, int>(64);

        cola.Enqueue(desde);
        padre[desde] = desde;
        dist[desde] = 0;

        Vector3 mejorDest = Vector3.zero;
        float mejorScore = float.MinValue;

        int explorados = 0;
        while (cola.Count > 0 && explorados++ < limiteBFS)
        {
            Vector3 actual = cola.Dequeue();
            int pasos = dist[actual];
            float tNec = pasos * timeBetweenMoves;

            bool fueraPeligro = !peligro.Contains(actual);
            bool suficienteDist = Vector3.Distance(desde, actual) >= distMin;
            bool aTiempo = tNec + margen <= tMax;

            if (actual != desde && fueraPeligro && suficienteDist && aTiempo
                && !EsHazard(actual)) // ► NUEVO: nunca elegir hazard como destino
            {
                float score = ContarSalidas(actual) * 25f
                            - pasos * 5f
                            + DistBomba(actual) * 4f
                            + AperturaZona(actual) * 10f
                            + DistHazard(actual) * 3f; // ► NUEVO: alejarse de hazards
                if (EsAdyacenteHazard(actual)) score -= penalizacionAdyacenteHazard;
                if (score > mejorScore) { mejorScore = score; mejorDest = actual; }
            }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = actual + _dirs[i];
                if (padre.ContainsKey(v)) continue;
                if (!EsCaminable(v) || HayPeligro(v)) continue;
                padre[v] = actual;
                dist[v] = pasos + 1;
                cola.Enqueue(v);
            }
        }

        if (mejorDest == Vector3.zero) return null;

        var ruta = new List<Vector3>(8);
        Vector3 paso = mejorDest;
        while (paso != desde) { ruta.Add(paso); paso = padre[paso]; }
        ruta.Reverse();
        return ruta;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // HUIDA TÁCTICA
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator HuirTactico(Vector3 desde)
    {
        var peligro = new HashSet<Vector3>(32);
        foreach (var kv in bombasRastreadas)
            AgregarZonaBomba(peligro, kv.Value.pos);

        Vector3 destino = CeldaMasSeguraTactica(desde, peligro);

        if (destino == desde)
        {
            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 c = desde + _dirs[i];
                // ► NUEVO: nunca huir hacia un hazard
                if (EsCaminable(c) && !peligro.Contains(c) && !EsHazard(c)) { destino = c; break; }
            }
            if (destino == desde)
            {
                for (int i = 0; i < _dirs.Length; i++)
                {
                    Vector3 c = desde + _dirs[i];
                    if (EsCaminable(c) && !ExplosionActivaEn(c) && !EsHazard(c)) { destino = c; break; }
                }
                if (destino == desde) yield break;
            }
        }

        List<Vector3> ruta = RutaBFSEscape(desde, destino);
        if (ruta == null || ruta.Count == 0) yield break;

        if (ruta.Count > 2)
        {
            int corteMin = 1;
            for (int i = 0; i < ruta.Count; i++)
                if (!peligro.Contains(ruta[i])) { corteMin = i + 1; break; }
            int colchon = Mathf.RoundToInt(Mathf.Lerp(0f, 3f, intensidadEscape));
            int corte = Mathf.Min(ruta.Count, corteMin + colchon);
            if (corte < ruta.Count) ruta = ruta.GetRange(0, corte);
        }

        yield return StartCoroutine(SeguirRutaEscape(ruta));
    }

    private Vector3 CeldaMasSeguraTactica(Vector3 desde, HashSet<Vector3> peligro)
    {
        _bfsCola.Clear();
        _bfsVisitadas.Clear();
        _bfsCola.Enqueue(desde);
        _bfsVisitadas.Add(desde);

        Vector3 mejorCelda = desde;
        float mejorScore = float.MinValue;

        while (_bfsCola.Count > 0 && _bfsVisitadas.Count < limiteBFS)
        {
            Vector3 actual = _bfsCola.Dequeue();

            // ► NUEVO: nunca evaluar hazards como destino seguro
            if (EsHazard(actual))
            {
                // Pero seguimos explorando vecinos por si rodea zonas válidas
            }
            else
            {
                float score = 0f;
                if (!peligro.Contains(actual)) score += 300f;
                if (!CeldaEnCalor(actual)) score += 80f;
                score += ContarSalidas(actual) * 40f;
                score += DistBomba(actual) * Mathf.Lerp(2f, 15f, intensidadEscape);
                score += AperturaZona(actual) * 20f;
                score += DistHazard(actual) * 6f;       // ► NUEVO
                if (EsAdyacenteHazard(actual))
                    score -= penalizacionAdyacenteHazard; // ► NUEVO
                if (memoriaCeldas.Contains(actual)) score -= 15f;
                score += Random.Range(-5f, 5f);

                if (score > mejorScore) { mejorScore = score; mejorCelda = actual; }
            }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = actual + _dirs[i];
                if (!_bfsVisitadas.Contains(v) && EsCaminable(v))
                { _bfsVisitadas.Add(v); _bfsCola.Enqueue(v); }
            }
        }
        return mejorCelda;
    }

    private IEnumerator SeguirRutaEscape(List<Vector3> ruta)
    {
        if (ruta == null) yield break;
        for (int i = 0; i < ruta.Count; i++)
        {
            if (ExplosionActivaEn(ruta[i])) yield break;
            if (EsHazard(ruta[i])) yield break; // ► NUEVO: nunca pisar hazard
            yield return StartCoroutine(MoverATile(ruta[i]));
            if (abortarMov) { abortarMov = false; yield break; }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // PERSECUCIÓN Y PRESIÓN
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 ObjetivoPresion(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = posAurora;
        float mejorScore = float.MinValue;
        int radio = _radioExplosion + 3 + Mathf.RoundToInt(Mathf.Lerp(0f, 3f, nivelAgresividad));

        for (int dx = -radio; dx <= radio; dx++)
            for (int dz = -radio; dz <= radio; dz++)
            {
                Vector3 c = new Vector3(posAurora.x + dx, alturaMovimiento, posAurora.z + dz);
                if (!EsCaminable(c) || HayPeligro(c) || CeldaEnCalor(c)) continue;
                if (EsHazard(c)) continue; // ► NUEVO

                float distAurora = Vector3.Distance(c, posAurora);
                float score = -distAurora * 100f;
                if (distAurora <= distanciaPersecucionIdeal) score += 150f;
                if (AuroraEnLineaDesde(c, posAurora)) score += 130f * MultiplicadorPresion;
                score -= Vector3.Distance(c, yo) * 2f;
                int salidas = ContarSalidas(c);
                if (salidas == 0) score -= 500f;
                else score += salidas * 5f;
                score += AperturaZona(c) * 8f;

                if (EsAdyacenteHazard(c)) score -= penalizacionAdyacenteHazard; // ► NUEVO

                foreach (var kv in bombasRastreadas)
                    if (CeldaEnZonaBomba(c, kv.Value.pos)) { score -= 200f; break; }

                if (score > mejorScore) { mejorScore = score; mejor = c; }
            }
        return mejor;
    }

    private Vector3 MejorPasoHaciaAurora(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = Vector3.zero;
        float mejorScore = float.MinValue;
        float distAct = Vector3.Distance(yo, posAurora);

        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 c = yo + _dirs[i];
            if (!EsCaminable(c) || ExplosionActivaEn(c)) continue;
            if (EsHazard(c)) continue; // ► NUEVO
            float score = distAct - Vector3.Distance(c, posAurora);
            if (HayPeligro(c)) score -= 0.5f;
            if (EsAdyacenteHazard(c)) score -= 1f; // ► NUEVO
            if (score > mejorScore) { mejorScore = score; mejor = c; }
        }
        return mejor;
    }

    private Vector3 ObjetivoDefensivo(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = yo;
        float mejorScore = float.MinValue;

        _bfsCola.Clear();
        _bfsVisitadas.Clear();
        _bfsCola.Enqueue(yo);
        _bfsVisitadas.Add(yo);

        while (_bfsCola.Count > 0 && _bfsVisitadas.Count < 200)
        {
            Vector3 a = _bfsCola.Dequeue();
            float distAurora = Vector3.Distance(a, posAurora);

            if (!HayPeligro(a) && !CeldaEnCalor(a) && !EsHazard(a)) // ► NUEVO
            {
                float score = -Mathf.Abs(distAurora - distanciaDefensiva) * 15f;
                if (distAurora >= distanciaDefensiva - 0.5f
                 && distAurora <= distanciaDefensiva + 1f) score += 50f;
                score += ContarSalidas(a) * 10f;
                score -= Vector3.Distance(yo, a) * 2f;
                if (EsAdyacenteHazard(a)) score -= penalizacionAdyacenteHazard;
                if (score > mejorScore) { mejorScore = score; mejor = a; }
            }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = a + _dirs[i];
                if (!_bfsVisitadas.Contains(v) && EsCaminable(v))
                { _bfsVisitadas.Add(v); _bfsCola.Enqueue(v); }
            }
        }
        return mejor;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // BFS
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 PrimerPaso(Vector3 inicio, Vector3 meta)
    {
        var ruta = RutaBFS(inicio, meta, evitarPeligro: true);
        return ruta.Count > 0 ? ruta[0] : Vector3.zero;
    }

    private Vector3 PrimerPasoSeguro(Vector3 inicio, Vector3 meta)
    {
        var ruta = RutaBFS(inicio, meta, evitarPeligro: true);
        return ruta.Count > 0 ? ruta[0] : Vector3.zero;
    }

    private List<Vector3> RutaBFS(Vector3 inicio, Vector3 meta, bool evitarPeligro = true)
    {
        var result = new List<Vector3>(8);
        Vector3 sI = Snap(inicio), sM = Snap(meta);
        if (sI == sM) return result;

        var cola = new Queue<Vector3>(128);
        var padre = new Dictionary<Vector3, Vector3>(128);
        cola.Enqueue(sI);
        padre[sI] = sI;

        bool ok = false;
        while (cola.Count > 0 && padre.Count < limiteBFS)
        {
            Vector3 c = cola.Dequeue();
            if (c == sM) { ok = true; break; }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = c + _dirs[i];
                if (padre.ContainsKey(v)) continue;
                bool esMeta = v == sM;
                // ► NUEVO: nunca pasar por hazards (ni aunque sea la meta)
                if (EsHazard(v)) continue;
                bool segura = esMeta || (EsCaminable(v) && (!evitarPeligro || !HayPeligro(v)));
                if (segura) { padre[v] = c; cola.Enqueue(v); }
            }
        }
        if (!ok) return result;

        Vector3 paso = sM;
        while (paso != sI) { result.Add(paso); paso = padre[paso]; }
        result.Reverse();
        return result;
    }

    private List<Vector3> RutaBFSEscape(Vector3 inicio, Vector3 meta) =>
        RutaBFS(inicio, meta, evitarPeligro: false);

    // ═════════════════════════════════════════════════════════════════════════
    // ACORRALAMIENTO
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 EncontrarBloqueoOptimo(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = yo;
        float menorD = Mathf.Infinity;

        for (int di = 0; di < _dirs.Length; di++)
            for (int i = 1; i <= _radioExplosion + 2; i++)
            {
                Vector3 c = posAurora + _dirs[di] * i;
                if (EsSolidBlock(c)) break;
                if (!EsCaminable(c)) continue;
                if (EsHazard(c)) continue; // ► NUEVO
                if (!AuroraEnLineaDesde(c, posAurora)) continue;

                bool hayEscapePropio = false;
                for (int j = 0; j < _dirs.Length; j++)
                {
                    Vector3 cc = c + _dirs[j];
                    if (EsCaminable(cc) && !CeldaEnZonaBomba(cc, c) && !CeldaEnCalor(cc) && !EsHazard(cc))
                    { hayEscapePropio = true; break; }
                }
                if (!hayEscapePropio) continue;

                float dist = Vector3.Distance(yo, c);
                if (dist < menorD) { menorD = dist; mejor = c; }
            }
        return mejor;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ANÁLISIS TÁCTICO
    // ═════════════════════════════════════════════════════════════════════════

    private float AperturaZona(Vector3 celda)
    {
        int libres = 0;
        int total = 0;
        for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            {
                if (dx == 0 && dz == 0) continue;
                total++;
                Vector3 c = new Vector3(celda.x + dx, alturaMovimiento, celda.z + dz);
                if (EsCaminable(c) && !HayPeligro(c)) libres++;
            }
        return total > 0 ? (float)libres / total : 0f;
    }

    private int ContarSalidas(Vector3 celda)
    {
        int n = 0;
        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 c = celda + _dirs[i];
            if (EsCaminable(c) && !HayPeligro(c)) n++;
        }
        return n;
    }

    private int ContarDestructiblesEnRango(Vector3 yo)
    {
        int n = 0;
        for (int di = 0; di < _dirs.Length; di++)
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = yo + _dirs[di] * i;
                if (EsSolidBlock(c)) break;
                if (EsDestructible(c)) { n++; break; }
            }
        return n;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // DETECCIÓN DE AURORA
    // ═════════════════════════════════════════════════════════════════════════

    private bool AuroraEnLinea(Vector3 yo) =>
        aurora != null && AuroraEnLineaDesde(yo, Snap(aurora.position));

    private bool AuroraEnLineaDesde(Vector3 desde, Vector3 posAurora)
    {
        if (Mathf.Abs(posAurora.z - desde.z) < 0.1f)
        {
            float dist = Mathf.Abs(posAurora.x - desde.x);
            if (dist > 0.1f && dist <= _radioExplosion)
            {
                Vector3 dir = posAurora.x > desde.x ? Vector3.right : Vector3.left;
                if (!MuroEntre(desde, posAurora, dir)) return true;
            }
        }
        if (Mathf.Abs(posAurora.x - desde.x) < 0.1f)
        {
            float dist = Mathf.Abs(posAurora.z - desde.z);
            if (dist > 0.1f && dist <= _radioExplosion)
            {
                Vector3 dir = posAurora.z > desde.z ? Vector3.forward : Vector3.back;
                if (!MuroEntre(desde, posAurora, dir)) return true;
            }
        }
        return false;
    }

    private bool MuroEntre(Vector3 desde, Vector3 hasta, Vector3 dir)
    {
        Vector3 p = desde + dir;
        int g = 0;
        while (Vector3.Distance(p, hasta) > 0.1f && g++ < 20)
        {
            if (EsSolidBlock(p)) return true;
            p += dir;
        }
        return false;
    }

    private bool DestructibleQueExpondriaAurora(Vector3 yo)
    {
        if (aurora == null) return false;
        Vector3 posA = Snap(aurora.position);
        for (int di = 0; di < _dirs.Length; di++)
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = yo + _dirs[di] * i;
                if (EsSolidBlock(c)) break;
                if (!EsDestructible(c)) continue;
                if (posA == c + _dirs[di]) return true;
                break;
            }
        return false;
    }

    private bool DestructibleHaciaAurora(Vector3 yo)
    {
        if (aurora == null) return false;
        Vector3 toA = (Snap(aurora.position) - yo).normalized;
        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 v = yo + _dirs[i];
            if (!EsDestructible(v)) continue;
            if (Vector3.Dot(_dirs[i], toA) > 0.5f) return true;
        }
        return false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAPA DE CALOR
    // ═════════════════════════════════════════════════════════════════════════

    private void RegistrarCalor(Vector3 centro, float duracion = -1f)
    {
        if (duracion < 0f) duracion = CalorDuracion;
        float expira = Time.time + duracion;
        memoriaCalor[centro] = expira;
        for (int di = 0; di < _dirs.Length; di++)
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = centro + _dirs[di] * i;
                if (EsSolidBlock(c)) break;
                if (!memoriaCalor.TryGetValue(c, out float prev) || expira > prev)
                    memoriaCalor[c] = expira;
                if (EsDestructible(c)) break;
            }
    }

    private bool CeldaEnCalor(Vector3 c) =>
        memoriaCalor.TryGetValue(c, out float t) && Time.time < t;

    private void LimpiarCalor()
    {
        if (memoriaCalor.Count == 0) return;
        _bufLimpCalor.Clear();
        float tNow = Time.time;
        foreach (var kv in memoriaCalor)
            if (tNow >= kv.Value) _bufLimpCalor.Add(kv.Key);
        for (int i = 0; i < _bufLimpCalor.Count; i++)
            memoriaCalor.Remove(_bufLimpCalor[i]);
    }

    /// <summary>
    /// ► MEJORADO: ahora considera hazards.
    /// </summary>
    private bool CeldaSegura(Vector3 c) =>
        !HayPeligro(c) && !PeligroInminente(c) && !CeldaEnCalor(c) && !EsHazard(c);

    // ═════════════════════════════════════════════════════════════════════════
    // VARIABILIDAD / DESATASCAR / DEAMBULAR
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 CeldaAlternativa(Vector3 desde, Vector3 excluir)
    {
        Vector3[] d = DirsAleatorio();
        for (int i = 0; i < d.Length; i++)
        {
            Vector3 c = desde + d[i];
            if (c == excluir) continue;
            if (CeldaSegura(c) && EsCaminable(c)) return c;
        }
        return Vector3.zero;
    }

    private Vector3 CeldaLibreControlMapa(Vector3 desde)
    {
        Vector3 mejor = Vector3.zero;
        float mejorScore = float.MinValue;
        Vector3[] d = DirsAleatorio();

        for (int i = 0; i < d.Length; i++)
        {
            Vector3 c = desde + d[i];
            if (!EsCaminable(c) || !CeldaSegura(c)) continue;

            float score = 0f;
            if (memoriaCeldas.Contains(c)) score -= 30f;
            score += ContarSalidas(c) * 6f;
            score += AperturaZona(c) * 15f;
            score += DistBomba(c) * 0.5f;
            score += DistHazard(c) * 2f; // ► NUEVO
            if (EsAdyacenteHazard(c)) score -= penalizacionAdyacenteHazard * 0.5f;
            score += Random.Range(-4f, 4f);

            if (score > mejorScore) { mejorScore = score; mejor = c; }
        }
        return mejor;
    }

    private IEnumerator Desatascar(Vector3 desde)
    {
        Vector3[] d = DirsAleatorio();
        for (int i = 0; i < d.Length; i++)
        {
            Vector3 c = desde + d[i];
            if (EsCaminable(c) && CeldaSegura(c))
            { yield return StartCoroutine(MoverATile(c)); yield break; }
        }
        for (int i = 0; i < d.Length; i++)
        {
            Vector3 c = desde + d[i];
            // ► NUEVO: incluso desatascando, JAMÁS pisar un hazard
            if (EsCaminable(c) && !EsHazard(c))
            { yield return StartCoroutine(MoverATile(c)); yield break; }
        }
        yield return new WaitForSeconds(0.15f);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MOVIMIENTO 3D
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator MoverATile(Vector3 destino)
{
    destino = Snap(destino);
    if (!EsCaminable(destino)) { rb.position = Snap(rb.position); yield break; }

    float tMax = Vector3.Distance(rb.position, destino) / Mathf.Max(0.5f, speed) + 0.1f;
    float t = 0f;
    float chk = 0f;
    const float UMBRAL = 0.05f;
    const float INTCHK = 0.05f;

    while (Vector3.Distance(rb.position, destino) > UMBRAL)
    {
        t += Time.fixedDeltaTime;
        chk += Time.fixedDeltaTime;

        if (chk >= INTCHK)
        {
            chk = 0f;
            ActualizarRastreoBombas();
            if (ExplosionActivaEn(destino))
            {
                abortarMov = true;
                rb.position = Snap(rb.position);
                yield break;
            }
        }

        if (t >= tMax) { rb.position = Snap(rb.position); yield break; }

        Vector3 dir = (destino - rb.position).normalized;
        Vector3 dirHorizontal = new Vector3(dir.x, 0f, dir.z);

        if (dirHorizontal.sqrMagnitude > 0.01f)
        {
            bool vaLateral = Mathf.Abs(dirHorizontal.x) > Mathf.Abs(dirHorizontal.z);
            if (vaLateral)
            {
                float yAngulo = dirHorizontal.x > 0 ? -90f : 90f;
                transform.rotation = Quaternion.Euler(-90f, yAngulo, 180f);
            }
            else
            {
                float xAngulo = dirHorizontal.z > 0 ? -100f : -60f;
                float yAngulo = dirHorizontal.z > 0 ? 180f : 0f;
                transform.rotation = Quaternion.Euler(xAngulo, yAngulo, 180f);
            }
        }

        Vector3 nuevaPos = rb.position + new Vector3(dir.x, 0f, dir.z) * speed * Time.fixedDeltaTime;
        nuevaPos.y = alturaMovimiento;
        rb.MovePosition(nuevaPos);
        yield return new WaitForFixedUpdate();

        Vector3 posAct = Snap(rb.position);
        if (!EsCaminable(posAct))
        {
            Vector3 rescate = BuscarCeldaCaminableCercana(posAct, 3);
            if (rescate != Vector3.zero)
                rb.position = new Vector3(rescate.x, alturaMovimiento, rescate.z);
            yield break;
        }
    }

    RegistrarMemoria(destino);
    rb.position = new Vector3(destino.x, alturaMovimiento, destino.z);
}

    private void RegistrarMemoria(Vector3 celda)
    {
        memoriaCeldas.Enqueue(celda);
        if (memoriaCeldas.Count > MEMORIA_SIZE) memoriaCeldas.Dequeue();
    }

    private Vector3 BuscarCeldaCaminableCercana(Vector3 desde, int radioMax)
    {
        var cola = new Queue<Vector3>(32);
        var visitadas = new HashSet<Vector3>();
        cola.Enqueue(desde); visitadas.Add(desde);
        int exp = 0;

        while (cola.Count > 0 && exp++ < 100)
        {
            Vector3 act = cola.Dequeue();
            // ► NUEVO: las celdas hazard nunca son rescate válido
            if (EsCaminable(act) && !EsHazard(act)) return act;
            if (Vector3.Distance(desde, act) > radioMax) continue;
            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = act + _dirs[i];
                if (visitadas.Contains(v)) continue;
                visitadas.Add(v); cola.Enqueue(v);
            }
        }
        return Vector3.zero;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // API PÚBLICA
    // ═════════════════════════════════════════════════════════════════════════

    public void NotificarDano()
    {
        tiempoFinModoDefensivo = Time.time + modoDefensivoTrasDano;
        bombaPuesta = false;
    }

    public void AddSpeed() { speed = Mathf.Min(speed + 1f, 10f); }
    public void ResetSpeed() { speed = velocidadBase; }

    public void NotificarPowerupRecogido(string tipo)
    {
        switch (tipo)
        {
            case "FireUp": rangoExplosionActual = Mathf.Min(rangoExplosionActual + 1, 8); break;
            case "BombUp": maxBombasActual++; break;
            case "SpeedUp": AddSpeed(); break;
        }
        powerupObjetivo = null;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // CACHE DE GRID WALKABLE
    // ═════════════════════════════════════════════════════════════════════════

    private void LimpiarCacheWalkable()
    {
        if (Time.time < proximaLimpiezaCache) return;
        proximaLimpiezaCache = Time.time + 1.5f;
        cacheWalkable.Clear();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // UTILIDADES 3D
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly Vector3[] _dirs =
        { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };

    private Vector3[] DirsAleatorio()
    {
        Vector3[] d = (Vector3[])_dirs.Clone();
        for (int i = 0; i < d.Length; i++)
        {
            int j = Random.Range(i, d.Length);
            (d[i], d[j]) = (d[j], d[i]);
        }
        return d;
    }

    private Vector3 Snap(Vector3 p) =>
        new Vector3(Mathf.Round(p.x), alturaMovimiento, Mathf.Round(p.z));

    private float ManhattanDist(Vector3 a, Vector3 b) =>
        Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z);

    /// <summary>
    /// ► MEJORADO: una celda con hazard NO es caminable. De este modo,
    /// TODOS los algoritmos (BFS, persecución, deambular, escape, etc.)
    /// la tratan automáticamente como un muro.
    /// </summary>
    private bool EsCaminable(Vector3 pos)
    {
        // Comprobación de hazard ANTES del cache para que los cambios
        // dinámicos en celdasHazard se reflejen aunque haya cache.
        if (EsHazard(pos)) return false;

        if (cacheWalkable.TryGetValue(pos, out bool cached)) return cached;

        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(new Ray(origen, Vector3.down), 10f);
        bool tieneSuelo = false;

        for (int i = 0; i < hits.Length; i++)
        {
            string tag = hits[i].collider.tag;
            if (tag == "SolidBlock" || tag == "DestructibleBlock")
            { cacheWalkable[pos] = false; return false; }
            if (tag == "Floor") tieneSuelo = true;

            // ► NUEVO: detección defensiva por física. Si el rayo
            // toca un hazard que no estaba en el set, lo añadimos
            // y rechazamos la celda al instante.
            for (int t = 0; t < tagsHazard.Length; t++)
            {
                if (tag == tagsHazard[t])
                {
                    celdasHazard.Add(pos);
                    cacheWalkable[pos] = false;
                    return false;
                }
            }
        }

        bool resultado = tieneSuelo;
        cacheWalkable[pos] = resultado;
        return resultado;
    }

    private bool EsSolidBlock(Vector3 pos)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            new Ray(new Vector3(pos.x, 5f, pos.z), Vector3.down), 10f);
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.CompareTag("SolidBlock")) return true;
        return false;
    }

    private bool EsDestructible(Vector3 pos)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            new Ray(new Vector3(pos.x, 5f, pos.z), Vector3.down), 10f);
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.CompareTag("DestructibleBlock")) return true;
        return false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // ► DEBUG GIZMOS — visualización de hazards en el editor
    // ═════════════════════════════════════════════════════════════════════════

    private void OnDrawGizmosSelected()
    {
        if (!debugMostrarHazards) return;

        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.6f);
        foreach (var hz in celdasHazard)
            Gizmos.DrawCube(new Vector3(hz.x, hz.y + 0.5f, hz.z), Vector3.one * 0.95f);

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.25f);
        foreach (var ad in celdasAdyacenteHazard)
            Gizmos.DrawCube(new Vector3(ad.x, ad.y + 0.5f, ad.z), Vector3.one * 0.85f);
    }
}