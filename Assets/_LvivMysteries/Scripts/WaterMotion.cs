using UnityEngine;
namespace LvivMysteries
{
    public class WaterMotion:MonoBehaviour
    {
        Vector3 origin;void Start(){origin=transform.localPosition;}
        void Update(){transform.localPosition=origin+Vector3.up*(Mathf.Sin(Time.time*2.3f)*.025f);}
    }
}
