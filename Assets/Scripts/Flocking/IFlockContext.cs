using UnityEngine;

public interface IFlockContext : IEnemyContext
{
    ISteering FlockingSteering { get; }
    Transform Leader { get; }
    float LeaderStoppingDistance { get; }
    float RegroupDistance { get; }
    FlockProfile ActiveFlockProfile { get; }

    void ApplyFlockProfile(FlockProfile profile);
    void PropagateFlockAlert();
}

