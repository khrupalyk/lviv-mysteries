using System;
using UnityEngine;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using Unity.Profiling;
#endif

namespace LvivMysteries
{
    public enum ExplorationAllocationArea { Camera, Input, Occlusion }
    public static class ExplorationAllocations
    {
        public static bool Enabled;
        public static bool Supported{get;private set;}
        public static bool BytesSupported{get;private set;}
        static int frame=-1;static readonly long[] bytes=new long[3],counts=new long[3];
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        static readonly ProfilerRecorder[] recorders=new ProfilerRecorder[3];
#endif
        static void Reset(){if(frame==Time.frameCount)return;frame=Time.frameCount;Array.Clear(bytes,0,3);Array.Clear(counts,0,3);}
        public static void Initialize()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Release();Supported=true;BytesSupported=true;
            for(int i=0;i<3;i++)
            {
                recorders[i]=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"GC.Alloc",128,ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
                if(!recorders[i].Valid){Supported=false;BytesSupported=false;continue;}
                BytesSupported&=recorders[i].UnitType.ToString()=="Bytes";recorders[i].Stop();
            }
            // A valid handle alone is insufficient: some backends expose silent
            // zero counters. Calibrate with a deliberate setup-only allocation.
            if(Supported)
            {
                Enabled=true;
                for(int i=0;i<3;i++){using(new Scope((ExplorationAllocationArea)i)){var probe=new byte[32];GC.KeepAlive(probe);}if(counts[i]==0)Supported=false;}
                Enabled=false;
            }
#endif
        }
        public static void Release()
        {
            Enabled=false;Supported=BytesSupported=false;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            for(int i=0;i<3;i++){if(recorders[i].Valid)recorders[i].Dispose();recorders[i]=default;}
#endif
        }
        public static void Read(out long cameraBytes,out long inputBytes,out long occlusionBytes){Reset();cameraBytes=BytesSupported?bytes[0]:-1;inputBytes=BytesSupported?bytes[1]:-1;occlusionBytes=BytesSupported?bytes[2]:-1;}
        public static void ReadCounts(out long cameraCount,out long inputCount,out long occlusionCount){Reset();cameraCount=Supported?counts[0]:-1;inputCount=Supported?counts[1]:-1;occlusionCount=Supported?counts[2]:-1;}
        public struct Scope:IDisposable
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int index;bool active;
#endif
            public Scope(ExplorationAllocationArea value)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                index=(int)value;active=Enabled&&Supported;if(!active)return;
                Reset();recorders[index].Reset();recorders[index].Start();
#endif
            }
            public void Dispose()
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if(!active)return;recorders[index].Stop();int count=recorders[index].Count;counts[index]+=count;
                if(BytesSupported)for(int i=0;i<count;i++)bytes[index]+=recorders[index].GetSample(i).Value;
#endif
            }
        }
    }
}
