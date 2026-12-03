using UnityEngine;

public class RangedProjectileFireMechanism : MonoBehaviour, IWeaponFireMechanism
{
    [Header("Disparo de Proyectiles")]
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private Vector3 fallbackMuzzleOffset = new Vector3(0.24f, 0.25f, 0.95f);
    [SerializeField] private float muzzleForwardPadding = 0.45f;
    [SerializeField] private float projectileSpeed = 20f;
    [SerializeField] private float projectileLifetime = 2.5f;

    public Vector3 GetMuzzlePosition(Transform attacker)
    {
        if (muzzlePoint != null)
        {
            return muzzlePoint.position + muzzlePoint.forward * muzzleForwardPadding;
        }

        return attacker != null ? attacker.TransformPoint(fallbackMuzzleOffset) : transform.position;
    }

    public bool ExecuteFire(Transform attacker, Transform target, Vector3 aimDirection, float damage, LayerMask obstacleMask)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{name}: falta asignar projectilePrefab en RangedProjectileFireMechanism.", this);
            return false;
        }

        Vector3 spawnPosition = GetMuzzlePosition(attacker);
        Vector3 direction = ResolveHorizontalDirection(spawnPosition, attacker, target, aimDirection);

        EnemyProjectile projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.LookRotation(direction));
        projectile.Initialize(attacker, direction, damage, obstacleMask, projectileSpeed, projectileLifetime);
        return true;
    }

    private static Vector3 ResolveHorizontalDirection(Vector3 spawnPosition, Transform attacker, Transform target, Vector3 aimDirection)
    {
        Vector3 direction = aimDirection;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f && target != null)
        {
            direction = target.position - spawnPosition;
            direction.y = 0f;
        }

        if (direction.sqrMagnitude <= 0.0001f && attacker != null)
        {
            direction = attacker.forward;
            direction.y = 0f;
        }

        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
    }
}
