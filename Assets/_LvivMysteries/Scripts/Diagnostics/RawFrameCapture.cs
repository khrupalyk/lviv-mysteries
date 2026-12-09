#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Profiling;

namespace LvivMysteries
{
    // Read-only measurement requests. No travel, input, preference or quest commands.
    [DefaultExecutionOrder(10000)] public sealed class RawFrameCapture:MonoBehaviour
    {
        [Serializable] public sealed class Request{public string id,scene;public bool overview;public float warmupSeconds=20,durationSeconds=30;public int samples=3;}
        [Serializable] public struct Row
        {
            public int frame;public double clock,deltaMs,cpuMs,mainMs,renderMs,gpuMs,recorderWorkMs;
            public int tramActive,tramReservations;public float tramClock;public Vector3 playerPosition;public float cameraYaw,cameraPitch,cameraSize;
            public ulong timingTimestamp;public bool cpuValid,gpuValid,gcValid;
            public long gcBytes,cameraBytes,inputBytes,occlusionBytes,cameraAllocations,inputAllocations,occlusionAllocations,engineAllocatedBytes;
        }
        [Serializable] public sealed class Report
        {
            public string id,scene,platform,status,scope,counterNote;
            public int sample,frames,screenWidth,screenHeight,worldWidth,worldHeight,cpuValidSamples,gpuValidSamples,gcValidSamples;
            public bool overview,scopedAllocationSupported,scopedAllocationBytesSupported;
            public float requestedWarmupSeconds,requestedDurationSeconds;
            public double actualSeconds,actualWarmupSeconds,meanMs,p95Ms,maxMs;public Row[] rows;
        }
        [Serializable] public sealed class Status{public string id,phase,scene,message;public int sample;}
        enum Phase{Idle,Warmup,Prime,Sampling,ReportGap}
        GameRoot root;Request request;SceneKind expectedScene;Row[] rows;
        readonly FrameTiming[] timings=new FrameTiming[1];ProfilerRecorder gc;
        Phase phase;int sample,count,primeFrames;double nextPoll,deadline,lastTick,sampleStart,warmingAt,actualWarmup;ulong lastTiming;
        string directory,requestPath,counterNote;
        public bool Active=>phase!=Phase.Idle;
        void Start(){root=GetComponent<GameRoot>();directory=Path.GetDirectoryName(GameState.PathName);requestPath=Path.Combine(directory,"qa-frame-request.json");}
        void State(string value,string message="")
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"qa-frame-status.json"),JsonUtility.ToJson(new Status{id=request?.id,phase=value,scene=root?root.sceneKind.ToString():"",sample=sample,message=message}));
        }
        bool ContextValid=>root&&root.WorldReady&&root.sceneKind==expectedScene&&root.overview==request.overview&&root.ui&&(!root.ui.ModalOpen||root.overview);
        void Poll(double now)
        {
            if(now<nextPoll||!root||!root.WorldReady)return;nextPoll=now+1;if(!File.Exists(requestPath))return;
            if(new FileInfo(requestPath).Length>4096)throw new InvalidDataException("Frame request exceeds 4096 bytes");
            var candidate=JsonUtility.FromJson<Request>(File.ReadAllText(requestPath));
            if(candidate==null||string.IsNullOrEmpty(candidate.id)||!Regex.IsMatch(candidate.id,"^[A-Za-z0-9_-]{1,80}$")||!Enum.TryParse(candidate.scene,out SceneKind scene)||!Enum.IsDefined(typeof(SceneKind),scene)||candidate.samples<1||candidate.samples>3||!float.IsFinite(candidate.warmupSeconds)||!float.IsFinite(candidate.durationSeconds)||candidate.warmupSeconds<0||candidate.warmupSeconds>120||candidate.durationSeconds<=0||candidate.durationSeconds>60)
                throw new InvalidDataException("Invalid development frame request");
            if(scene!=root.sceneKind||candidate.overview!=root.overview||root.ui.ModalOpen&&!root.overview)return;
            request=candidate;expectedScene=scene;File.Delete(requestPath);sample=count=0;rows??=new Row[8192];counterNote="";
            try{gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);}catch(Exception error){gc=default;counterNote=error.GetType().Name;}
            ExplorationAllocations.Initialize();ExplorationAllocations.Enabled=true;phase=Phase.Warmup;State("warming");warmingAt=Time.realtimeSinceStartupAsDouble;deadline=warmingAt+request.warmupSeconds;
        }
        void LateUpdate()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            try
            {
                if(phase==Phase.Idle){Poll(now);return;}
                if(!ContextValid){Abort("Scene/view/modal changed during measurement");return;}
                if(phase==Phase.Warmup||phase==Phase.ReportGap)
                {
                    if(now<deadline)return;sample++;count=0;lastTiming=0;primeFrames=2;phase=Phase.Prime;State("sampling");return;
                }
                // Exclude report/status I/O and prior-frame counters from sample boundaries.
                if(phase==Phase.Prime){if(--primeFrames>0)return;lastTick=sampleStart=now;if(sample==1)actualWarmup=now-warmingAt;phase=Phase.Sampling;ExplorationAllocations.Enabled=true;return;}
                if(count>=rows.Length){Abort("Frame capacity exceeded");return;}
                var angles=root.worldCamera.transform.eulerAngles;
                var row=new Row{tramActive=root.Trams?root.Trams.ActiveCount:0,tramReservations=root.Trams?root.Trams.ReservationCount:0,tramClock=root.Trams?root.Trams.ActiveSeconds:0,frame=Time.frameCount,clock=now,deltaMs=(now-lastTick)*1000,gcValid=gc.Valid&&gc.Count>0,engineAllocatedBytes=Profiler.GetTotalAllocatedMemoryLong(),playerPosition=root.player.transform.position,cameraYaw=angles.y,cameraPitch=angles.x,cameraSize=root.worldCamera.orthographicSize};
                row.gcBytes=row.gcValid?gc.LastValue:-1;lastTick=now;
                ExplorationAllocations.Read(out row.cameraBytes,out row.inputBytes,out row.occlusionBytes);ExplorationAllocations.ReadCounts(out row.cameraAllocations,out row.inputAllocations,out row.occlusionAllocations);FrameTimingManager.CaptureFrameTimings();
                if(FrameTimingManager.GetLatestTimings(1,timings)>0&&timings[0].frameStartTimestamp!=lastTiming)
                {
                    var t=timings[0];lastTiming=t.frameStartTimestamp;row.timingTimestamp=lastTiming;row.cpuValid=t.cpuFrameTime>0;row.gpuValid=t.gpuFrameTime>0;
                    row.cpuMs=t.cpuFrameTime;row.mainMs=t.cpuMainThreadFrameTime;row.renderMs=t.cpuRenderThreadFrameTime;row.gpuMs=t.gpuFrameTime;
                }
                row.recorderWorkMs=(Time.realtimeSinceStartupAsDouble-now)*1000;rows[count++]=row;
                if(now-sampleStart<request.durationSeconds)return;
                ExplorationAllocations.Enabled=false;WriteReport(now,"MEASURED");
                if(sample>=request.samples){Stop();State("complete");request=null;}
                else{phase=Phase.ReportGap;deadline=Time.realtimeSinceStartupAsDouble+2;State("report-gap");}
            }
            catch(Exception error){Abort(error.Message);}
        }
        void WriteReport(double now,string status)
        {
            if(count==0)return;var values=new double[count];var output=new Row[count];Array.Copy(rows,output,count);double sum=0;int cpu=0,gpu=0,gcCount=0;
            for(int i=0;i<count;i++){values[i]=rows[i].deltaMs;sum+=values[i];if(rows[i].cpuValid)cpu++;if(rows[i].gpuValid)gpu++;if(rows[i].gcValid)gcCount++;}Array.Sort(values);
            var texture=root.worldCamera.targetTexture;
            var report=new Report{id=request.id,scene=request.scene,platform=Application.platform.ToString(),status=status,scope="Player-loop intervals; asynchronous last-completed FrameTiming counters; previous-frame whole-app GC. Scoped main-thread GC.Alloc recorders cover controller+street-assist Tick, input-router Update and root visibility branch. Existing development telemetry stays enabled. Engine allocated memory is not Android PSS.",counterNote=counterNote,sample=sample,frames=count,screenWidth=Screen.width,screenHeight=Screen.height,worldWidth=texture?texture.width:0,worldHeight=texture?texture.height:0,overview=request.overview,scopedAllocationSupported=ExplorationAllocations.Supported,scopedAllocationBytesSupported=ExplorationAllocations.BytesSupported,requestedWarmupSeconds=request.warmupSeconds,requestedDurationSeconds=request.durationSeconds,actualSeconds=now-sampleStart,meanMs=sum/count,p95Ms=values[Math.Max(0,(int)Math.Ceiling(count*.95)-1)],maxMs=values[count-1],cpuValidSamples=cpu,gpuValidSamples=gpu,gcValidSamples=gcCount,rows=output};
            report.actualWarmupSeconds=actualWarmup;File.WriteAllText(Path.Combine(directory,"qa-frames-"+request.id+"-"+sample+".json"),JsonUtility.ToJson(report));
        }
        void Stop(){ExplorationAllocations.Release();if(gc.Valid)gc.Dispose();gc=default;phase=Phase.Idle;nextPoll=Time.realtimeSinceStartupAsDouble+1;}
        void Abort(string message)
        {
            try{if(request!=null&&phase==Phase.Sampling)WriteReport(Time.realtimeSinceStartupAsDouble,"INVALID");if(File.Exists(requestPath))File.Delete(requestPath);Stop();State("aborted",message);}
            catch(Exception error){Stop();enabled=false;Debug.LogWarning("Frame recording unavailable: "+error.Message);}
            request=null;
        }
        void OnDestroy(){if(Active)Abort("Scene unloaded during measurement");Stop();}
    }
}
#endif
