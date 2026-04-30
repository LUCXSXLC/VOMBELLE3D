using UnityEngine;

public class PortalAnimator : MonoBehaviour
{
    public float rotationSpeed = 30f;
    public float pulseSpeed = 1.5f;
    public float pulseAmount = 0.08f;

    private Vector3 originalScale;
    private Renderer portalRenderer;
    private Color originalEmission;

    // ── NUEVO: multiplicador externo que PortalClick puede modificar ──
    [HideInInspector] public float scaleMultiplier = 1f;

    void Start()
    {
        originalScale = transform.localScale;
        portalRenderer = GetComponent<Renderer>();
        if (portalRenderer != null)
            originalEmission = portalRenderer.material
                .GetColor("_EmissionColor");
    }

    void Update()
    {
        transform.Rotate(Vector3.forward * rotationSpeed * Time.deltaTime);

        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        // ── CAMBIO: incluye el multiplicador externo ──
        transform.localScale = originalScale * pulse * scaleMultiplier;
    }

    void OnMouseEnter()
    {
        if (portalRenderer != null)
            portalRenderer.material.SetColor(
                "_EmissionColor", originalEmission * 2.5f);
    }

    void OnMouseExit()
    {
        if (portalRenderer != null)
            portalRenderer.material.SetColor(
                "_EmissionColor", originalEmission);
    }
}