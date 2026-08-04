using UnityEngine;

public class InvestigateState : State
{
    public InvestigateState(EnemyAI ai) : base(ai)
    {

    }

    public override void Enter()
    {
        movement.MoveTo(ai.LastKnownPos);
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
            ai.ChangeState(ai.IdleState);
        }
    }

    public override void Exit()
    {
        
    }
}
