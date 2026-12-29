using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerHealth))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private float attackRadius = 1.65f;
    [SerializeField] private int attackDamage = 25;
    [SerializeField] private LayerMask targetMask = ~0;
    [SerializeField] private ParticleSystem hitEffect;
    [SerializeField] private float attackCooldown = 0.55f;
    private float nextAttackTime;
    private bool attackHitResolved;
    private readonly HashSet<Health> hitThisSwing = new HashSet<Health>();

    private void Update()
    {
        if (GameManager.IsGameOver || Time.time < nextAttackTime) return;
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J))
        {
            nextAttackTime = Time.time + attackCooldown;
            hitThisSwing.Clear();
            attackHitResolved = false;
            if (animator != null) animator.SetTrigger("Attack");
            else ApplyAttackHit();
            if (animator != null) StartCoroutine(ResolveAttackHitFallback());
        }
    }

    // Keeps attacks functional if an imported or regenerated animation has no event.
    private System.Collections.IEnumerator ResolveAttackHitFallback()
    {
        yield return new WaitForSeconds(0.4f);
        if (!attackHitResolved && !GameManager.IsGameOver) ApplyAttackHit();
    }

    // Called by the attack animation's Animation Event at the contact frame.
    public void ApplyAttackHit()
    {
        if (attackHitResolved) return;
        attackHitResolved = true;
        Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position + transform.forward * 0.9f + Vector3.up;
        Collider[] hits = Physics.OverlapSphere(origin, attackRadius, targetMask, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health.IsDead || health.gameObject == gameObject || hitThisSwing.Contains(health)) continue;
            hitThisSwing.Add(health);
            health.TakeDamage(attackDamage, origin, transform.forward);
            if (hitEffect != null) Instantiate(hitEffect, hit.ClosestPoint(origin), Quaternion.identity).Play();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position + transform.forward * 0.9f + Vector3.up;
        Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.8f);
        Gizmos.DrawWireSphere(origin, attackRadius);
    }
}
