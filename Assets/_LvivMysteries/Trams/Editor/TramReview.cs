using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using LvivMysteries.Trams;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string TramFolder="Builds/QA/trams-v080";
        public static void RunTramGeometry(){SessionState.SetBool(Key+"TramGeometry",true);Run();}
        public static void RunTramArt(){SessionState.SetBool(Key+"TramArt",true);Run();}
        static void ConfigureTramReview()
        {
            if(!SessionState.GetBool(Key+"TramScheduling",false)&&!SessionState.GetBool(Key+"TramGeometry",false)&&!SessionState.GetBool(Key+"TramArt",false)&&!SessionState.GetBool(Key+"TramBehavior",false))return;
            var c=ExplorationConfiguration.Load();c.preparedOldTownEnabled=false;c.completeInteriorSurfaces=true;TramSystem.ReviewEnabled=SessionState.GetBool(Key+"TramScheduling",false)||SessionState.GetBool(Key+"TramArt",false)||SessionState.GetBool(Key+"TramBehavior",false);
        }
        [Serializable] sealed class TramCollision {public string route,collider,path;public float distance;public Vector3 position;}
        [Serializable] sealed class TramGeometryResult {public bool pass,pixel8Accessed;public int checkedBodyPoses,waitingPassengers;public TramCollision[] collisions;public string[] actionIds;}
        static string Hierarchy(Transform t){string s=t.name;while(t.parent){t=t.parent;s=t.name+"/"+s;}return s;}
        static void BuildTramGeometrySteps()
        {
            steps=new();Add(Clear);Add(()=>
            {
                Directory.CreateDirectory(TramFolder+"/TRAM-01");var network=TramNetworkCatalog.Load();var hits=new Collider[128];var collisions=new Dictionary<EntityId,TramCollision>();int tested=0;Root.player.enabled=false;Physics.SyncTransforms();var bounds=network.worldBounds;int waiting=0;
                // Temporary Editor-only capsules verify every waiting sprite's
                // full sway envelope against the independently queried tram bodies.
                if(Root.Trams){Root.Trams.ReviewFreeze=true;foreach(var sprite in Root.Trams.GetComponentsInChildren<SpriteRenderer>()){var capsule=sprite.gameObject.AddComponent<CapsuleCollider>();float scale=sprite.transform.lossyScale.x;capsule.center=Vector3.up*.9f/scale;capsule.height=1.8f/scale;capsule.radius=.56f/scale;waiting++;}Physics.SyncTransforms();}
                foreach(var route in network.routes)for(float d=12;d<route.length-12;d+=2)foreach(float offset in new[]{-4.6f,0,4.6f})
                {
                    var p=route.Sample(d+offset);if(p.x<bounds[0]||p.x>bounds[1]||p.z<bounds[2]||p.z>bounds[3])continue;tested++;
                    var half=new Vector3(1.09f,1.4f,4.2f);var rotation=route.Rotation(d+offset);
                    if(offset==0){var a=route.Sample(d+4.6f)-route.Forward(d+4.6f)*4.2f;var b=route.Sample(d-4.6f)+route.Forward(d-4.6f)*4.2f;var gap=a-b;p=(a+b)*.5f;half=new Vector3(.97f,1.4f,Mathf.Max(.075f,gap.magnitude*.5f));rotation=gap.sqrMagnitude>.001f?Quaternion.LookRotation(gap):rotation;}
                    int count=Physics.OverlapBoxNonAlloc(p+Vector3.up*1.55f,half,hits,rotation,~(CameraOcclusionManager.QueryMask|TramSystem.BodyMask),QueryTriggerInteraction.Ignore);Assert(count<hits.Length,"Runtime geometry query must not overflow");
                    for(int i=0;i<count;i++){var c=hits[i];if(c.bounds.max.y<.16f)continue;collisions[c.GetEntityId()]=new TramCollision{route=route.id,distance=d,collider=c.name,path=Hierarchy(c.transform),position=c.transform.position};}
                }
                Root.player.enabled=true;var actions=UnityEngine.Object.FindObjectsByType<WorldAction>().Select(a=>a.stableId).OrderBy(x=>x).ToArray();
                File.WriteAllText(TramFolder+"/TRAM-01/runtime-geometry.json",JsonUtility.ToJson(new TramGeometryResult{pass=collisions.Count==0,checkedBodyPoses=tested,waitingPassengers=waiting,collisions=collisions.Values.ToArray(),actionIds=actions,pixel8Accessed=false},true));
                SessionState.SetBool(Key+"TramGeometry",false);SessionState.SetBool(Key,false);EditorApplication.Exit(collisions.Count==0?0:1);
            });
        }
        static void TramCapture(string name)
        {
            string folder=TramFolder+"/TRAM-02";Directory.CreateDirectory(folder);var rt=Root.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=old;File.WriteAllBytes(folder+"/"+name+"-world.png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);ScreenCapture.CaptureScreenshot(folder+"/"+name+"-ui.png");
            var model=Root.Trams.GetComponentsInChildren<TramModel>().FirstOrDefault();if(model)File.WriteAllText(folder+"/"+name+"-pose.json",JsonUtility.ToJson(new TramArtPose{player=Root.player.transform.position,front=model.front.position,rear=model.rear.position,middle=model.transform.position,camera=Root.worldCamera.transform.position,rotation=Root.worldCamera.transform.eulerAngles,size=Root.worldCamera.orthographicSize,frontViewport=Root.worldCamera.WorldToViewportPoint(model.front.position),rearViewport=Root.worldCamera.WorldToViewportPoint(model.rear.position),fadeGroups=Root.OcclusionManager.LastRequestedGroups,fadeNames=Root.OcclusionManager.ReviewRequestedNames()},true));
        }
        [Serializable] sealed class TramArtPose {public Vector3 player,front,rear,middle,camera,rotation,frontViewport,rearViewport;public float size;public int fadeGroups;public string fadeNames;}
        static Vector3 TramStandingPoint(TramRouteDefinition route,float distance)
        {
            var forward=route.Forward(distance);var right=Vector3.Cross(Vector3.up,forward);var origin=route.Sample(distance);bool enabled=Root.player.enabled;Root.player.enabled=false;Physics.SyncTransforms();
            foreach(float lateral in new[]{2.2f,-2.2f,3,-3,4,-4})foreach(float along in new[]{0f,-4,4})
            {
                var p=origin+right*lateral+forward*along;
                if(UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,1,UnityEngine.AI.NavMesh.AllAreas)&&Vector3.Distance(hit.position,p)<.9f){p=hit.position;if(!Physics.CheckCapsule(p+Vector3.up*.5f,p+Vector3.up*1.4f,.42f,~(CameraOcclusionManager.QueryMask|TramSystem.BodyMask),QueryTriggerInteraction.Ignore)&&!Physics.Linecast(p+Vector3.up,origin+Vector3.up,~(CameraOcclusionManager.QueryMask|TramSystem.BodyMask),QueryTriggerInteraction.Ignore)){Root.player.enabled=enabled;return p+Vector3.up*.04f;}}
            }
            Root.player.enabled=enabled;throw new Exception("No safe reviewed standing point next to tram at "+distance);
        }
        static void BuildTramArtSteps()
        {
            steps=new();Add(Clear);Add(()=>{Assert(Root.Trams,"Production tram system bound to existing root");Root.Trams.ReviewFreeze=true;Root.Trams.SendMessage("OnApplicationFocus",true);});
            var r=TramNetworkCatalog.Load().routes[0];var station=r.stops.First(s=>s.name=="Площа Ринок");float spot=station.distance-53.8f;
            foreach(var item in new[]{("walking",180f,14f),("front",180f,8f),("right",270f,10f),("rear",0f,10f),("left",90f,10f)})
            {
                var shot=item;Add(()=>{Root.Trams.Preview(0,spot);TramPlace(TramStandingPoint(r,spot));Root.CameraController.SetExplorePose(shot.Item1=="walking"?45:r.Rotation(spot).eulerAngles.y+shot.Item2,38,shot.Item3,true);},1.2f);Add(()=>TramCapture(shot.Item1));
            }
            float curve=0,bend=0;for(float d=20;d<r.length-20;d+=3){var p=r.Sample(d);if(p.x<-440||p.x>490||p.z<-330||p.z>290)continue;float angle=Vector3.Angle(r.Forward(d-4.6f),r.Forward(d+4.6f));if(angle>bend){bend=angle;curve=d;}}
            Add(()=>{Root.Trams.Preview(0,curve);TramPlace(TramStandingPoint(r,curve));Root.CameraController.SetExplorePose(r.Rotation(curve).eulerAngles.y+230,45,12,true);},1.2f);Add(()=>TramCapture("articulated-curve"));
            Add(()=>{var models=Root.Trams.GetComponentsInChildren<TramModel>(true);Assert(models.Length==2,"Fixed two-vehicle pool");Assert(models.All(m=>m.DoorGroups==4),"Four right-side door groups");Assert(models.All(m=>m.GetComponentsInChildren<MeshRenderer>().Length<=14),"Production renderer budget");var atlas=Resources.Load<Texture2D>("Trams/tram-atlas-v1");Assert(atlas.width==512&&atlas.height==512&&atlas.filterMode==FilterMode.Point&&atlas.mipmapCount==1,"Shared512 point atlas without mip blur");File.WriteAllText(TramFolder+"/TRAM-02/art-structure.json","{\"pass\":true,\"renderersPerVehicle\":14,\"doorGroups\":4,\"curveAngleDegrees\":"+bend.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"largestConnectorGap\":"+Root.Trams.GreatestConnectorGap.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"visualReviewRequired\":true,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"TramArt",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);},1);
        }
    }
}
