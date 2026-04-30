using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
//  LYSARA — IA v4.1 3D — Fix explosión propia
//  Fixes aplicados:
//   · explosionDuration cubre el gap entre detonación y desaparición del objeto
//   · ExplosionActivaEn usa calor como respaldo (cubre gap de 0.5 s)
//   · SeguirRutaEscape checa calor además de explosión activa
//   · MoverATile aborta si detecta calor en destino
//   · BuclePrincipal espera activamente zona limpia tras poner bomba
// ═══════════════════════════════════════════════════════════════════════════════

public class LysaraIA : MonoBehaviour
{
    // ═════════════════════════════════════════════════════════════════════════
    // [ INSPECTOR ]
    // ═════════════════════════════════════════════════════════════════════════

    [Header("═══ REFERENCIAS ═══")]
    public Transform aurora;

    [Header("═══ NIVEL DE INTELIGENCIA ═══")]
    public NivelInteligencia nivelInteligencia = NivelInteligencia.Normal;
    public bool aplicarPresetAutomatico = true;

    [Header("═══ ESTILO DE JUEGO ═══")]
    [Range(0f, 1f)] public float intensidadEscape = 0.5f;
    [Range(0f, 1f)] public float nivelAgresividad = 0.5f;

    [Header("═══ CAPACIDADES ═══")]
    public bool puedeColocarBombas = true;
    public bool usarPrediccionAurora = true;
    public bool puedeAcorralar = true;
    public bool puedeRomperBloques = true;
    public bool huirPreventivamente = true;
    [Range(0f, 0.5f)] public float probabilidadError = 0f;

    [Header("═══ MOVIMIENTO ═══")]
    [Range(1f, 10f)] public float speed = 5f;
    [Range(0.08f, 0.4f)] public float timeBetweenMoves = 0.18f;
    [Range(0f, 0.1f)] public float timingJitter = 0.04f;
    [Range(0f, 10f)] public float delayInicio = 3f;

    [Header("═══ COMBATE ═══")]
    [Range(0f, 1f)] public float bombChance = 0.90f;
    [Range(0f, 0.3f)] public float wanderChance = 0.08f;

    [Header("═══ SUPERVIVENCIA ═══")]
    [Range(1.5f, 5f)] public float distanciaEscapeMinima = 2.5f;
    [Range(0.2f, 2f)] public float margenSeguridadEscape = 0.6f;
    [Range(0.3f, 2f)] public float umbralAbortoBomba = 0.8f;
    [Range(0.5f, 3f)] public float umbralBombaInminente = 1.5f;
    [Range(0f, 10f)] public float modoDefensivoTrasDano = 3f;

    [Header("═══ PERSECUCIÓN ═══")]
    [Range(0f, 1f)] public float tiempoPrediccionAurora = 0.3f;
    [Range(2f, 8f)] public float distanciaDefensiva = 4.5f;
    [Range(1f, 5f)] public float distanciaPersecucionIdeal = 2f;
    public bool perseguirSiempre = true;

    [Header("═══ ACORRALAMIENTO ═══")]
    [Range(1, 4)] public int maxSalidasAuroraParaAcorralar = 2;
    [Range(2f, 12f)] public float distanciaMaxAcorralar = 6f;

    [Header("═══ BFS ═══")]
    [Range(100, 800)] public int limiteBFS = 400;
    [Range(0.05f, 0.3f)] public float intervaloRefrescoCache = 0.08f;

    [Header("═══ EXPLOSIÓN ═══")]
    [Tooltip("Debe coincidir con ExplosionRay.duration del prefab de explosión")]
    public float explosionDuration = 0.5f;

    [Header("═══ DEBUG ═══")]
    public EstadoIA estado = EstadoIA.Idle;

    // ═════════════════════════════════════════════════════════════════════════
    // [ ENUMS Y PRESETS ]
    // ═════════════════════════════════════════════════════════════════════════

    public enum EstadoIA { Idle, Perseguir, Acorralar, Huir, Bomba, Recuperando, Defensivo }
    public enum NivelInteligencia { Principiante, Facil, Normal, Dificil, Experto, Personalizado }

