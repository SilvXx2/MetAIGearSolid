using System.Collections.Generic;
using UnityEngine;

public class FlockingManager : MonoBehaviour, ISteering
{
    public int maxBoids = 20;
    public float radius = 6f;
    public LayerMask maskBoids = ~0;
    [SerializeField] private float directionSmoothSpeed = 10f;

    private Collider[] _colls;
    private List<IBoid> _boids;
    private IBoid _self;
    private IFlockingBehaviour[] _behaviours;
    private SeparationBehaviour _separation;
    private CohesionBehaviour _cohesion;
    private AlignmentBehaviour _alignment;
    private LeaderBehaviour _leader;
    private Vector3 _smoothedDir;
    private FlockProfile _activeProfile = FlockProfile.FreeSwarm;

    public IReadOnlyList<IBoid> CurrentNeighbors => _boids;
    public FlockProfile ActiveProfile => _activeProfile;

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        int capacity = Mathf.Max(4, maxBoids);
        _colls = new Collider[capacity];
        _self = GetComponent<IBoid>();
        _behaviours = GetComponents<IFlockingBehaviour>();
        _separation = GetComponent<SeparationBehaviour>();
        _cohesion = GetComponent<CohesionBehaviour>();
        _alignment = GetComponent<AlignmentBehaviour>();
        _leader = GetComponent<LeaderBehaviour>();
        _boids = new List<IBoid>(capacity);
    }

    public void ApplyProfile(FlockProfile profile)
    {
        if (_behaviours == null) Initialize();

        _activeProfile = profile;
        if (_separation != null) _separation.multiplier = profile.SeparationWeight;
        if (_cohesion != null) _cohesion.multiplier = profile.CohesionWeight;
        if (_alignment != null) _alignment.multiplier = profile.AlignmentWeight;
        if (_leader != null) _leader.multiplier = profile.LeaderWeight;
    }

    public void RefreshNeighbors()
    {
        if (_colls == null || _boids == null || _behaviours == null)
        {
            Initialize();
        }

        _boids.Clear();
        int mask = maskBoids.value != 0 ? maskBoids.value : ~0;
        int count = Physics.OverlapSphereNonAlloc(transform.position, radius, _colls, mask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (_colls[i] == null) continue;
            var boid = _colls[i].GetComponent<IBoid>() ?? _colls[i].GetComponentInParent<IBoid>();
            if (boid == null || boid == _self) continue;
            if (!_boids.Contains(boid))
            {
                _boids.Add(boid);
            }
        }
    }

    public Vector3 GetDir()
    {
        RefreshNeighbors();

        if (!_activeProfile.Enabled)
        {
            _smoothedDir = Vector3.zero;
            return Vector3.zero;
        }

        Vector3 dir = Vector3.zero;
        for (int i = 0; i < _behaviours.Length; i++)
        {
            if (_behaviours[i] == null) continue;
            dir += _behaviours[i].GetDir(_boids, _self);
        }

        dir.y = 0f;
        // Acotamos a magnitud 1 sin inflar ruidos mínimos para evitar vibraciones cuando la manada está equilibrada
        Vector3 targetDir = dir.sqrMagnitude > 0.0025f ? Vector3.ClampMagnitude(dir, 1f) : Vector3.zero;

        if (directionSmoothSpeed > 0f && Time.deltaTime > 0f)
        {
            float blend = 1f - Mathf.Exp(-directionSmoothSpeed * Time.deltaTime);
            _smoothedDir = Vector3.Lerp(_smoothedDir, targetDir, blend);
        }
        else
        {
            _smoothedDir = targetDir;
        }

        return _smoothedDir.sqrMagnitude > 0.0025f ? _smoothedDir : Vector3.zero;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}

