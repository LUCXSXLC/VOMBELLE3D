using UnityEngine;

public class MusicaFondo : MonoBehaviour
{
    public AudioClip musica;
    [Range(0f, 1f)] public float volumen = 1f;

    private AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = musica;
        source.loop = true;
        source.volume = volumen;
        source.spatialBlend = 0f; // 2D, se escucha sin importar posición
        source.playOnAwake = false;
    }

    void Start()
    {
        source.Play();
        Debug.Log("Musica iniciada: " + source.isPlaying);
    }
}