    private void AplicarPreset()
    {
        switch (nivelInteligencia)
        {
            case NivelInteligencia.Principiante:
                intensidadEscape = 0.20f; nivelAgresividad = 0.20f;
                timeBetweenMoves = 0.32f; bombChance = 0.35f; wanderChance = 0.30f;
                probabilidadError = 0.35f; distanciaEscapeMinima = 1.5f;
                margenSeguridadEscape = 0.4f; umbralAbortoBomba = 0.5f;
                umbralBombaInminente = 0.8f; modoDefensivoTrasDano = 5f;
                tiempoPrediccionAurora = 0f; distanciaDefensiva = 3f;
                distanciaPersecucionIdeal = 2f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 1; distanciaMaxAcorralar = 5f;
                usarPrediccionAurora = false; puedeAcorralar = false;
                huirPreventivamente = false; puedeRomperBloques = true;
                break;

            case NivelInteligencia.Facil:
                intensidadEscape = 0.25f; nivelAgresividad = 0.55f;
                timeBetweenMoves = 0.20f; bombChance = 0.80f; wanderChance = 0.10f;
                probabilidadError = 0.15f; distanciaEscapeMinima = 1.5f;
                margenSeguridadEscape = 0.35f; umbralAbortoBomba = 0.4f;
                umbralBombaInminente = 1.3f; modoDefensivoTrasDano = 2.5f;
                tiempoPrediccionAurora = 0.2f; distanciaDefensiva = 2f;
                distanciaPersecucionIdeal = 1.2f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 2; distanciaMaxAcorralar = 8f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                break;

            case NivelInteligencia.Normal:
                intensidadEscape = 0.35f; nivelAgresividad = 0.85f;
                timeBetweenMoves = 0.13f; bombChance = 0.95f; wanderChance = 0.04f;
                probabilidadError = 0.04f; distanciaEscapeMinima = 1.8f;
                margenSeguridadEscape = 0.4f; umbralAbortoBomba = 0.45f;
                umbralBombaInminente = 1.6f; modoDefensivoTrasDano = 1.8f;
                tiempoPrediccionAurora = 0.35f; distanciaDefensiva = 1.5f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 3; distanciaMaxAcorralar = 15f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                break;

            case NivelInteligencia.Dificil:
                intensidadEscape = 0.45f; nivelAgresividad = 1f;
                timeBetweenMoves = 0.10f; bombChance = 1f; wanderChance = 0.02f;
                probabilidadError = 0f; distanciaEscapeMinima = 1.8f;
                margenSeguridadEscape = 0.35f; umbralAbortoBomba = 0.4f;
                umbralBombaInminente = 1.9f; modoDefensivoTrasDano = 1f;
                tiempoPrediccionAurora = 0.5f; distanciaDefensiva = 1.2f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 3; distanciaMaxAcorralar = 20f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                break;

            case NivelInteligencia.Experto:
                intensidadEscape = 0.55f; nivelAgresividad = 1f;
                timeBetweenMoves = 0.08f; bombChance = 1f; wanderChance = 0f;
                probabilidadError = 0f; distanciaEscapeMinima = 1.8f;
                margenSeguridadEscape = 0.35f; umbralAbortoBomba = 0.35f;
                umbralBombaInminente = 2.3f; modoDefensivoTrasDano = 0.2f;
                tiempoPrediccionAurora = 0.65f; distanciaDefensiva = 1f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 3; distanciaMaxAcorralar = 30f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                break;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ PROPIEDADES DERIVADAS ]
    // ═════════════════════════════════════════════════════════════════════════

    private float DistanciaEscapeEfectiva =>
        distanciaEscapeMinima * Mathf.Lerp(0.7f, 1.2f, intensidadEscape);
    private float BombChanceEfectiva =>
        Mathf.Clamp01(bombChance * Mathf.Lerp(0.3f, 1.2f, nivelAgresividad));
    private float MultiplicadorPresion =>
        Mathf.Lerp(0.4f, 1.5f, nivelAgresividad);

    // ═════════════════════════════════════════════════════════════════════════
    // [ CAMPOS PRIVADOS ]
    // ═════════════════════════════════════════════════════════════════════════

    private Rigidbody rb;
    private BombPlacer bombPlacer;
    private PlayerHealth playerHealth;

    private bool iaActiva = false;
    private bool bombaPuesta = false;
    private float tiempoFinModoDefensivo = 0f;
    private bool EnModoDefensivo => Time.time < tiempoFinModoDefensivo;

    private Vector3 posicionAnterior;
    private float tiempoAtasco = 0f;
    private const float LIM_ATASCO = 0.8f;

    // Memoria de celdas visitadas (anti-loop)
    private const int MEMORIA_SIZE = 10;
    private readonly Queue<Vector3> memoriaCeldas = new Queue<Vector3>(MEMORIA_SIZE);

    // Memoria de calor (zonas de explosión reciente)
    private readonly Dictionary<Vector3, float> memoriaCalor = new Dictionary<Vector3, float>(64);
    private readonly List<Vector3> _bufferLimpiezaCalor = new List<Vector3>(32);

    // Predicción de Aurora
    private Vector3 auroraVelocidad = Vector3.zero;
    private Vector3 auroraPosAnterior;
    private float auroraTiempoAnterior;

    // Rastreo de bombas con timestamp
    private struct BombaRastreada
    {
        public Vector3 pos;
        public float tiempoPrimerAvistamiento;
        public GameObject objeto;
    }
    private readonly Dictionary<GameObject, BombaRastreada> bombasRastreadas =
        new Dictionary<GameObject, BombaRastreada>(16);
    private float proximaActualizacionCache = 0f;
    private readonly List<GameObject> _bufferLimpieza = new List<GameObject>(16);

    // Buffers BFS reutilizables
    private readonly Queue<Vector3> _bufferCola = new Queue<Vector3>(128);
    private readonly HashSet<Vector3> _bufferVisitadas = new HashSet<Vector3>();

    // Radio de explosión (se lee del BombPlacer)
    private int _radioExplosion = 2;

    // Abort de movimiento en curso
    private bool abortarMovimiento = false;

    // Altura fija de movimiento
    private float alturaMovimiento = 1f;

    // Velocidad base
    private float speedBase;

    // ─── CalorDuracion cubre: mecha + explosión activa + colchón ───────────
    private float CalorDuracion =>
        bombPlacer != null ? bombPlacer.bombDelay + explosionDuration + 1.0f : 5.5f;

    // ═════════════════════════════════════════════════════════════════════════
    // [ INICIO ]
    // ═════════════════════════════════════════════════════════════════════════

    private void Awake()
    {
        if (aplicarPresetAutomatico) AplicarPreset();
        rb = GetComponent<Rigidbody>();
        bombPlacer = GetComponent<BombPlacer>();
        playerHealth = GetComponent<PlayerHealth>();
        speedBase = speed;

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
        StartCoroutine(Iniciar());
    }

    private IEnumerator Iniciar()
    {
        alturaMovimiento = transform.position.y;
        Vector3 posInicial = Snap(rb.position);

        if (!EsCaminable(posInicial))
        {
            Vector3 posValida = BuscarCeldaCaminableCercana(posInicial, 5);
            if (posValida != Vector3.zero) posInicial = posValida;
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
    }

    private Vector3 BuscarCeldaCaminableCercana(Vector3 desde, int radioMax)
    {
        var cola = new Queue<Vector3>(32);
        var visitadas = new HashSet<Vector3>();
        cola.Enqueue(desde);
        visitadas.Add(desde);
        int explorados = 0;

        while (cola.Count > 0 && explorados++ < 100)
        {
            Vector3 actual = cola.Dequeue();
            if (EsCaminable(actual)) return actual;
            if (Vector3.Distance(desde, actual) > radioMax) continue;

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = actual + _dirs[i];
                if (visitadas.Contains(v)) continue;
                visitadas.Add(v);
                cola.Enqueue(v);
            }
        }
        return Vector3.zero;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ RASTREO DE BOMBAS Y AURORA ]
    // ═════════════════════════════════════════════════════════════════════════

    private void ActualizarRastreoBombas()
    {
        if (Time.time < proximaActualizacionCache) return;
        proximaActualizacionCache = Time.time + intervaloRefrescoCache;

        var bombasActuales = GameObject.FindGameObjectsWithTag("Bomb");
        _bufferLimpieza.Clear();
        float tNow = Time.time;

        for (int i = 0; i < bombasActuales.Length; i++)
        {
            var b = bombasActuales[i];
            if (b == null || !b.activeInHierarchy) continue;
            if (!bombasRastreadas.ContainsKey(b))
            {
                bombasRastreadas[b] = new BombaRastreada
                {
                    pos = Snap(b.transform.position),
                    tiempoPrimerAvistamiento = tNow,
                    objeto = b
                };
            }
        }

        foreach (var kv in bombasRastreadas)
        {
            bool encontrada = false;
            for (int i = 0; i < bombasActuales.Length; i++)
                if (bombasActuales[i] == kv.Key) { encontrada = true; break; }
            if (!encontrada || kv.Key == null) _bufferLimpieza.Add(kv.Key);
        }
        for (int i = 0; i < _bufferLimpieza.Count; i++)
            bombasRastreadas.Remove(_bufferLimpieza[i]);
    }

    // FIX: TiempoRestanteBomba incluye explosionDuration para que
    // PeligroInminente y AisladaPorBombas sigan activos durante la explosión.
    private float TiempoRestanteBomba(BombaRastreada b)
    {
        float fuse = bombPlacer != null
            ? bombPlacer.bombDelay + explosionDuration
            : 3.5f;
        return Mathf.Max(0f, fuse - (Time.time - b.tiempoPrimerAvistamiento));
    }

    private void ActualizarVelocidadAurora()
    {
        if (aurora == null) return;
        float dt = Time.time - auroraTiempoAnterior;
        if (dt < 0.08f) return;
        Vector3 posActual = aurora.position;
        auroraVelocidad = (posActual - auroraPosAnterior) / dt;
        auroraPosAnterior = posActual;
        auroraTiempoAnterior = Time.time;
    }

    private Vector3 PredecirAurora(float segundos)
    {
        if (aurora == null) return Vector3.zero;
        Vector3 actual = aurora.position;
        if (auroraVelocidad.sqrMagnitude < 0.5f) return Snap(actual);
        Vector3 predicha = actual + auroraVelocidad * segundos;
        if (!EsCaminable(Snap(predicha))) return Snap(actual);
        return Snap(predicha);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ BUCLE PRINCIPAL ]
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator BuclePrincipal()
    {
        while (true)
        {
            float espera = timeBetweenMoves + Random.Range(-timingJitter, timingJitter);
            yield return new WaitForSeconds(Mathf.Max(0.06f, espera));
            if (!iaActiva) yield break;

            ActualizarRastreoBombas();
            ActualizarVelocidadAurora();
            LimpiarCalor();

            // Leer radio del prefab de bomba
            if (bombPlacer != null && bombPlacer.bombPrefab != null)
            {
                Bomb bombScript = bombPlacer.bombPrefab.GetComponent<Bomb>();
                if (bombScript != null) _radioExplosion = bombScript.blastRadius;
            }
            else if (bombPlacer != null && bombPlacer.GetComponent<Bomb>() != null)
            {
                _radioExplosion = bombPlacer.GetComponent<Bomb>().blastRadius;
            }

            Vector3 yo = Snap(transform.position);

            // ── 0. Anti-atasco ────────────────────────────────────────────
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

            // ── Red de seguridad mínima ───────────────────────────────────
            if (ExplosionActivaEn(yo) || AisladaPorBombas(yo))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── PRIORIDAD 1: ATAQUE ───────────────────────────────────────
            bool ataqueRealizado = false;
            if (!EnModoDefensivo && !bombaPuesta
                && puedeColocarBombas && bombPlacer != null)
            {
                DecisionBomba decision = EvaluarDecisionBomba(yo);

                if (decision.debeColocar && Random.value < BombChanceEfectiva)
                {
                    List<Vector3> rutaEscape = BuscarRutaEscapeValida(yo);
                    if (rutaEscape != null && rutaEscape.Count > 0)
                    {
                        estado = EstadoIA.Bomba;
                        bombaPuesta = true;

                        // Registrar calor ANTES de poner la bomba
                        RegistrarCalor(yo, CalorDuracion);
                        bombPlacer.TryPlaceBomb();
                        proximaActualizacionCache = 0f;
                        ActualizarRastreoBombas();
                        yield return new WaitForSeconds(0.02f);

                        // Huir por la ruta calculada
                        yield return StartCoroutine(SeguirRutaEscape(rutaEscape));
                        bombaPuesta = false;

                        // ── FIX CRÍTICO: esperar zona limpia antes de reanudar ──
                        // Evita que la IA vuelva corriendo durante la explosión
                        float tEsperaMax = Time.time + explosionDuration + 0.3f;
                        while (Time.time < tEsperaMax)
                        {
                            Vector3 yoAhora = Snap(transform.position);
                            bool zonaLimpia = !ExplosionActivaEn(yoAhora);
                            if (zonaLimpia)
                            {
                                // Checar también celdas adyacentes
                                for (int di = 0; di < _dirs.Length; di++)
                                {
                                    if (ExplosionActivaEn(yoAhora + _dirs[di]))
                                    { zonaLimpia = false; break; }
                                }
                            }
                            if (zonaLimpia) break;
                            yield return new WaitForSeconds(0.05f);
                        }

                        ataqueRealizado = true;
                    }
                }
                else if (decision.debeAcorralar)
                {
                    estado = EstadoIA.Acorralar;
                    Vector3 sig = PrimerPaso(yo, decision.celdaBloqueo);
                    if (sig != Vector3.zero && CeldaSegura(sig))
                    {
                        yield return StartCoroutine(MoverATile(sig));
                        ataqueRealizado = true;
                    }
                }
            }
            if (ataqueRealizado) continue;

            // ── PRIORIDAD 2: HUIDA PREVENTIVA ─────────────────────────────
            if (HayPeligro(yo) || (huirPreventivamente && PeligroInminente(yo)))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── PRIORIDAD 3: PERSECUCIÓN ──────────────────────────────────
            if (aurora != null && (perseguirSiempre || nivelAgresividad >= 0.3f))
            {
                estado = EnModoDefensivo ? EstadoIA.Defensivo : EstadoIA.Perseguir;

                Vector3 auroraPredicha = usarPrediccionAurora
                    ? PredecirAurora(tiempoPrediccionAurora)
                    : Snap(aurora.position);

                Vector3 objetivo;
                if (EnModoDefensivo)
                    objetivo = ObjetivoDefensivo(yo, auroraPredicha);
                else
                {
                    float distAurora = Vector3.Distance(yo, auroraPredicha);
                    objetivo = distAurora > distanciaPersecucionIdeal + 1f
                        ? auroraPredicha
                        : ObjetivoPresion(yo, auroraPredicha);
                }

                Vector3 siguiente = PrimerPaso(yo, objetivo);
                if (siguiente == Vector3.zero)
                    siguiente = PrimerPaso(yo, auroraPredicha);

                if (siguiente != Vector3.zero && Random.value < probabilidadError)
                {
                    Vector3 alt = CeldaAlternativa(yo, siguiente);
                    if (alt != Vector3.zero) siguiente = alt;
                }
                else if (siguiente != Vector3.zero && Random.value < wanderChance)
                {
                    Vector3 alt = CeldaAlternativa(yo, siguiente);
                    if (alt != Vector3.zero) siguiente = alt;
                }

                if (siguiente != Vector3.zero && !ExplosionActivaEn(siguiente))
                {
                    yield return StartCoroutine(MoverATile(siguiente));
                    continue;
                }

                Vector3 acercamiento = MejorPasoHaciaAurora(yo, auroraPredicha);
                if (acercamiento != Vector3.zero && !ExplosionActivaEn(acercamiento))
                {
                    yield return StartCoroutine(MoverATile(acercamiento));
                    continue;
                }
            }

            // ── PRIORIDAD 4: DEAMBULAR ────────────────────────────────────
            Vector3 libre = CeldaLibreConMemoria(yo);
            if (libre != Vector3.zero && CeldaSegura(libre))
                yield return StartCoroutine(MoverATile(libre));
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ DECISIÓN DE BOMBA ]
    // ═════════════════════════════════════════════════════════════════════════

    private struct DecisionBomba
    {
        public bool debeColocar;
        public bool debeAcorralar;
        public Vector3 celdaBloqueo;
    }

    private DecisionBomba EvaluarDecisionBomba(Vector3 yo)
    {
        DecisionBomba d = new DecisionBomba();
        if (aurora == null) return d;

        Vector3 posA = Snap(aurora.position);
        Vector3 posAPredicha = usarPrediccionAurora
            ? PredecirAurora(bombPlacer != null ? bombPlacer.bombDelay * 0.6f : 1.5f)
            : posA;

        if (AuroraEnLinea(yo)) { d.debeColocar = true; return d; }
        if (usarPrediccionAurora && AuroraEnLineaDesde(yo, posAPredicha))
        { d.debeColocar = true; return d; }

        float dist = ManhattanDist(yo, posA);
        if (dist <= _radioExplosion + 1.5f) { d.debeColocar = true; return d; }
        if (nivelAgresividad >= 0.7f && dist <= 3.5f) { d.debeColocar = true; return d; }

        if (puedeRomperBloques)
        {
            if (DestructibleQueExpondriaAurora(yo)) { d.debeColocar = true; return d; }
            if (DestructibleHaciaAurora(yo)) { d.debeColocar = true; return d; }
        }

        if (puedeAcorralar)
        {
            int maxSalidas = maxSalidasAuroraParaAcorralar
                + (nivelAgresividad > 0.7f ? 1 : 0);
            float distMax = distanciaMaxAcorralar * Mathf.Lerp(0.6f, 1.4f, nivelAgresividad);
            int salidasAurora = ContarSalidas(posA);

            if (salidasAurora <= maxSalidas && dist <= distMax)
            {
                Vector3 bloqueo = EncontrarBloqueoOptimo(yo, posA);
                if (bloqueo != yo)
                {
                    d.debeAcorralar = true;
                    d.celdaBloqueo = bloqueo;
                    if (Vector3.Distance(yo, bloqueo) < 0.1f)
                    {
                        d.debeColocar = true;
                        d.debeAcorralar = false;
                    }
                }
            }
        }

        return d;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ VALIDACIÓN DE ESCAPE ]
    // ═════════════════════════════════════════════════════════════════════════

    private List<Vector3> BuscarRutaEscapeValida(Vector3 desde)
    {
        // FIX: fuseTime incluye explosionDuration para calcular el tiempo real de peligro
        float fuseTime = bombPlacer != null
            ? bombPlacer.bombDelay + explosionDuration
            : 3.5f;

        var rutaEstricta = BuscarRutaEscapeInterna(desde, fuseTime,
            DistanciaEscapeEfectiva, margenSeguridadEscape, umbralAbortoBomba);
        if (rutaEstricta != null) return rutaEstricta;

        return BuscarRutaEscapeInterna(desde, fuseTime, 1.5f, 0.25f, 0.3f);
    }

    private List<Vector3> BuscarRutaEscapeInterna(Vector3 desde, float fuseTime,
        float distMinReal, float margenSeg, float umbralAborto)
    {
        float tiempoMaxEscape = fuseTime - umbralAborto;
        if (tiempoMaxEscape <= 0) return null;

        var peligro = new HashSet<Vector3>(32);
        AgregarZonaBomba(peligro, desde);
        foreach (var kv in bombasRastreadas)
            AgregarZonaBomba(peligro, kv.Value.pos);

        var cola = new Queue<Vector3>(32);
        var padre = new Dictionary<Vector3, Vector3>(32);
        var distancia = new Dictionary<Vector3, int>(32);

        cola.Enqueue(desde);
        padre[desde] = desde;
        distancia[desde] = 0;

        Vector3 mejorDest = Vector3.zero;
        float mejorScore = float.MinValue;

        int explorados = 0;
        while (cola.Count > 0 && explorados++ < limiteBFS)
        {
            Vector3 actual = cola.Dequeue();
            int dist = distancia[actual];
            float tiempoNecesario = dist * timeBetweenMoves;

            bool fueraPeligro = !peligro.Contains(actual);
            bool lejosSuficiente = Vector3.Distance(desde, actual) >= distMinReal;
            bool aTiempo = tiempoNecesario + margenSeg <= tiempoMaxEscape;
            bool valida = actual != desde && fueraPeligro && lejosSuficiente && aTiempo;

            if (valida)
            {
                float score = ContarSalidas(actual) * 20f - dist * 4f + DistBomba(actual) * 3f;
                if (score > mejorScore) { mejorScore = score; mejorDest = actual; }
            }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = actual + _dirs[i];
                if (padre.ContainsKey(v)) continue;
                if (!EsCaminable(v) || HayPeligro(v)) continue;
                padre[v] = actual;
                distancia[v] = dist + 1;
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
    // [ DETECCIÓN DE PELIGRO ]
    // ═════════════════════════════════════════════════════════════════════════

    // Detecta explosión FÍSICA activa en escena (tag "Explosion")
    // Usar en rutas de escape — no incluye calor para no bloquear la huida propia
    private bool ExplosionFisicaEn(Vector3 celda)
    {
        Collider[] cols = Physics.OverlapSphere(celda, 0.6f);
        foreach (var c in cols)
            if (c.CompareTag("Explosion")) return true;
        return false;
    }

    // Detecta peligro completo: explosión física + calor registrado
    // Usar en navegación normal (persecución, deambular) para evitar
    // volver a zonas recién explotadas tras escapar de la propia bomba
    private bool ExplosionActivaEn(Vector3 celda)
    {
        if (ExplosionFisicaEn(celda)) return true;
        // Calor solo aplica si NO estamos escapando de nuestra propia bomba
        if (!bombaPuesta && CeldaEnCalor(celda)) return true;
        return false;
    }

    private bool HayPeligro(Vector3 celda)
    {
        if (ExplosionActivaEn(celda)) return true;
        foreach (var kv in bombasRastreadas)
            if (CeldaEnZonaBomba(celda, kv.Value.pos)) return true;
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
            if (Snap(c) == Snap(celda)) return true;
            if (EsDestructible(c)) return false;
        }
        return false;
    }

    private void AgregarZonaBomba(HashSet<Vector3> destino, Vector3 centro)
    {
        destino.Add(centro);
        for (int dirIdx = 0; dirIdx < _dirs.Length; dirIdx++)
        {
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = centro + _dirs[dirIdx] * i;
                if (EsSolidBlock(c)) break;
                destino.Add(c);
                if (EsDestructible(c)) break;
            }
        }
    }

    private bool AisladaPorBombas(Vector3 yo)
    {
        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 c = yo + _dirs[i];
            if (EsCaminable(c) && !HayPeligro(c) && !PeligroInminente(c))
                return false;
        }
        foreach (var kv in bombasRastreadas)
        {
            if (TiempoRestanteBomba(kv.Value) > 2.5f) continue;
            if (CeldaEnZonaBomba(yo, kv.Value.pos)) return true;
        }
        return false;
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

    // ═════════════════════════════════════════════════════════════════════════
    // [ HUIDA TÁCTICA ]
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
                if (EsCaminable(c) && !peligro.Contains(c)) { destino = c; break; }
            }
            if (destino == desde)
            {
                for (int i = 0; i < _dirs.Length; i++)
                {
                    Vector3 c = desde + _dirs[i];
                    if (EsCaminable(c) && !ExplosionActivaEn(c)) { destino = c; break; }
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
            {
                if (!peligro.Contains(ruta[i])) { corteMin = i + 1; break; }
            }
            int colchon = Mathf.RoundToInt(Mathf.Lerp(0f, 2f, intensidadEscape));
            int corte = Mathf.Min(ruta.Count, corteMin + colchon);
            if (corte < ruta.Count) ruta = ruta.GetRange(0, corte);
        }

        yield return StartCoroutine(SeguirRutaEscape(ruta));
    }

    private Vector3 CeldaMasSeguraTactica(Vector3 desde, HashSet<Vector3> peligro)
    {
        _bufferCola.Clear();
        _bufferVisitadas.Clear();
        _bufferCola.Enqueue(desde);
        _bufferVisitadas.Add(desde);

        Vector3 mejorCelda = desde;
        float mejorScore = float.MinValue;

        while (_bufferCola.Count > 0 && _bufferVisitadas.Count < limiteBFS)
        {
            Vector3 actual = _bufferCola.Dequeue();

            float score = 0f;
            if (!peligro.Contains(actual)) score += 300f;
            if (!CeldaEnCalor(actual)) score += 80f;
            score += ContarSalidas(actual) * 35f;
            score += DistBomba(actual) * Mathf.Lerp(2f, 12f, intensidadEscape);
            if (memoriaCeldas.Contains(actual)) score -= 12f;
            score += Random.Range(-5f, 5f);

            if (score > mejorScore) { mejorScore = score; mejorCelda = actual; }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = actual + _dirs[i];
                if (!_bufferVisitadas.Contains(v) && EsCaminable(v))
                { _bufferVisitadas.Add(v); _bufferCola.Enqueue(v); }
            }
        }
        return mejorCelda;
    }

