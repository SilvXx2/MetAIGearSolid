using UnityEngine;

// Estado 3 de SecurityCamera: Alarma activa con onda expansiva visual y transmisión continua a Guardias cercanos vía TacticalAlertBus.
public class CameraAlarmState : IState, IDescribedState
{
    private readonly ISecurityCameraContext context;
    private float alarmTimer;
    private float reBroadcastTimer;

    public CameraAlarmState(ISecurityCameraContext context)
    {
        this.context = context;
    }

    public string StatusLabel => "¡ALARMA! GUARDIAS EN CAMINO";
    public NpcAlertLevel AlertLevel => NpcAlertLevel.Hostile;

    public void Enter()
    {
        alarmTimer = Mathf.Max(0.5f, context.AlarmDuration);
        reBroadcastTimer = Mathf.Max(0.25f, context.ReBroadcastInterval);

        context.SetAlarmWaveActive(true);
        context.SetStatusLightColor(NpcAlertPalette.Hostile);

        int notified = context.BroadcastAlarm(context.LastKnownTargetPosition);
        Debug.Log($"[SecurityCamera] ¡ALARMA ACTIVADA! Posición transmitida a {notified} guardia(s) cercano(s).");
    }

    public void Update()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
        context.SetStatusLightColor(Color.Lerp(NpcAlertPalette.Hostile, Color.white, pulse * 0.5f));

        bool seesTarget = context.Vision != null && context.Vision.CanSeeTarget && context.Vision.Target != null;

        if (seesTarget)
        {
            context.LastKnownTargetPosition = context.Vision.Target.position;
            alarmTimer = Mathf.Max(0.5f, context.AlarmDuration);
            context.AimAtPosition(context.LastKnownTargetPosition, context.TrackRotationSpeed);

            reBroadcastTimer -= Time.deltaTime;
            if (reBroadcastTimer <= 0f)
            {
                reBroadcastTimer = Mathf.Max(0.25f, context.ReBroadcastInterval);
                context.BroadcastAlarm(context.LastKnownTargetPosition);
            }
        }
        else
        {
            context.AimAtPosition(context.LastKnownTargetPosition, context.TrackRotationSpeed * 0.6f);
            alarmTimer -= Time.deltaTime;
            if (alarmTimer <= 0f)
            {
                context.StateMachine.ChangeState(context.SweepState);
            }
        }
    }

    public void Exit()
    {
        context.SetAlarmWaveActive(false);
    }
}
