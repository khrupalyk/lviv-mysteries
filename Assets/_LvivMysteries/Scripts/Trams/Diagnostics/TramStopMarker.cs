#if UNITY_EDITOR
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    public sealed class TramStopMarker : MonoBehaviour
    {
        public string displayName = "Площа Ринок";
        [Min(0f)] public float dwellSeconds = 12f;
        [Tooltip("Read-only at runtime; refreshed when trams initialize. Based on mapped track position.")]
        public float routeDistanceMeters;
        public Transform passengerWaitingArea;

        public void Bind(TramRoute route)
        {
            if (route != null && route.Valid) routeDistanceMeters = route.NearestDistance(transform.position);
        }
    }
}

#endif
