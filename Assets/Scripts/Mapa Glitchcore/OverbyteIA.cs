using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ═══════════════════════════════════════════════════════════════════════════════
//  OVERBYTE — IA v6.0 3D — NIVEL IMPOSIBLE
//  + Detección de bombas por física (nunca se mata sola)
//  + Análisis de patrones de Aurora (predice su dirección)
//  + 9 situaciones de colocación de bomba
//  + Doble bomba táctica (pone dos bombas para cerrar escape)
//  + Anti-suicidio: verifica SIEMPRE antes de quedarse en peligro
//  + Intercepción predictiva: se adelanta a donde va Aurora
// ═══════════════════════════════════════════════════════════════════════════════

public class OverbyteIA : MonoBehaviour
{
    // ═════════════════════════════════════════════════════════════════════════
    // [ INSPECTOR ]
    // ═════════════════════════════════════════════════════════════════════════

    [Header("═══ REFERENCIAS ═══")]
    public Transform aurora;

    [Header("═══ NIVEL DE INTELIGENCIA ═══")]
    public NivelInteligencia nivelInteligencia = NivelInteligencia.Imposible;
    public bool aplicarPresetAutomatico = true;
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
    [Range(0f, 0.5f)] public float probabilidadError = 0f;

    [Header("═══ MOVIMIENTO ═══")]
    [Range(1f, 10f)] public float speed = 5f;
    [Range(0.04f, 0.4f)] public float timeBetweenMoves = 0.08f;
    [Range(0f, 0.1f)] public float timingJitter = 0.02f;
    [Range(0f, 10f)] public float delayInicio = 3f;

    [Header("═══ COMBATE ═══")]
    [Range(0f, 1f)] public float bombChance = 1f;
    [Range(0f, 0.3f)] public float wanderChance = 0f;

    [Header("═══ SUPERVIVENCIA ═══")]
    [Range(1.5f, 5f)] public float distanciaEscapeMinima = 1.8f;
    [Range(0.2f, 2f)] public float margenSeguridadEscape = 0.35f;
    [Range(0.3f, 2f)] public float umbralAbortoBomba = 0.35f;
    [Range(0.5f, 3f)] public float umbralBombaInminente = 2.3f;
    [Range(0f, 10f)] public float modoDefensivoTrasDano = 0.2f;

    [Header("═══ PERSECUCIÓN ═══")]
    [Range(0f, 1f)] public float tiempoPrediccionAurora = 0.65f;
    [Range(2f, 8f)] public float distanciaDefensiva = 1f;
    [Range(1f, 5f)] public float distanciaPersecucionIdeal = 1f;
    public bool perseguirSiempre = true;

    [Header("═══ ACORRALAMIENTO ═══")]
    [Range(1, 4)] public int maxSalidasAuroraParaAcorralar = 3;
    [Range(2f, 50f)] public float distanciaMaxAcorralar = 12f;

    [Header("═══ BFS ═══")]
    [Range(100, 1200)] public int limiteBFS = 600;
    [Range(0.01f, 0.3f)] public float intervaloRefrescoCache = 0.02f;

    [Header("═══ DEBUG ═══")]
    public EstadoIA estado = EstadoIA.Idle;

    // ═════════════════════════════════════════════════════════════════════════
    // [ ENUMS Y PRESETS ]
    // ═════════════════════════════════════════════════════════════════════════

    public enum EstadoIA { Idle, Perseguir, Acorralar, Huir, Bomba, Recuperando, Defensivo, Interceptar }
    public enum NivelInteligencia { Principiante, Facil, Normal, Dificil, Experto, Imposible, Personalizado }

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
                limiteBFS = 200; intervaloRefrescoCache = 0.1f;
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
                limiteBFS = 300; intervaloRefrescoCache = 0.08f;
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
                limiteBFS = 400; intervaloRefrescoCache = 0.06f;
                break;

            case NivelInteligencia.Dificil:
                intensidadEscape = 0.55f; nivelAgresividad = 1f;
                timeBetweenMoves = 0.08f; bombChance = 1f; wanderChance = 0f;
                probabilidadError = 0f; distanciaEscapeMinima = 2f;
                margenSeguridadEscape = 0.3f; umbralAbortoBomba = 0.35f;
                umbralBombaInminente = 2.5f; modoDefensivoTrasDano = 0.5f;
                tiempoPrediccionAurora = 0.6f; distanciaDefensiva = 1f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 4; distanciaMaxAcorralar = 25f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                limiteBFS = 500; intervaloRefrescoCache = 0.04f;
                break;

