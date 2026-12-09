using System;
using Unity.Profiling;

namespace LvivMysteries.Editor
{
    public static class MeasuredAllocations
    {
        // GC.GetAllocatedBytesForCurrentThread is not a validated allocation
        // counter on this Editor backend. GC.Alloc event counts prove zero only
        // after a positive control; no unsupported byte-unit claims are made.
        public static long RequireZero(Action action,int repetitions,string context)
        {
            using var recorder=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"GC.Alloc",256,ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            var probe=new byte[64];GC.KeepAlive(probe);recorder.Stop();
            if(!recorder.Valid||recorder.Count==0)throw new InvalidOperationException(context+": GC.Alloc positive control unavailable");
            recorder.Reset();recorder.Start();for(int i=0;i<repetitions;i++)action();recorder.Stop();
            if(recorder.Count!=0)throw new InvalidOperationException(context+": observed "+recorder.Count+" managed allocation events");return 0;
        }
    }
}
