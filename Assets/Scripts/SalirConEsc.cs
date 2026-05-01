using UnityEngine;
using TMPro;

public class SalirConEsc : MonoBehaviour
{
    public TMP_Text continuarText; // Arrastra tu texto aquí en el Inspector
    public float blinkSpeed = 2f;

    void Update()
    {
        // Parpadeo
        float alpha = Mathf.Lerp(0.1f, 1f, (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f);
        Color c = continuarText.color;
        c.a = alpha;
        continuarText.color = c;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log("Saliendo del juego...");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}