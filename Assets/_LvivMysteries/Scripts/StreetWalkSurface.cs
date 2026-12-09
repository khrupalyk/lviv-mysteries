using UnityEngine;
namespace LvivMysteries
{
    // Only explicitly authored walkable slopes participate; roofs cannot become save spawns.
    public sealed class StreetWalkSurface:MonoBehaviour
    {
        public float halfWidth,near,far,rise;
        public bool Place(ref Vector3 position)
        {
            var local=transform.InverseTransformPoint(position);
            if(Mathf.Abs(local.x)>halfWidth||local.z<near||local.z>far)return false;
            local.y=Mathf.Lerp(rise,0,Mathf.InverseLerp(near,far,local.z))+.05f;position=transform.TransformPoint(local);return true;
        }
    }
}
