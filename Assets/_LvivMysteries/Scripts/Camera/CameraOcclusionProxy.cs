using UnityEngine;
namespace LvivMysteries
{
    // Dedicated query binding; never a physical gameplay collider.
    public sealed class CameraOcclusionProxy:MonoBehaviour { public int group;public CameraOcclusionManager manager; }
}
