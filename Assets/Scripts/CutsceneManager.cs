using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class CutsceneManager : MonoBehaviour
{
    [Header("Fondos")]
    public GameObject fondo0;
    public GameObject fondo1;
    public GameObject fondo2;
    public GameObject fondo3;

    [Header("Contenedor Dialogos")]
    public GameObject dialogos;

    [Header("Paneles")]
    public GameObject panel0;
    public GameObject panel1;
    public GameObject panel2;
    public GameObject panel3;

    [Header("Continuar")]
    public TMP_Text continuarText;

    [Header("Fade")]
    public GameObject fadePanel;       // arrastra aqui el FadePanel
    public float fadeDuration = 1f;

    [Header("Escena siguiente")]
    public string nextSceneName;

    [Header("Velocidad de tipeo")]
    public float typingSpeed = 0.04f;

    [Header("Velocidad de parpadeo")]
    public float blinkSpeed = 2f;

    private int step = 0;
    private bool isTyping = false;
    private bool isFading = false;

    private GameObject[] fondos;
    private GameObject[] panels;
    private string[] texts;

    private Image fadePanelImage;

    void Start()
    {
        fondos = new GameObject[] { fondo0, fondo1, fondo2, fondo3 };
        panels = new GameObject[] { panel0, panel1, panel2, panel3 };

        texts = new string[]
        {
            GetTxt(panel0).text,
            GetTxt(panel1).text,
            GetTxt(panel2).text,
            GetTxt(panel3).text
        };

        // Setup FadePanel: empieza transparente y activo
        fadePanelImage = fadePanel.GetComponent<Image>();
        SetFadeAlpha(0f);
        fadePanel.SetActive(true);

        // Ocultar todo
        dialogos.SetActive(false);
        fondo0.SetActive(false);
        foreach (var p in panels) p.SetActive(false);

        ShowStep(0);
    }

    void Update()
    {
        // Parpadeo del texto Continuar (se detiene durante el fade)
        if (!isFading)
        {
            float alpha = Mathf.Lerp(0.1f, 1f, (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f);
            Color c = continuarText.color;
            c.a = alpha;
            continuarText.color = c;
        }

        if (Input.GetKeyDown(KeyCode.Return) && !isFading)
        {
            if (isTyping)
            {
                SkipTyping();
                return;
            }
            NextStep();
        }
    }

    void ShowStep(int index)
    {
        if (index == 0)
        {
            fondo0.SetActive(true);
        }
        else
        {
            dialogos.SetActive(true);
            fondos[index].SetActive(true);
        }

        panels[index].SetActive(true);
        StartCoroutine(TypeText(GetTxt(panels[index]), texts[index]));
    }

    void HideStep(int index)
    {
        if (index == 0)
            fondo0.SetActive(false);
        else
            fondos[index].SetActive(false);

        panels[index].SetActive(false);
    }

    void NextStep()
{
    step++;

    if (step < fondos.Length)
    {
        HideStep(step - 1);
        ShowStep(step);
    }
    else
    {
        // Fondo3 se queda visible, solo ocultamos su panel y hacemos fade
        panels[step - 1].SetActive(false);
        dialogos.SetActive(true); // asegurarse que sigue activo
        StartCoroutine(FadeAndLoadScene());
    }
}

    IEnumerator FadeAndLoadScene()
    {
        isFading = true;

        // Ocultar texto Continuar durante el fade
        Color c = continuarText.color;
        c.a = 0f;
        continuarText.color = c;

        // Fade de transparente a negro
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetFadeAlpha(Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        SetFadeAlpha(1f);
        SceneManager.LoadScene(nextSceneName);
    }

    void SetFadeAlpha(float alpha)
    {
        Color c = fadePanelImage.color;
        c.a = alpha;
        fadePanelImage.color = c;
    }

    IEnumerator TypeText(TMP_Text textComponent, string fullText)
    {
        isTyping = true;
        textComponent.text = "";

        foreach (char letter in fullText)
        {
            textComponent.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }

    void SkipTyping()
    {
        StopAllCoroutines();
        isTyping = false;
        GetTxt(panels[step]).text = texts[step];
    }

    TMP_Text GetTxt(GameObject panel)
    {
        return panel.transform.Find("Txt").GetComponent<TMP_Text>();
    }
}