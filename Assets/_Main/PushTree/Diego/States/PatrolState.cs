using UnityEngine;

public class PatrolState : State
{
    private int currentPoint;

    public PatrolState(EnemyAI ai) : base(ai)
    {

    }

    public override void Enter()
    {
        movement.MoveTo(ai.PatrolPoints[currentPoint].position); 
    }

    public override void Update()
    {
        if (vision.CanSeePlayer())
        {
            ai.ChangeState(ai.AttackState);
            return;
        }

        if (movement.ReachedDestination())
        {
            currentPoint++;

            if (currentPoint >= ai.PatrolPoints.Length)
                currentPoint = 0;

            movement.MoveTo(ai.PatrolPoints[currentPoint].position);
        }
    }

    public override void Exit()
    {
        
    }
}
