using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.LowLevel;
using UnityEditor;

namespace LvivMysteries.Editor
{
    // Screen dimensions and UI raycasts must use the gameplay rendering context,
    // not EditorApplication.update's currently focused Editor window.
    public static class CameraReviewPlayLoop
    {
        static PlayerLoopSystem original;static bool installed;
        public static void Install()
        {
            original=PlayerLoop.GetCurrentPlayerLoop();var loop=original;
            loop.subSystemList=(PlayerLoopSystem[])original.subSystemList.Clone();bool found=false;
            for(int i=0;i<loop.subSystemList.Length;i++)
            {
                var update=loop.subSystemList[i];if(update.type!=typeof(UnityEngine.PlayerLoop.Update))continue;
                var children=new List<PlayerLoopSystem>(update.subSystemList);int at=children.FindIndex(s=>s.type==typeof(UnityEngine.PlayerLoop.Update.ScriptRunBehaviourUpdate));
                if(at<0)throw new InvalidOperationException("Play Mode behavior update is unavailable");
                children.Insert(at,new PlayerLoopSystem{type=typeof(CameraReviewPlayLoop),updateDelegate=CameraUpgradeReview.TickFromPlayLoop});update.subSystemList=children.ToArray();loop.subSystemList[i]=update;found=true;break;
            }
            if(!found)throw new InvalidOperationException("Play Mode update loop is unavailable");
            PlayerLoop.SetPlayerLoop(loop);installed=true;EditorApplication.quitting-=Restore;EditorApplication.quitting+=Restore;
        }
        static void Restore(){if(installed){PlayerLoop.SetPlayerLoop(original);installed=false;}}
    }
    public static partial class CameraUpgradeReview
    {
        internal static void TickFromPlayLoop(){try{warmRoute?.Tick();MaintainTramBenchmarkFocus();ObserveTramSoak();Tick();}catch(Exception error){Fail(error.ToString());}}
    }
}
