using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PortalClickPB : MonoBehaviour
{
    public string targetScene = "PinkBlossom";
    public float clickScale = 1.2f;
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
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            if (animator != null) animator.scaleMultiplier = 1f + t * 0.5f;
            yield return null;
        }
        SceneManager.LoadScene(targetScene);
    }
}