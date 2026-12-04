using UnityEngine;

public interface ISecurityCameraContext
{
    StateMachine StateMachine { get; }
    IVisionSensor Vision { get; }

    float SweepHalfAngle { get; }
    float SweepSpeed { get; }
    float EdgePauseDuration { get; }

    float LockOnDuration { get; }
    float LockDecayRate { get; }
    float TrackRotationSpeed { get; }

    float AlarmDuration { get; }
    float ReBroadcastInterval { get; }

    IState SweepState { get; }
    IState LockOnState { get; }
    IState AlarmState { get; }

    Vector3 LastKnownTargetPosition { get; set; }

    float GetCurrentYawOffset();
    void SetYawOffset(float yawOffsetDegrees);
    void AimAtPosition(Vector3 worldPosition, float degreesPerSecond);
    int BroadcastAlarm(Vector3 targetPosition);
    void SetAlarmWaveActive(bool active);
    void SetStatusLightColor(Color color);
}
