namespace _Main.PushTree.Development.Scripts
{
using UnityEngine;

public class EnemyDashTargetT : MonoBehaviour
{
    [Header("Efectos opcionales")]
    [SerializeField] private GameObject deathEffect;

    public bool IsDead => _isDead;

    private bool _isDead;

    public void ExecuteByDash(GameObject attacker)
    {
        if (_isDead)
            return;

        _isDead = true;

        Debug.Log(
        $"{gameObject.name} fue ejecutado por {attacker.name}"
        );

        if (deathEffect != null)
        {
            Instantiate(
            deathEffect,
            transform.position,
            transform.rotation
            );
        }

        Destroy(gameObject);
    }
}
}
