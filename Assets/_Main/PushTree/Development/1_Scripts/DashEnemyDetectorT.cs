namespace _Main.PushTree.Development.Scripts
{
using UnityEngine;

public class DashEnemyDetectorT : MonoBehaviour
{
    [Header("Detección")]
    [SerializeField, Min(0.01f)] private float detectionRadius = 1.5f;
    [SerializeField] private LayerMask enemyLayer;
    private Transform _detectionPoint;

    private void Start() {
        _detectionPoint = transform;
    }

    /// <summary>
    /// Busca al enemigo más cercano al punto de detección.
    /// </summary>
    public bool TryGetClosestEnemy(out GameObject enemy)
    {
        enemy = null;

        Vector3 center = _detectionPoint != null
            ? _detectionPoint.position
            : transform.position;

        Collider[] detectedColliders = Physics.OverlapSphere(
        center,
        detectionRadius,
        enemyLayer,
        QueryTriggerInteraction.Collide
        );

        if (detectedColliders.Length == 0)
            return false;

        float closestDistance = float.MaxValue;

        foreach (Collider detectedCollider in detectedColliders)
        {
            Vector3 closestPoint = detectedCollider.ClosestPoint(center);

            float distance = (
                closestPoint - center
            ).sqrMagnitude;

            if (distance >= closestDistance)
                continue;

            closestDistance = distance;

            enemy = detectedCollider.attachedRigidbody != null
                ? detectedCollider.attachedRigidbody.gameObject
                : detectedCollider.gameObject;
        }

        return enemy != null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = _detectionPoint != null
            ? _detectionPoint.position
            : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, detectionRadius);
    }
}
}
