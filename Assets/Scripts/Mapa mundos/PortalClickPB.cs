using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class PortalClickPB : MonoBehaviour
{
    public string targetScene = "PinkBlossom";
    public float clickScale = 1.2f;
    private bool isLoading = false;
    private PortalAnimator animator;
    public AudioClip clickSound;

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
        if (clickSound != null)
        {
            // Crear AudioSource temporal que sobreviva el cambio de escena
            GameObject tempAudio = new GameObject("TempAudio");
            AudioSource source = tempAudio.AddComponent<AudioSource>();
            source.clip = clickSound;
            source.Play();
            DontDestroyOnLoad(tempAudio); // ← Clave: sobrevive el cambio
            Destroy(tempAudio, clickSound.length + 0.1f); // Se destruye solo después

            yield return new WaitForSeconds(clickSound.length);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        SceneManager.LoadScene(targetScene);
    }
}