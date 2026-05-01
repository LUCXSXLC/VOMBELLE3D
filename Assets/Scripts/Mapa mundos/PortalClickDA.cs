using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PortalClickDA : MonoBehaviour
{
    public string targetScene = "Darkmoon Abyss";
    public float clickScale = 1.05f;
    public AudioClip clickSound; // ← Asigna tu audio aquí en el Inspector
    private bool isLoading = false;
    private PortalAnimator animator;

    void Start()
    {
        animator = GetComponent<PortalAnimator>();
    }

    void Update()
    {
        if (isLoading) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider.gameObject == gameObject ||
                hit.collider.transform.IsChildOf(transform) ||
                hit.collider.transform.root == transform.root)
            {
                if (animator != null) animator.scaleMultiplier = clickScale;

                if (Input.GetMouseButtonDown(0))
                {
                    isLoading = true;
                    StartCoroutine(CargarEscena());
                }
            }
            else
            {
                if (animator != null) animator.scaleMultiplier = 1f;
            }
        }
        else
        {
            if (animator != null) animator.scaleMultiplier = 1f;
        }
    }

    IEnumerator CargarEscena()
    {
        // Reproducir sonido con DontDestroyOnLoad para que sobreviva el cambio de escena
        if (clickSound != null)
        {
            GameObject tempAudio = new GameObject("TempAudio");
            AudioSource source = tempAudio.AddComponent<AudioSource>();
            source.clip = clickSound;
            source.Play();
            DontDestroyOnLoad(tempAudio);
            Destroy(tempAudio, clickSound.length + 0.1f);
        }

        // Animación de escala antes de cargar
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            if (animator != null) animator.scaleMultiplier = 1f + t * 0.5f;
            yield return null;
        }

        // Esperar a que termine el sonido si es más largo que la animación
        if (clickSound != null && clickSound.length > 0.4f)
        {
            yield return new WaitForSeconds(clickSound.length - 0.4f);
        }

        SceneManager.LoadScene(targetScene);
    }
}