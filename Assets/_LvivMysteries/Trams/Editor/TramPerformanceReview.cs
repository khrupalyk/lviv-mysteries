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
        const string TramPerfFolder=TramFolder+"/TRAM-07/editor-performance-final";
        public static void RunTramPerformance(){SessionState.SetString(Key+"TramPerfOnly","");SessionState.SetBool(Key+"TramPerformance",true);Run();}
        public static void RunTramTwoVehiclePerformance(){SessionState.SetString(Key+"TramPerfOnly","two-vehicle");SessionState.SetBool(Key+"TramPerformance",true);Run();}
        static bool tramBenchmarkActive;static int tramBenchmarkFocusRestorations;
        static void MaintainTramBenchmarkFocus()
        {
            // The desktop benchmark intentionally runs in the background. Actual
            // focus-loss behavior is covered separately on Editor and Android.
            // Restore only the benchmark's focus signal after a lost-focus event;
            // production code and real pause/modal signals remain authoritative.
            if(tramBenchmarkActive&&Root&&Root.Trams&&Root.Trams.Suspended){Root.Trams.SendMessage("OnApplicationFocus",true);tramBenchmarkFocusRestorations++;}
        }
        public static void RunTramSoak(){SessionState.SetBool(Key+"TramSoak",true);Run();}
        [Serializable] sealed class TramSoakSample {public float clock;public int active,departures,retirements,bells,materials,voices,models;public long memory;}
        static readonly List<TramSoakSample> tramSoakSamples=new();static double nextSoakSample,soakHostStart;static bool soakRunning;
        static void ObserveTramSoak()
        {
            if(!soakRunning||!Root||!Root.Trams||EditorApplication.timeSinceStartup<nextSoakSample)return;nextSoakSample=EditorApplication.timeSinceStartup+10;
            var t=Root.Trams;tramSoakSamples.Add(new TramSoakSample{clock=t.ActiveSeconds,active=t.ActiveCount,departures=t.Departures,retirements=t.Retirements,bells=t.Bells,materials=Resources.FindObjectsOfTypeAll<Material>().Length,voices=t.GetComponentsInChildren<AudioSource>(true).Length,models=t.GetComponentsInChildren<TramModel>(true).Length,memory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()});
        }
        static void TramPerfPose()
        {
            Clear();var route=TramNetworkCatalog.Load().routes[0];TramPlace(TramStandingPoint(route,route.stops.First(s=>s.name=="Площа Ринок").distance-53.8f));Root.CameraController.SetExplorePose(45,38,14,true);Root.Trams.SendMessage("OnApplicationFocus",true);
        }
        static void BuildTramPerformanceSteps()
        {
            tramBenchmarkActive=true;tramBenchmarkFocusRestorations=0;string only=SessionState.GetString(Key+"TramPerfOnly","");
            steps=new();Add(Clear);Add(Baseline);Add(TramPerfPose);Add(PrepareWarmViewport,.5f);
            foreach(string mode in new[]{"passing","stops","two-vehicle"}.Where(mode=>string.IsNullOrEmpty(only)||mode==only))
            {
                string id="tram-"+mode;
                Add(()=>{TramPerfPose();if(mode=="stops"){var r=TramNetworkCatalog.Load().routes[0];TramPlace(TramStandingPoint(r,r.stops.First(s=>s.name=="Площа Ринок").distance-8.8f));Root.CameraController.SetExplorePose(45,38,14,true);}Directory.CreateDirectory(TramPerfFolder);File.WriteAllText(CapturePath("qa-tram-request.json"),JsonUtility.ToJson(new TramDiagnosticWorkload.Request{mode=mode,seconds=140}));},2);
                Add(()=>{Assert(Root.Trams.ActiveCount==(mode=="two-vehicle"?2:1),"Diagnostic vehicle fixture ready "+mode);qaView.Focus();RequestFrames(id,20,30,3);},117);
                Add(()=>
                {
                    Assert(FrameStatus().id==id&&FrameStatus().phase=="complete","Three capture-free30-second samples after20-second warmup: "+id);
                    for(int i=1;i<=3;i++){string path=CapturePath("qa-frames-"+id+"-"+i+".json");var r=JsonUtility.FromJson<RawFrameCapture.Report>(File.ReadAllText(path));Assert(r.status=="MEASURED"&&r.actualWarmupSeconds>=20&&r.actualSeconds>=30,"Complete protocol "+id);Assert(r.rows[r.rows.Length-1].tramClock-r.rows[0].tramClock>29.5f,"Traffic active throughout timed workload");if(mode=="two-vehicle")Assert(r.rows.All(row=>row.tramActive==2),"Two vehicles throughout worst-case sample");File.Copy(path,TramPerfFolder+"/"+id+"-"+i+".json",true);}
                    Root.GetComponent<TramDiagnosticWorkload>().StopWorkload();
                },.5f);
            }
            Add(()=>{tramBenchmarkActive=false;File.WriteAllText(TramPerfFolder+"/result.json","{\"status\":\"MEASURED\",\"workloads\":3,\"thisRunWorkloads\":"+(string.IsNullOrEmpty(only)?3:1)+",\"editorFocusRestorations\":"+tramBenchmarkFocusRestorations+",\"samplesPerWorkload\":3,\"warmupSeconds\":20,\"sampleSeconds\":30,\"fixture\":\"Explicit repeated passing,stop and two-car diagnostic fixtures; production simulation; desktop benchmark focus held active\",\"physicalPerformanceVerified\":false,\"pixel8Accessed\":false}");SessionState.SetString(Key+"TramPerfOnly","");SessionState.SetBool(Key+"TramPerformance",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
        [Serializable] sealed class TramSoakResult {public bool pass,productionCadence,pixel8Accessed;public double hostSeconds;public float activeSeconds;public TramSoakSample[] samples;}
        static void BuildTramSoakSteps()
        {
            steps=new();Add(Clear);Add(Baseline);Add(TramPerfPose);Add(()=>{Root.Trams.EndDiagnostics();tramSoakSamples.Clear();soakRunning=true;nextSoakSample=0;soakHostStart=EditorApplication.timeSinceStartup;deadline=soakHostStart+800;},635);
            Add(()=>{ObserveTramSoak();soakRunning=false;var t=Root.Trams;Assert(t.ActiveSeconds>=600,"Ten real active minutes at production cadence");Assert(t.Departures>=5&&t.Retirements>=3,"Natural dispatch/retirement continues");Assert(tramSoakSamples.All(s=>s.active<=2&&s.voices==4&&s.models==2),"Bounded vehicles and audio sources");var stable=tramSoakSamples.Where(s=>s.clock>=200).ToArray();Assert(stable.Length>20&&stable.Max(s=>s.materials)-stable.Min(s=>s.materials)<=8,"Stable material counts after warmup");Directory.CreateDirectory(TramFolder+"/TRAM-07/editor-soak");File.WriteAllText(TramFolder+"/TRAM-07/editor-soak/result.json",JsonUtility.ToJson(new TramSoakResult{pass=true,productionCadence=true,hostSeconds=EditorApplication.timeSinceStartup-soakHostStart,activeSeconds=t.ActiveSeconds,samples=tramSoakSamples.ToArray(),pixel8Accessed=false},true));SessionState.SetBool(Key+"TramSoak",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
    }
}
