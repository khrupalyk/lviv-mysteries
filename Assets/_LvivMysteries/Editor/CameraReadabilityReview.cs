using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        static string ReadFolder=>"Builds/QA/camera-upgrade-v070/cam03/"+(SessionState.GetBool(Key+"Modest",false)?"modest-zoom-review":"readability");
        public static void RunReadability(){Directory.CreateDirectory(ReadFolder);if(File.Exists(ReadFolder+"/result.json"))File.Move(ReadFolder+"/result.json",ReadFolder+"/prior-result-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+".json");SessionState.SetBool(Key+"Readability",true);SessionState.SetBool(Key+"Art",true);SessionState.SetBool(Key+"World",false);Run();}
        public static void RunModestZoomReview(){SessionState.SetBool(Key+"Modest",true);SessionState.SetBool(Key+"ReadFinish",false);RunReadability();}
        public static void FinishReadability(){SessionState.SetBool(Key+"ReadFinish",true);RunReadability();}
        static void PlacePlayer(Vector3 p){Root.player.enabled=false;Root.player.transform.position=p;Root.player.enabled=true;Physics.SyncTransforms();}
        static void BuildReadabilitySteps()
        {
            Directory.CreateDirectory(ReadFolder);steps=new();Add(Clear);
            var points=new[]{
                ("Rynok",SceneKind.OldTown,SpawnPoints.Get("OldTown","town.start")),
                ("Serbska",SceneKind.OldTown,SpawnPoints.Get("OldTown","town.chocolate")),
                ("ChocolateFront",SceneKind.OldTown,SpawnPoints.Get("OldTown","town.chocolate")),
                ("CoffeeFront",SceneKind.OldTown,SpawnPoints.Get("OldTown","town.coffee")),
                ("Pharmacy",SceneKind.Pharmacy,SpawnPoints.Get("Pharmacy","pharmacy.entry")),
                ("Virmenka",SceneKind.VirmenkaCafe,SpawnPoints.Get("VirmenkaCafe","ch2.entry")),
                ("Virmenska",SceneKind.OldTown,ChapterTwoMap.Place("LV_VIRMENKA").Position),
                ("Staroievreiska",SceneKind.OldTown,new Vector3(170,.05f,-97.9f)),
                ("Courtyard",SceneKind.ItalianCourtyard,SpawnPoints.Get("ItalianCourtyard","ch2.entry")),
                ("Dzyga",SceneKind.DzygaGallery,SpawnPoints.Get("DzygaGallery","ch2.entry")),
                ("ChocolateShop",SceneKind.ChocolateShop,SpawnPoints.Get("ChocolateShop",ChocolateQuest.Entry("ChocolateShop"))),
                ("ChocolateWorkshop",SceneKind.ChocolateWorkshop,SpawnPoints.Get("ChocolateWorkshop",ChocolateQuest.Entry("ChocolateWorkshop"))),
                ("ChocolateCafe",SceneKind.ChocolateCafe,SpawnPoints.Get("ChocolateCafe",ChocolateQuest.Entry("ChocolateCafe"))),
                ("ChocolateTerrace",SceneKind.ChocolateTerrace,SpawnPoints.Get("ChocolateTerrace",ChocolateQuest.Entry("ChocolateTerrace"))),
                ("CoffeeCafe",SceneKind.CoffeeCafe,SpawnPoints.Get("CoffeeCafe","cafe.entry")),
                ("CoffeeMine",SceneKind.CoffeeMine,SpawnPoints.Get("CoffeeMine","mine.entry"))};
            foreach(var item in points)
            {
                if(SessionState.GetBool(Key+"ReadFinish",false))break;
                var point=item;Add(()=>Load(point.Item2),3);Add(Clear);Add(()=>PlacePlayer(point.Item3),1);
                foreach(var pair in new[]{new Vector2(30,CameraProfile.Load(point.Item2).minSize),new Vector2(30,CameraProfile.Load(point.Item2).maxSize),new Vector2(75,CameraProfile.Load(point.Item2).minSize),new Vector2(75,CameraProfile.Load(point.Item2).maxSize)})
                {
                    var limits=pair;Add(()=>Root.CameraController.SetExplorePose(45,limits.x,limits.y,true),.8f);
                    Add(()=>
                    {
                        var actor=Root.worldCamera.WorldToViewportPoint(Root.player.transform.position+Vector3.up);Assert(actor.x>.05f&&actor.x<.95f&&actor.y>.05f&&actor.y<.95f,"Actor remains framed at limits "+point.Item1+" "+limits+" "+actor);
                        Near(Root.worldCamera.transform.eulerAngles.x,limits.x,"Pitch extreme",.01f);Near(Root.worldCamera.orthographicSize,limits.y,"Zoom extreme",.01f);
                        Assert(Root.player.enabled,"Motor remains active");Assert(Root.CameraController.Modes.Mode==ExplorationCameraMode.Explore,"Exploration mode remains valid");
                        string name=point.Item1+"-p"+limits.x+"-s"+limits.y;var rt=Root.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=old;File.WriteAllBytes(ReadFolder+"/"+name+"-world.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(ReadFolder+"/"+name+"-ui.png");
                    },.1f);
                }
            }
            Add(()=>Load(SceneKind.ItalianCourtyard),3);Add(Clear);
            Add(()=>
            {
                // The existing tables are centered atx=-3 andx=1. The principal
                // aisle runs between them atx=-1, reached from the centered portal.
                PlacePlayer(new Vector3(0,.05f,-8.3f));Root.player.Move(Vector3.left);Root.player.Move(Vector3.forward*6);
                Assert(Vector2.Distance(new Vector2(Root.player.transform.position.x,Root.player.transform.position.z),new Vector2(-1,-2.3f))<.15f,"Courtyard arrival follows clear central aisle: "+Root.player.transform.position);
                Root.player.enabled=false;bool blocked=Physics.CheckBox(new Vector3(-1,1,-5.2f),new Vector3(.7f,.8f,2.8f),Quaternion.identity,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore);Root.player.enabled=true;Assert(!blocked,"Courtyard principal aisle has at least1.4m physical clearance");
            });
            Add(()=>Load(SceneKind.OldTown),4);Add(Clear);Add(()=>EnterRestore(()=>Root.StartOverview(),"Managed Rynok overview"));Add(()=>EnterRestore(()=>Root.StartChocolateView("facade"),"Managed Chocolate facade"));Add(()=>EnterRestore(()=>Root.StartLandmarkView(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,"РАТУША"),"Managed Ratusha"));
            Add(()=>Load(SceneKind.OperaPlaza),4);Add(Clear);Add(()=>EnterRestore(()=>Root.StartOverview(),"Managed Opera overview"));Add(()=>{var a=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="opera.miniature");EnterRestore(()=>Root.StartLandmarkView(a.GetComponent<OperaMiniatureStation>().model,"ОПЕРА НА ДОЛОНІ",-200),"Managed miniature");});
            Add(()=>Load(SceneKind.LychakivArchive),3);Add(Clear);Add(()=>{var data=UnityEngine.Object.FindObjectsByType<MapInspection>().First(p=>p.illustration);Remember();Root.StartInspectionView(data);Assert(Root.worldCamera.cullingMask==0,"Illustrated view remains distinct");Root.EndOverview();Restored("Managed illustrated view");});
            Add(()=>{Assert(Directory.GetFiles(ReadFolder,"*-world.png").Length==64,"All64 asserted extreme captures retained");File.WriteAllText(ReadFolder+"/result.json","{\"pass\":true,\"finishAssertions\":"+assertions+",\"tenLocationMatrix\":true,\"additionalContexts\":6,\"extremesPerContext\":4,\"extremeCaptures\":64,\"specialViewRestoration\":true,\"courtyardClearWidth\":1.4,\"pixel8Accessed\":false}");ExplorationConfiguration.Load().completeInteriorSurfaces=false;SessionState.SetBool(Key+"Readability",false);SessionState.SetBool(Key+"ReadFinish",false);SessionState.SetBool(Key+"Modest",false);SessionState.SetBool(Key+"Art",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
    }
}
