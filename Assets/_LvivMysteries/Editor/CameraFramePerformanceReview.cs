using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        static string WarmFolder=>SessionState.GetBool(Key+"RynokPerformance",false)?"Builds/QA/rynok-v090/editor-warm":"Builds/QA/camera-upgrade-v070/cam07b/editor-warm";
        public static void RunRynokPerformance(){SessionState.SetString(Key+"RynokStage","final");SessionState.SetBool(Key+"RynokPerformance",true);RunFramePerformance();}
        static CameraPerformanceRoute warmRoute;
        [Serializable] sealed class WarmFocusRecord
        {
            public string workload;public bool applicationActiveAtBegin,applicationActiveAtEnd,gameViewFocusedAtBegin,gameViewFocusedAtEnd;public int focusLosses;
        }
        static WarmFocusRecord warmFocus;
        static void RecordWarmFocus(bool active){if(warmFocus!=null&&!active)warmFocus.focusLosses++;}
        public static void RunFramePerformance(){Directory.CreateDirectory(WarmFolder);SessionState.SetBool(Key+"FramePerformance",true);try{Run();}catch(Exception error){Fail(error.ToString());}}
        public static void RunWarmViewportReview()
        {
            try
            {
                string recovery=Environment.GetEnvironmentVariable("LVIV_CAMERA_QA_RESTORE_LAYOUT");
                if(!string.IsNullOrEmpty(recovery)&&(!File.Exists(recovery)||!LoadQaLayout(recovery)))throw new InvalidOperationException("Cannot restore requested original QA layout");
                SessionState.SetBool(Key+"ViewportOnly",true);RunFramePerformance();
            }
            catch(Exception error){Fail(error.ToString());}
        }
        static void BeginWarm(string id,Vector3[] route=null)
        {
            deadline=EditorApplication.timeSinceStartup+700;
            Assert(!Root.GetComponent<RawFrameCapture>().Active,"Recorder idle before workload request: "+id);
            ValidateWarmViewport();
            warmFocus=new WarmFocusRecord{workload=id,applicationActiveAtBegin=UnityEditorInternal.InternalEditorUtility.isApplicationActive,gameViewFocusedAtBegin=EditorWindow.focusedWindow==qaView};
            EditorApplication.focusChanged-=RecordWarmFocus;EditorApplication.focusChanged+=RecordWarmFocus;
            if(route!=null){warmRoute=new CameraPerformanceRoute();warmRoute.Begin(Root,route);}
            RequestFrames(id,20,30,3);
        }
        static void RetainWarm(string id)
        {
            var status=FrameStatus();Assert(status.id==id&&status.phase=="complete","Three full warm samples completed for matching request: "+id);
            for(int i=1;i<=3;i++)
            {
                string path=CapturePath("qa-frames-"+id+"-"+i+".json");var report=JsonUtility.FromJson<RawFrameCapture.Report>(File.ReadAllText(path));
                Assert(report.status=="MEASURED"&&report.actualSeconds>=30&&report.actualWarmupSeconds>=20,"Full protocol: "+id);
                File.Copy(path,WarmFolder+"/"+id+"-"+i+".json",true);
            }
            warmRoute?.Stop();warmRoute=null;Root.ui.ResetMovementInput();
            EditorApplication.focusChanged-=RecordWarmFocus;
            if(warmFocus!=null)
            {
                warmFocus.applicationActiveAtEnd=UnityEditorInternal.InternalEditorUtility.isApplicationActive;warmFocus.gameViewFocusedAtEnd=EditorWindow.focusedWindow==qaView;
                File.WriteAllText(WarmFolder+"/"+id+"-focus.json",JsonUtility.ToJson(warmFocus,true));warmFocus=null;
            }
        }
        static void WarmPose(Vector3 point){Clear();Root.player.enabled=false;Root.player.transform.position=point;Root.player.enabled=true;}
        static void BuildFramePerformanceSteps()
        {
            steps=new();Add(Clear);Add(Baseline);Add(()=>{foreach(var device in InputSystem.devices)if(device is Keyboard||device is Mouse)InputSystem.DisableDevice(device);WarmPose(new Vector3(-43,.05f,5));});
            Add(PrepareWarmViewport,.5f);
            if(SessionState.GetBool(Key+"ViewportOnly",false))
            {
                Add(ValidateWarmViewport);
                Add(()=>
                {
                    File.WriteAllText(WarmFolder+"/viewport-setup-result.json","{\"status\":\"VIEWPORT_VALIDATED_BEFORE_RESTORE\",\"timingSamplesCollected\":0,\"performanceAccepted\":false}");
                    SessionState.SetBool(Key+"ViewportOnly",false);SessionState.SetBool(Key+"FramePerformance",false);SessionState.SetBool(Key,false);ExitQaReview(0);
                });
                return;
            }
            if(SessionState.GetBool(Key+"RynokPerformance",false))
            {
                Add(RynokPreparedChecks);Add(()=>Root.CameraController.SetExplorePose(45,38,14,true));
                Add(()=>BeginWarm("rynok-walk",new[]{new Vector3(-43,.05f,-15),new Vector3(-43,.05f,30)}),117);Add(()=>RetainWarm("rynok-walk"));
                Add(()=>{WarmPose(new Vector3(58,.05f,-28));Root.StartOverview();});Add(()=>BeginWarm("rynok-overview"),117);Add(()=>RetainWarm("rynok-overview"));Add(Clear);
                Add(()=>{WarmPose(new Vector3(71,.05f,-7));Root.CameraController.SetExplorePose(45,38,14,true);});Add(()=>BeginWarm("coffee-approach",new[]{new Vector3(71,.05f,-7),new Vector3(85,.05f,-10)}),117);Add(()=>RetainWarm("coffee-approach"));
                Add(()=>{WarmPose(new Vector3(7.7369f,.05f,-49.3601f));Root.CameraController.SetExplorePose(45,38,14,true);tramBenchmarkActive=true;tramBenchmarkFocusRestorations=0;File.WriteAllText(CapturePath("qa-tram-request.json"),"{\"mode\":\"two-vehicle\",\"seconds\":150}");},3);
                Add(()=>{Assert(Root.Trams.ActiveCount==2,"Two active cars before timing");BeginWarm("tram-occlusion");},117);Add(()=>RetainWarm("tram-occlusion"));
                Add(()=>{File.WriteAllText(WarmFolder+"/result.json","{\"status\":\"MEASURED\",\"workloads\":4,\"samplesPerWorkload\":3,\"warmupSeconds\":20,\"sampleSeconds\":30,\"pixel8Accessed\":false,\"focusRestorations\":"+tramBenchmarkFocusRestorations+"}");tramBenchmarkActive=false;SessionState.SetBool(Key+"RynokPerformance",false);SessionState.SetBool(Key+"FramePerformance",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
                return;
            }
            Add(()=>BeginWarm("rynok-walk",new[]{new Vector3(-43,.05f,-15),new Vector3(-43,.05f,30)}),117);Add(()=>RetainWarm("rynok-walk"));
            Add(()=>Root.StartOverview());Add(()=>BeginWarm("rynok-overview"),117);Add(()=>RetainWarm("rynok-overview"));Add(Clear);
            Add(()=>WarmPose(new Vector3(97,.05f,-46)));Add(()=>BeginWarm("serbska-traversal",new[]{new Vector3(95.8f,.05f,-40),new Vector3(101.6f,.05f,-63)}),117);Add(()=>RetainWarm("serbska-traversal"));
            Add(()=>Load(SceneKind.ChocolateWorkshop),6);Add(Clear);Add(()=>BeginWarm("chocolate-workshop"),117);Add(()=>RetainWarm("chocolate-workshop"));
            Add(()=>Load(SceneKind.Pharmacy),6);Add(Clear);Add(()=>BeginWarm("pharmacy"),117);Add(()=>RetainWarm("pharmacy"));
            Add(()=>{File.WriteAllText(WarmFolder+"/result.json","{\"status\":\"MEASURED\",\"workloads\":5,\"samplesPerWorkload\":3,\"warmupSeconds\":20,\"sampleSeconds\":30,\"performanceAccepted\":false,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"FramePerformance",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
    }
}
