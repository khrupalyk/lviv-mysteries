using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static partial class CircusUpgradeReview091
    {
        const string Key="CircusUpgrade091",Folder="Builds/QA/circus-v091";
        static int checks,phase;static double next,deadline;static GameRoot game;
        static string Stage=>SessionState.GetBool(Key+"sample",true)?"sample":"play";
        static string Out=>Folder+"/"+Stage;
        static CircusUpgradeReview091()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
                Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                GameState.TestDirectory=Path.GetFullPath(Out+"/saves");GameState.Load();CircusReviewOptions.Sample=SessionState.GetBool(Key+"sample",true);
                SceneManager.LoadScene("CircusPlaza");phase=0;next=EditorApplication.timeSinceStartup+7;deadline=next+900;
                EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
            };
        }
        static void Check(bool value,string detail){if(!value)throw new Exception("CIRCUS091: "+detail);checks++;}
        public static void Rules()
        {
            Directory.CreateDirectory(Folder);checks=0;var d=CircusAreaDefinition.Current;
            Check(d.bounds[1]-d.bounds[0]==180&&d.bounds[3]-d.bounds[2]==140,"180 by 140 metre area");
            Check(d.paths[0].Length>=450&&d.paths[0].Length<=550,"Main loop length");
            Check(d.paths.Count(p=>p.driving)==3,"Main loop and two connectors");Check(d.buildings.Length==8,"Eight facade definitions");
            foreach(var p in d.paths){Check(p.width>=(p.driving?6:2),"Clear route width "+p.id);if(p.driving)for(int i=0;i<p.Count;i++){Check(d.Driveable(d.Origin+p.Point(i),CircusDriveMotion.Radius),"Drive surface "+p.id+"/"+i);var local=p.Point(i);Check(Vector2.Distance(new Vector2(local.x,local.z),new Vector2(d.hall[0],d.hall[1]))>d.hall[2]+CircusDriveMotion.Radius,"Route avoids hall");}}
            var loop=d.paths[0];for(int i=1;i<loop.Count;i++){var a=loop.Point(i-1);var b=loop.Point(i);var right=Vector3.Cross(Vector3.up,(b-a).normalized);foreach(int side in new[]{-1,1})Check(loop.Distance((a+b)/2+right*loop.width*.5f*side)>loop.width*.5f-.25f,"No loop kerb crosses its own lane "+i);}
            Check(d.Driveable(d.Parking,CircusDriveMotion.Radius),"Station accessible to car");Check(!d.Driveable(d.Origin+new Vector3(100,0,0),CircusDriveMotion.Radius),"Bounds stop car");
            for(int i=0;i<3;i++)Check(d.Driveable(d.Checkpoint(i),CircusDriveMotion.Radius),"Reachable checkpoint "+i);
            foreach(int fps in new[]{15,30,60,120})
            {
                float dt=1f/fps;var m=new CircusDriveMotion();m.Reset(0);for(int i=0;i<fps*2;i++)m.Step(Vector3.forward,dt);
                Check(Mathf.Abs(m.Speed-16)<.001f,"16 m/s cap at "+fps);float before=m.Speed;m.Step(Vector3.back,dt);Check(m.Speed<before&&Mathf.Abs(m.Heading)<.001f,"Reverse brakes before steering "+fps);
                for(int i=0;i<fps*3;i++)m.Step(Vector3.back,dt);Check(Mathf.Abs(Mathf.DeltaAngle(m.Heading,180))<.1f,"Reverse turns car "+fps);
                for(int i=0;i<fps;i++)m.Step(Vector3.zero,dt);Check(m.Speed<.001f,"Release stops car "+fps);
                m.Reset(0);for(int i=0;i<fps*2;i++)m.Step(Vector3.forward*.5f,dt);Check(Mathf.Abs(m.Speed-8)<.001f,"Analog speed "+fps);m.Stop();Check(m.Speed==0,"Interruption stops immediately");
            }
            Check(LvivBuild.ProductionPaths().Length==27,"27 production scenes retained");Check(ChapterTwoMap.Locations.Length==20&&ChapterTwoQuestCatalog.Rules.quests.Length==25,"Locations and missions retained");
            var map=ChapterTwoMap.Geography("CircusPlaza");Check(map.roads.Length==d.paths.Length&&map.buildings.Length==9,"Map consumes area definition");
            File.WriteAllText(Folder+"/rules-result.json",JsonUtility.ToJson(new Result{pass=true,checks=checks,loopMetres=d.paths[0].Length,stage="rules"},true));
            Debug.Log("CIRCUS091_RULES_PASS "+checks);
        }
        public static void Sample()=>Run(true);
        public static void Play()=>Run(false);
        public static void Cutaway(){Run(false);SessionState.SetBool(Key+"cutaway",true);}
        static void Run(bool sample)
        {
            Rules();SessionState.SetBool(Key+"cutaway",false);SessionState.SetBool(Key+"sample",sample);Directory.CreateDirectory(Out+"/saves");foreach(var name in new[]{"failure.txt","result.json","drive-result.json","drive-positions.txt"})if(File.Exists(Out+"/"+name))File.Delete(Out+"/"+name);
            GameState.TestDirectory=Path.GetFullPath(Out+"/saves");var p=CircusAreaDefinition.Current.Arrival;
            GameState.Current=new SaveData{scene="CircusPlaza",spawnId="ch2.entry",x=p.x,y=p.y,z=p.z,positionHasHeight=true};GameState.Save();
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/CircusPlaza.unity");EditorApplication.isPlaying=true;
        }
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)Fail(new Exception(message+"\n"+stack));}
        static void Fail(Exception error){File.WriteAllText(Out+"/failure.txt",error.ToString());SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(1);}
        static void Capture(string name)
        {
            var rt=game.worldCamera.targetTexture;var prior=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=prior;File.WriteAllBytes(Out+"/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);
        }
        static void Place(Vector3 local,float yaw,float pitch,float size)
        {game.player.enabled=false;game.player.transform.position=CircusAreaDefinition.Current.Origin+local;game.player.enabled=true;game.CameraController.SetExplorePose(yaw,pitch,size,true);}
        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup<next)return;if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Circus review timeout phase "+phase);
                game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!game||!game.WorldReady)return;
                if(phase>=200){AcceptanceTick();return;}if(phase>=100){DriveTick();return;}
                switch(phase++)
                {
                    case 0:
                        Check(game.sceneKind==SceneKind.CircusPlaza&&!game.TitleOnly,"Circus ready");Check(game.Ride&&game.Ride.Station.markers.Length==3,"Ride references");
                        Check(game.worldCamera.targetTexture.height==360,"Native pixel height");Place(new Vector3(0,0,-15),45,38,14);next=EditorApplication.timeSinceStartup+2;break;
                    case 1:Capture("arrival-walking");Place(new Vector3(-15,0,-8),15,38,20);next=EditorApplication.timeSinceStartup+2;break;
                    case 2:Capture("entrance-sample");Place(new Vector3(0,0,-15),0,32,18);next=EditorApplication.timeSinceStartup+2;break;
                    case 3:Capture("circus-front");Place(new Vector3(-27,0,9),75,38,16);next=EditorApplication.timeSinceStartup+2;break;
                    case 4:Capture("circus-oblique");Place(new Vector3(-31,0,20),210,38,14);next=EditorApplication.timeSinceStartup+2;break;
                    case 5:Capture("sample-facade");
                        var hall=GameObject.Find("Circus authored glazed drum and shallow dome");game.StartLandmarkView(hall.transform,"ОГЛЯД ЦИРКУ");game.CameraController.SetViewRotation(Quaternion.Euler(38,15,0));game.CameraController.SetClipping(.3f,700);game.CameraController.SetView(CircusAreaDefinition.Current.Origin+new Vector3(-5,5,18),27,150,true);next=EditorApplication.timeSinceStartup+2;break;
                    case 6:Capture("sample-composition");if(Stage=="play"){game.EndOverview();phase=SessionState.GetBool(Key+"cutaway",false)?210:100;next=EditorApplication.timeSinceStartup+1;}else Finish();break;
                }
            }
            catch(Exception error){Fail(error);}
        }
        static void Finish(){File.WriteAllText(Out+"/result.json",JsonUtility.ToJson(new Result{pass=true,checks=checks,stage=Stage,loopMetres=CircusAreaDefinition.Current.paths[0].Length},true));SessionState.SetBool(Key,false);EditorApplication.update-=Tick;EditorApplication.Exit(0);}
        [Serializable] sealed class Result{public bool pass;public int checks;public float loopMetres;public string stage;}
    }
}
