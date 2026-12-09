using UnityEngine;

namespace LvivMysteries
{
    [CreateAssetMenu(menuName="Lviv Mysteries/Exploration configuration")]
    public sealed class ExplorationConfiguration:ScriptableObject
    {
        // Release only after the input AND full360 art/occlusion gates pass.
        public bool cameraControlsReleased;
        public bool completeInteriorSurfaces;
        public bool navigationEnabled;
        public bool preparedOldTownEnabled;
        public float tapDistanceDp=8,tapSeconds=.25f,yawDegreesPerDp=.30f,pitchDegreesPerDp=.22f;
        public static ExplorationConfiguration Load()
        {
            var value=Resources.Load<ExplorationConfiguration>("Exploration/Settings");
            if(value)return value;value=CreateInstance<ExplorationConfiguration>();value.hideFlags=HideFlags.DontSave;return value;
        }
    }
    public enum WorldGestureOwner { World, UI }
    public struct WorldPointerGesture
    {
        public int id;public bool active,dragged,suppressed,rightSide;
        public WorldGestureOwner owner;public Vector2 start,previous;public double started;
        public void Begin(int pointer,Vector2 position,double now,bool ui,bool right)
        {id=pointer;active=true;dragged=suppressed=false;owner=ui?WorldGestureOwner.UI:WorldGestureOwner.World;start=previous=position;started=now;rightSide=right;}
        public Vector2 Move(Vector2 position,float threshold)
        {if((position-start).sqrMagnitude>threshold*threshold)dragged=true;var delta=position-previous;previous=position;return delta;}
        public bool End(Vector2 position,double now,float threshold,float maxSeconds,bool uiAtRelease)
        {Move(position,threshold);bool tap=active&&owner==WorldGestureOwner.World&&!dragged&&!suppressed&&!uiAtRelease&&now-started<=maxSeconds;active=false;return tap;}
    }
}
