using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string AngleFolder="Builds/QA/camera-angle-081";
        static string angleQuestSignature;static Vector2 angleTouchStart;static float angleExpectedYaw;
        public static void RunWideAngles(){SessionState.SetBool(Key+"WideAngles",true);Run();}
        static void AngleCapture(string id)
        {
            var rt=Root.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;
            var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=previous;
            File.WriteAllBytes(AngleFolder+"/"+id+"-world.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(AngleFolder+"/"+id+"-ui.png");
        }
        static void AngleDrag(int id,Vector2 fraction)
        {
            Add(()=>{angleTouchStart=new Vector2(Screen.width*.70f,Screen.height*.50f);Touch(id,angleTouchStart,UnityEngine.InputSystem.TouchPhase.Began);},.1f);
            Add(()=>Touch(id,angleTouchStart+Vector2.Scale(fraction,new Vector2(Screen.width,Screen.height)),UnityEngine.InputSystem.TouchPhase.Moved),.1f);
            Add(()=>Touch(id,angleTouchStart+Vector2.Scale(fraction,new Vector2(Screen.width,Screen.height)),UnityEngine.InputSystem.TouchPhase.Ended),.2f);
        }
        static void BuildWideAngleSteps()
        {
            Directory.CreateDirectory(AngleFolder);steps=new();Add(Clear);Add(Baseline);Add(Controls);
            Add(()=>Root.CameraController.SetExplorePose(45,15,Root.CameraController.MaxZoom,true),.7f);
            Add(()=>{var c=Root.worldCamera;Assert(c.ViewportToWorldPoint(new Vector3(.5f,0,c.nearClipPlane)).y>.15f,"Lowest near-plane edge stays above ground at widest low-angle zoom");});
            Add(()=>
            {
                angleQuestSignature=TramQuestSignature();touchScreen=InputSystem.AddDevice<Touchscreen>("Wide angle QA touchscreen");Root.InputRouter.TouchInputForTests=true;Root.CameraController.SetExplorePose(45,38,14,true);
                var settings=ExplorationConfiguration.Load();Near(settings.yawDegreesPerDp,.30f,"Fifty percent faster horizontal swipe");Near(settings.pitchDegreesPerDp,.22f,"More responsive vertical swipe");
                float dp=Screen.dpi>0?Mathf.Max(.5f,Screen.dpi/160):1;angleExpectedYaw=CameraMath.Wrap(45+Screen.width*.14f/dp*settings.yawDegreesPerDp);
            });
            AngleDrag(601,new Vector2(.14f,0));
            Add(()=>Near(Root.CameraController.Yaw,angleExpectedYaw,"Actual world touch uses increased sensitivity",.1f));
            for(int i=0;i<3;i++)AngleDrag(610+i,new Vector2(0,.30f));
            Add(()=>Near(Root.CameraController.Pitch,85,"Upward world drag reaches new top-down limit"));
            for(int i=0;i<3;i++)AngleDrag(620+i,new Vector2(0,-.30f));
            Add(()=>{Near(Root.CameraController.Pitch,15,"Downward world drag reaches new low-angle limit");Root.InputRouter.TouchInputForTests=false;InputSystem.RemoveDevice(touchScreen);Root.CameraController.SetExplorePose(315,15,14,true);Root.CameraController.FlushPreferences();Load(SceneKind.OldTown);},4);
            Add(()=>{Clear();Near(Root.CameraController.Pitch,15,"Low angle persists through scene reload");Near(Root.CameraController.Yaw,315,"Horizontal angle persists through scene reload");EnterRestore(()=>Root.StartOverview(),"Overview restores expanded walking angle");},.6f);
            foreach(var scene in new[]{SceneKind.OldTown,SceneKind.CoffeeCafe,SceneKind.CoffeeMine,SceneKind.Pharmacy,SceneKind.ChocolateWorkshop})
            {
                var kind=scene;Add(()=>Load(kind),4);Add(Clear);
                Add(()=>Root.CameraController.SetExplorePose(45,15,Root.CameraController.Profile.size,true),.7f);
                Add(()=>{Near(Root.worldCamera.transform.eulerAngles.x,15,"Rendered low angle "+kind,.1f);AngleCapture(kind+"-low");});
                Add(()=>Root.CameraController.SetExplorePose(225,85,Root.CameraController.Profile.size,true),.7f);
                Add(()=>{Near(Root.worldCamera.transform.eulerAngles.x,85,"Rendered high angle "+kind,.1f);AngleCapture(kind+"-high");});
            }
            Add(()=>{Assert(TramQuestSignature()==angleQuestSignature,"Camera angles do not change quest progress");Assert(GameState.Current.saveVersion==3,"Quest saves remain v3");File.WriteAllText(AngleFolder+"/editor-result.json",JsonUtility.ToJson(new AngleResult{pass=true,assertions=assertions,profiles=27,renderedScenes=5,minPitch=15,maxPitch=85,yawDegreesPerDp=.30f,pitchDegreesPerDp=.22f,questSaveVersion=3,cameraPreferenceVersion=2},true));SessionState.SetBool(Key+"WideAngles",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
        [Serializable] sealed class AngleResult{public bool pass;public int assertions,profiles,renderedScenes,questSaveVersion,cameraPreferenceVersion;public float minPitch,maxPitch,yawDegreesPerDp,pitchDegreesPerDp;}
    }
}
