using UnityEngine;
using System.Collections.Generic;

public class MovingObstacle : MonoBehaviour
{
    [Header("═══ MOVIMIENTO ═══")]
    public float speed = 2f;

    [Header("═══ DAÑO ═══")]
    public int damage = 1;
    [Tooltip("Segundos entre golpes para evitar spam de daño.")]
    public float damageCooldown = 1f;

    // Waypoints asignados por MapGenerator (posición de m + posiciones de M en orden)
    [HideInInspector] public List<Vector3> waypoints = new List<Vector3>();

    private int _currentTarget = 1;
    private int _direction = 1;       // +1 avanza, -1 retrocede
    private float _lastDamageTime = -999f;

    void Update()
    {
        if (waypoints.Count < 2) return;

        // Mover hacia el waypoint actual
        transform.position = Vector3.MoveTowards(
            transform.position,
            waypoints[_currentTarget],
            speed * Time.deltaTime
        );

        // Llegó al waypoint — calcular siguiente
        if (Vector3.Distance(transform.position, waypoints[_currentTarget]) < 0.01f)
        {
            transform.position = waypoints[_currentTarget];

            _currentTarget += _direction;

            // Rebotar en los extremos
            if (_currentTarget >= waypoints.Count)
            {
                _currentTarget = waypoints.Count - 2;
                _direction = -1;
            }
            else if (_currentTarget < 0)
            {
                _currentTarget = 1;
                _direction = 1;
            }
        }
    }

    void OnTriggerEnter(Collider other) => TryDamage(other);
    void OnTriggerStay(Collider other) => TryDamage(other);

    void TryDamage(Collider other)
    {
        if (Time.time - _lastDamageTime < damageCooldown) return;

        // IAs inmunes — nunca reciben daño del obstáculo móvil
        if (other.CompareTag("Noctra") || other.CompareTag("Overbyte")) return;

        var health = other.GetComponent<PlayerHealth>();
        if (health == null) return;
        if (health.EstaInvulnerable()) return;

        health.TakeDamage(damage);
        _lastDamageTime = Time.time;
    }
}