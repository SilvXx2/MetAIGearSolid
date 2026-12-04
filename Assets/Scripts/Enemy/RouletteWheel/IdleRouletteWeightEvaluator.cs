using UnityEngine;

public class IdleRouletteWeightEvaluator
{
    private const float RecentAlertRadius = 28f;
    private const float RecentAlertWindowSeconds = 12f;
    private const float ForwardCheckDistance = 3.0f;
    private const float RatCheckRadius = 3.2f;

    private readonly IEnemyContext context;
    private readonly IWeaponStatusSource weaponStatus;
    private readonly Collider[] nearbyBuffer = new Collider[12];

    private Transform cachedPlayerTransform;
    private IPlayerContext cachedPlayerContext;

    public IdleRouletteWeightEvaluator(IEnemyContext context)
    {
        this.context = context;
        this.weaponStatus = context as IWeaponStatusSource;
    }

    // Opción 1: Inspección corta frontal — alta en calma total, cae si hay peligro o alerta reciente
    public float EvaluateNarrowScanWeight()
    {
        float proximity = GetTargetProximity01();
        bool recentAlert = HasRecentAlertInSector();
        bool targetRunning = proximity > 0.05f && IsTargetRunning();

        float weight = Mathf.Lerp(0.75f, 0.12f, proximity);
        if (recentAlert) weight -= 0.25f;
        if (targetRunning) weight -= 0.15f;

        return Mathf.Clamp(weight, 0.10f, 0.75f);
    }

    // Opción 2: Vigilancia activa 360° — sube con la cercanía del jugador, si corre o si sonó una alarma
    public float EvaluateAlertWideScanWeight()
    {
        float proximity = GetTargetProximity01();
        bool recentAlert = HasRecentAlertInSector();
        bool targetRunning = proximity > 0.05f && IsTargetRunning();

        float weight = Mathf.Lerp(0.15f, 0.70f, proximity);
        if (targetRunning) weight += 0.20f;
        if (recentAlert) weight += 0.25f;

        return Mathf.Clamp(weight, 0.15f, 0.95f);
    }

    // Opción 3: Ronda corta de pasos — sube si el corredor frontal está despejado y sin ratas cercanas; cae frente a muros o alerta alta
    public float EvaluateGuardStepWeight()
    {
        float proximity = GetTargetProximity01();
        bool recentAlert = HasRecentAlertInSector();

        if (!IsForwardCorridorClear() || HasNearbyAvoidableAgent())
        {
            return 0.12f;
        }

        float weight = Mathf.Lerp(0.65f, 0.22f, proximity);
        if (recentAlert) weight -= 0.18f;

        return Mathf.Clamp(weight, 0.12f, 0.65f);
    }

    // Opción 4 (Nueva): Chequeo de retaguardia 180° — sube si el jugador está a espaldas del guardia o si tiene poca munición
    public float EvaluateRearFlankCheckWeight()
    {
        float weight = 0.10f;
        float proximity = GetTargetProximity01();

        if (proximity > 0.05f && IsTargetBehindAgent())
        {
            weight += Mathf.Lerp(0.25f, 0.60f, proximity);
        }

        if (IsLowOnAmmo())
        {
            weight += 0.25f;
        }

        if (HasRecentAlertInSector())
        {
            weight += 0.15f;
        }

        return Mathf.Clamp(weight, 0.10f, 0.85f);
    }

    private float GetTargetProximity01()
    {
        if (context?.Vision?.Target == null || context.Transform == null)
        {
            return 0f;
        }

        Vector3 toTarget = context.Vision.Target.position - context.Transform.position;
        toTarget.y = 0f;
        float maxSenseRange = Mathf.Max(8f, context.Vision.VisionDistance * 1.8f);
        return 1f - Mathf.Clamp01(toTarget.magnitude / maxSenseRange);
    }

    private bool IsTargetBehindAgent()
    {
        if (context?.Vision?.Target == null || context.Transform == null)
        {
            return false;
        }

        Vector3 toTarget = context.Vision.Target.position - context.Transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) return false;

        Vector3 forward = context.Transform.forward;
        forward.y = 0f;
        return Vector3.Dot(forward.normalized, toTarget.normalized) < 0f;
    }

    private bool IsTargetRunning()
    {
        Transform target = context?.Vision?.Target;
        if (target == null) return false;

        if (cachedPlayerContext == null || cachedPlayerTransform != target)
        {
            cachedPlayerTransform = target;
            cachedPlayerContext = target.GetComponent<IPlayerContext>() ?? target.GetComponentInParent<IPlayerContext>();
        }

        return cachedPlayerContext?.StateMachine != null &&
               cachedPlayerContext.StateMachine.CurrentState == cachedPlayerContext.RunningState;
    }

    private bool IsLowOnAmmo()
    {
        if (weaponStatus == null || !weaponStatus.HasWeapon || weaponStatus.MaxAmmo <= 0)
        {
            return false;
        }

        return (float)weaponStatus.CurrentAmmo / weaponStatus.MaxAmmo <= 0.5f;
    }

    private bool HasRecentAlertInSector()
    {
        if (context?.Transform == null) return false;
        return TacticalAlertBus.HasRecentAlert(context.Transform.position, RecentAlertRadius, RecentAlertWindowSeconds);
    }

    private bool IsForwardCorridorClear()
    {
        if (context?.Transform == null || context.Avoidance == null)
        {
            return true;
        }

        LayerMask obstacleMask = context.Avoidance.ObstacleMask;
        if (obstacleMask.value == 0) return true;

        Vector3 origin = context.Transform.position + Vector3.up * 0.5f;
        Vector3 forward = context.Transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) return true;

        return !Physics.Raycast(origin, forward.normalized, ForwardCheckDistance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private bool HasNearbyAvoidableAgent()
    {
        if (context?.Transform == null) return false;

        Vector3 probeCenter = context.Transform.position + context.Transform.forward * 1.2f;
        int hitCount = Physics.OverlapSphereNonAlloc(probeCenter, RatCheckRadius, nearbyBuffer, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = nearbyBuffer[i];
            if (col == null || col.transform.root == context.Transform.root) continue;

            if (col.GetComponent<IAvoidableAgent>() != null || col.GetComponentInParent<IAvoidableAgent>() != null)
            {
                return true;
            }
        }

        return false;
    }
}
