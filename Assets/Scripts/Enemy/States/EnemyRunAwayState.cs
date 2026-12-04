using UnityEngine;

public class EnemyRunAwayState : IState, IDescribedState
{
    private readonly IEnemyContext context;
    private readonly IFlockContext flockContext;
    private readonly float safeDistance;
    private readonly HideSteering hideSteering;

    private float loseTimer;
    private Vector3 lastTargetPos;
    private Vector3 targetVelocity;

    public HideSteering HideBehavior => hideSteering;

    public EnemyRunAwayState(IEnemyContext context, float safeDistance = 12f, LayerMask obstacleMask = default)
    {
        this.context = context;
        this.flockContext = context as IFlockContext;
        this.safeDistance = safeDistance;

        LayerMask mask = (obstacleMask.value != 0)
            ? obstacleMask
            : (context.Avoidance != null ? context.Avoidance.ObstacleMask : LayerMask.GetMask("Enemy"));

        hideSteering = new HideSteering(
            agentTransform: context.Transform,
            obstacleMask: mask,
            scanRadius: 16f,
            coverOffset: 1.5f,
            slowingDistance: 3f,
            arrivalThreshold: 0.8f);
    }

    public string StatusLabel
    {
        get
        {
            string baseLabel = flockContext != null
                ? $"MANADA · {flockContext.ActiveFlockProfile.DisplayMode}"
                : "HUYENDO · HIDE/EVADE";
            return StateLabelFormatter.WithNavigation(baseLabel, context.PathNavigator);
        }
    }

    public NpcAlertLevel AlertLevel => NpcAlertLevel.Fleeing;

    public void Enter()
    {
        loseTimer = 0f;
        flockContext?.ApplyFlockProfile(FlockProfile.PanicScatter);

        if (context.Vision?.Target != null)
        {
            lastTargetPos = context.Vision.Target.position;
            targetVelocity = Vector3.zero;
        }
    }

    public void Update()
    {
        Transform target = context.Vision?.Target;
        if (target == null)
        {
            context.StateMachine.ChangeState(context.PatrolState);
            return;
        }

        if (context.Vision.CanSeeTarget)
        {
            loseTimer = 0f;
        }
        else
        {
            loseTimer += Time.deltaTime;
            if (loseTimer >= context.LoseTargetTime)
            {
                context.StateMachine.ChangeState(context.IdleState ?? context.PatrolState);
                return;
            }
        }

        if (Time.deltaTime > 0f)
        {
            targetVelocity = (target.position - lastTargetPos) / Time.deltaTime;
            targetVelocity.y = 0f;
            lastTargetPos = target.position;
        }

        Vector3 toTarget = target.position - context.Transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance >= safeDistance && !context.Vision.CanSeeTarget)
        {
            context.StateMachine.ChangeState(context.IdleState ?? context.PatrolState);
            return;
        }

        // Calculamos Hide/Evade puro (sin Avoidance todavía) para combinarlo con la dispersión del Flocking
        Vector3 hideVelocity = hideSteering.CalculateHideDirection(
            targetPosition: target.position,
            targetVelocity: targetVelocity,
            agentSpeed: context.ChaseSpeed,
            avoidanceSensor: null);

        Vector3 flockScatter = flockContext?.FlockingSteering != null
            ? flockContext.FlockingSteering.GetDir()
            : Vector3.zero;

        Vector3 combinedDirection = hideVelocity;
        if (flockScatter.sqrMagnitude > 0.0025f)
        {
            combinedDirection = (combinedDirection + flockScatter * 0.9f).normalized * Mathf.Max(hideVelocity.magnitude, 0.45f);
        }

        float speedScale = Mathf.Clamp01(combinedDirection.magnitude);
        float currentSpeed = context.ChaseSpeed * speedScale;

        if (combinedDirection.sqrMagnitude > 0.0001f && currentSpeed > 0.05f)
        {
            // Prioridad estricta: Avoidance se aplica UNA SOLA VEZ al final para no empujar nunca contra paredes
            Vector3 desiredDir = combinedDirection.normalized;
            Vector3 moveDir = context.Avoidance != null
                ? context.Avoidance.GetSteeredDirection(desiredDir)
                : desiredDir;

            context.Mover.Move(moveDir, currentSpeed);
            context.Mover.Rotate(moveDir);
        }
        else
        {
            context.Mover.Move(Vector3.zero, 0f);

            if (toTarget.sqrMagnitude > 0.001f)
            {
                context.Mover.Rotate(-toTarget.normalized);
            }
        }
    }

    public void Exit()
    {
        loseTimer = 0f;
        context.Mover.Move(Vector3.zero, 0f);
    }
}
