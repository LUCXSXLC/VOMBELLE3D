using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Referencias UI")]
    public GameObject pausePanel;

    [Header("═══ AUDIO ═══")]
    public MusicaFondo musicaFondo; // ← ahora apunta a tu script

    private bool isPaused = false;

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Buscarla automáticamente si no fue asignada
        if (musicaFondo == null)
            musicaFondo = FindObjectOfType<MusicaFondo>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Reanudar();
            else Pausar();
        }
    }

    public void Pausar()
    {
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        musicaFondo?.Pausar();   // ✅
    }

    public void Reanudar()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
        musicaFondo?.Reanudar(); // ✅
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        musicaFondo?.Detener();  // ✅
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void SalirDePartida()
    {
        Time.timeScale = 1f;
        musicaFondo?.Detener();  // ✅
        SceneManager.LoadScene("SeleccionMundo");
    }
}