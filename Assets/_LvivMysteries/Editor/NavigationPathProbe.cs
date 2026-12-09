using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;

namespace LvivMysteries.Editor
{
    public static class NavigationPathProbe
    {
        [Serializable] sealed class Probe{public string id,status;public bool crossesTravelVolume;public Vector3[] corners;}
        [Serializable] sealed class Report{public Probe[] routes;}
        public static void RunAndPrepare()
        {
            var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(NavigationPreparation.AssetsFolder+"/WesternCenter.asset");
            if(data)
            {
                var instance=NavMesh.AddNavMeshData(data);var rows=new List<Probe>();
                try
                {
                    var start=new Vector3(-452,.05f,-1.2f);NavMesh.SamplePosition(start,out var origin,1.2f,NavMesh.AllAreas);
                    foreach(var target in new[]{("LV_POTOCKI",new Vector3(-361.33575f,.045f,-402.90121f)),("LV_BOOKFORUM",new Vector3(-429.66345f,.045f,-418.96072f))})
                    {
                        var path=new NavMeshPath();NavMesh.CalculatePath(origin.position,target.Item2,NavMesh.AllAreas,path);var corners=path.corners;bool crosses=false;var previous=origin.position;
                        foreach(var point in corners){crosses|=!NavigationTravelLimits.Segment(SceneKind.WesternCenter,previous,point);previous=point;}
                        rows.Add(new Probe{id=target.Item1,status=path.status.ToString(),crossesTravelVolume=crosses,corners=corners});
                    }
                    Directory.CreateDirectory(NavigationPreparation.ReportFolder);File.WriteAllText(NavigationPreparation.ReportFolder+"/western-before-travel-exclusions.json",JsonUtility.ToJson(new Report{routes=rows.ToArray()},true));
                }
                finally{instance.Remove();}
            }
            NavigationPreparation.Run();
        }
    }
}