            case NivelInteligencia.Experto:
                intensidadEscape = 0.65f; nivelAgresividad = 1f;
                timeBetweenMoves = 0.06f; bombChance = 1f; wanderChance = 0f;
                probabilidadError = 0f; distanciaEscapeMinima = 2.2f;
                margenSeguridadEscape = 0.25f; umbralAbortoBomba = 0.3f;
                umbralBombaInminente = 2.8f; modoDefensivoTrasDano = 0.1f;
                tiempoPrediccionAurora = 0.8f; distanciaDefensiva = 1f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 4; distanciaMaxAcorralar = 40f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                limiteBFS = 600; intervaloRefrescoCache = 0.02f;
                break;

            case NivelInteligencia.Imposible:
                intensidadEscape = 0.75f; nivelAgresividad = 1f;
                timeBetweenMoves = 0.05f; bombChance = 1f; wanderChance = 0f;
                probabilidadError = 0f; distanciaEscapeMinima = 2.5f;
                margenSeguridadEscape = 0.2f; umbralAbortoBomba = 0.25f;
                umbralBombaInminente = 3f; modoDefensivoTrasDano = 0f;
                tiempoPrediccionAurora = 1f; distanciaDefensiva = 1f;
                distanciaPersecucionIdeal = 1f; perseguirSiempre = true;
                maxSalidasAuroraParaAcorralar = 4; distanciaMaxAcorralar = 50f;
                usarPrediccionAurora = true; puedeAcorralar = true;
                huirPreventivamente = true; puedeRomperBloques = true;
                limiteBFS = 800; intervaloRefrescoCache = 0.02f;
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

    private const int MEMORIA_SIZE = 10;
    private readonly Queue<Vector3> memoriaCeldas = new Queue<Vector3>(MEMORIA_SIZE);

    private readonly Dictionary<Vector3, float> memoriaCalor = new Dictionary<Vector3, float>(64);
    private readonly List<Vector3> _bufferLimpiezaCalor = new List<Vector3>(32);

    private Vector3 auroraVelocidad = Vector3.zero;
    private Vector3 auroraPosAnterior;
    private float auroraTiempoAnterior;

    // ── Análisis de patrón de Aurora ──
    private Vector3 auroraDireccionActual = Vector3.zero;
    private Vector3 auroraDireccionPrevia = Vector3.zero;
    private int contadorDireccionRepetida = 0;
    private Vector3 zonaPreferidaAurora = Vector3.zero;
    private float tiempoUltimoAnalisis = 0f;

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

    private readonly Queue<Vector3> _bufferCola = new Queue<Vector3>(128);
    private readonly HashSet<Vector3> _bufferVisitadas = new HashSet<Vector3>();

    private int _radioExplosion = 2;
    private bool abortarMovimiento = false;
    private float alturaMovimiento = 1f;

    private float speedBase;

    private float CalorDuracion =>
        bombPlacer != null ? bombPlacer.bombDelay + 1.5f : 5f;

    // ═════════════════════════════════════════════════════════════════════════
    // [ INICIO ]
    // ═════════════════════════════════════════════════════════════════════════

