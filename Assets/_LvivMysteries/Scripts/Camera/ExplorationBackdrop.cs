using UnityEngine;
namespace LvivMysteries
{
    // Original atmospheric illustration, not geographic geometry. Keeps the established
    // terrace skyline behind the view when orbiting; never covers gameplay or collision.
    [DefaultExecutionOrder(100)] public sealed class ExplorationBackdrop:MonoBehaviour
    {
        Camera worldCamera;
        void Start(){var root=FindAnyObjectByType<GameRoot>();if(root)worldCamera=root.worldCamera;}
        void LateUpdate()
        {
            if(!worldCamera)return;var rotation=worldCamera.transform.rotation;transform.rotation=rotation;
            float scale=Mathf.Max(worldCamera.orthographicSize/10.5f,worldCamera.orthographicSize*2*worldCamera.aspect/46f);
            transform.localScale=Vector3.one*scale;
            transform.position=new Vector3(0,0,1.5f)+rotation*Vector3.up*(10.2f*scale)+rotation*Vector3.forward*35;
        }
    }
}
