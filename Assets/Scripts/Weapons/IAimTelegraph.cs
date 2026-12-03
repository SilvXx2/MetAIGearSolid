using UnityEngine;

public interface IAimTelegraph
{
    void UpdateAim(Vector3 origin, Vector3 targetPoint, float progress01, bool isLocked);
    void StopAim();
}
