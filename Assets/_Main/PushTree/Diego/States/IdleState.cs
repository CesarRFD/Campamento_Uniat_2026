using UnityEngine;

public class IdleState : State
{
    float timer;

    const float waitTime = 3;

    public IdleState(EnemyAI ai) : base(ai)
    {

    }

    public override void Enter()
    {
        timer = waitTime;

        movement.Stop();
    }

    public override void Update()
    {
        if (vision.CanSeePlayer())
        {
            ai.ChangeState(ai.AttackState);
            return;
        }

        timer -= Time.deltaTime;

        if (timer <= 0)
        {
            ai.ChangeState(ai.PatrolState);
        }
    }

    public override void Exit()
    {
        
    }
}