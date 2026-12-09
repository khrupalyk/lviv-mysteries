using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string FrameFolder="Builds/QA/camera-upgrade-v070/cam07b/frame-recorder-smoke";
        static string captureQuest;
        static string CapturePath(string name)=>Path.Combine(GameState.TestDirectory,name);
        public static void RunFrameCapture(){Directory.CreateDirectory(FrameFolder);SessionState.SetBool(Key+"FrameCapture",true);Run();}
        static void RequestFrames(string id,float warmup,float duration,int samples=1)=>File.WriteAllText(CapturePath("qa-frame-request.json"),JsonUtility.ToJson(new RawFrameCapture.Request{id=id,scene=Root.sceneKind.ToString(),overview=Root.overview,warmupSeconds=warmup,durationSeconds=duration,samples=samples}));
        static RawFrameCapture.Status FrameStatus()=>JsonUtility.FromJson<RawFrameCapture.Status>(File.ReadAllText(CapturePath("qa-frame-status.json")));
        static void BuildFrameCaptureSteps()
        {
            steps=new();Add(Clear);Add(Baseline);Add(()=>Load(SceneKind.CoffeeCafe),4);Add(Clear);
            Add(()=>
            {
                captureQuest=PreparedQuestSignature();Assert(Root.GetComponent<RawFrameCapture>()!=null,"Development frame recorder present");
                long before=GC.GetAllocatedBytesForCurrentThread();var gcProbe=new byte[12345];GC.KeepAlive(gcProbe);long observed=GC.GetAllocatedBytesForCurrentThread()-before;
                File.WriteAllText(FrameFolder+"/legacy-gc-counter-probe.json","{\"deliberateArrayBytes\":12345,\"reportedDeltaBytes\":"+observed+"}");
                Assert(Root.CameraController.PublicControlsEnabled,"Saved final configuration enables controls");Assert(Root.Navigation!=null,"Saved final configuration enables navigation");
                ExplorationAllocations.Initialize();ExplorationAllocations.Enabled=true;
                using(new ExplorationAllocations.Scope(ExplorationAllocationArea.Camera)){var bytes=new byte[12345];GC.KeepAlive(bytes);}
                ExplorationAllocations.Read(out long camera,out _,out _);ExplorationAllocations.ReadCounts(out long cameraCount,out _,out _);Assert(ExplorationAllocations.Supported&&cameraCount>0,"GC.Alloc scoped recorder observes deliberate allocation; count="+cameraCount+" bytes="+camera);if(ExplorationAllocations.BytesSupported)Assert(camera>=12345,"Byte-unit counter retains allocated size");ExplorationAllocations.Release();
                foreach(string path in Directory.GetFiles(GameState.TestDirectory,"qa-frames-*.json"))File.Delete(path);
                RequestFrames("recorder-smoke",.5f,2,2);
            },9);
            Add(()=>
            {
                Assert(FrameStatus().phase=="complete","Two requested samples complete");
                foreach(int sample in new[]{1,2})
                {
                    string path=CapturePath("qa-frames-recorder-smoke-"+sample+".json");var report=JsonUtility.FromJson<RawFrameCapture.Report>(File.ReadAllText(path));
                    Assert(report.status=="MEASURED"&&report.sample==sample&&report.frames>25,"Raw frame sample retained");Assert(report.requestedWarmupSeconds==.5f&&report.requestedDurationSeconds==2,"Smoke scope does not pretend to be20/30s protocol");
                    Assert(report.rows.Length==report.frames&&report.rows.All(r=>r.deltaMs>0),"Raw intervals valid");Assert(Math.Abs(report.rows.Sum(r=>r.deltaMs)/1000-report.actualSeconds)<.001,"Intervals span exact measured duration");
                    var sorted=report.rows.Select(r=>r.deltaMs).OrderBy(x=>x).ToArray();Assert(Math.Abs(sorted[(int)Math.Ceiling(sorted.Length*.95)-1]-report.p95Ms)<.001,"p95 derives from raw observations");
                    Assert(report.worldHeight==360&&report.scopedAllocationSupported,"Pixel texture and supported allocation scope recorded");
                    Assert(report.rows.All(r=>r.cameraAllocations==0&&r.inputAllocations==0&&r.occlusionAllocations==0),"Idle measured camera/input/occlusion scopes allocate zero");
                    File.Copy(path,FrameFolder+"/sample-"+sample+".json",true);
                }
                Assert(!ExplorationAllocations.Enabled&&!Root.GetComponent<RawFrameCapture>().Active,"Finished recording restores idle state");
                Assert(captureQuest==PreparedQuestSignature(),"Recording leaves quest/reward state intact");RequestFrames("recorder-abort",.1f,5);
            },2);
            Add(()=>Root.ui.BackFromExploration(),.5f);
            Add(()=>{Assert(FrameStatus().phase=="aborted","Blocking modal invalidates a running sample");Assert(!ExplorationAllocations.Enabled,"Abort stops allocation measurement");Clear();File.WriteAllText(CapturePath("qa-frame-request.json"),"{\"id\":\"../escape\",\"scene\":\"CoffeeCafe\"}");},1.5f);
            Add(()=>
            {
                Assert(FrameStatus().phase=="aborted"&&!File.Exists(CapturePath("qa-frame-request.json")),"Malformed request rejected and consumed");Assert(captureQuest==PreparedQuestSignature(),"Invalid requests grant no rewards");
                File.WriteAllText(FrameFolder+"/result.json","{\"status\":\"PASS\",\"assertions\":"+assertions+",\"warmPerformanceAccepted\":false,\"smokeDurationSeconds\":2,\"samples\":2,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"FrameCapture",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
    }
}