    // SOLO detener si hay explosión física activa — el calor NO bloquea la huida
    // (el calor se registra antes de poner la bomba, entonces la ruta de escape
    //  ya está "caliente" y bloquearla congelaría a la IA junto a su bomba)
    private IEnumerator SeguirRutaEscape(List<Vector3> ruta)
    {
        if (ruta == null) yield break;
        for (int i = 0; i < ruta.Count; i++)
        {
            // Solo parar si hay una explosión física real en esa celda
            Collider[] cols = Physics.OverlapSphere(ruta[i], 0.6f);
            bool hayExplosionFisica = false;
            foreach (var c in cols)
                if (c.CompareTag("Explosion")) { hayExplosionFisica = true; break; }
            if (hayExplosionFisica) yield break;

            yield return StartCoroutine(MoverATile(ruta[i]));
            if (abortarMovimiento) { abortarMovimiento = false; yield break; }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ PERSECUCIÓN ]
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 ObjetivoPresion(Vector3 yo, Vector3 posAurora)
    {
        if (aurora == null) return yo;

        Vector3 mejor = posAurora;
        float mejorScore = float.MinValue;
        int radioBusqueda = _radioExplosion + 3
            + Mathf.RoundToInt(Mathf.Lerp(0f, 3f, nivelAgresividad));

        for (int dx = -radioBusqueda; dx <= radioBusqueda; dx++)
        {
            for (int dz = -radioBusqueda; dz <= radioBusqueda; dz++)
            {
                Vector3 c = new Vector3(posAurora.x + dx, alturaMovimiento, posAurora.z + dz);
                if (!EsCaminable(c) || HayPeligro(c) || CeldaEnCalor(c)) continue;

                float distAurora = Vector3.Distance(c, posAurora);
                float score = -distAurora * 100f;

                if (distAurora <= distanciaPersecucionIdeal) score += 150f;
                if (AuroraEnLineaDesde(c, posAurora)) score += 120f * MultiplicadorPresion;
                score -= Vector3.Distance(c, yo) * 2f;
                if (ContarSalidas(c) == 0) score -= 500f;
                else score += ContarSalidas(c) * 3f;

                foreach (var kv in bombasRastreadas)
                    if (CeldaEnZonaBomba(c, kv.Value.pos)) { score -= 200f; break; }

                if (score > mejorScore) { mejorScore = score; mejor = c; }
            }
        }
        return mejor;
    }

    private Vector3 MejorPasoHaciaAurora(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = Vector3.zero;
        float mejorScore = float.MinValue;
        float distActual = Vector3.Distance(yo, posAurora);

        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 c = yo + _dirs[i];
            if (!EsCaminable(c) || ExplosionActivaEn(c)) continue;
            float score = distActual - Vector3.Distance(c, posAurora);
            if (HayPeligro(c)) score -= 0.3f;
            if (score > mejorScore) { mejorScore = score; mejor = c; }
        }
        return mejor;
    }

