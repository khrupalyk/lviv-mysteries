#if UNITY_EDITOR
using System;
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    /// <summary>Moves a two-section tram with realistic bending on tight curves and stop dwell.</summary>
    public sealed class TramVehicleController : MonoBehaviour
    {
        [Header("Geometry (metres)")]
        public Transform frontSection;
        public Transform rearSection;
        public Transform flexibleConnector;
        [Min(1f)] public float halfCentreSpacing = 4.3f;
        public TextMesh frontRouteSign;
        public TramDoors[] doors;

        [Header("Speed and safety")]
        [Min(0.5f)] public float cruiseSpeedMetersPerSecond = 3.5f;
        [Min(0.25f)] public float acceleration = 1.4f;
        [Min(0.25f)] public float braking = 2.2f;
        public bool yieldToPedestrians = true;
        [Min(1f)] public float pedestrianLookAhead = 7.5f;

        private TramRoute _route;
        private Action<TramVehicleController> _onFinish;
        private float _distance, _speed, _dwellRemaining;
        private int _nextStop;
        private bool _initialized;
        private readonly Collider[] _hits = new Collider[32];
        public TramRoute Route => _route;
        public float DistanceMeters => _distance;
        public bool IsDwelling => _dwellRemaining > 0f;

        public void Initialize(TramRoute route, float speed, string routeNumber,
            Action<TramVehicleController> completed = null)
        {
            _route = route;
            if (_route != null && !_route.Valid) _route.Rebuild();
            if (_route == null || !_route.Valid)
            {
                Debug.LogWarning("Tram route has fewer than two valid points.", this);
                return;
            }
            cruiseSpeedMetersPerSecond = Mathf.Max(0.5f, speed);
            _onFinish = completed;
            _distance = 0f; _speed = 0f; _nextStop = 0;
            _dwellRemaining = 0f; _initialized = true;
            if (frontRouteSign != null) frontRouteSign.text = routeNumber;
            if (_route.stops != null)
            {
                foreach (var stop in _route.stops)
                    if (stop != null) stop.Bind(_route);
                Array.Sort(_route.stops, (a, b) => a == null ? 1 :
                    b == null ? -1 : a.routeDistanceMeters.CompareTo(b.routeDistanceMeters));
            }
            SetDoors(false);
            GetComponent<TramAudio>()?.Begin();
            UpdateVisuals();
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Mathf.Min(Time.deltaTime, 0.075f);
            if (_dwellRemaining > 0f)
            {
                _dwellRemaining -= dt;
                if (_dwellRemaining <= 0f)
                {
                    SetDoors(false); _nextStop++;
                    GetComponent<TramAudio>()?.Chime();
                    GetComponent<TramAudio>()?.SetStopped(false);
                }
                UpdateVisuals(); return;
            }

            TramStopMarker next = null;
            if (_route.stops != null && _nextStop < _route.stops.Length)
                next = _route.stops[_nextStop];
            if (next != null && next.routeDistanceMeters < _distance - 0.1f)
            { _nextStop++; next = null; }

            float target = cruiseSpeedMetersPerSecond;
            if (next != null)
            {
                float remaining = next.routeDistanceMeters - _distance;
                float stoppingDistance = _speed * _speed / (2f * Mathf.Max(braking, 0.01f)) + 0.6f;
                if (remaining < stoppingDistance + 1.0f)
                    target = Mathf.Min(target, Mathf.Sqrt(Mathf.Max(0f, 2f * braking * remaining)));
            }
            if (yieldToPedestrians && IsPedestrianOnTracksAhead()) target = 0f;
            _speed = Mathf.MoveTowards(_speed, target, (target < _speed ? braking : acceleration) * dt);
            float travel = _speed * dt;

            if (next != null && next.routeDistanceMeters - _distance <= travel + 0.075f)
            {
                _distance = next.routeDistanceMeters;
                _speed = 0f;
                _dwellRemaining = Mathf.Max(0.5f, next.dwellSeconds);
                SetDoors(true);
                GetComponent<TramAudio>()?.SetStopped(true);
            }
            else _distance += travel;
            UpdateVisuals();
            // Extra 5 m lets both body sections clear the map edge before despawn.
            if (_distance > _route.LengthMeters + halfCentreSpacing + 5f)
            { _onFinish?.Invoke(this); Destroy(gameObject); }
        }

        private bool IsPedestrianOnTracksAhead()
        {
            // Future tram path, not the surrounding sidewalk: no false stops from nearby crowds.
            // The tram nose is ahead of the centre by half-section spacing PLUS half a car.
            // Test the entire upcoming path after the nose, rather than a point inside the tram.
            float noseDistance = _distance + halfCentreSpacing + 4.2f;
            float testDistance = noseDistance + pedestrianLookAhead * 0.5f;
            Vector3 test = _route.PositionAt(testDistance);
            Vector3 tangent = _route.TangentAt(testDistance);
            Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up);
            int count = Physics.OverlapBoxNonAlloc(test + Vector3.up * 1.0f,
                new Vector3(0.9f, 1f, pedestrianLookAhead * 0.5f), _hits, rot, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit == null || hit.transform.IsChildOf(transform)) continue;
                if (hit.CompareTag("Player") || hit.GetComponentInParent<TramPedestrianMarker>() != null)
                    return true;
            }
            return false;
        }

        private void SetDoors(bool open)
        {
            if (doors == null) return;
            foreach (var door in doors) if (door != null) door.SetOpen(open);
        }

        private void UpdateVisuals()
        {
            if (_route == null) return;
            Vector3 front = _route.PositionAt(_distance + halfCentreSpacing);
            Vector3 rear = _route.PositionAt(_distance - halfCentreSpacing);
            transform.position = 0.5f * (front + rear);
            if (frontSection != null)
            {
                frontSection.position = front;
                frontSection.rotation = Quaternion.LookRotation(_route.TangentAt(_distance + halfCentreSpacing));
            }
            if (rearSection != null)
            {
                rearSection.position = rear;
                rearSection.rotation = Quaternion.LookRotation(_route.TangentAt(_distance - halfCentreSpacing));
            }
            if (flexibleConnector != null)
            {
                // Accordion spans near the two car bodies; it flexes on corners.
                Vector3 from = front - _route.TangentAt(_distance + halfCentreSpacing) * 3.95f;
                Vector3 to = rear + _route.TangentAt(_distance - halfCentreSpacing) * 3.95f;
                flexibleConnector.position = 0.5f * (from + to) + Vector3.up * 1.75f;
                Vector3 delta = from - to;
                if (delta.sqrMagnitude > 0.01f)
                    flexibleConnector.rotation = Quaternion.LookRotation(delta);
                Vector3 size = flexibleConnector.localScale;
                flexibleConnector.localScale = new Vector3(size.x, size.y,
                    Mathf.Clamp(delta.magnitude, 0.30f, 2.2f));
            }
        }
    }
}

#endif
