using UnityEngine;

public class LoopPatrolStrategy : PatrolRouteStrategyBase
{
    private readonly int pauseEveryNWaypoints;
    private int visitedCount;

    public LoopPatrolStrategy(int pauseEveryNWaypoints = 2)
    {
        this.pauseEveryNWaypoints = Mathf.Max(0, pauseEveryNWaypoints);
    }

    public override void Reset()
    {
        visitedCount = 0;
    }

    protected override int AdvanceFromInitialIndex(int index, Transform[] waypoints)
    {
        return (index + 1) % waypoints.Length;
    }

    public override PatrolStepResult GetNextWaypoint(int currentIndex, Transform[] waypoints)
    {
        if (waypoints == null || waypoints.Length <= 1)
        {
            return new PatrolStepResult(Mathf.Max(0, currentIndex), false);
        }

        visitedCount++;
        bool periodicPause = pauseEveryNWaypoints > 0 && (visitedCount % pauseEveryNWaypoints == 0);
        bool metadataPause = PatrolPointMetadata.ShouldPauseAt(waypoints[currentIndex]);
        int nextIndex = (currentIndex + 1) % waypoints.Length;

        return new PatrolStepResult(nextIndex, periodicPause || metadataPause);
    }
}
