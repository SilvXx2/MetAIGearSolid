using UnityEngine;

// Estado 2 de SecurityCamera: Sigue al intruso llenando el medidor de detección 0% -> 100%; si se cubre a tiempo, decae y vuelve al barrido.
public class CameraLockOnState : IState, IDescribedState
{
    private readonly ISecurityCameraContext context;
    private float detectionProgress;

    public CameraLockOnState(ISecurityCameraContext context)
    {
        this.context = context;
    }

    public string StatusLabel => $"FIJANDO OBJETIVO {Mathf.RoundToInt(Mathf.Clamp01(detectionProgress) * 100f)}%";
    public NpcAlertLevel AlertLevel => NpcAlertLevel.Suspicious;

    public void Enter()
    {
        detectionProgress = 0.05f;
        context.SetAlarmWaveActive(false);
        context.SetStatusLightColor(NpcAlertPalette.Suspicious);
    }

    public void Update()
    {
        bool seesTarget = context.Vision != null && context.Vision.CanSeeTarget && context.Vision.Target != null;

        if (seesTarget)
        {
            context.LastKnownTargetPosition = context.Vision.Target.position;
            context.AimAtPosition(context.LastKnownTargetPosition, context.TrackRotationSpeed);

            detectionProgress += Time.deltaTime / Mathf.Max(0.1f, context.LockOnDuration);

            float pulseSpeed = Mathf.Lerp(6f, 18f, Mathf.Clamp01(detectionProgress));
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            context.SetStatusLightColor(Color.Lerp(NpcAlertPalette.Suspicious, Color.white, pulse * 0.45f));

            if (detectionProgress >= 1f)
            {
                detectionProgress = 1f;
                context.StateMachine.ChangeState(context.AlarmState);
                return;
            }
        }
        else
        {
            // Contra-juego táctico: mantiene la última dirección sospechosa mientras el medidor decae
            context.AimAtPosition(context.LastKnownTargetPosition, context.TrackRotationSpeed * 0.5f);
            detectionProgress -= Time.deltaTime * Mathf.Max(0.05f, context.LockDecayRate);
            context.SetStatusLightColor(NpcAlertPalette.Suspicious);

            if (detectionProgress <= 0f)
            {
                detectionProgress = 0f;
                context.StateMachine.ChangeState(context.SweepState);
            }
        }
    }

    public void Exit()
    {
        detectionProgress = 0f;
    }
}
