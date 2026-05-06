using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class WinnerPanel : MonoBehaviour
{
    [Header("═══ UI ═══")]
    public TextMeshProUGUI tituloText;
    public TextMeshProUGUI subtituloText;
    public Button btnJugarDeNuevo;
    public Button btnElegirMundo;

    [Header("═══ ESCENAS ═══")]
    public string escenaSeleccionMundo = "Seleccion Mundo";

    [Header("═══ ANIMACIÓN ═══")]
    public float duracionFadeIn = 0.6f;

    [Header("═══ MÚSICA DE RESULTADO ═══")]
    [Range(0f, 1f)] public float volumenResultado = 1f;
    public float fadeMusicaFondo = 0.8f;

    [Header("── Victoria ──")]
    public AudioClip musicaVictoria;
    public float victoriaInicio = 0f;
    public float victoriaFin    = 0f;   // 0 = hasta el final del clip

    [Header("── Derrota ──")]
    public AudioClip musicaDerrota;
    public float derrotaInicio = 0f;
    public float derrotaFin    = 0f;

    [Header("── Empate ──")]
    public AudioClip musicaEmpate;
    public float empateInicio = 0f;
    public float empateFin    = 0f;

    [Header("── Tiempo Acabado ──")]
    public AudioClip musicaTiempoAcabado;
    public float tiempoInicio = 0f;
    public float tiempoFin    = 0f;

    // Estructura interna para agrupar clip + rango
    private struct ClipInfo
    {
        public AudioClip clip;
        public float inicio;
        public float fin;
    }

    private AudioSource sourceResultado;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);

        sourceResultado = gameObject.AddComponent<AudioSource>();
        sourceResultado.loop         = false;
        sourceResultado.spatialBlend = 0f;
        sourceResultado.playOnAwake  = false;
        sourceResultado.volume       = volumenResultado;
    }

    public void Mostrar(string titulo, string subtitulo = "", string tipoResultado = "")
    {
        gameObject.SetActive(true);
        tituloText.text    = titulo;
        subtituloText.text = subtitulo;

        GameObject btnMenu = GameObject.Find("BtnMenu");
        if (btnMenu != null) btnMenu.SetActive(false);

        if (titulo.Contains("VICTORIA"))
        {
            tituloText.color        = new Color32(0, 229, 255, 255);
            tituloText.outlineColor = new Color32(58, 134, 255, 255);
        }
        else if (titulo.Contains("DERROTA"))
        {
            tituloText.color        = new Color32(255, 77, 141, 255);
            tituloText.outlineColor = new Color32(90, 42, 131, 255);
        }
        else
        {
            tituloText.color        = new Color32(157, 78, 221, 255);
            tituloText.outlineColor = new Color32(90, 42, 131, 255);
        }

        btnJugarDeNuevo.onClick.RemoveAllListeners();
        btnElegirMundo.onClick.RemoveAllListeners();
        btnJugarDeNuevo.onClick.AddListener(JugarDeNuevo);
        btnElegirMundo.onClick.AddListener(ElegirMundo);

        canvasGroup.alpha = 1f;

        StartCoroutine(CambiarMusica(ResolverClipInfo(titulo, tipoResultado)));
    }

    ClipInfo ResolverClipInfo(string titulo, string tipo)
    {
        if (!string.IsNullOrEmpty(tipo))
        {
            return tipo.ToLower() switch
            {
                "victoria" => new ClipInfo { clip = musicaVictoria,      inicio = victoriaInicio, fin = victoriaFin },
                "derrota"  => new ClipInfo { clip = musicaDerrota,       inicio = derrotaInicio,  fin = derrotaFin  },
                "empate"   => new ClipInfo { clip = musicaEmpate,        inicio = empateInicio,   fin = empateFin   },
                "tiempo"   => new ClipInfo { clip = musicaTiempoAcabado, inicio = tiempoInicio,   fin = tiempoFin   },
                _          => default
            };
        }

        if (titulo.Contains("VICTORIA"))    return new ClipInfo { clip = musicaVictoria,      inicio = victoriaInicio, fin = victoriaFin };
        if (titulo.Contains("DERROTA"))     return new ClipInfo { clip = musicaDerrota,       inicio = derrotaInicio,  fin = derrotaFin  };
        if (titulo.Contains("EMPATE"))      return new ClipInfo { clip = musicaEmpate,        inicio = empateInicio,   fin = empateFin   };
        if (titulo.Contains("TIEMPO"))      return new ClipInfo { clip = musicaTiempoAcabado, inicio = tiempoInicio,   fin = tiempoFin   };

        return default;
    }

    IEnumerator CambiarMusica(ClipInfo info)
    {
        // 1. Fade-out de la música de fondo
        MusicaFondo musicaFondo = FindObjectOfType<MusicaFondo>();
        if (musicaFondo != null)
            musicaFondo.DetenerConFade(fadeMusicaFondo);

        yield return new WaitForSecondsRealtime(fadeMusicaFondo);

        if (info.clip == null) yield break;

        // 2. Calcula el fin real (0 significa "hasta el final del clip")
        float finReal = (info.fin > 0f) ? info.fin : info.clip.length;

        // Protección: inicio no puede superar el fin ni la duración del clip
        float inicioReal = Mathf.Clamp(info.inicio, 0f, finReal - 0.01f);

        // 3. Reproduce desde el segundo indicado
        sourceResultado.clip = info.clip;
        sourceResultado.time = inicioReal;
        sourceResultado.Play();

        // 4. Detiene en el segundo indicado
        float duracion = finReal - inicioReal;
        yield return new WaitForSecondsRealtime(duracion);

        sourceResultado.Stop();
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < duracionFadeIn)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / duracionFadeIn);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    void JugarDeNuevo()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ElegirMundo()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaSeleccionMundo);
    }
}