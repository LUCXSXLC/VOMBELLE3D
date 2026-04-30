using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PortalClickDA : MonoBehaviour
{
    public string targetScene = "Darkmoon Abyss";
    public float clickScale = 1.2f;
    private Vector3 originalScale;
    private bool isLoading = false;

    void Start()
    {
        originalScale = transform.localScale;
    }

    void Update()
    {
        if (isLoading) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.collider.gameObject == gameObject ||
                hit.collider.transform.IsChildOf(transform))
            {
                // Mouse encima — agrandar ligeramente
                transform.localScale = originalScale * clickScale;

                // Clic
                if (Input.GetMouseButtonDown(0))
                {
                    isLoading = true;
                    StartCoroutine(CargarEscena());
                }
            }
            else
            {
                transform.localScale = originalScale;
            }
        }
        else
        {
            transform.localScale = originalScale;
        }
    }

    IEnumerator CargarEscena()
    {
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            transform.localScale = originalScale * (1f + t * 0.5f);
            yield return null;
        }
        SceneManager.LoadScene(targetScene);
    }
}