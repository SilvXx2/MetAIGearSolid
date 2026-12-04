using UnityEngine;

// Enemigo fijo de vigilancia: no hereda de EnemyController (ISP/LSP) al no requerir Rigidbody, Waypoints ni PathNavigator.
// Reutiliza StateMachine, EnemyLineOfSightSensor, VisionConeMeshRenderer y NpcStatusView.
public class SecurityCameraController : MonoBehaviour, ISecurityCameraContext, INpcStatusSource
{
    private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorPropertyId = Shader.PropertyToID("_EmissionColor");

    [Header("Barrido (CameraSweepState)")]
    [SerializeField, Range(10f, 150f)] private float sweepHalfAngle = 55f;
    [SerializeField] private float sweepSpeed = 32f;
    [SerializeField] private float edgePauseDuration = 0.6f;

    [Header("Fijación Progresiva (CameraLockOnState)")]
    [SerializeField] private float lockOnDuration = 1.15f;
    [SerializeField] private float lockDecayRate = 0.45f;
    [SerializeField] private float trackRotationSpeed = 120f;
    [SerializeField, Range(0f, 120f)] private float extraTrackMarginAngle = 35f;

    [Header("Alarma Táctica (CameraAlarmState)")]
    [SerializeField] private float alarmDuration = 5.0f;
    [SerializeField] private float reBroadcastInterval = 1.0f;
    [SerializeField] private float alertRadius = 32f;
    [SerializeField] private float alarmWaveVisualRadius = 11f;

    [Header("Referencias")]
    [SerializeField] private Transform pivotTransform;
    [SerializeField] private EnemyLineOfSightSensor visionSensor;
    [SerializeField] private RadioAlertWaveEffect alarmWaveEffect;
    [SerializeField] private Renderer statusLightRenderer;

    private Quaternion baseRotation;
    private MaterialPropertyBlock lightPropertyBlock;

    public StateMachine StateMachine { get; private set; }
    public IVisionSensor Vision => visionSensor;
    public Transform Transform => transform;

    public float SweepHalfAngle => sweepHalfAngle;
    public float SweepSpeed => sweepSpeed;
    public float EdgePauseDuration => edgePauseDuration;
    public float LockOnDuration => lockOnDuration;
    public float LockDecayRate => lockDecayRate;
    public float TrackRotationSpeed => trackRotationSpeed;
    public float AlarmDuration => alarmDuration;
    public float ReBroadcastInterval => reBroadcastInterval;

    public IState SweepState { get; private set; }
    public IState LockOnState { get; private set; }
    public IState AlarmState { get; private set; }

    public Vector3 LastKnownTargetPosition { get; set; }

    public string StatusLabel => StateMachine?.CurrentState is IDescribedState described
        ? described.StatusLabel
        : "CÁMARA";

    public NpcAlertLevel AlertLevel => StateMachine?.CurrentState is IDescribedState described
        ? described.AlertLevel
        : NpcAlertLevel.Calm;

    private Transform ActivePivot => pivotTransform != null ? pivotTransform : transform;

    private void Awake()
    {
        CacheComponents();
        baseRotation = ActivePivot.rotation;
        lightPropertyBlock = new MaterialPropertyBlock();

        StateMachine = new StateMachine();
        SweepState = new CameraSweepState(this);
        LockOnState = new CameraLockOnState(this);
        AlarmState = new CameraAlarmState(this);
    }

    private void Start()
    {
        StateMachine.Initialize(SweepState);
    }

    private void Update()
    {
        StateMachine.Update();
    }

    private void OnValidate()
    {
        CacheComponents();
    }

    private void CacheComponents()
    {
        if (pivotTransform == null) pivotTransform = transform;
        if (visionSensor == null) visionSensor = GetComponent<EnemyLineOfSightSensor>();
        if (alarmWaveEffect == null) alarmWaveEffect = GetComponent<RadioAlertWaveEffect>();
    }

    public float GetCurrentYawOffset()
    {
        float baseYaw = baseRotation.eulerAngles.y;
        float currentYaw = ActivePivot.rotation.eulerAngles.y;
        return Mathf.DeltaAngle(baseYaw, currentYaw);
    }

    public void SetYawOffset(float yawOffsetDegrees)
    {
        ActivePivot.rotation = baseRotation * Quaternion.Euler(0f, yawOffsetDegrees, 0f);
    }

    public void AimAtPosition(Vector3 worldPosition, float degreesPerSecond)
    {
        Vector3 toTarget = worldPosition - ActivePivot.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) return;

        float desiredWorldYaw = Quaternion.LookRotation(toTarget.normalized, Vector3.up).eulerAngles.y;
        float baseYaw = baseRotation.eulerAngles.y;
        float maxTrackAngle = Mathf.Min(175f, sweepHalfAngle + extraTrackMarginAngle);
        float clampedOffset = Mathf.Clamp(Mathf.DeltaAngle(baseYaw, desiredWorldYaw), -maxTrackAngle, maxTrackAngle);

        Quaternion targetRotation = baseRotation * Quaternion.Euler(0f, clampedOffset, 0f);
        ActivePivot.rotation = Quaternion.RotateTowards(ActivePivot.rotation, targetRotation, degreesPerSecond * Time.deltaTime);
    }

    public int BroadcastAlarm(Vector3 targetPosition)
    {
        return TacticalAlertBus.Broadcast(targetPosition, alertRadius);
    }

    public void SetAlarmWaveActive(bool active)
    {
        alarmWaveEffect?.SetWaveActive(active, alarmWaveVisualRadius);
    }

    public void SetStatusLightColor(Color color)
    {
        if (statusLightRenderer == null) return;
        if (lightPropertyBlock == null) lightPropertyBlock = new MaterialPropertyBlock();

        statusLightRenderer.GetPropertyBlock(lightPropertyBlock);
        lightPropertyBlock.SetColor(BaseColorPropertyId, color);
        lightPropertyBlock.SetColor(ColorPropertyId, color);
        lightPropertyBlock.SetColor(EmissionColorPropertyId, color * 2.2f);
        statusLightRenderer.SetPropertyBlock(lightPropertyBlock);
    }

    private void OnDrawGizmosSelected()
    {
        Transform pivot = pivotTransform != null ? pivotTransform : transform;
        Quaternion originRot = Application.isPlaying ? baseRotation : pivot.rotation;
        Vector3 origin = pivot.position + Vector3.up * 0.5f;

        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, alertRadius);

        float rayLength = visionSensor != null ? visionSensor.VisionDistance : 11f;
        Vector3 leftEdge = originRot * Quaternion.Euler(0f, -sweepHalfAngle, 0f) * Vector3.forward;
        Vector3 rightEdge = originRot * Quaternion.Euler(0f, sweepHalfAngle, 0f) * Vector3.forward;

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(origin, leftEdge * rayLength);
        Gizmos.DrawRay(origin, rightEdge * rayLength);
    }
}
