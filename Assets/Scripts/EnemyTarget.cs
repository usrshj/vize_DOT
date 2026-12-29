using UnityEngine;

[RequireComponent(typeof(Health))]
public class EnemyTarget : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    public void OnDefeated() { if (gameManager != null) gameManager.RegisterEnemyDefeated(); }
}
