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
        public static void RunTramScheduling(){SessionState.SetBool(Key+"TramScheduling",true);Run();}
        [Serializable] sealed class TramDeparture {public float clock;public int direction,service;public bool fallback;}
        [Serializable] sealed class TramSchedulingResult {public bool pass,pixel8Accessed;public int assertions,reservationScenarios;public float simulatedSeconds;public TramDeparture[] departures;}
        static bool TramBodiesOverlap(TramSystem t)
        {
            if(t.Phase(0)==TramPhase.Inactive||t.Phase(1)==TramPhase.Inactive)return false;
            var a=t.VehicleTransform(0).GetComponentsInChildren<BoxCollider>();var b=t.VehicleTransform(1).GetComponentsInChildren<BoxCollider>();
            foreach(var x in a)foreach(var y in b)if(Physics.ComputePenetration(x,x.transform.position,x.transform.rotation,y,y.transform.position,y.transform.rotation,out _,out float depth)&&depth>.005f)return true;return false;
        }
        static void BuildTramSchedulingSteps()
        {
            steps=new();Add(Clear);Add(()=>
            {
                Directory.CreateDirectory(TramFolder+"/TRAM-03");var t=Root.Trams;Assert(t,"Tram coordinator bound");t.ReviewFreeze=true;t.ReviewDispatchEnabled=false;t.SendMessage("OnApplicationFocus",true);var network=TramNetworkCatalog.Load();var r=network.routes[0];float target=r.stops.First(s=>s.name=="Площа Ринок").distance-8.8f;string signature=TramQuestSignature();
                t.Preview(0,target);var front=t.VehicleTransform(0).GetComponent<TramModel>().front;TramPlace(front.TransformPoint(new Vector3(1.7f,0,2.1f)));int bells=t.Bells;
                for(int i=0;i<900;i++)t.ReviewStep(1/30f);Assert(t.Phase(0)==TramPhase.Dwelling&&t.Bells==bells,"Blocked door zone prevents departure after dwell: phase="+t.Phase(0)+" doors="+t.DoorBlend(0)+" held="+t.VehicleHeld(0)+" at="+t.VehicleDistance(0)+" target="+target+" local="+front.InverseTransformPoint(Root.player.transform.position));
                TramPlace(TramStandingPoint(r,target)+Vector3.Cross(Vector3.up,r.Forward(target))*3);for(int i=0;i<90;i++)t.ReviewStep(1/30f);Assert(t.Bells==bells+1&&t.DoorBlend(0)<.01f,"Clear door zone closes and rings once");
                t.Preview(0,target);front=t.VehicleTransform(0).GetComponent<TramModel>().front;TramPlace(front.TransformPoint(new Vector3(1.7f,0,0)));bells=t.Bells;for(int i=0;i<600;i++)t.ReviewStep(1/30f);Assert(t.Bells==bells+1&&t.VehicleDistance(0)>target+5,"Waiting beside the solid middle wall does not block departure");
                float clock=t.ActiveSeconds;Root.StartLandmarkView(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,"РАТУША");t.ReviewStep(.05f);Assert(t.ActiveSeconds>clock,"Landmark inspection continues traffic");Root.EndOverview();Clear();
                // Real frustum rejection of the preferred gate must still permit
                // the other off-camera entry; no synthetic eligibility override.
                TramPlace(TramStandingPoint(r,target));t.EndDiagnostics();float viewer=r.NearestDistance(Root.player.transform.position),entry=12;foreach(float gate in r.gates){if(gate>viewer-140)break;entry=gate;}
                var cameraBefore=Root.CameraController.Capture();var gatePoint=r.Sample(entry);Root.worldCamera.transform.position=gatePoint+new Vector3(0,20,-20);Root.worldCamera.transform.LookAt(gatePoint);Root.worldCamera.orthographicSize=8;
                for(int i=0;i<390;i++)t.ReviewStep(1/30f);Assert(t.Phase(0)==TramPhase.Inactive&&t.Phase(1)!=TramPhase.Inactive,"Blocked preferred entry falls back to the eligible direction");t.EndDiagnostics();t.ReviewDispatchEnabled=false;Root.CameraController.Restore(cameraBefore);Root.CameraController.SetExplorePose(45,38,14,true);Root.CameraController.Tick(1,false);Root.CameraController.Tick(1,false);
                int tested=0;foreach(var conflict in network.conflicts)
                {
                    float da=Mathf.Max(12,conflict.minA-5),db=Mathf.Max(12,conflict.minB-5);var middle=r.Sample((conflict.minA+conflict.maxA)*.5f);TramPlace(middle+Vector3.Cross(Vector3.up,r.Forward((conflict.minA+conflict.maxA)*.5f))*7);t.PreviewBoth(da,db);bool held=false;
                    for(int i=0;i<7500;i++){t.ReviewStep(1/30f);Assert(!TramBodiesOverlap(t),"Articulated bodies never overlap at "+conflict.id);held|=t.VehicleHeld(0)||t.VehicleHeld(1);}
                    Assert(held,"Conflict reservation yields one vehicle: "+conflict.id);Assert((t.Phase(0)==TramPhase.Inactive||t.VehicleDistance(0)>conflict.maxA)&&(t.Phase(1)==TramPhase.Inactive||t.VehicleDistance(1)>conflict.maxB),"Both vehicles clear conflict without deadlock: "+conflict.id);tested++;
                }
                TramPlace(TramStandingPoint(r,target));Root.CameraController.SetExplorePose(45,38,14,true);t.EndDiagnostics();var events=new List<TramDeparture>();int count=t.Departures;float began=t.ActiveSeconds;
                for(int i=0;i<18000;i++)
                {
                    t.ReviewStep(1/30f);Assert(t.ActiveCount<=2,"Two-vehicle global cap");Assert(!TramBodiesOverlap(t),"Naturally dispatched cars remain separated");
                    if(t.Departures!=count){Assert(t.Departures==count+1,"One departure per coordinator tick");int direction=t.LastDepartedDirection;events.Add(new TramDeparture{clock=t.ActiveSeconds-began,direction=direction,service=t.VehicleService(direction),fallback=t.LastDispatchUsedFallback});count=t.Departures;}
                }
                Assert(events.Count>=5,"Production cadence continues for ten simulated active minutes");Near(events[0].clock,12,"Initial twelve-second dispatch",.1f);
                for(int i=1;i<events.Count;i++){float interval=events[i].clock-events[i-1].clock;Assert(interval>=74.99f&&interval<=120.1f,"Combined75–120 active-second headway");Assert(events[i].direction!=events[i-1].direction||events[i].fallback,"Directions alternate unless the preferred entry is blocked");}
                foreach(int d in new[]{0,1}){var services=events.Where(e=>e.direction==d).Select(e=>e.service).ToArray();Assert(services.Length>=2&&services.Distinct().Count()==2,"Both service numbers used in direction "+d);for(int i=1;i<services.Length;i++)Assert(services[i]!=services[i-1],"Service number alternates per direction");}
                Assert(signature==TramQuestSignature(),"Scheduling/reservations do not alter quests");File.WriteAllText(TramFolder+"/TRAM-03/scheduling.json",JsonUtility.ToJson(new TramSchedulingResult{pass=true,assertions=assertions,reservationScenarios=tested,simulatedSeconds=600,departures=events.ToArray(),pixel8Accessed=false},true));SessionState.SetBool(Key+"TramScheduling",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
    }
}
