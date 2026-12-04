using UnityEngine;

public class FlockEnemyController : EnemyController, IBoid, IFlockContext
{
    [Header("Configuración de Flocking (Clase 12)")]
    [SerializeField] private FlockingManager flockingManager;
    [SerializeField] private Transform leader;
    [SerializeField] private float leaderStoppingDistance = 2.0f;
    [SerializeField] private float regroupDistance = 7.5f;

    [Header("Reacción al Ver al Jugador (LoS)")]
    [Tooltip("True = huye al ver al jugador (ej. ratones); False = persigue al jugador (ej. escoltas).")]
    [SerializeField] private bool fleeOnPlayerDetected = true;
    [SerializeField] private float safeDistance = 12f;

    public Vector3 Position => transform.position;
    public Vector3 Forward => transform.forward;

    public ISteering FlockingSteering => flockingManager;
    public Transform Leader => leader;
    public float LeaderStoppingDistance => leaderStoppingDistance;
    public float RegroupDistance => Mathf.Max(leaderStoppingDistance * 2f, regroupDistance);
    public FlockProfile ActiveFlockProfile => flockingManager != null ? flockingManager.ActiveProfile : FlockProfile.Disabled;

    public override IState AlertState => fleeOnPlayerDetected ? RunAwayState : ChaseState;
    protected override float SafeDistance => safeDistance;

    public void ApplyFlockProfile(FlockProfile profile)
    {
        flockingManager?.ApplyProfile(profile);
    }

    public void PropagateFlockAlert()
    {
        if (flockingManager == null || AlertState == null) return;

        flockingManager.RefreshNeighbors();
        var neighbors = flockingManager.CurrentNeighbors;
        if (neighbors == null) return;

        for (int i = 0; i < neighbors.Count; i++)
        {
            if (neighbors[i] is FlockEnemyController neighborBoid && neighborBoid != this)
            {
                neighborBoid.ReceiveFlockAlert();
            }
        }
    }

    private void ReceiveFlockAlert()
    {
        if (StateMachine == null || AlertState == null) return;
        if (StateMachine.CurrentState == PatrolState)
        {
            StateMachine.ChangeState(AlertState);
        }
    }

    protected override void Awake()
    {
        EnsureFlockingComponents();
        base.Awake();
    }

    protected override void InitializeStates()
    {
        base.InitializeStates();
        // LSP: asignamos EnemyFlockState como estado base de retorno para que al terminar de huir o perseguir vuelva al Flocking
        PatrolState = new EnemyFlockState(this);
    }

    private void EnsureFlockingComponents()
    {
        var separation = GetComponent<SeparationBehaviour>();
        if (separation == null)
        {
            separation = gameObject.AddComponent<SeparationBehaviour>();
        }

        var cohesion = GetComponent<CohesionBehaviour>();
        if (cohesion == null)
        {
            cohesion = gameObject.AddComponent<CohesionBehaviour>();
        }

        var alignment = GetComponent<AlignmentBehaviour>();
        if (alignment == null)
        {
            alignment = gameObject.AddComponent<AlignmentBehaviour>();
        }

        var leaderBehaviour = GetComponent<LeaderBehaviour>();
        if (leaderBehaviour == null)
        {
            leaderBehaviour = gameObject.AddComponent<LeaderBehaviour>();
        }

        if (flockingManager == null)
        {
            flockingManager = GetComponent<FlockingManager>();
            if (flockingManager == null)
            {
                flockingManager = gameObject.AddComponent<FlockingManager>();
            }
        }

        flockingManager.Initialize();
        if (leader != null)
        {
            leaderBehaviour.SetTarget(leader);
            flockingManager.ApplyProfile(FlockProfile.LeaderFormation);
        }
        else
        {
            flockingManager.ApplyProfile(FlockProfile.FreeSwarm);
        }
    }
}

