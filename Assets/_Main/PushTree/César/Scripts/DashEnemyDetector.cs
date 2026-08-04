namespace PushTree.César.Scripts
{
using UnityEngine;

public class DashEnemyDetector : MonoBehaviour
{
    [Header("Detección")]
    [SerializeField] private Transform detectionPoint;
    [SerializeField, Min(0.01f)] private float detectionRadius = 1.5f;
    [SerializeField] private LayerMask enemyLayer;

    /// <summary>
    /// Busca al enemigo más cercano al punto de detección.
    /// </summary>
    public bool TryGetClosestEnemy(out GameObject enemy)
    {
        enemy = null;

        Vector3 center = detectionPoint != null
            ? detectionPoint.position
            : transform.position;

        Collider[] detectedColliders = Physics.OverlapSphere(
        center,
        detectionRadius,
        enemyLayer,
        QueryTriggerInteraction.Collide
        );

        if (detectedColliders.Length == 0)
            return false;

        float _closestDistance = float.MaxValue;

        foreach (Collider detectedCollider in detectedColliders)
        {
            Vector3 closestPoint = detectedCollider.ClosestPoint(center);

            float distance = (
                closestPoint - center
            ).sqrMagnitude;

            if (distance >= _closestDistance)
                continue;

            _closestDistance = distance;

            enemy = detectedCollider.attachedRigidbody != null
                ? detectedCollider.attachedRigidbody.gameObject
                : detectedCollider.gameObject;
        }

        return enemy != null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = detectionPoint != null
            ? detectionPoint.position
            : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, detectionRadius);
    }
}
}
