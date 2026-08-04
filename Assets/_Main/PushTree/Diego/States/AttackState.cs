using UnityEngine;

public class AttackState : State
{
    public AttackState(EnemyAI ai) : base(ai)
    {

    }

    public override void Enter()
    {

    }

    public override void Update()
    {
        if (vision.CanSeePlayer())
        {
            ai.LastKnownPos = vision.Player.position;

            movement.MoveTo(vision.Player.position);

            combat.Attack();
        }
        else
        {
            ai.ChangeState(ai.InvestigateState);
        }
    }

    public override void Exit()
    {

    }
}
