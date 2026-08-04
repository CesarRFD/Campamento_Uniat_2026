using UnityEngine;

public class EnemyVision : MonoBehaviour
{
    public Transform Player;

    public float ViewDistance = 10f;

    public bool CanSeePlayer()
    {
        if (Player == null)
            return false;

        return Vector3.Distance(transform.position, Player.position) <= ViewDistance;
    }
}
