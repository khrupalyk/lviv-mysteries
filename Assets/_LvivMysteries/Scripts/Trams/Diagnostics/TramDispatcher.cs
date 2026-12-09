#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    /// <summary>Ambient frequency is GAME DESIGN, not a claim of live Lviv service intervals.</summary>
    public sealed class TramDispatcher : MonoBehaviour
    {
        public TramRoute route;
        public TramVehicleController vehiclePrefab;
        [Tooltip("Rotation of values to show on destination signs. Use routes that actually use this track!")]
        public string[] routeNumbers = { "1", "2" };
        [Min(10f)] public float headwaySeconds = 95f;
        [Range(0f, 60f)] public float randomVariationSeconds = 18f;
        [Min(0f)] public float firstDepartureDelaySeconds = 4f;
        [Range(1, 4)] public int maximumActiveTrams = 2;
        [Min(12f)] public float minimumStartClearanceMeters = 23f;
        [Range(1f, 8f)] public float movementSpeedMetersPerSecond = 3.5f;
        public bool dispatchOnStart = true;
        private readonly List<TramVehicleController> _active = new List<TramVehicleController>();
        private float _timeUntilNext;
        private int _numberIndex;

        private void Start() => _timeUntilNext = firstDepartureDelaySeconds;
        private void Update()
        {
            if (!dispatchOnStart || route == null || vehiclePrefab == null) return;
            _timeUntilNext -= Time.deltaTime;
            if (_timeUntilNext > 0f) return;
            _active.RemoveAll(v => v == null);
            if (_active.Count >= maximumActiveTrams || !EntryClear())
            { _timeUntilNext = 1.0f; return; }
            string number = routeNumbers != null && routeNumbers.Length > 0
                ? routeNumbers[_numberIndex++ % routeNumbers.Length] : "1";
            TramVehicleController instance = Instantiate(vehiclePrefab, route.PositionAt(0f),
                Quaternion.LookRotation(route.TangentAt(0f)), transform);
            instance.Initialize(route, movementSpeedMetersPerSecond, number, Completed);
            _active.Add(instance);
            _timeUntilNext = Mathf.Max(10f, headwaySeconds +
                Random.Range(-randomVariationSeconds, randomVariationSeconds));
        }
        private bool EntryClear()
        {
            foreach (var v in _active)
                if (v != null && v.DistanceMeters < minimumStartClearanceMeters) return false;
            return true;
        }
        private void Completed(TramVehicleController tram) => _active.Remove(tram);
    }
}

#endif
