using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private int damage = 20;
    [SerializeField] private float cooldown = 1f;
    [SerializeField] private ParticleSystem contactEffect;
    private float nextHit;
    private void OnCollisionEnter(Collision collision) { DamagePlayer(collision.collider); }
    private void OnCollisionStay(Collision collision) { DamagePlayer(collision.collider); }
    private void OnTriggerEnter(Collider other) { DamagePlayer(other); }
    private void DamagePlayer(Collider other)
    {
        if (Time.time < nextHit) return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player.IsDead) return;
        nextHit = Time.time + cooldown;
        player.TakeDamage(damage, other.ClosestPoint(transform.position), (player.transform.position - transform.position).normalized);
        if (contactEffect != null) Instantiate(contactEffect, other.ClosestPoint(transform.position), Quaternion.identity).Play();
    }
}
