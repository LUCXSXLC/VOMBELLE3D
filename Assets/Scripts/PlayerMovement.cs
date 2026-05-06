﻿using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("═══ MOVIMIENTO ═══")]
    public float moveSpeed = 5f;
    public int playerIndex = 1;

    [Header("═══ POWERUP VELOCIDAD ═══")]
    public float incrementoVelocidad = 1f;
    public float velocidadMaxima = 10f;

    private bool isMoving = false;
    private float moveSpeedBase;
    private Rigidbody rb;
    private float alturaMovimiento = 1f;
    private Animator animator;

    [Header("═══ MODELO ═══")]
    public Transform modelTransform;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        rb.constraints = RigidbodyConstraints.FreezeRotationX
                       | RigidbodyConstraints.FreezeRotationY
                       | RigidbodyConstraints.FreezeRotationZ
                       | RigidbodyConstraints.FreezePositionY;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        animator = GetComponent<Animator>();
    }

    void Start()
    {
        alturaMovimiento = transform.position.y;
        rb.position = SnapToGrid(transform.position);
        moveSpeedBase = moveSpeed;
    }

    void Update()
    {
        bool lanzarPresionado = (playerIndex == 1)
            ? Input.GetKeyDown(KeyCode.Space)
            : Input.GetKeyDown(KeyCode.Return);

        if (lanzarPresionado)
        {
            TriggerThrow();
            return;
        }

        if (isMoving) return;

        Vector3 dir = GetInput();
        if (dir == Vector3.zero) return;

        RotarHaciaDir(dir);

        Vector3 nextPos = SnapToGrid(rb.position) + dir;
        if (PuedeMover(nextPos))
            StartCoroutine(MoverATile(nextPos));
    }

    public void TriggerThrow()
    {
        if (animator != null)
            animator.SetTrigger("throw");
    }

    void RotarHaciaDir(Vector3 dir)
{
    if (dir == Vector3.zero) return;

    bool vaLateral = Mathf.Abs(dir.x) > Mathf.Abs(dir.z);

    if (vaLateral)
    {
        float yAngulo = dir.x > 0 ? -90f : 90f;
        transform.rotation = Quaternion.Euler(-90f, yAngulo, 180f);
    }
    else
    {
        if (dir.z > 0)
            transform.rotation = Quaternion.Euler(-90f, 180f, 180f);
        else
            transform.rotation = Quaternion.Euler(-60f, 0f, 180f);
    }
}

    Vector3 GetInput()
    {
        if (playerIndex == 1)
        {
            if (Input.GetKey(KeyCode.W)) return Vector3.forward;
            if (Input.GetKey(KeyCode.S)) return Vector3.back;
            if (Input.GetKey(KeyCode.A)) return Vector3.left;
            if (Input.GetKey(KeyCode.D)) return Vector3.right;
        }
        else
        {
            if (Input.GetKey(KeyCode.UpArrow)) return Vector3.forward;
            if (Input.GetKey(KeyCode.DownArrow)) return Vector3.back;
            if (Input.GetKey(KeyCode.LeftArrow)) return Vector3.left;
            if (Input.GetKey(KeyCode.RightArrow)) return Vector3.right;
        }
        return Vector3.zero;
    }

    bool PuedeMover(Vector3 pos)
    {
        Vector3 origen = new Vector3(pos.x, 5f, pos.z);
        Ray ray = new Ray(origen, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 10f);

        bool tieneSuelo = false;
        foreach (var hit in hits)
        {
            if (hit.collider.GetComponent<PowerUps>() != null) continue;

            string tag = hit.collider.tag;
            if (tag == "SolidBlock" || tag == "DestructibleBlock" || tag == "Bomb")
                return false;
            if (tag == "Floor")
                tieneSuelo = true;
        }
        return tieneSuelo;
    }

    IEnumerator MoverATile(Vector3 destino)
    {
        isMoving = true;
        if (animator != null) animator.SetBool("isWalking", true);

        destino = SnapToGrid(destino);
        destino.y = alturaMovimiento;

        yield return new WaitForFixedUpdate();

        const float UMBRAL = 0.05f;
        while (Vector3.Distance(rb.position, destino) > UMBRAL)
        {
            Vector3 nuevaPos = Vector3.MoveTowards(
                rb.position,
                destino,
                moveSpeed * Time.fixedDeltaTime
            );
            nuevaPos.y = alturaMovimiento;

            rb.MovePosition(nuevaPos);
            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(destino);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        isMoving = false;
        if (animator != null) animator.SetBool("isWalking", false);
    }

    Vector3 SnapToGrid(Vector3 pos)
    {
        return new Vector3(
            Mathf.Round(pos.x),
            alturaMovimiento,
            Mathf.Round(pos.z)
        );
    }

    public void AddSpeed()
    {
        moveSpeed = Mathf.Min(moveSpeed + incrementoVelocidad, velocidadMaxima);
    }

    public void ResetSpeed()
    {
        moveSpeed = moveSpeedBase;
    }

    public float GetSpeed() => moveSpeed;
    public float GetSpeedBase() => moveSpeedBase;
    public bool SeEstaMoviendo() => isMoving;

    void LateUpdate()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, 0.6f);
        foreach (var col in hits)
        {
            PowerUps pu = col.GetComponent<PowerUps>();
            if (pu != null)
                pu.OnItemPickup(gameObject);
        }
    }
}