using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IAHUD : MonoBehaviour
{
    [Header("═══ REFERENCIA A LA IA ═══")]
    public GameObject iaPlayer; // arrastra el GameObject de Lysara aquí

    [Header("═══ VIDAS ═══")]
    public GameObject vida1;
    public GameObject vida2;
    public GameObject vida3;

    [Header("═══ STATS ═══")]
    public TextMeshProUGUI velocidadTxt;
    public TextMeshProUGUI rangoTxt;
    public TextMeshProUGUI bombaTxt;

    private PlayerHealth playerHealth;
    private LysaraIA lysaraIA;
    private BombPlacer bombPlacer;

    void Start()
    {
        if (iaPlayer == null) return;

        playerHealth = iaPlayer.GetComponent<PlayerHealth>();
        lysaraIA     = iaPlayer.GetComponent<LysaraIA>();
        bombPlacer   = iaPlayer.GetComponent<BombPlacer>();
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
        // Velocidad — viene de LysaraIA directamente
        if (velocidadTxt != null && lysaraIA != null)
                velocidadTxt.text = "x"+lysaraIA.speed.ToString("F0");

        // Rango y bombas — igual que Aurora
        if (bombPlacer != null)
        {
            if (rangoTxt != null)
                rangoTxt.text = "x"+bombPlacer.GetBlastRadius().ToString();
            if (bombaTxt != null)
                bombaTxt.text = "x"+bombPlacer.GetMaxBombs().ToString();
        }
    }
}