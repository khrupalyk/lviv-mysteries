using UnityEngine;
namespace LvivMysteries
{
    // Dedicated landmark prefab: the local OSM footprint supplies the outer and courtyard rings.
    public class TownHallLandmark:MonoBehaviour
    {
        [SerializeField] bool geometryBuilt;
        void Awake(){if(geometryBuilt)return;WorldBuilder.HallGeometry(transform);geometryBuilt=true;}
    }
}
