using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class CutsceneManager : MonoBehaviour
{
    [Header("Fondos")]
    public GameObject fondo1;
    public GameObject fondo2;

    [Header("Paneles de Fondo 1")]
    public GameObject panel1;

    [Header("Paneles de Fondo 2")]
    public GameObject panel2_1;
    public GameObject panel2_2;
    public GameObject panel2_3;

    [Header("Continuar")]
    public TMP_Text continuarText; // arrastra el texto Continuar aqui

    [Header("Escena siguiente")]
    public string nextSceneName;

    [Header("Velocidad de tipeo")]
    public float typingSpeed = 0.04f;

    [Header("Velocidad de parpadeo")]
    public float blinkSpeed = 2f;

    private int step = 0;
    private bool isTyping = false;
    private string text1, text2_1, text2_2, text2_3;

    void Start()
    {
        text1 = GetTxt(panel1).text;
        text2_1 = GetTxt(panel2_1).text;
        text2_2 = GetTxt(panel2_2).text;
        text2_3 = GetTxt(panel2_3).text;

        fondo2.SetActive(false);
        panel2_1.SetActive(false);
        panel2_2.SetActive(false);
        panel2_3.SetActive(false);

        fondo1.SetActive(true);
        panel1.SetActive(true);
        StartCoroutine(TypeText(GetTxt(panel1), text1));
    }

    void Update()
    {
        // Parpadeo constante todo el tiempo
        float alpha = Mathf.Lerp(0.1f, 1f, (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f);
        Color c = continuarText.color;
        c.a = alpha;
        continuarText.color = c;

        if (Input.GetKeyDown(KeyCode.Return))
        {
            if (isTyping)
            {
                SkipTyping();
                return;
            }
            NextStep();
        }
    }

    void NextStep()
    {
        step++;

        switch (step)
        {
            case 1:
                fondo1.SetActive(false);
                fondo2.SetActive(true);
                panel2_1.SetActive(true);
                StartCoroutine(TypeText(GetTxt(panel2_1), text2_1));
                break;

            case 2:
                panel2_1.SetActive(false);
                panel2_2.SetActive(true);
                StartCoroutine(TypeText(GetTxt(panel2_2), text2_2));
                break;

            case 3:
                panel2_2.SetActive(false);
                panel2_3.SetActive(true);
                StartCoroutine(TypeText(GetTxt(panel2_3), text2_3));
                break;

            case 4:
                SceneManager.LoadScene(nextSceneName);
                break;
        }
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

        switch (step)
        {
            case 0: GetTxt(panel1).text = text1; break;
            case 1: GetTxt(panel2_1).text = text2_1; break;
            case 2: GetTxt(panel2_2).text = text2_2; break;
            case 3: GetTxt(panel2_3).text = text2_3; break;
        }
    }

    TMP_Text GetTxt(GameObject panel)
    {
        return panel.transform.Find("Txt").GetComponent<TMP_Text>();
    }
}