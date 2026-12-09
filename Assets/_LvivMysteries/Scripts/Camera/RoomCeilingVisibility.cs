using UnityEngine;
namespace LvivMysteries
{
    // The existing scene is the floor boundary. A mine bay can narrow this volume.
    // Collision, stairs and clues stay active. A nonzero normal cuts away only
    // the foreground courtyard wing, retaining the far architectural elevation.
    public sealed class RoomCeilingVisibility:MonoBehaviour {public Bounds worldRoom;public Vector3 foregroundNormal;}
}
