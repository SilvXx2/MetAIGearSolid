using UnityEngine;

// Estado 1 de SecurityCamera: Barrido automático continuo entre límites con pausa breve de enfoque en los extremos.
public class CameraSweepState : IState, IDescribedState
{
    private readonly ISecurityCameraContext context;
    private float currentYawOffset;
    private float sweepDirection = 1f;
    private float edgePauseTimer;

    public CameraSweepState(ISecurityCameraContext context)
    {
        this.context = context;
    }

    public string StatusLabel => "CÁMARA · BARRIDO";
    public NpcAlertLevel AlertLevel => NpcAlertLevel.Calm;

    public void Enter()
    {
        currentYawOffset = Mathf.Clamp(context.GetCurrentYawOffset(), -context.SweepHalfAngle, context.SweepHalfAngle);
        edgePauseTimer = 0f;
        context.SetAlarmWaveActive(false);
        context.SetStatusLightColor(NpcAlertPalette.Calm);
    }

    public void Update()
    {
        if (context.Vision != null && context.Vision.CanSeeTarget)
        {
            if (context.Vision.Target != null)
            {
                context.LastKnownTargetPosition = context.Vision.Target.position;
            }

            context.StateMachine.ChangeState(context.LockOnState);
            return;
        }

        if (edgePauseTimer > 0f)
        {
            edgePauseTimer -= Time.deltaTime;
            return;
        }

        float halfAngle = Mathf.Max(5f, context.SweepHalfAngle);
        currentYawOffset += sweepDirection * context.SweepSpeed * Time.deltaTime;

        if (currentYawOffset >= halfAngle)
        {
            currentYawOffset = halfAngle;
            sweepDirection = -1f;
            edgePauseTimer = context.EdgePauseDuration;
        }
        else if (currentYawOffset <= -halfAngle)
        {
            currentYawOffset = -halfAngle;
            sweepDirection = 1f;
            edgePauseTimer = context.EdgePauseDuration;
        }

        context.SetYawOffset(currentYawOffset);
    }

    public void Exit()
    {
        edgePauseTimer = 0f;
    }
}
