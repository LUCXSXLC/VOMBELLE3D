using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class IAHUD : MonoBehaviour
{
    [Header("═══ REFERENCIA A LA IA ═══")]
    public GameObject iaPlayer;

    [Header("═══ VIDAS ═══")]
    // Agrega aquí todos los iconos de vida que necesites en el Inspector
    public List<GameObject> iconosVida;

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

        for (int i = 0; i < iconosVida.Count; i++)
        {
            if (iconosVida[i] != null)
                iconosVida[i].SetActive(i < vidas);
        }
    }

    void ActualizarStats()
    {
        if (velocidadTxt != null && lysaraIA != null)
            velocidadTxt.text = "x" + lysaraIA.speed.ToString("F0");

        if (bombPlacer != null)
        {
            if (rangoTxt != null)
                rangoTxt.text = "x" + bombPlacer.GetBlastRadius().ToString();
            if (bombaTxt != null)
                bombaTxt.text = "x" + bombPlacer.GetMaxBombs().ToString();
        }
    }
}