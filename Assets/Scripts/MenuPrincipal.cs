using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

// ═══════════════════════════════════════════════════════════════════════════════
//  VOMBELLE — Menú Principal
//  Controla el título, botones Jugar e Instrucciones, y el panel emergente
// ═══════════════════════════════════════════════════════════════════════════════

public class MenuPrincipal : MonoBehaviour
{
    [Header("═══ NAVEGACIÓN ═══")]
    [Tooltip("Nombre exacto de la escena de selección de mundos")]
    public string escenaSeleccionMundo = "SeleccionMundo";

    [Header("═══ PANEL INSTRUCCIONES ═══")]
    public GameObject panelInstrucciones;

    [Header("═══ ANIMACIÓN TÍTULO (opcional) ═══")]
    public TextMeshProUGUI tituloText;
    public bool animarTitulo = true;
    [Range(0f, 0.2f)] public float intensidadFlotar = 0.05f;
    [Range(0.5f, 3f)] public float velocidadFlotar = 1.5f;

    private Vector3 posInicialTitulo;

    private void Start()
    {
        // Asegurar que el panel empiece oculto
        if (panelInstrucciones != null)
            panelInstrucciones.SetActive(false);

        if (tituloText != null)
            posInicialTitulo = tituloText.rectTransform.anchoredPosition;
    }

    private void Update()
    {
        // Animación sutil del título (flota arriba y abajo)
        if (animarTitulo && tituloText != null)
        {
            float offset = Mathf.Sin(Time.time * velocidadFlotar) * intensidadFlotar * 100f;
            tituloText.rectTransform.anchoredPosition =
                new Vector2(posInicialTitulo.x, posInicialTitulo.y + offset);
        }

        // ESC cierra panel instrucciones si está abierto
        if (Input.GetKeyDown(KeyCode.Escape) &&
            panelInstrucciones != null && panelInstrucciones.activeSelf)
        {
            CerrarInstrucciones();
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ BOTONES PÚBLICOS — asignar al OnClick de cada botón ]
    // ═════════════════════════════════════════════════════════════════════════

    public void Jugar()
    {
        StartCoroutine(CargarEscenaConFade(escenaSeleccionMundo));
    }

    public void AbrirInstrucciones()
    {
        if (panelInstrucciones == null) return;
        panelInstrucciones.SetActive(true);
        StartCoroutine(FadeInPanel(panelInstrucciones));
    }

    public void CerrarInstrucciones()
    {
        if (panelInstrucciones == null) return;
        panelInstrucciones.SetActive(false);
    }

    public void SalirJuego()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ═════════════════════════════════════════════════════════════════════════
    // [ TRANSICIONES ]
    // ═════════════════════════════════════════════════════════════════════════

    private IEnumerator CargarEscenaConFade(string nombreEscena)
    {
        // Pequeña pausa para efectos de sonido/animación
        yield return new WaitForSeconds(0.15f);
        SceneManager.LoadScene(nombreEscena);
    }

    private IEnumerator FadeInPanel(GameObject panel)
    {
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) yield break;

        cg.alpha = 0f;
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(0f, 1f, t / 0.25f);
            yield return null;
        }
        cg.alpha = 1f;
    }
}