using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        public static void RunVisibilityProbe(){SessionState.SetBool(Key+"Probe",true);SessionState.SetBool(Key+"Art",true);Run();}
        static void BuildVisibilityProbe()
        {
            steps=new();Add(Clear);Add(()=>PlacePlayer(SpawnPoints.Get("OldTown","town.chocolate")),1);Add(()=>Root.CameraController.SetExplorePose(45,30,5,true),1);
            Add(()=>
            {
                Physics.SyncTransforms();var lines=new List<string>();var root=Root;var point=root.player.transform.position+Vector3.up*1.6f;var direction=root.worldCamera.transform.forward;var origin=point-direction*150;
                lines.Add("player="+root.player.transform.position+" camera="+root.worldCamera.transform.position+" forward="+direction+" projected="+root.worldCamera.WorldToViewportPoint(point));
                var groups=(Array)typeof(CameraOcclusionManager).GetField("groups",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(root.OcclusionManager);
                foreach(var hit in Physics.SphereCastAll(origin,.18f,direction,150,~0,QueryTriggerInteraction.Collide).OrderBy(h=>h.distance))
                {
                    string extra="";if(hit.collider.TryGetComponent<CameraOcclusionProxy>(out var proxy)){var g=groups.GetValue(proxy.group);var type=g.GetType();extra=" owner="+type.GetField("owner").GetValue(g)+" level="+type.GetField("level").GetValue(g)+" fade="+type.GetField("fade").GetValue(g);}
                    lines.Add("HIT "+hit.collider.name+" layer="+hit.collider.gameObject.layer+" distance="+hit.distance+" bounds="+hit.collider.bounds+extra);
                }
                root.OcclusionManager.Explore(root.worldCamera,root.player,1);File.WriteAllLines("Builds/QA/camera-upgrade-v070/cam03/visibility-probe.txt",lines);
            },1);
            Add(()=>{CaptureInterior(SceneKind.OldTown,0);SessionState.SetBool(Key+"Probe",false);SessionState.SetBool(Key+"Art",false);ExplorationConfiguration.Load().completeInteriorSurfaces=false;SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
    }
}
