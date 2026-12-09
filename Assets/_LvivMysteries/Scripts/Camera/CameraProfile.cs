using UnityEngine;

namespace LvivMysteries
{
    public enum CameraFocusPolicy { Player, Room }

    [CreateAssetMenu(menuName="Lviv Mysteries/Camera profile")]
    public sealed class CameraProfile:ScriptableObject
    {
        public SceneKind scene;
        public CameraFocusPolicy focusPolicy;
        public float yaw=45,pitch=38,size=14,minPitch=15,maxPitch=85,minSize=5,maxSize=24;
        public float followSeconds=.20f,orbitSeconds=.16f,resetSeconds=.40f;
        public float distance=90,nearClip=.3f,farClip=1000,roomVerticalBias;
        public Vector3 roomCenter=new(0,0,1.5f),worldOffset;

        public void SetDefaults(SceneKind kind)
        {
            // Extra depth keeps the lower near-plane edge above ground at15°
            // and tall roofs in front of the camera at85°, without changing zoom.
            minPitch=15;maxPitch=85;distance=90;
            scene=kind;bool outdoor=ChapterTwoMap.Outdoor(kind),mine=kind==SceneKind.CoffeeMine,cafe=kind==SceneKind.CoffeeCafe,chocolate=ChocolateQuest.IsScene(kind.ToString()),expansion=ChapterTwoMap.IsScene(kind.ToString());
            focusPolicy=!outdoor&&!mine&&kind!=SceneKind.ItalianCourtyard?CameraFocusPolicy.Room:CameraFocusPolicy.Player;
            size=chocolate?10.5f:mine?11:outdoor?14:kind==SceneKind.ItalianCourtyard?11:kind==SceneKind.ScientistsHall?14.8f:kind==SceneKind.PotockiGallery||kind==SceneKind.BookForumFestival?15:expansion?11.5f:cafe?12.5f:14.5f;
            minSize=Mathf.Max(outdoor?4:3,size*(outdoor?.4f:.3f));maxSize=size*1.6f;
            roomVerticalBias=kind==SceneKind.ItalianCourtyard?0:kind==SceneKind.ScientistsHall?4.8f:expansion?4.4f:chocolate?2.2f:cafe?1.4f:3.5f;
            worldOffset=outdoor?Vector3.right*4:Vector3.zero;
        }

        public static CameraProfile Load(SceneKind scene)
        {
            var value=Resources.Load<CameraProfile>("Exploration/CameraProfiles/"+scene);
            if(value)return value;
            value=CreateInstance<CameraProfile>();value.hideFlags=HideFlags.DontSave;value.SetDefaults(scene);return value;
        }
    }

    public static class CameraMath
    {
        public static float Wrap(float yaw)=>Mathf.Repeat(yaw,360);
        public static float FiniteOr(float value,float fallback)=>float.IsFinite(value)?value:fallback;
        public static int SpriteDirection(float worldHeading,float cameraYaw)=>Mathf.RoundToInt((worldHeading-Mathf.DeltaAngle(45,cameraYaw))/45f)&7;
        public static Vector3 GroundDirection(Quaternion rotation,Vector2 input)
        {
            var forward=rotation*Vector3.forward;forward.y=0;forward.Normalize();var right=rotation*Vector3.right;right.y=0;right.Normalize();input=Vector2.ClampMagnitude(input,1);return forward*input.y+right*input.x;
        }
    }
}
