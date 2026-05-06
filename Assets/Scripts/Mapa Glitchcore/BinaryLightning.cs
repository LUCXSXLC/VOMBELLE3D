using UnityEngine;
using TMPro;   // ► NUEVO: necesario para TextMeshPro
using System.Collections;

// ═══════════════════════════════════════════════════════════════════════════════
//  BINARY LIGHTNING — Rayo de números binarios que cae en Glitchcore
//  Versión con soporte para TextMeshPro (TMP_Text)
//
//  CAMPO 'Texto Binario' EN EL INSPECTOR:
//  Acepta cualquier componente que herede de TMP_Text:
//    - TextMeshPro (3D, el de la jerarquía 3D Object)
//    - TextMeshProUGUI (el de Canvas/UI)
//  Si dejas el campo vacío, se autodetecta del hijo al iniciar.
// ═══════════════════════════════════════════════════════════════════════════════

[RequireComponent(typeof(Collider))]
public class BinaryLightning : MonoBehaviour
{
    [Header("═══ APARIENCIA ═══")]
    [Tooltip("Componente TextMeshPro hijo donde se renderizan los binarios. Si está vacío, se autodetecta.")]
    public TMP_Text textoBinario;   // ► CAMBIADO: ahora acepta TextMeshPro

    [Tooltip("Cuántos dígitos binarios se muestran apilados verticalmente.")]
    [Range(3, 20)] public int cantidadDigitos = 8;

    [Tooltip("Cada cuánto cambian los dígitos para crear efecto de animación.")]
    [Range(0.02f, 0.3f)] public float velocidadAnimacion = 0.05f;

    [Header("═══ DAÑO ═══")]
    [Range(1, 10)] public int dano = 1;

    [Tooltip("Cuánto dura el rayo activo antes de desaparecer.")]
    [Range(0.3f, 5f)] public float duracionRayo = 1.5f;

    [Tooltip("Tag del objeto que NUNCA debe recibir daño (tu IA).")]
    public string tagInmune = "Overbyte";

    [Header("═══ COLOR ═══")]
    [ColorUsage(true, true)]  // ► Activa el selector HDR en el inspector (necesario para Bloom)
    public Color colorVerde = new Color(0f, 3f, 0.8f, 1f);  // HDR por defecto

    [Header("═══ LUZ PUNTUAL ═══")]
    [Tooltip("Si está activo, crea automáticamente una Point Light verde al spawnear.")]
    public bool crearLuz = true;
    [Range(1f, 30f)] public float intensidadLuz = 10f;
    [Range(1f, 10f)] public float rangoLuz = 4f;

    private float tiempoSpawn;
    private bool yaImpacto = false;

    void Start()
    {
        tiempoSpawn = Time.time;

        // Auto-detectar el TMP_Text del hijo si no se asignó manualmente
        if (textoBinario == null)
            textoBinario = GetComponentInChildren<TMP_Text>();

        // ► Crear Point Light automáticamente para iluminar el entorno
        if (crearLuz)
        {
            GameObject luzObj = new GameObject("LuzRayo");
            luzObj.transform.SetParent(transform);
            luzObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(0f, 1f, 0.4f, 1f);  // verde fosforescente
            luz.intensity = intensidadLuz;
            luz.range = rangoLuz;
        }

        StartCoroutine(AnimarBinarios());
        Destroy(gameObject, duracionRayo);
    }

    IEnumerator AnimarBinarios()
    {
        while (true)
        {
            if (textoBinario != null)
            {
                string nuevo = "";
                for (int i = 0; i < cantidadDigitos; i++)
                {
                    // ► 3 columnas separadas por espacio
                    nuevo += Random.Range(0, 2).ToString()
                           + "  "
                           + Random.Range(0, 2).ToString()
                           + "  "
                           + Random.Range(0, 2).ToString();
                    if (i < cantidadDigitos - 1) nuevo += "\n";
                }
                textoBinario.text = nuevo;
                textoBinario.color = colorVerde;
            }
            yield return new WaitForSeconds(velocidadAnimacion);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        AplicarDano(other);
    }

    void OnTriggerStay(Collider other)
    {
        if (!yaImpacto) AplicarDano(other);
    }

    void AplicarDano(Collider other)
    {
        if (yaImpacto) return;

        // ► PROTECCIÓN ABSOLUTA: Overbyte (la IA Noctra) nunca recibe daño
        if (other.CompareTag(tagInmune)) return;

        PlayerHealth hp = other.GetComponent<PlayerHealth>();
        if (hp == null) hp = other.GetComponentInParent<PlayerHealth>();

        if (hp != null)
        {
            // Llamada directa — sin reflection, sin ambigüedad
            hp.TakeDamage(dano);
            yaImpacto = true;
        }
    }

}