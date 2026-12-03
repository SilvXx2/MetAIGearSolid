using UnityEngine;

public interface IPatrolRouteStrategy
{
    int GetInitialIndex(Transform agent, Transform[] waypoints, int closestIndex, float waypointThreshold);
    PatrolStepResult GetNextWaypoint(int currentIndex, Transform[] waypoints);
    void Reset();
}

public abstract class PatrolRouteStrategyBase : IPatrolRouteStrategy
{
    public virtual void Reset() { }

    public int GetInitialIndex(Transform agent, Transform[] waypoints, int closestIndex, float waypointThreshold)
    {
        if (waypoints == null || waypoints.Length == 0) return -1;

        int index = Mathf.Clamp(closestIndex, 0, waypoints.Length - 1);
        if (waypoints.Length > 1 && IsAgentAtWaypoint(agent, waypoints[index], waypointThreshold))
        {
            return AdvanceFromInitialIndex(index, waypoints);
        }

        return index;
    }

    public abstract PatrolStepResult GetNextWaypoint(int currentIndex, Transform[] waypoints);

    protected abstract int AdvanceFromInitialIndex(int index, Transform[] waypoints);

    private static bool IsAgentAtWaypoint(Transform agent, Transform waypoint, float threshold)
    {
        if (agent == null || waypoint == null) return false;
        Vector3 toWp = waypoint.position - agent.position;
        toWp.y = 0f;
        return toWp.sqrMagnitude <= threshold * threshold;
    }
}
