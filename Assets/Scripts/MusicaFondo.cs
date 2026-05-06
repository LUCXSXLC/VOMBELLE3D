using UnityEngine;
using System.Collections;

public class MusicaFondo : MonoBehaviour
{
    public AudioClip musica;
    [Range(0f, 1f)] public float volumen = 1f;
    public float tiempoInicio = 0f;
    public float tiempoFin = 0f;

    private AudioSource source;
    private bool usaRangoPersonalizado => tiempoFin > 0f && tiempoFin > tiempoInicio;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = musica;
        source.volume = volumen;
        source.spatialBlend = 0f;
        source.playOnAwake = false;

        // Si no hay rango personalizado, dejamos que Unity haga el loop nativamente
        source.loop = !usaRangoPersonalizado;
    }

    void Start()
    {
        source.time = tiempoInicio;
        source.Play();
    }

    void Update()
    {
        // Solo necesitamos gestionar el loop manualmente si hay rango personalizado
        if (!usaRangoPersonalizado) return;
        if (!source.isPlaying) return;

        if (source.time >= tiempoFin)
        {
            source.time = tiempoInicio;
            // No llamamos Play() de nuevo, solo reposicionamos — evita el glitch de audio
        }
    }

    public void Pausar()   => source.Pause();
    public void Reanudar() => source.UnPause();
    public void Detener()  => source.Stop();

    public void DetenerConFade(float duracion = 0.8f)
    {
        StartCoroutine(FadeOutYDetener(duracion));
    }

    IEnumerator FadeOutYDetener(float duracion)
    {
        float volumenOriginal = source.volume;
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(volumenOriginal, 0f, t / duracion);
            yield return null;
        }

        source.Stop();
        source.volume = volumenOriginal;
    }
}