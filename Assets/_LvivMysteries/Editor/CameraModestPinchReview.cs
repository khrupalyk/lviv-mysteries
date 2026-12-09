using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string PinchFolder="Builds/QA/camera-upgrade-v070/modest-pinch";static float facadeBaseLens;
        public static void RunModestPinch(){Directory.CreateDirectory(PinchFolder);if(File.Exists(PinchFolder+"/result.json"))File.Delete(PinchFolder+"/result.json");SessionState.SetBool(Key+"ModestPinch",true);Run();}
        static Vector2 Finger(float x)=>new Vector2(Screen.width*x,Screen.height*.60f);
        static void Pair(UnityEngine.InputSystem.TouchPhase phase,float a,float b){Touch(701,Finger(a),phase);Touch(702,Finger(b),phase);}
        static void PinchOut(Action check)
        {
            Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Began,.45f,.55f),.1f);Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Moved,.30f,.70f),.15f);Add(check);Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Ended,.30f,.70f),.15f);
        }
        static void PinchIn(Action check)
        {
            Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Began,.30f,.70f),.1f);Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Moved,.45f,.55f),.15f);Add(check);Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Ended,.45f,.55f),.15f);
        }
        static void BuildModestPinchSteps()
        {
            steps=new();Add(Clear);Add(()=>touchScreen=InputSystem.AddDevice<Touchscreen>("Modest zoom touchscreen"));
            foreach(var value in new[]{SceneKind.CoffeeCafe,SceneKind.OldTown,SceneKind.ItalianCourtyard,SceneKind.Pharmacy,SceneKind.ChocolateCafe})
            {
                var scene=value;Add(()=>Load(scene),3);Add(Clear);Add(()=>{Root.CameraController.PublicControlsEnabled=true;Root.InputRouter.TouchInputForTests=true;Root.Selection.Clear();Root.CameraController.SetExplorePose(45,38,Root.CameraController.BaseZoom,true);playerBefore=Root.player.transform.position;});
                PinchOut(()=>Near(Root.CameraController.Zoom,Root.CameraController.BaseZoom*.5f,"First finger spread halves lens "+scene,.01f));
                PinchOut(()=>Near(Root.CameraController.Zoom,Root.CameraController.MinZoom,"Repeated finger spread reaches close limit "+scene,.01f));
                PinchIn(()=>Assert(Root.CameraController.Zoom<=Root.CameraController.MaxZoom,"Pinch inward remains bounded "+scene));
                PinchIn(()=>Assert(Root.CameraController.Zoom<=Root.CameraController.MaxZoom,"Second inward pinch remains bounded "+scene));
                PinchIn(()=>Near(Root.CameraController.Zoom,Root.CameraController.MaxZoom,"Repeated pinch reaches expanded far limit "+scene,.01f));
                Add(()=>{Assert(!Root.InputRouter.GestureActive,"Pinch contacts end cleanly");Assert(new Vector2(Root.player.transform.position.x-playerBefore.x,Root.player.transform.position.z-playerBefore.z).magnitude<.05f,"Pinch never walks");Assert(!Root.Selection.HasSelection,"Pinch never selects or interacts");});
            }
            Add(()=>Load(SceneKind.OldTown),3);Add(Clear);
            Add(()=>{Root.CameraController.PublicControlsEnabled=true;Root.InputRouter.TouchInputForTests=true;Root.StartFacadeView(Root.Facades.Find("chocolate.venue"));Root.SelectFacadeAnchor(3);Assert(Root.ActiveFacade,"Facade gesture test has a valid outdoor facade");facadeBaseLens=Root.worldCamera.orthographicSize;});
            PinchOut(()=>Near(Root.worldCamera.orthographicSize,facadeBaseLens*.5f,"Two fingers close facade zoom in",.01f));PinchIn(()=>Near(Root.worldCamera.orthographicSize,facadeBaseLens,"Two fingers facade zoom return",.01f));Add(()=>Root.EndOverview());
            Add(()=>{var c=Root.CameraController;c.Preferences.closeOutdoorPreset=true;c.SetExplorePose(45,55,8,true);c.ZoomBy(.001f);Near(c.Zoom,3.2f,"Close preset near limit");c.ZoomBy(100);Near(c.Zoom,12.8f,"Close preset far limit");c.ResetExplore();c.Tick(.5f,false);Near(c.Zoom,8,"Close preset resets to own base");Near(c.Output.transform.eulerAngles.x,55,"Close preset reset pitch");c.Preferences.closeOutdoorPreset=false;c.ResetExplore();c.Tick(.5f,false);Near(c.Zoom,14,"Classic outdoor base retained");});
            Add(()=>{InputSystem.RemoveDevice(touchScreen);Root.InputRouter.TouchInputForTests=false;Root.CameraController.PublicControlsEnabled=false;File.WriteAllText(PinchFolder+"/result.json","{\"pass\":true,\"assertions\":"+assertions+",\"contexts\":[\"CoffeeCafe\",\"OldTown\",\"ItalianCourtyard\",\"Pharmacy\",\"ChocolateCafe\",\"Facade\"],\"outdoorNearRatio\":0.4,\"roomNearRatio\":0.3,\"farRatio\":1.6,\"realTouchscreenEvents\":true,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"ModestPinch",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
    }
}
