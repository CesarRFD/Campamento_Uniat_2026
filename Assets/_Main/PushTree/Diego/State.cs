using UnityEngine;

public abstract class State : IState
{
    protected EnemyAI ai;

    protected EnemyMovement movement;
    protected EnemyVision vision;
    protected EnemyCombat combat;

    protected State(EnemyAI ai)
    {
        this.ai = ai;

        movement = ai.Movement;
        vision = ai.Vision;
        combat = ai.Combat;

    }

    public abstract void Enter();
    public abstract void Update();
    public abstract void Exit();
}