    private Vector3 ObjetivoDefensivo(Vector3 yo, Vector3 posAurora)
    {
        if (aurora == null) return yo;
        Vector3 mejor = yo;
        float mejorScore = float.MinValue;

        _bufferCola.Clear();
        _bufferVisitadas.Clear();
        _bufferCola.Enqueue(yo);
        _bufferVisitadas.Add(yo);

        while (_bufferCola.Count > 0 && _bufferVisitadas.Count < 200)
        {
            Vector3 a = _bufferCola.Dequeue();
            float distAurora = Vector3.Distance(a, posAurora);

            if (!HayPeligro(a) && !CeldaEnCalor(a))
            {
                float score = -Mathf.Abs(distAurora - distanciaDefensiva) * 15f;
                if (distAurora >= distanciaDefensiva - 0.5f
                    && distAurora <= distanciaDefensiva + 1f) score += 50f;
                score += ContarSalidas(a) * 8f;
                score -= Vector3.Distance(yo, a) * 2f;
                if (score > mejorScore) { mejorScore = score; mejor = a; }
            }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = a + _dirs[i];
                if (!_bufferVisitadas.Contains(v) && EsCaminable(v))
                { _bufferVisitadas.Add(v); _bufferCola.Enqueue(v); }
            }
        }
        return mejor;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ BFS — PATHFINDING ]
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 PrimerPaso(Vector3 inicio, Vector3 meta)
    {
        var ruta = RutaBFS(inicio, meta);
        return ruta.Count > 0 ? ruta[0] : Vector3.zero;
    }

    private List<Vector3> RutaBFS(Vector3 inicio, Vector3 meta)
    {
        var result = new List<Vector3>(8);
        if (Snap(inicio) == Snap(meta)) return result;

        var cola = new Queue<Vector3>(64);
        var padre = new Dictionary<Vector3, Vector3>(64);
        cola.Enqueue(Snap(inicio));
        padre[Snap(inicio)] = Snap(inicio);

        bool ok = false;
        Vector3 snapMeta = Snap(meta);

        while (cola.Count > 0 && padre.Count < limiteBFS)
        {
            Vector3 c = cola.Dequeue();
            if (c == snapMeta) { ok = true; break; }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = c + _dirs[i];
                if (padre.ContainsKey(v)) continue;
                bool esMeta = v == snapMeta;
                bool segura = esMeta || (EsCaminable(v) && !HayPeligro(v));
                if (segura) { padre[v] = c; cola.Enqueue(v); }
            }
        }
        if (!ok) return result;

        Vector3 paso = snapMeta;
        Vector3 snapInicio = Snap(inicio);
        while (paso != snapInicio) { result.Add(paso); paso = padre[paso]; }
        result.Reverse();
        return result;
    }

    private List<Vector3> RutaBFSEscape(Vector3 inicio, Vector3 meta)
    {
        var result = new List<Vector3>(8);
        if (Snap(inicio) == Snap(meta)) return result;

        var cola = new Queue<Vector3>(64);
        var padre = new Dictionary<Vector3, Vector3>(64);
        cola.Enqueue(Snap(inicio));
        padre[Snap(inicio)] = Snap(inicio);

        bool ok = false;
        Vector3 snapMeta = Snap(meta);

        while (cola.Count > 0 && padre.Count < limiteBFS)
        {
            Vector3 c = cola.Dequeue();
            if (c == snapMeta) { ok = true; break; }

            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 v = c + _dirs[i];
                if (padre.ContainsKey(v)) continue;
                bool libre = v == snapMeta || (EsCaminable(v) && !HayPeligro(v));
                if (libre) { padre[v] = c; cola.Enqueue(v); }
            }
        }
        if (!ok) return result;

        Vector3 paso = snapMeta;
        Vector3 snapInicio = Snap(inicio);
        while (paso != snapInicio) { result.Add(paso); paso = padre[paso]; }
        result.Reverse();
        return result;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ ACORRALAMIENTO ]
    // ═════════════════════════════════════════════════════════════════════════

    private Vector3 EncontrarBloqueoOptimo(Vector3 yo, Vector3 posAurora)
    {
        Vector3 mejor = yo;
        float menorD = Mathf.Infinity;

        for (int dirIdx = 0; dirIdx < _dirs.Length; dirIdx++)
        {
            for (int i = 1; i <= _radioExplosion + 2; i++)
            {
                Vector3 c = posAurora + _dirs[dirIdx] * i;
                if (EsSolidBlock(c)) break;
                if (!EsCaminable(c)) continue;

                if (AuroraEnLineaDesde(c, posAurora))
                {
                    bool hayEscape = false;
                    for (int j = 0; j < _dirs.Length; j++)
                    {
                        Vector3 cc = c + _dirs[j];
                        if (EsCaminable(cc) && !CeldaEnZonaBomba(cc, c) && !CeldaEnCalor(cc))
                        { hayEscape = true; break; }
                    }
                    if (!hayEscape) continue;

                    float dist = Vector3.Distance(yo, c);
                    if (dist < menorD) { menorD = dist; mejor = c; }
                }
            }
        }
        return mejor;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ DETECCIÓN DE AURORA ]
    // ═════════════════════════════════════════════════════════════════════════

    private bool AuroraEnLinea(Vector3 yo)
    {
        if (aurora == null) return false;
        return AuroraEnLineaDesde(yo, Snap(aurora.position));
    }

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
        int guard = 0;
        while (Vector3.Distance(p, hasta) > 0.1f && guard++ < 20)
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
        for (int dirIdx = 0; dirIdx < _dirs.Length; dirIdx++)
        {
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = yo + _dirs[dirIdx] * i;
                if (EsSolidBlock(c)) break;
                if (!EsDestructible(c)) continue;
                if (posA == c + _dirs[dirIdx]) return true;
                break;
            }
        }
        return false;
    }

    private bool DestructibleHaciaAurora(Vector3 yo)
    {
        if (aurora == null) return false;
        Vector3 a = Snap(aurora.position);
        Vector3 toA = (a - yo).normalized;
        for (int i = 0; i < _dirs.Length; i++)
        {
            Vector3 v = yo + _dirs[i];
            if (!EsDestructible(v)) continue;
            if (Vector3.Dot(_dirs[i], toA) > 0.5f) return true;
        }
        return false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ ANÁLISIS / CALOR ]
    // ═════════════════════════════════════════════════════════════════════════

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

    private float ManhattanDist(Vector3 a, Vector3 b) =>
        Mathf.Abs(a.x - b.x) + Mathf.Abs(a.z - b.z);

    private void RegistrarCalor(Vector3 centro, float duracion = -1f)
    {
        if (duracion < 0f) duracion = CalorDuracion;
        float expira = Time.time + duracion;
        memoriaCalor[centro] = expira;
        for (int dirIdx = 0; dirIdx < _dirs.Length; dirIdx++)
        {
            for (int i = 1; i <= _radioExplosion; i++)
            {
                Vector3 c = centro + _dirs[dirIdx] * i;
                if (EsSolidBlock(c)) break;
                if (!memoriaCalor.TryGetValue(c, out float prev) || expira > prev)
                    memoriaCalor[c] = expira;
                if (EsDestructible(c)) break;
            }
        }
    }

    private bool CeldaEnCalor(Vector3 c) =>
        memoriaCalor.TryGetValue(c, out float t) && Time.time < t;

    private void LimpiarCalor()
    {
        if (memoriaCalor.Count == 0) return;
        _bufferLimpiezaCalor.Clear();
        float tNow = Time.time;
        foreach (var kv in memoriaCalor)
            if (tNow >= kv.Value) _bufferLimpiezaCalor.Add(kv.Key);
        for (int i = 0; i < _bufferLimpiezaCalor.Count; i++)
            memoriaCalor.Remove(_bufferLimpiezaCalor[i]);
    }

    private bool CeldaSegura(Vector3 c) =>
        !HayPeligro(c) && !PeligroInminente(c) && !CeldaEnCalor(c);

    // ═════════════════════════════════════════════════════════════════════════
    // [ VARIABILIDAD / DESATASCAR ]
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

    private Vector3 CeldaLibreConMemoria(Vector3 desde)
    {
        Vector3 mejorCelda = Vector3.zero;
        float mejorScore = float.MinValue;
        Vector3[] d = DirsAleatorio();

        for (int i = 0; i < d.Length; i++)
        {
            Vector3 c = desde + d[i];
            if (!EsCaminable(c) || !CeldaSegura(c)) continue;
            float score = 0f;
            if (memoriaCeldas.Contains(c)) score -= 30f;
            score += ContarSalidas(c) * 5f;
            score += Random.Range(-4f, 4f);
            if (score > mejorScore) { mejorScore = score; mejorCelda = c; }
        }
        return mejorCelda;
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
            if (EsCaminable(c))
            { yield return StartCoroutine(MoverATile(c)); yield break; }
        }
        yield return new WaitForSeconds(0.15f);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ MOVIMIENTO 3D ]
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator MoverATile(Vector3 destino)
    {
        destino = Snap(destino);

        if (!EsCaminable(destino))
        {
            rb.position = Snap(rb.position);
            yield break;
        }

        float tMax = (Vector3.Distance(rb.position, destino) / Mathf.Max(0.5f, speed)) + 0.4f;
        float t = 0f;
        const float UMBRAL = 0.05f;
        const float INTERVALO_CHEQUEO = 0.05f;
        float chequeo = 0f;

        while (Vector3.Distance(rb.position, destino) > UMBRAL)
        {
            t += Time.fixedDeltaTime;
            chequeo += Time.fixedDeltaTime;

            if (chequeo >= INTERVALO_CHEQUEO)
            {
                chequeo = 0f;
                ActualizarRastreoBombas();
                // Solo abortar si hay explosión física activa en el destino
                // NO usar calor aquí — bloquearía la ruta de escape propia
                Collider[] cols = Physics.OverlapSphere(destino, 0.6f);
                bool hayExplosionFisica = false;
                foreach (var c in cols)
                    if (c.CompareTag("Explosion")) { hayExplosionFisica = true; break; }
                if (hayExplosionFisica)
                {
                    abortarMovimiento = true;
                    rb.position = Snap(rb.position);
                    yield break;
                }
            }

            if (t >= tMax) { rb.position = Snap(rb.position); yield break; }

            Vector3 dir = (destino - rb.position).normalized;
            Vector3 dirHorizontal = new Vector3(dir.x, 0f, dir.z);

            // Rotar según la dirección de movimiento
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
                    float yAngulo = dirHorizontal.z > 0 ? 180f : 0f;
                    transform.rotation = Quaternion.Euler(-60f, yAngulo, 180f);
                }
            }
            Vector3 nuevaPos = rb.position + new Vector3(dir.x, 0f, dir.z) * speed * Time.fixedDeltaTime;
            nuevaPos.y = alturaMovimiento;
            rb.MovePosition(nuevaPos);
            yield return new WaitForFixedUpdate();

            Vector3 posActual = Snap(rb.position);
            if (!EsCaminable(posActual))
            {
                Vector3 rescate = BuscarCeldaCaminableCercana(posActual, 3);
                if (rescate != Vector3.zero)
                    rb.position = new Vector3(rescate.x, alturaMovimiento, rescate.z);
                yield break;
            }
        }

        RegistrarMemoria(destino);
        Vector3 posSnap = destino;
        posSnap.y = alturaMovimiento;
        rb.position = posSnap;
    }

    private void RegistrarMemoria(Vector3 celda)
    {
        memoriaCeldas.Enqueue(celda);
        if (memoriaCeldas.Count > MEMORIA_SIZE) memoriaCeldas.Dequeue();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ DAÑO Y MODO DEFENSIVO ]
    // ═════════════════════════════════════════════════════════════════════════

    public void NotificarDano()
    {
        tiempoFinModoDefensivo = Time.time + modoDefensivoTrasDano;
        bombaPuesta = false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ POWERUP VELOCIDAD ]
    // ═════════════════════════════════════════════════════════════════════════

    public void AddSpeed()
    {
        speed = Mathf.Min(speed + 1f, 10f);
    }

    public void ResetSpeed()
    {
        speed = speedBase;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ UTILIDADES 3D ]
    // ═════════════════════════════════════════════════════════════════════════

    private static readonly Vector3[] _dirs = {
        Vector3.forward, Vector3.back, Vector3.left, Vector3.right
    };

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

    private bool EsCaminable(Vector3 pos)
    {
        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        Ray ray = new Ray(origen, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 10f);

        bool tieneSuelo = false;
        foreach (var hit in hits)
        {
            string tag = hit.collider.tag;
            if (tag == "SolidBlock" || tag == "DestructibleBlock") return false;
            if (tag == "Floor") tieneSuelo = true;
        }
        return tieneSuelo;
    }

    private bool EsSolidBlock(Vector3 pos)
    {
        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        Ray ray = new Ray(origen, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 10f);
        foreach (var hit in hits)
            if (hit.collider.CompareTag("SolidBlock")) return true;
        return false;
    }

    private bool EsDestructible(Vector3 pos)
    {
        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        Ray ray = new Ray(origen, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 10f);
        foreach (var hit in hits)
            if (hit.collider.CompareTag("DestructibleBlock")) return true;
        return false;
    }
}