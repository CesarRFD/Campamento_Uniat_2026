using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    public EnemyMovement Movement;
    public EnemyVision Vision;
    public EnemyCombat Combat;

    public Transform[] PatrolPoints;

    public Vector3 LastKnownPos;

    private IState currentState;

    public PatrolState PatrolState;
    public AttackState AttackState;
    public InvestigateState InvestigateState;
    public IdleState IdleState;

    void Awake()
    {
        PatrolState = new PatrolState(this);
        AttackState = new AttackState(this);
        InvestigateState = new InvestigateState(this);
        IdleState = new IdleState(this);
    }

    void Start()
    {
        ChangeState(PatrolState);
    }

    void Update()
    {
        currentState.Update();
    }
    

    public void ChangeState(IState newState)
    {
        currentState?.Exit();

        currentState = newState;

        currentState.Enter();
    }
}