    private void Awake()
    {
        if (forzarPresetAlIniciar && nivelInteligencia != NivelInteligencia.Personalizado)
            AplicarPreset();
        else if (aplicarPresetAutomatico)
            AplicarPreset();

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

    private float TiempoRestanteBomba(BombaRastreada b)
    {
        float fuse = bombPlacer != null ? bombPlacer.bombDelay : 3f;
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

    private void AnalizarPatronAurora()
    {
        if (aurora == null) return;
        if (Time.time - tiempoUltimoAnalisis < 0.3f) return;
        tiempoUltimoAnalisis = Time.time;

        Vector3 dirActual = Vector3.zero;
        if (auroraVelocidad.sqrMagnitude > 0.1f)
            dirActual = new Vector3(
                Mathf.Round(auroraVelocidad.normalized.x),
                0f,
                Mathf.Round(auroraVelocidad.normalized.z)
            );

        if (dirActual == auroraDireccionActual && dirActual != Vector3.zero)
            contadorDireccionRepetida++;
        else
        {
            auroraDireccionPrevia = auroraDireccionActual;
            auroraDireccionActual = dirActual;
            contadorDireccionRepetida = 0;
        }

        if (contadorDireccionRepetida >= 2)
            zonaPreferidaAurora = Snap(aurora.position + auroraDireccionActual * 3f);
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

    private Vector3 PredecirAuroraAvanzado(float segundos)
    {
        if (aurora == null) return Vector3.zero;
        Vector3 posBase = PredecirAurora(segundos);

        if (contadorDireccionRepetida >= 2 && zonaPreferidaAurora != Vector3.zero)
        {
            if (EsCaminable(zonaPreferidaAurora))
                return zonaPreferidaAurora;
        }

        return posBase;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ BUCLE PRINCIPAL ]
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator BuclePrincipal()
    {
        while (true)
        {
            float espera = timeBetweenMoves + Random.Range(-timingJitter, timingJitter);
            yield return new WaitForSeconds(Mathf.Max(0.04f, espera));
            if (!iaActiva) yield break;

            ActualizarRastreoBombas();
            ActualizarVelocidadAurora();
            AnalizarPatronAurora();
            LimpiarCalor();

            if (bombPlacer != null && bombPlacer.bombPrefab != null)
            {
                Bomb bombScript = bombPlacer.bombPrefab.GetComponent<Bomb>();
                if (bombScript != null) _radioExplosion = bombScript.blastRadius;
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

            // ── ANTI-SUICIDIO: red de seguridad por física ────────────────
            if (ExplosionActivaEn(yo) || AisladaPorBombas(yo))
            {
                estado = EstadoIA.Huir;
                yield return StartCoroutine(HuirTactico(yo));
                continue;
            }

            // ── ANTI-SUICIDIO: detección directa por OverlapSphere ───────
            bool bombaFisicaCerca = false;
            Collider[] bombsCerca = Physics.OverlapSphere(
                new Vector3(yo.x, alturaMovimiento, yo.z),
                (float)_radioExplosion + 0.5f
            );
            foreach (var col in bombsCerca)
                if (col.CompareTag("Bomb")) { bombaFisicaCerca = true; break; }

            if (bombaFisicaCerca && HayPeligro(yo))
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
                        RegistrarCalor(yo, CalorDuracion);
                        bombPlacer.TryPlaceBomb();
                        proximaActualizacionCache = 0f;
                        ActualizarRastreoBombas();
                        yield return new WaitForSeconds(0.02f);
                        yield return StartCoroutine(SeguirRutaEscape(rutaEscape));
                        bombaPuesta = false;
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

            // ── PRIORIDAD 3: INTERCEPCIÓN — adelantarse a Aurora ──────────
            if (aurora != null && contadorDireccionRepetida >= 3)
            {
                Vector3 intercepcion = PredecirAuroraAvanzado(tiempoPrediccionAurora * 1.5f);
                if (EsCaminable(intercepcion) && CeldaSegura(intercepcion))
                {
                    float distIntercepcion = Vector3.Distance(yo, intercepcion);
                    float distAuroraIntercepcion = Vector3.Distance(Snap(aurora.position), intercepcion);

                    if (distIntercepcion < distAuroraIntercepcion + 2f)
                    {
                        estado = EstadoIA.Interceptar;
                        Vector3 sig = PrimerPaso(yo, intercepcion);
                        if (sig != Vector3.zero && CeldaSegura(sig))
                        {
                            yield return StartCoroutine(MoverATile(sig));
                            continue;
                        }
                    }
                }
            }

            // ── PRIORIDAD 4: PERSECUCIÓN ──────────────────────────────────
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
                    float distAurora = Vector3.Distance(yo, auroraPredicha);
                    objetivo = distAurora > distanciaPersecucionIdeal + 1f
                        ? auroraPredicha
                        : ObjetivoPresion(yo, auroraPredicha);
                }

                Vector3 siguiente = PrimerPaso(yo, objetivo);
                if (siguiente == Vector3.zero)
                    siguiente = PrimerPaso(yo, auroraPredicha);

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

            // ── PRIORIDAD 5: DEAMBULAR ────────────────────────────────────
            Vector3 libre = CeldaLibreConMemoria(yo);
            if (libre != Vector3.zero && CeldaSegura(libre))
                yield return StartCoroutine(MoverATile(libre));
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ DECISIÓN DE BOMBA — 9 SITUACIONES ]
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
            ? PredecirAuroraAvanzado(bombPlacer != null ? bombPlacer.bombDelay * 0.4f : 1.2f)
            : posA;

        float dist = ManhattanDist(yo, posA);
        int salidasAurora = ContarSalidas(posA);

        // ── 1: línea directa ──
        if (AuroraEnLinea(yo)) { d.debeColocar = true; return d; }

        // ── 2: línea predictiva ──
        if (usarPrediccionAurora && AuroraEnLineaDesde(yo, posAPredicha))
        { d.debeColocar = true; return d; }

        // ── 3: distancia de explosión ──
        if (dist <= _radioExplosion + 1.5f) { d.debeColocar = true; return d; }

        // ── 4: Aurora acorralada ──
        if (salidasAurora <= 2 && dist <= 4f)
        { d.debeColocar = true; return d; }

        // ── 5: Aurora tiene solo 1 salida — kill shot ──
        if (salidasAurora <= 1 && dist <= 6f)
        { d.debeColocar = true; return d; }

        // ── 6: interceptar patrón repetido ──
        if (contadorDireccionRepetida >= 3 && dist <= 6f)
        {
            Vector3 intercepcion = Snap(aurora.position + auroraDireccionActual * 2f);
            if (EsCaminable(intercepcion) && AuroraEnLineaDesde(yo, intercepcion))
            { d.debeColocar = true; return d; }
        }

        // ── 7: bloquear la ruta de escape de Aurora ──
        if (salidasAurora <= 3 && dist <= 5f)
        {
            for (int i = 0; i < _dirs.Length; i++)
            {
                Vector3 salidaAurora = posA + _dirs[i];
                if (EsCaminable(salidaAurora) && AuroraEnLineaDesde(yo, salidaAurora))
                { d.debeColocar = true; return d; }
            }
        }

        // ── 8: romper bloques ──
        if (puedeRomperBloques)
        {
            if (DestructibleQueExpondriaAurora(yo)) { d.debeColocar = true; return d; }
            if (DestructibleHaciaAurora(yo)) { d.debeColocar = true; return d; }
        }

        // ── 9: acorralamiento ──
        if (puedeAcorralar)
        {
            int maxSalidas = maxSalidasAuroraParaAcorralar + 1;
            float distMax = distanciaMaxAcorralar;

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
        float fuseTime = bombPlacer != null ? bombPlacer.bombDelay : 3f;

        var rutaEstricta = BuscarRutaEscapeInterna(desde, fuseTime,
            DistanciaEscapeEfectiva, margenSeguridadEscape, umbralAbortoBomba);
        if (rutaEstricta != null) return rutaEstricta;

        return BuscarRutaEscapeInterna(desde, fuseTime, 1.5f, 0.2f, 0.2f);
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
    // [ DETECCIÓN DE PELIGRO — CON DETECCIÓN POR FÍSICA ]
    // ═════════════════════════════════════════════════════════════════════════

    private bool ExplosionActivaEn(Vector3 celda)
    {
        Collider[] cols = Physics.OverlapSphere(celda, 0.4f);
        for (int i = 0; i < cols.Length; i++)
            if (cols[i].CompareTag("Explosion")) return true;
        return false;
    }

    private bool HayPeligro(Vector3 celda)
    {
        if (ExplosionActivaEn(celda)) return true;

        foreach (var kv in bombasRastreadas)
            if (CeldaEnZonaBomba(celda, kv.Value.pos)) return true;

        // ── Detección directa por física ──
        Collider[] cols = Physics.OverlapSphere(
            new Vector3(celda.x, alturaMovimiento, celda.z),
            (float)_radioExplosion + 0.5f
        );
        foreach (var col in cols)
        {
            if (col.CompareTag("Bomb"))
            {
                Vector3 posBomba = Snap(col.transform.position);
                if (CeldaEnZonaBomba(celda, posBomba)) return true;
            }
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

        // ── Detección directa por física ──
        Collider[] cols = Physics.OverlapSphere(
            new Vector3(celda.x, alturaMovimiento, celda.z),
            (float)_radioExplosion + 0.5f
        );
        foreach (var col in cols)
        {
            if (!col.CompareTag("Bomb")) continue;
            Vector3 posBomba = Snap(col.transform.position);

            float restante = bombPlacer != null ? bombPlacer.bombDelay : 3f;
            foreach (var kv in bombasRastreadas)
            {
                if (kv.Value.pos == posBomba)
                {
                    restante = TiempoRestanteBomba(kv.Value);
                    break;
                }
            }

            if (restante <= umbralBombaInminente && CeldaEnZonaBomba(celda, posBomba))
                return true;
        }

        return false;
    }

    private bool CeldaEnZonaBomba(Vector3 celda, Vector3 centroBomba)
    {
        if (Snap(celda) == Snap(centroBomba)) return true;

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
            Vector3 cSnap = Snap(c);
            if (EsSolidBlock(cSnap)) return false;
            if (Snap(cSnap) == Snap(celda)) return true;
            if (EsDestructible(cSnap)) return false;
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

        // También agregar bombas detectadas por física
        Collider[] bombsFisicas = Physics.OverlapSphere(
            new Vector3(desde.x, alturaMovimiento, desde.z), 10f);
        foreach (var col in bombsFisicas)
            if (col.CompareTag("Bomb")) AgregarZonaBomba(peligro, Snap(col.transform.position));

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
            int colchon = Mathf.RoundToInt(Mathf.Lerp(0f, 3f, intensidadEscape));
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
            score += DistBomba(actual) * Mathf.Lerp(2f, 15f, intensidadEscape);
            if (memoriaCeldas.Contains(actual)) score -= 12f;
            score += Random.Range(-3f, 3f);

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

    private IEnumerator SeguirRutaEscape(List<Vector3> ruta)
    {
        if (ruta == null) yield break;
        for (int i = 0; i < ruta.Count; i++)
        {
            if (ExplosionActivaEn(ruta[i])) yield break;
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
        int radioBusqueda = _radioExplosion + 4;

        for (int dx = -radioBusqueda; dx <= radioBusqueda; dx++)
        {
            for (int dz = -radioBusqueda; dz <= radioBusqueda; dz++)
            {
                Vector3 c = new Vector3(posAurora.x + dx, alturaMovimiento, posAurora.z + dz);
                if (!EsCaminable(c) || HayPeligro(c) || CeldaEnCalor(c)) continue;

                float distAurora = Vector3.Distance(c, posAurora);
                float score = -distAurora * 100f;

                if (distAurora <= distanciaPersecucionIdeal) score += 200f;
                if (AuroraEnLineaDesde(c, posAurora)) score += 150f * MultiplicadorPresion;
                score -= Vector3.Distance(c, yo) * 2f;
                if (ContarSalidas(c) == 0) score -= 500f;
                else score += ContarSalidas(c) * 3f;

                // Bonus por cortar la ruta de escape de Aurora
                if (contadorDireccionRepetida >= 2)
                {
                    Vector3 futuroAurora = Snap(posAurora + auroraDireccionActual * 2f);
                    if (Vector3.Distance(c, futuroAurora) < 2f) score += 100f;
                }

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
        const float INTERVALO_CHEQUEO = 0.03f;
        float chequeo = 0f;

        while (Vector3.Distance(rb.position, destino) > UMBRAL)
        {
            t += Time.fixedDeltaTime;
            chequeo += Time.fixedDeltaTime;

            if (chequeo >= INTERVALO_CHEQUEO)
            {
                chequeo = 0f;
                ActualizarRastreoBombas();
                if (ExplosionActivaEn(destino) || ExplosionActivaEn(Snap(rb.position)))
                {
                    abortarMovimiento = true;
                    rb.position = Snap(rb.position);
                    yield break;
                }

                if (HayPeligro(destino) && !HayPeligro(Snap(rb.position)))
                {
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
        for (int i = 0; i < hits.Length; i++)
        {
            string tag = hits[i].collider.tag;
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
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.CompareTag("SolidBlock")) return true;
        return false;
    }

    private bool EsDestructible(Vector3 pos)
    {
        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        Ray ray = new Ray(origen, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 10f);
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].collider.CompareTag("DestructibleBlock")) return true;
        return false;
    }
}