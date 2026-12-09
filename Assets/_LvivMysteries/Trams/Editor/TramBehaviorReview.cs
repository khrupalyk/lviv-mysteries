using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using LvivMysteries.Trams;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        public static void RunTramBehavior(){SessionState.SetBool(Key+"TramBehavior",true);Run();}
        static void TramPlace(Vector3 p){Root.player.enabled=false;Root.player.transform.position=p;Root.player.enabled=true;Physics.SyncTransforms();}
        static void TramCall(string method)=>typeof(GameUI).GetMethod(method,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(Root.ui,null);
        static string TramQuestSignature()=>string.Join("|",GameState.Current.chapterFlags)+JsonUtility.ToJson(GameState.Current.chapterTwo)+string.Join("|",GameState.Current.chocolateFlags);
        static void BuildTramBehaviorSteps()
        {
            steps=new();Add(Clear);Add(()=>
            {
                Directory.CreateDirectory(TramFolder+"/TRAM-04");var t=Root.Trams;Assert(t,"Tram coordinator bound");t.ReviewFreeze=true;t.ReviewDispatchEnabled=false;t.SendMessage("OnApplicationFocus",true);var r=TramNetworkCatalog.Load().routes[0];var stop=r.stops.First(s=>s.name=="Площа Ринок");float target=stop.distance-8.8f;var side=Vector3.Cross(Vector3.up,r.Forward(target));TramPlace(TramStandingPoint(r,target));string state=TramQuestSignature();t.Preview(0,target-35);int bells=t.Bells;var seen=new HashSet<TramPhase>();float dwellBegin=-1,dwellEnd=-1;
                t.Preview(0,target);var body=t.VehicleTransform(0).GetComponent<TramModel>().front;
                Assert(!t.BlocksPlayerStep(body.TransformPoint(new Vector3(2.5f,0,7)),body.right*-2),"Pedestrian ahead of the nose retains crossing priority");
                Assert(!t.BlocksPlayerStep(body.TransformPoint(new Vector3(1.6f,0,0)),body.right*.4f),"Pedestrian within a predicted envelope can retreat");
                Assert(t.BlocksPlayerStep(body.TransformPoint(new Vector3(2.2f,0,0)),body.right*-1),"Motor rejects entry into the occupied sweep");
                var crossingFrom=body.TransformPoint(new Vector3(2.2f,0,0));var crossingStep=body.right*-1;
                Assert(MeasuredAllocations.RequireZero(()=>t.BlocksPlayerStep(crossingFrom,crossingStep),120,"Warm motor swept clearance")==0,"Motor turn prediction is allocation-free");
                t.Preview(0,target-35);
                for(int i=0;i<1350;i++){t.ReviewStep(1/30f);var phase=t.Phase(0);seen.Add(phase);if(phase==TramPhase.Dwelling&&dwellBegin<0)dwellBegin=t.ActiveSeconds;if(phase==TramPhase.Closing&&dwellEnd<0)dwellEnd=t.ActiveSeconds;}
                Assert(seen.Contains(TramPhase.Braking)&&seen.Contains(TramPhase.Opening)&&seen.Contains(TramPhase.Dwelling)&&seen.Contains(TramPhase.Closing)&&seen.Contains(TramPhase.Departing),"Full mapped-stop state sequence");Assert(dwellEnd-dwellBegin>=11.9f&&dwellEnd-dwellBegin<12.2f,"Twelve-second dwell after opening");Assert(t.Bells==bells+1,"One discrete departure bell");Assert(t.DoorBlend(0)<.01f&&t.VehicleDistance(0)>target+5,"Doors closed and tram departed");
                t.Preview(0,target-35);Vector3 actor=r.Sample(target-20);TramPlace(actor);Vector3 original=Root.player.transform.position;
                for(int i=0;i<600;i++)t.ReviewStep(1/30f);Assert(t.VehicleSpeed(0)<.02f,"Tram yields to actual player capsule");Assert(new Vector2(Root.player.transform.position.x-original.x,Root.player.transform.position.z-original.z).magnitude<.001f,"Waiting tram never pushes or teleports player");
                var hit=new Collider[16];int overlaps=Physics.OverlapCapsuleNonAlloc(original+Vector3.up*.45f,original+Vector3.up*1.35f,.45f,hit,TramSystem.BodyMask,QueryTriggerInteraction.Ignore);Assert(overlaps==0,"No actual tram-body/player overlap");float stopped=t.VehicleDistance(0);TramPlace(actor+side*5);for(int i=0;i<150;i++)t.ReviewStep(1/30f);Assert(t.VehicleDistance(0)>stopped+2,"Tram resumes once crossing clears");
                Assert(t.GetComponentsInChildren<AudioSource>(true).Length==4,"Four prewarmed tram audio sources");Assert(t.GetComponentsInChildren<AudioSource>(true).All(a=>a.clip&&a.clip.loadState==AudioDataLoadState.Loaded&&a.spatialBlend==1),"Original spatial audio clips loaded");var listener=UnityEngine.Object.FindAnyObjectByType<AudioListener>();Assert(listener&&Vector2.Distance(new Vector2(listener.transform.position.x,listener.transform.position.z),new Vector2(Root.player.transform.position.x,Root.player.transform.position.z))<.01f,"Listener remains with player");
                float viewClock=t.ActiveSeconds;Root.StartOverview();t.ReviewStep(.05f);Assert(t.ActiveSeconds>viewClock&&(Root.worldCamera.cullingMask&TramSystem.BodyMask)!=0,"Overview keeps live traffic ticking and visible");Assert(t.GetComponentsInChildren<MeshRenderer>().All(r=>r.enabled),"Overview leaves live tram renderers enabled");Root.EndOverview();Clear();
                float before=t.ActiveSeconds;Root.ui.ShowNotice("ОГЛЯД ТРАМВАЯ","Діалог не зупиняє рух міста.");t.ReviewStep(.05f);Assert(t.ActiveSeconds>before,"Dialogue permits city traffic");Clear();TramCall("ShowPause");before=t.ActiveSeconds;var pose=t.VehicleTransform(0).position;t.ReviewStep(.1f);Assert(t.ActiveSeconds==before&&t.VehicleTransform(0).position==pose,"Pause freezes clock and pose");Clear();Root.ui.ShowJournal();before=t.ActiveSeconds;t.ReviewStep(.1f);Assert(t.ActiveSeconds==before,"Notebook freezes traffic");TramCall("ShowDistrictMap");t.ReviewStep(.1f);Assert(t.ActiveSeconds==before,"Nested map preserves suspended traffic");Clear();
                t.SendMessage("OnApplicationFocus",false);before=t.ActiveSeconds;t.ReviewStep(.1f);Assert(t.ActiveSeconds==before,"Focus loss freezes traffic");t.SendMessage("OnApplicationFocus",true);t.SendMessage("OnApplicationPause",true);t.ReviewStep(.1f);Assert(t.ActiveSeconds==before,"Application suspension freezes traffic");t.SendMessage("OnApplicationPause",false);t.ReviewStep(.05f);Assert(t.ActiveSeconds>before&&t.ActiveSeconds-before<.1f,"Resume has no schedule catch-up");
                t.Preview(0,target-35);float distance=t.VehicleDistance(0);t.ReviewStep(10);Assert(t.VehicleDistance(0)-distance<.36f,"Frame stall does not teleport a vehicle");
                Assert(state==TramQuestSignature(),"Traffic, doors, clocks and UI never grant quest rewards");DianaTramChecks.Run();Assert(state==TramQuestSignature(),"Existing fictional ticket case checks preserve gameplay state");
                TramPlace(TramStandingPoint(r,target));t.Preview(0,target-35);for(int i=0;i<30;i++)t.ReviewStep(1/30f);long allocations=MeasuredAllocations.RequireZero(()=>t.ReviewStep(.001f),120,"Warm tram movement/safety");Assert(allocations==0,"Warm tram simulation is allocation-free");
                TramCapture("behavior-after-stop");File.WriteAllText(TramFolder+"/TRAM-04/behavior.json",JsonUtility.ToJson(new TramBehaviorResult{pass=true,assertions=assertions,dwellSeconds=dwellEnd-dwellBegin,steadyTramManagedBytes=allocations,playerPushed=false,questStatePreserved=true,pixel8Accessed=false},true));SessionState.SetBool(Key+"TramBehavior",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
        [Serializable] sealed class TramBehaviorResult {public bool pass,playerPushed,questStatePreserved,pixel8Accessed;public int assertions;public float dwellSeconds;public long steadyTramManagedBytes;}
    }
}
