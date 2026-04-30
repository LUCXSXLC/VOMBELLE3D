using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Referencias UI")]
    public GameObject pausePanel;

    private bool isPaused = false;

    void Start()
    {
        // Asegurarse de que el panel empiece oculto
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    void Update()
    {
        // Permitir pausar/reanudar con Escape
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
                Reanudar();
            else
                Pausar();
        }
    }

    public void Pausar()
    {
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f; // Congela el juego
    }

    public void Reanudar()
    {
        isPaused = false;
        pausePanel.SetActive(false);
        Time.timeScale = 1f; // Reanuda el juego
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f; // Restaurar timeScale antes de cargar
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void SalirDePartida()
    {
        Time.timeScale = 1f; // Restaurar timeScale antes de cargar
        SceneManager.LoadScene("SeleccionMundo");
    }
}