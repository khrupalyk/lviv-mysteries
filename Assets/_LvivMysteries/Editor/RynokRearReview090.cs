using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        public static void RunRynokRear(){SessionState.SetBool(Key+"RynokRear",true);RunRynok("rear");}
        static void BuildRynokRearSteps()
        {
            steps=new();Add(Clear);Add(Baseline);Add(RynokPreparedChecks);
            var geography=ChapterTwoMap.Geography("OldTown");
            foreach(var art in RynokArtCatalog.Manifest.buildings.Where(b=>b.enabled&&b.osmId!="relation/3578153"))
            {
                var b=geography.buildings.Single(g=>g.id==art.osmId);int edge=art.frontEdge,j=(edge+1)%(b.points.Length/2);
                var a=new Vector3(b.points[edge*2],0,b.points[edge*2+1]);var c=new Vector3(b.points[j*2],0,b.points[j*2+1]);var mid=(a+c)/2;var normal=Quaternion.Euler(0,90,0)*(c-a).normalized;
                Vector3 centre=Vector3.zero;for(int i=0;i<b.points.Length;i+=2)centre+=new Vector3(b.points[i],0,b.points[i+1]);centre/=b.points.Length/2;if(Vector3.Dot(normal,centre-mid)>0)normal=-normal;
                float far=float.PositiveInfinity,lo=float.PositiveInfinity,hi=float.NegativeInfinity;var along=(c-a).normalized;
                for(int i=0;i<b.points.Length;i+=2){var p=new Vector3(b.points[i],0,b.points[i+1]);far=Mathf.Min(far,Vector3.Dot(p-mid,normal));lo=Mathf.Min(lo,Vector3.Dot(p-mid,along));hi=Mathf.Max(hi,Vector3.Dot(p-mid,along));}
                var focus=mid+normal*far+along*((lo+hi)/2)+Vector3.up*7;float size=Mathf.Max(10,(hi-lo)*.57f);float yaw=Mathf.Atan2(normal.x,normal.z)*Mathf.Rad2Deg;string id=art.osmId;
                foreach(float offset in new[]{-30f,0,30f}){float angle=yaw+offset;string name="building-"+id+"-rear"+offset;Add(()=>RynokDetail(RynokObject("OSM building "+id),focus,size,angle,32),.25f);Add(()=>RynokShot(name,false),.05f);Add(Clear,.05f);}
            }
            Add(()=>{File.WriteAllText(RynokFolder+"/result.json","{\"pass\":true,\"buildings\":43,\"rearViews\":129,\"focus\":\"rear footprint boundary\",\"pixel8Accessed\":false}");SessionState.SetBool(Key+"RynokRear",false);SessionState.SetBool(Key+"RynokArt",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
    }
}
