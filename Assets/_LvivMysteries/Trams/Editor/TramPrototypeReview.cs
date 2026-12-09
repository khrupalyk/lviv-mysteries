using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LvivMysteries.Trams.Prototype;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class TramPrototypeReview
    {
        const string Key="LvivTramPrototypeReview",Folder="Builds/QA/trams-v080/TRAM-00/prototype-play";
        static double began,finishAt;static bool moving,dwelling,two,articulation;static float gap;
        static TramPrototypeReview(){EditorApplication.playModeStateChanged+=s=>{if(s!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;finishAt=0;began=EditorApplication.timeSinceStartup;Application.runInBackground=true;Application.targetFrameRate=30;EditorApplication.update+=Tick;};}
        public static void Run(){Directory.CreateDirectory(Folder);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Trams/Diagnostics/Generated/LvivTramDemo.unity");EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Show();EditorApplication.isPlaying=true;}
        static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();if(finishAt>0){if(EditorApplication.timeSinceStartup>=finishAt)EditorApplication.Exit(moving&&dwelling&&two?0:1);return;}var vehicles=UnityEngine.Object.FindObjectsByType<TramVehicleController>();moving|=vehicles.Any(v=>v.DistanceMeters>10);dwelling|=vehicles.Any(v=>v.IsDwelling);two|=vehicles.Length==2;
            foreach(var v in vehicles)if(v.frontSection&&v.rearSection){float a=Quaternion.Angle(v.frontSection.rotation,v.rearSection.rotation);gap=Mathf.Max(gap,a);articulation|=a>.1f;}
            double elapsed=EditorApplication.timeSinceStartup-began;if(elapsed<110)return;
            bool pass=moving&&dwelling&&two;ScreenCapture.CaptureScreenshot(Folder+"/demo-play.png");File.WriteAllText(Folder+"/result.json",JsonUtility.ToJson(new Result{pass=pass,elapsedSeconds=(float)elapsed,movementObserved=moving,dwellObserved=dwelling,twoDispatchersObserved=two,independentSectionRotationsObserved=articulation,greatestSectionAngle=gap,editorOnly=true,pixel8Accessed=false},true));SessionState.SetBool(Key,false);finishAt=EditorApplication.timeSinceStartup+1;
        }
        [Serializable] sealed class Result {public bool pass,movementObserved,dwellObserved,twoDispatchersObserved,independentSectionRotationsObserved,editorOnly,pixel8Accessed;public float elapsedSeconds,greatestSectionAngle;}
    }
}
