using UnityEngine;

namespace LvivMysteries
{
    // Describes authored view surfaces, not navigation or a claim of surveyed layout.
    public sealed class InteriorOrbitDefinition:MonoBehaviour
    {
        public SceneKind scene;public Vector2 size;public float height;
        public bool openSky;public int surfaceVersion=1;
    }
}
