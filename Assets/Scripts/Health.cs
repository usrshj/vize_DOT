using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private bool isPlayer;
    [SerializeField] private ParticleSystem damageEffect;
    private int currentHealth;
    private HealthBar healthBar;
    private bool dead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => dead;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        healthBar = GetComponentInChildren<HealthBar>();
        if (healthBar != null) healthBar.SetValue(currentHealth, maxHealth);
    }

    public virtual void TakeDamage(int amount, Vector3 hitPoint, Vector3 impulseDirection)
    {
        if (dead || amount <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (healthBar != null) healthBar.SetValue(currentHealth, maxHealth);
        if (damageEffect != null) Instantiate(damageEffect, hitPoint, Quaternion.identity).Play();
        Rigidbody targetBody = GetComponent<Rigidbody>();
        if (targetBody != null && !isPlayer) targetBody.AddForce(impulseDirection * 3f + Vector3.up, ForceMode.Impulse);
        if (currentHealth == 0)
        {
            dead = true;
            if (isPlayer) GameManager.Instance?.EndGame(false, "GAME OVER\nOyuncu etkisiz hale geldi!");
            else
            {
                EnemyTarget enemy = GetComponent<EnemyTarget>();
                if (enemy != null) enemy.OnDefeated();
                Destroy(gameObject, 0.15f);
            }
        }
    }
}
