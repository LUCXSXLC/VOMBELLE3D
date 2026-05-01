using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Jugadores")]
    public GameObject player1;
    public GameObject player2;

    [Header("UI — Timer")]
    public TextMeshProUGUI timerText;

    [Header("UI — Vidas")]
    public TextMeshProUGUI p1VidasText;
    public TextMeshProUGUI p2VidasText;

    [Header("UI — Panel Final")]
    public WinnerPanel winnerPanel;

    [Header("Timer")]
    public float tiempoTotal = 120f;

    private float tiempoRestante;
    private bool gameOver = false;

    void Awake()
    {
        Instance = this;

        // ── Auto-buscar textos si no están asignados ──
        if (p1VidasText == null)
            p1VidasText = GameObject.Find("P1VidasText")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (p2VidasText == null)
            p2VidasText = GameObject.Find("P2VidasText")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (timerText == null)
            timerText = GameObject.Find("TimerText")?.GetComponent<TMPro.TextMeshProUGUI>();
    }

    void Start()
    {
        tiempoRestante = tiempoTotal;
        ActualizarVidasUI(1, player1.GetComponent<PlayerHealth>().maxVidas);
        ActualizarVidasUI(2, player2.GetComponent<PlayerHealth>().maxVidas);
    }

    void Update()
    {
        if (gameOver) return;

        tiempoRestante -= Time.deltaTime;

        if (tiempoRestante <= 0f)
        {
            tiempoRestante = 0f;
            ActualizarTextoTimer();

            // Verificar quién tiene más vidas
            int vidasP1 = player1.GetComponent<PlayerHealth>().vidas;
            int vidasP2 = player2.GetComponent<PlayerHealth>().vidas;

            if (vidasP1 > vidasP2)
                EndGame("VICTORIA", "¡Bien jugado, Aurora!");
            else if (vidasP2 > vidasP1)
                EndGame("DERROTA", "No lograste salvar el planeta");
            else
                EndGame("EMPATE", "¡Nadie gana!");

            return;
        }

        ActualizarTextoTimer();
    }

    void ActualizarTextoTimer()
    {
        if (timerText == null) return;
        int minutos = Mathf.FloorToInt(tiempoRestante / 60f);
        int segundos = Mathf.FloorToInt(tiempoRestante % 60f);
        timerText.text = string.Format("{0}:{1:00}", minutos, segundos);
        timerText.color = tiempoRestante <= 30f ? Color.red : Color.white;
    }

    public void ActualizarVidasUI(int playerIndex, int vidas)
    {
        string corazonesLlenos = "";
        string corazonesVacios = "";

        int maxVidas = playerIndex == 1
            ? player1.GetComponent<PlayerHealth>().maxVidas
            : player2.GetComponent<PlayerHealth>().maxVidas;

        for (int i = 0; i < vidas; i++)
            corazonesLlenos += "<color=red>♥</color> ";
        for (int i = 0; i < maxVidas - vidas; i++)
            corazonesVacios += "<color=grey>♥</color> ";

        string lineaCorazones = corazonesLlenos + corazonesVacios;

        if (playerIndex == 1 && p1VidasText != null)
        {
            p1VidasText.text = "P1\n" + lineaCorazones;
            p1VidasText.color = vidas <= 1 ? Color.red : Color.white;
        }
        else if (playerIndex == 2 && p2VidasText != null)
        {
            p2VidasText.text = "IA\n" + lineaCorazones;
            p2VidasText.color = Color.white;
        }
    }

    public void PlayerDied(int playerIndex)
    {
        if (gameOver) return;
        StartCoroutine(CheckWinnerNextFrame());
    }

    IEnumerator CheckWinnerNextFrame()
    {
        yield return null;

        bool p1Vivo = player1 != null && player1.activeSelf;
        bool p2Vivo = player2 != null && player2.activeSelf;

        if (!p1Vivo && !p2Vivo)
            EndGame("EMPATE", "¡Nadie gana!");
        else if (!p1Vivo)
            EndGame("DERROTA", "No lograste salvar al planeta");
        else if (!p2Vivo)
            EndGame("VICTORIA", "¡Bien jugado, Aurora!");
    }

    void EndGame(string titulo, string subtitulo)
    {
        gameOver = true;
        Time.timeScale = 0f;
        winnerPanel.Mostrar(titulo, subtitulo);
    }
}