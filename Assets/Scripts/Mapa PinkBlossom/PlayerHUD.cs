using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("═══ REFERENCIA AL JUGADOR ═══")]
    public GameObject player;

    [Header("═══ VIDAS ═══")]
    public GameObject vida1;
    public GameObject vida2;
    public GameObject vida3;

    [Header("═══ STATS ═══")]
    public TextMeshProUGUI velocidadTxt;
    public TextMeshProUGUI rangoTxt;
    public TextMeshProUGUI bombaTxt;

    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private BombPlacer bombPlacer;

    void Start()
    {
        if (player == null) return;

        playerHealth   = player.GetComponent<PlayerHealth>();
        playerMovement = player.GetComponent<PlayerMovement>();
        bombPlacer     = player.GetComponent<BombPlacer>();
    }

    void Update()
    {
        ActualizarVidas();
        ActualizarStats();
    }

    void ActualizarVidas()
    {
        if (playerHealth == null) return;

        int vidas = playerHealth.GetVidas();
        if (vida1 != null) vida1.SetActive(vidas >= 1);
        if (vida2 != null) vida2.SetActive(vidas >= 2);
        if (vida3 != null) vida3.SetActive(vidas >= 3);
    }

    void ActualizarStats()
    {
        if (playerMovement != null && velocidadTxt != null)
            velocidadTxt.text = "X"+playerMovement.GetSpeed().ToString("F0");

        if (bombPlacer != null)
        {
            if (rangoTxt != null)
                rangoTxt.text = "X"+bombPlacer.GetBlastRadius().ToString();
            if (bombaTxt != null)
                bombaTxt.text = "X"+bombPlacer.GetMaxBombs().ToString();
        }
    }
}