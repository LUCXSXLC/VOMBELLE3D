using UnityEngine;

public class AnimacionMovimiento : MonoBehaviour
{
    private Animator animator;
    private Rigidbody rb;

    // Umbral mínimo de velocidad para considerar que está caminando
    [SerializeField] private float umbralMovimiento = 0.1f;

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        // Leemos la velocidad horizontal del Rigidbody (ignora Y)
        float speed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;

        // Actualizamos el parámetro Speed en el Animator
        animator.SetFloat("Speed", speed);
    }
}