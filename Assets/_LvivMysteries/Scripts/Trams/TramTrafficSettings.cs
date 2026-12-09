using UnityEngine;
namespace LvivMysteries.Trams
{
    [CreateAssetMenu(menuName="Lviv Mysteries/Tram traffic settings")]
    public sealed class TramTrafficSettings:ScriptableObject
    {
        public bool productionEnabled;public float firstDelay=12,minimumHeadway=75,maximumHeadway=120,cruiseSpeed=3.5f,acceleration=1.4f,braking=2.2f,volume=.7f;public int seed=17031;
        public static TramTrafficSettings Load()=>Resources.Load<TramTrafficSettings>("Trams/TrafficSettings");
    }
}
