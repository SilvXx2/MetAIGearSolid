using UnityEngine;

public class EnemyObstacleAvoidanceSensor : MonoBehaviour, IAvoidanceSensor
{
    [SerializeField] private float detectionRadius = 3.5f;
    [SerializeField] private float clearanceRadius = 1.4f;
    [SerializeField] private float avoidanceWeight = 2.5f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private Vector3 sensorOffset = new Vector3(0f, 0.5f, 0f);
    [SerializeField] private float steeringSmoothSpeed = 14f;
    [SerializeField] private int maxBufferHits = 24;

    private Collider[] hitBuffer;
    private int currentObstacleId = 0;
    private float currentAvoidanceSign = 1f;

    private Vector3 smoothedSteeredDir;
    private bool hasSmoothedDir;
    private Vector3 lastDesiredDir;
    private Vector3 lastSteeredDir;
    private Vector3 lastObstaclePos;
    private bool hasDetectedObstacle;

    public LayerMask ObstacleMask => obstacleMask;

    private void Awake()
    {
        EnsureHitBuffer();
    }

    public Vector3 GetSteeredDirection(Vector3 desiredDirection)
    {
        desiredDirection.y = 0f;
        if (desiredDirection.sqrMagnitude <= 0.0001f)
        {
            hasSmoothedDir = false;
            hasDetectedObstacle = false;
            return Vector3.zero;
        }

        EnsureHitBuffer();

        Vector3 origin = transform.position + sensorOffset;
        Vector3 normalizedDesired = desiredDirection.normalized;

        int hitCount = Physics.OverlapSphereNonAlloc(origin, detectionRadius, hitBuffer, obstacleMask, QueryTriggerInteraction.Ignore);

        Collider closestCollider = null;
        Vector3 closestThreatPoint = Vector3.zero;
        float minForwardDist = float.MaxValue;
        float clearanceSqr = clearanceRadius * clearanceRadius;

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = hitBuffer[i];
            if (col == null || col.transform.root == transform.root) continue;

            Vector3 surfacePoint = col.ClosestPoint(origin);
            Vector3 toSurface = surfacePoint - origin;
            toSurface.y = 0f;

            float forwardDist = Vector3.Dot(toSurface, normalizedDesired);
            if (forwardDist <= 0.05f || forwardDist > detectionRadius) continue;

            Vector3 lateralToSurface = toSurface - normalizedDesired * forwardDist;
            if (lateralToSurface.sqrMagnitude > clearanceSqr) continue;

            if (forwardDist < minForwardDist)
            {
                minForwardDist = forwardDist;
                closestCollider = col;
                closestThreatPoint = surfacePoint;
            }
        }

        if (closestCollider == null)
        {
            currentObstacleId = 0;
            hasDetectedObstacle = false;
            lastDesiredDir = normalizedDesired;
            Vector3 clearDir = SmoothDirection(normalizedDesired);
            lastSteeredDir = clearDir;
            return clearDir;
        }

        hasDetectedObstacle = true;
        lastObstaclePos = closestThreatPoint;

        Vector3 lateralRight = Vector3.Cross(Vector3.up, normalizedDesired).normalized;
        int obstacleId = closestCollider.GetInstanceID();
        if (currentObstacleId != obstacleId)
        {
            currentObstacleId = obstacleId;
            // Usamos el punto de superficie más cercano (no bounds.center) para manejar correctamente paredes largas
            Vector3 toThreat = closestThreatPoint - origin;
            toThreat.y = 0f;
            float sideDot = Vector3.Dot(toThreat, lateralRight);
            float preferredSign = sideDot >= 0f ? -1f : 1f;
            currentAvoidanceSign = ChooseClearLateralSign(origin, lateralRight, preferredSign);
        }

        Vector3 lateralAvoidDir = lateralRight * currentAvoidanceSign;
        Vector3 awayFromSurface = origin - closestThreatPoint;
        awayFromSurface.y = 0f;
        Vector3 surfaceNormalPush = awayFromSurface.sqrMagnitude > 0.0001f ? awayFromSurface.normalized : lateralAvoidDir;

        float urgency = 1f - Mathf.Clamp01(minForwardDist / detectionRadius);
        float forwardWeight = Mathf.Lerp(1f, 0.12f, urgency);
        float lateralWeight = avoidanceWeight * Mathf.Lerp(0.8f, 1.65f, urgency);
        float pushWeight = urgency * 0.9f;

        Vector3 rawFinalDirection = (normalizedDesired * forwardWeight + lateralAvoidDir * lateralWeight + surfaceNormalPush * pushWeight).normalized;
        Vector3 finalDirection = SmoothDirection(rawFinalDirection);

        lastDesiredDir = normalizedDesired;
        lastSteeredDir = finalDirection;

        return finalDirection;
    }

    private float ChooseClearLateralSign(Vector3 origin, Vector3 lateralRight, float preferredSign)
    {
        if (obstacleMask.value == 0) return preferredSign;

        float probeDistance = clearanceRadius + 0.9f;
        Vector3 preferredDir = lateralRight * preferredSign;
        bool preferredBlocked = Physics.Raycast(origin, preferredDir, probeDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        if (!preferredBlocked) return preferredSign;

        bool oppositeBlocked = Physics.Raycast(origin, -preferredDir, probeDistance, obstacleMask, QueryTriggerInteraction.Ignore);
        return oppositeBlocked ? preferredSign : -preferredSign;
    }

    private Vector3 SmoothDirection(Vector3 targetDirection)
    {
        if (!hasSmoothedDir || steeringSmoothSpeed <= 0f || Time.deltaTime <= 0f)
        {
            smoothedSteeredDir = targetDirection;
            hasSmoothedDir = true;
            return targetDirection;
        }

        // Si hay un giro abrupto (> 120°), evita pasar por cero y gira limpiamente
        if (Vector3.Dot(smoothedSteeredDir, targetDirection) < -0.5f)
        {
            smoothedSteeredDir = targetDirection;
            return targetDirection;
        }

        float blend = 1f - Mathf.Exp(-steeringSmoothSpeed * Time.deltaTime);
        smoothedSteeredDir = Vector3.Slerp(smoothedSteeredDir, targetDirection, blend).normalized;
        return smoothedSteeredDir;
    }

    private void EnsureHitBuffer()
    {
        if (hitBuffer == null || hitBuffer.Length == 0)
        {
            hitBuffer = new Collider[Mathf.Max(8, maxBufferHits)];
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + sensorOffset;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.2f);
        Gizmos.DrawWireSphere(origin, detectionRadius);

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Gizmos.color = new Color(0f, 1f, 1f, 0.35f);
        Gizmos.DrawLine(origin + right * clearanceRadius, origin + right * clearanceRadius + forward * detectionRadius);
        Gizmos.DrawLine(origin - right * clearanceRadius, origin - right * clearanceRadius + forward * detectionRadius);

        if (!Application.isPlaying) return;

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(origin, lastDesiredDir * 2f);

        if (hasDetectedObstacle)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(lastObstaclePos, 0.2f);
            Gizmos.DrawLine(origin, lastObstaclePos);

            Gizmos.color = Color.magenta;
            Gizmos.DrawRay(origin, lastSteeredDir * 2.5f);
        }
    }
}
