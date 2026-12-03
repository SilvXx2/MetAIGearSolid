using UnityEngine;

public class PingPongPatrolStrategy : PatrolRouteStrategyBase
{
    private int direction = 1;

    public override void Reset()
    {
        direction = 1;
    }

    protected override int AdvanceFromInitialIndex(int index, Transform[] waypoints)
    {
        direction = index >= waypoints.Length - 1 ? -1 : 1;
        return index + direction;
    }

    public override PatrolStepResult GetNextWaypoint(int currentIndex, Transform[] waypoints)
    {
        if (waypoints == null || waypoints.Length <= 1)
        {
            return new PatrolStepResult(Mathf.Max(0, currentIndex), false);
        }

        bool reachedEndpoint = false;
        if (currentIndex >= waypoints.Length - 1)
        {
            direction = -1;
            reachedEndpoint = true;
        }
        else if (currentIndex <= 0)
        {
            direction = 1;
            reachedEndpoint = true;
        }

        bool metadataPause = PatrolPointMetadata.ShouldPauseAt(waypoints[currentIndex]);
        int nextIndex = Mathf.Clamp(currentIndex + direction, 0, waypoints.Length - 1);
        return new PatrolStepResult(nextIndex, reachedEndpoint || metadataPause);
    }
}
