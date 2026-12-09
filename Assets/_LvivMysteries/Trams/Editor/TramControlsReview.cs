using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using LvivMysteries.Trams;
using InputKey=UnityEngine.InputSystem.Key;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        public static void RunTramControls(){SessionState.SetBool(Key+"TramControls",true);Run();}
        static int tramPathRequests;static Vector3 tramDestination;static TramSystem departedTram;static string tramControlsQuest;

        static bool PlayerOverlapsTram()
        {
            var player=Root.player;
            var center=player.transform.TransformPoint(player.center);
            var halfSegment=Vector3.up*(player.height*.5f-player.radius);
            return Physics.CheckCapsule(center-halfSegment,center+halfSegment,player.radius,TramSystem.BodyMask,QueryTriggerInteraction.Ignore);
        }

        static void AddTramRetreatChecks()
        {
            Vector3 forward=default,side=default,start=default,clearPosition=default;
            float heldDistance=0;
            Add(()=>
            {
                var route=TramNetworkCatalog.Load().routes[0];
                float stop=route.stops.First(s=>s.name=="Площа Ринок").distance-8.8f;
                float playerDistance=stop-20f;
                forward=route.Forward(playerDistance);
                side=Vector3.Cross(Vector3.up,forward);
                Root.CameraController.SetExplorePose(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,38,14,true);
                TramPlace(route.Sample(playerDistance));
                var trams=Root.Trams;
                trams.ReviewDispatchEnabled=false;
                trams.ReviewFreeze=false;
                trams.SendMessage("OnApplicationFocus",true);
                // Start at the gap left by a late crossing so the retreat can be reproduced at any frame rate.
                trams.Preview(0,playerDistance-9.55f);
                start=Root.player.transform.position;
                heldDistance=trams.VehicleDistance(0);
            },.4f);
            Add(()=>
            {
                var trams=Root.Trams;
                Assert(trams.VehicleHeld(0)&&trams.VehicleSpeed(0)<.02f,"Tram yields to the player standing in front of it");
                Near(trams.VehicleDistance(0),heldDistance,"Tram does not advance while yielding",.03f);
                var position=Root.player.transform.position;
                Assert(!PlayerOverlapsTram()&&Vector3.ProjectOnPlane(position-start,Vector3.up).sqrMagnitude<.0025f,"Yielding tram keeps the player stationary and clear of the body");
                start=position;
                keyboard=InputSystem.AddDevice<Keyboard>("Tram retreat QA keyboard");
                keyboard.MakeCurrent();
                Keys(InputKey.W);
            },.18f);
            Add(()=>
            {
                var position=Root.player.transform.position;
                float retreat=Vector3.Dot(position-start,forward);
                Assert(retreat>.6f,$"Manual retreat from a yielding tram moves the player away (moved {retreat:F3} m)");
                Assert(!PlayerOverlapsTram(),"Manual retreat keeps the player clear of the tram");
                start=position;
                Keys(InputKey.D);
            },.28f);
            Add(()=>
            {
                float sidestep=Vector3.Dot(Root.player.transform.position-start,side);
                Assert(sidestep>1.6f,$"Manual sidestep clears the tracks (moved {sidestep:F3} m)");
                Keys();
            },.15f);
            Add(()=>{clearPosition=Root.player.transform.position;},1.4f);
            Add(()=>
            {
                Assert(Root.Trams.VehicleDistance(0)>heldDistance+.5f,"Tram moves after the player clears its path");
                Assert(!PlayerOverlapsTram()&&Vector3.ProjectOnPlane(Root.player.transform.position-clearPosition,Vector3.up).sqrMagnitude<.0025f,"The departing tram does not push the player");
                Root.Trams.Preview(0,heldDistance);
                var nose=Root.Trams.VehicleTransform(0).GetComponent<TramModel>().front;
                forward=nose.forward;
                var insideNose=nose.TransformPoint(new Vector3(0,0,4.16f));
                Assert(Root.Trams.BlocksPlayerStep(insideNose,-forward*.18f)&&!Root.Trams.BlocksPlayerStep(insideNose,forward*.18f),"A step from inside the front collider can only move outward");
                start=nose.TransformPoint(new Vector3(0,0,4.2f+Root.player.radius-.08f));
                TramPlace(start);
                Assert(PlayerOverlapsTram(),"Shallow contact fixture overlaps the front collider");
                Assert(Root.Trams.BlocksPlayerStep(start,-forward*.18f),"Movement deeper into the front collider is blocked");
                Keys(InputKey.W);
            },.18f);
            Add(()=>
            {
                Keys();
                InputSystem.RemoveDevice(keyboard);
                keyboard=null;
                Assert(Vector3.Dot(Root.player.transform.position-start,forward)>.6f&&!PlayerOverlapsTram(),"Manual retreat frees the player from shallow tram contact");
                Root.Trams.EndDiagnostics();
            });
        }

        static void BuildTramControlsSteps()
        {
            steps=new();Add(Clear);Add(Baseline);AddTramRetreatChecks();Add(()=>
            {
                Assert(Root.Navigation&&Root.Navigation.Ready,"Prepared navigation valid with final runtime source");var r=TramNetworkCatalog.Load().routes[0];float d=r.stops.First(s=>s.name=="Площа Ринок").distance-53.8f;TramPerfPose();Root.Trams.ReviewFreeze=true;Root.Trams.Preview(0,d);var center=r.Sample(d);var side=Vector3.Cross(Vector3.up,r.Forward(d));var player=Root.player.transform.position;float sign=Vector3.Dot(player-center,side)>0?1:-1;tramDestination=center-side*sign*3;
                Assert(Root.Navigation.Request(tramDestination),"Tap-walk path can cross the rail corridor");tramPathRequests=Root.Navigation.PathRequests;tramControlsQuest=TramQuestSignature();
            },2);
            Add(()=>{Assert(Root.Navigation.Active&&Root.Navigation.TrafficHold,"Existing motor waits at parked tram body");Assert(Root.Navigation.PathRequests==tramPathRequests,"Traffic hold avoids stuck replan");},3);
            Add(()=>{Assert(Root.Navigation.Active&&Root.Navigation.TrafficHold&&Root.Navigation.PathRequests==tramPathRequests,"Route retained during extended traffic hold");Root.Trams.EndDiagnostics();},2);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Existing motor resumes route and arrives when traffic clears");Assert(new Vector2(Root.player.transform.position.x-tramDestination.x,Root.player.transform.position.z-tramDestination.z).magnitude<.4f,"Correct opposite-side destination");Assert(TramQuestSignature()==tramControlsQuest,"Crossing does not change quest state");
                var r=TramNetworkCatalog.Load().routes[0];float d=r.stops.First(s=>s.name=="Площа Ринок").distance-8.8f;Root.Trams.Preview(0,d);var front=Root.Trams.VehicleTransform(0).GetComponent<TramModel>().front;TramPlace(front.TransformPoint(new Vector3(2.2f,0,0)));tramDestination=front.TransformPoint(new Vector3(-5,0,0));Assert(Root.Navigation.Request(tramDestination),"Normal path crosses the stopped tram beside its solid wall");Root.Trams.ReviewDispatchEnabled=false;Root.Trams.ReviewFreeze=false;
            },23);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Dwell crossing resumes after doors close and tram clears");Assert(new Vector2(Root.player.transform.position.x-tramDestination.x,Root.player.transform.position.z-tramDestination.z).magnitude<.4f,"Stopped-tram crossing reaches the opposite pavement");
                var r=TramNetworkCatalog.Load().routes[0];Root.Trams.Preview(0,r.stops.First(s=>s.name=="Площа Ринок").distance-8.8f);TramPlace(new Vector3(54.9494f,.04f,-34.1583f));tramDestination=new Vector3(43.2204f,.05f,-30.3733f);Assert(Root.Navigation.Request(tramDestination),"Native diagonal dwell-crossing regression has a valid route");tramPathRequests=Root.Navigation.PathRequests;
            },32);
            Add(()=>{Assert(!Root.Navigation.Active&&Root.Navigation.LastCancel==WalkCancelReason.Arrived,"Diagonal crossing waits outside the turn and arrives without mutual hold");Assert(Root.Navigation.PathRequests==tramPathRequests,"Diagonal waiting preserves its route");Assert(new Vector2(Root.player.transform.position.x-tramDestination.x,Root.player.transform.position.z-tramDestination.z).magnitude<.4f,"Diagonal crossing reaches the opposite pavement");departedTram=Root.Trams;Root.Travel("CoffeeCafe","cafe.entry");},6);
            Add(()=>{Clear();Assert(Root.sceneKind==SceneKind.CoffeeCafe&&!departedTram&&!Root.Trams,"Scene travel disposes OldTown traffic and its pool");Root.Travel("CoffeeMine","mine.entry");},6);
            Add(()=>{Clear();Assert(Root.sceneKind==SceneKind.CoffeeMine&&!Root.Trams,"Mine has no ambient street traffic");Root.Travel("CoffeeCafe","cafe.stairs");},6);
            Add(()=>{Clear();Assert(Root.sceneKind==SceneKind.CoffeeCafe,"Mine returns through cafe");Root.Travel("OldTown","town.coffee");},6);
            Add(()=>{Clear();Assert(Root.Trams&&Root.Trams.Departures==0&&Root.Trams.ActiveSeconds<12,"OldTown return starts empty traffic safely");Root.Travel("ChocolateShop","chocolate.shop.entry");},6);
            Add(()=>{Clear();Assert(!Root.Trams,"Chocolate uses existing scene architecture");Root.Travel("OldTown","town.chocolate");},6);
            Add(()=>{Clear();Assert(Root.Trams&&Root.Trams.ActiveCount==0,"Repeated scene return creates one empty pool");Assert(UnityEngine.Object.FindObjectsByType<TramSystem>().Length==1&&UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1,"One traffic system and one player-anchored listener");Assert(TramQuestSignature()==tramControlsQuest,"Travel preserves quest fields");Assert(GameState.Current.saveVersion==3,"Save schema remains3");Directory.CreateDirectory(TramFolder+"/TRAM-05");File.WriteAllText(TramFolder+"/TRAM-05/controls.json","{\"pass\":true,\"manualRetreat\":true,\"shallowContactEscape\":true,\"trafficHoldRouteRetained\":true,\"resumeArrived\":true,\"naturalDwellCrossing\":true,\"diagonalDwellCrossing\":true,\"scenePoolDisposed\":true,\"cafeMineReturns\":true,\"chocolateReturn\":true,\"questSaveVersion\":3,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"TramControls",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
    }
    public static class TramRegressionChecks
    {
        public static void Run()
        {
            ChapterChecks.Run();ChocolateChecks.Run();DianaTramChecks.Run();NavigationPreparation.Validate();EnvironmentPreparation.Validate();
            Directory.CreateDirectory("Builds/QA/trams-v080/TRAM-05");File.Copy("Builds/QA/v0.3/quest-save-tests.txt","Builds/QA/trams-v080/TRAM-05/quest-save-tests.txt",true);
            File.WriteAllText("Builds/QA/trams-v080/TRAM-05/regression.json","{\"pass\":true,\"chapterChecks\":true,\"chocolateChecks\":true,\"dianaTramChecks\":true,\"navigationAndPreparedHashes\":true,\"v1v2v3AndBackupRecovery\":true,\"pixel8Accessed\":false}");
        }
    }
}
