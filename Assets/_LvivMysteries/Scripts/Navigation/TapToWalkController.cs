using UnityEngine;
using UnityEngine.AI;
namespace LvivMysteries
{
    public enum WalkCancelReason { None, Arrived, Manual, Modal, Focus, Travel, Invalid, Stuck }
    // Path steering only. GameRoot's existing CharacterController remains the sole motor.
    public sealed class TapToWalkController:MonoBehaviour
    {
        GameRoot game;NavMeshDataInstance instance;NavigationTargetMarker marker;NavMeshPath path;readonly Vector3[] corners=new Vector3[256];
        int count,index,replans;Vector3 destination,progressPosition;float progressSeconds;
        public bool Ready{get;private set;}public bool Active{get;private set;}public Vector3 Destination=>destination;
        public WalkCancelReason LastCancel{get;private set;}public int PathRequests{get;private set;}
        bool trafficHold;
        public bool TrafficHold=>trafficHold;
        public void SetTrafficHold(bool value){trafficHold=value;if(value){progressSeconds=0;progressPosition=game.player.transform.position;}}
        public void Bind(GameRoot root)
        {
            game=root;path=new NavMeshPath();var catalog=PreparedNavigationCatalog.Load();var entry=catalog?catalog.Find(root.sceneKind):null;
            if(catalog&&catalog.Valid(entry)){instance=NavMesh.AddNavMeshData(entry.data);Ready=instance.valid;}
            root.ManualMovement+=Manual;root.InputRouter.GesturesCancelled+=GestureCancel;
            root.Selection.GroundRequested+=Ground;
            marker=new GameObject("Navigation destination · original pixel ring").AddComponent<NavigationTargetMarker>();marker.transform.SetParent(transform,false);marker.Bind(this);
            if(!Ready)Debug.LogError("LVIV_NAVIGATION_INVALID "+root.sceneKind+"; Editor preparation required. No runtime bake is permitted.");
        }
        void Ground(Vector3 point)
        {
            if(game.CameraController.Preferences.tapToWalk&&!game.IsRiding&&!Request(point))
                game.ui.ShowNavigationFeedback("Не вдалося прокласти шлях. Обери інше місце.");
        }
        void Manual()=>Cancel(WalkCancelReason.Manual);
        void GestureCancel()=>Cancel(game&&game.overview?WalkCancelReason.Modal:WalkCancelReason.Focus);
        public void Cancel(WalkCancelReason reason){Active=false;LastCancel=reason;count=index=0;progressSeconds=0;}
        public bool Request(Vector3 point)
        {
            Cancel(WalkCancelReason.Invalid);replans=0;
            if(!Ready||!game.ExplorationInputAllowed||game.IsRiding||!Finite(point)||!NavigationTravelLimits.Contains(game.sceneKind,point))return false;
            var filter=new NavMeshQueryFilter{agentTypeID=0,areaMask=NavMesh.AllAreas};
            if(!NavMesh.SamplePosition(point,out var hit,1.2f,filter)||Mathf.Abs(hit.position.y-point.y)>1.2f||!NavigationTravelLimits.Contains(game.sceneKind,hit.position))return false;
            destination=hit.position;return Calculate();
        }
        // An entrance anchor can lie in a wall or just beyond the playable edge.
        // Route to a safe standing point in its existing interaction range.
        public bool RequestApproach(Vector3 point,float range)
        {
            Cancel(WalkCancelReason.Invalid);
            if(!Ready||!game.ExplorationInputAllowed||game.IsRiding||!Finite(point)||!float.IsFinite(range)||range<=.35f)return false;
            float reach=Mathf.Min(3,range-.35f);var position=game.player.transform.position;
            if(Vector3.Distance(position,point)<=reach&&Request(position))return true;
            if(Request(point)&&Vector3.Distance(destination,point)<=reach)return true;
            Cancel(WalkCancelReason.Invalid);
            var toward=position-point;toward.y=0;if(toward.sqrMagnitude<.01f)toward=Vector3.back;toward.Normalize();
            float angle=Mathf.Atan2(toward.x,toward.z);
            for(int ring=0;ring<2;ring++)for(int i=0;i<8;i++)
            {
                float yaw=angle+i*Mathf.PI/4,radius=reach*(ring==0?.7f:1);
                var candidate=point+new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw))*radius;
                if(Request(candidate)&&Vector3.Distance(destination,point)<=reach)return true;
                Cancel(WalkCancelReason.Invalid);
            }
            return false;
        }
        bool Calculate()
        {
            PathRequests++;if(!NavMesh.SamplePosition(game.player.transform.position,out var start,1.2f,NavMesh.AllAreas))return false;
            var filter=new NavMeshQueryFilter{agentTypeID=0,areaMask=NavMesh.AllAreas};
            if(!NavMesh.CalculatePath(start.position,destination,filter,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
            count=path.GetCornersNonAlloc(corners);if(count<1||count>=corners.Length){Cancel(WalkCancelReason.Invalid);return false;}
            var previous=game.player.transform.position;for(int i=0;i<count;i++){if(!NavigationTravelLimits.Segment(game.sceneKind,previous,corners[i])){Cancel(WalkCancelReason.Invalid);return false;}previous=corners[i];}
            index=count>1?1:0;progressPosition=game.player.transform.position;progressSeconds=0;LastCancel=WalkCancelReason.None;Active=true;return true;
        }
        public Vector3 Steering(float speed,float dt)
        {
            if(!Active)return Vector3.zero;
            if(!game.ExplorationInputAllowed||game.IsRiding){Cancel(WalkCancelReason.Modal);return Vector3.zero;}
            var position=game.player.transform.position;
            while(index<count)
            {
                var delta=corners[index]-position;float horizontal=new Vector2(delta.x,delta.z).magnitude;
                if(horizontal>.25f||Mathf.Abs(delta.y)>.65f)break;index++;
            }
            if(index>=count){Cancel(WalkCancelReason.Arrived);return Vector3.zero;}
            if(trafficHold){progressSeconds=0;progressPosition=position;}else progressSeconds+=Mathf.Max(0,dt);
            if(progressSeconds>=1)
            {
                if(Vector3.Distance(position,progressPosition)<.1f)
                {
                    if(replans++!=0||!Calculate())
                    {
                        Cancel(WalkCancelReason.Stuck);
                        game.ui.ShowNavigationFeedback("Шлях перекрито. Обери інший шлях або скористайся джойстиком.");
                        return Vector3.zero;
                    }
                }
                else{progressPosition=position;progressSeconds=0;}
            }
            var offset=corners[index]-position;offset.y=0;float distance=offset.magnitude;
            return distance>.0001f?offset/distance*Mathf.Min(1,distance/Mathf.Max(.001f,speed*dt)):Vector3.zero;
        }
        void Update(){if(Active&&(!game.ExplorationInputAllowed||game.IsRiding))Cancel(WalkCancelReason.Modal);}
        void OnApplicationFocus(bool focus){if(!focus)Cancel(WalkCancelReason.Focus);}
        void OnApplicationPause(bool pause){if(pause)Cancel(WalkCancelReason.Focus);}
        void OnDisable(){Cancel(WalkCancelReason.Focus);}
        void OnDestroy()
        {
            if(game){game.ManualMovement-=Manual;if(game.InputRouter)game.InputRouter.GesturesCancelled-=GestureCancel;if(game.Selection)game.Selection.GroundRequested-=Ground;}
            if(instance.valid)instance.Remove();
        }
        static bool Finite(Vector3 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z);
    }
}
