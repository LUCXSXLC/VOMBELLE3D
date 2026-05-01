using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class WinnerPanel : MonoBehaviour
{
    [Header("═══ UI ═══")]
    public TextMeshProUGUI tituloText;      // "VICTORIA" / "DERROTA" / "EMPATE"
    public TextMeshProUGUI subtituloText;   // "Lysara gana" / "¡Bien jugado!" etc
    public Button btnJugarDeNuevo;
    public Button btnElegirMundo;

    [Header("═══ ESCENAS ═══")]
    public string escenaSeleccionMundo = "Seleccion Mundo";

    [Header("═══ ANIMACIÓN ═══")]
    public float duracionFadeIn = 0.6f;

    private CanvasGroup canvasGroup;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        gameObject.SetActive(false);
    }

    public void Mostrar(string titulo, string subtitulo = "")
    {
        gameObject.SetActive(true);  
        tituloText.text = titulo;
        subtituloText.text = subtitulo;

        GameObject btnMenu = GameObject.Find("BtnMenu"); 
        if (btnMenu != null) btnMenu.SetActive(false);

        if (titulo.Contains("VICTORIA"))
        {
            // Cian energético con outline azul eléctrico
            tituloText.color = new Color32(0, 229, 255, 255);        // #00E5FF
            tituloText.outlineColor = new Color32(58, 134, 255, 255); // #3A86FF
        }
        else if (titulo.Contains("DERROTA"))
        {
            // Rosa cósmico con outline morado nebulosa
            tituloText.color = new Color32(255, 77, 141, 255);        // #FF4D8D
            tituloText.outlineColor = new Color32(90, 42, 131, 255);  // #5A2A83
        }
        else // EMPATE
        {
            // Violeta brillante con outline morado nebulosa
            tituloText.color = new Color32(157, 78, 221, 255);        // #9D4EDD
            tituloText.outlineColor = new Color32(90, 42, 131, 255);  // #5A2A83
        }

        btnJugarDeNuevo.onClick.RemoveAllListeners();
        btnElegirMundo.onClick.RemoveAllListeners();
        btnJugarDeNuevo.onClick.AddListener(JugarDeNuevo);
        btnElegirMundo.onClick.AddListener(ElegirMundo);

        // ── FIX: el canvas group empieza visible directamente ──
        canvasGroup.alpha = 1f;

        // ── Si quieres el fade, usa GameManager para iniciarlo ──
        // GameManager.Instance.StartCoroutine(FadeIn());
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
        // Recarga la escena actual, sea cual sea
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void ElegirMundo()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaSeleccionMundo);
    }
}