public readonly struct FlockProfile
{
    public readonly bool Enabled;
    public readonly float SeparationWeight;
    public readonly float CohesionWeight;
    public readonly float AlignmentWeight;
    public readonly float LeaderWeight;
    public readonly string DisplayMode;

    public FlockProfile(
        bool enabled,
        float separationWeight,
        float cohesionWeight,
        float alignmentWeight,
        float leaderWeight,
        string displayMode)
    {
        Enabled = enabled;
        SeparationWeight = separationWeight;
        CohesionWeight = cohesionWeight;
        AlignmentWeight = alignmentWeight;
        LeaderWeight = leaderWeight;
        DisplayMode = displayMode;
    }

    public static readonly FlockProfile LeaderFormation = new FlockProfile(
        enabled: true,
        separationWeight: 1.55f,
        cohesionWeight: 0.50f,
        alignmentWeight: 0.25f,
        leaderWeight: 2.60f,
        displayMode: "FORMACIÓN");

    public static readonly FlockProfile Regrouping = new FlockProfile(
        enabled: true,
        separationWeight: 1.35f,
        cohesionWeight: 1.15f,
        alignmentWeight: 0.35f,
        leaderWeight: 3.00f,
        displayMode: "REAGRUPANDO");

    public static readonly FlockProfile FreeSwarm = new FlockProfile(
        enabled: true,
        separationWeight: 1.50f,
        cohesionWeight: 1.00f,
        alignmentWeight: 1.00f,
        leaderWeight: 0.00f,
        displayMode: "MANADA");

    public static readonly FlockProfile PanicScatter = new FlockProfile(
        enabled: true,
        separationWeight: 2.20f,
        cohesionWeight: 0.00f,
        alignmentWeight: 0.30f,
        leaderWeight: 0.00f,
        displayMode: "DISPERSIÓN");

    public static readonly FlockProfile Disabled = new FlockProfile(
        enabled: false,
        separationWeight: 0f,
        cohesionWeight: 0f,
        alignmentWeight: 0f,
        leaderWeight: 0f,
        displayMode: "INACTIVO");
}
