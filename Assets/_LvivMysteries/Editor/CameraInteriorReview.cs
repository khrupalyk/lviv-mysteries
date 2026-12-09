using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        static string ArtFolder=>"Builds/QA/camera-upgrade-v070/cam03/"+(SessionState.GetBool(Key+"World",false)?"world-review":SessionState.GetBool(Key+"ArtRevision",false)?"interior-revision-review":"interior-review");
        public static void RunArt(){SessionState.SetBool(Key+"Art",true);SessionState.SetBool(Key+"Input",false);Run();}
        public static void RunArtRevision(){SessionState.SetBool(Key+"ArtRevision",true);RunArt();}
        public static void RunWorldReview(){SessionState.SetBool(Key+"World",true);SessionState.SetBool(Key+"ArtRevision",false);RunArt();}
        static void BuildArtSteps()
        {
            Directory.CreateDirectory(ArtFolder);steps=new();Add(Clear);int count=0;
            foreach(SceneKind value in Enum.GetValues(typeof(SceneKind)))
            {
                if(ChapterTwoMap.Outdoor(value)&&!SessionState.GetBool(Key+"World",false))continue;
                if(SessionState.GetBool(Key+"ArtRevision",false)&&value!=SceneKind.ChocolateTerrace&&value!=SceneKind.ItalianCourtyard&&value!=SceneKind.ScientistsHall&&value!=SceneKind.PotockiGallery&&value!=SceneKind.BookForumFestival&&value!=SceneKind.LychakivArchive)continue;
                var scene=value;count++;Add(()=>Load(scene),3);Add(Clear);
                Add(()=>
                {
                    Baseline();Assert(Root.OcclusionManager,"Cached visibility manager bound");
                    if(ChapterTwoMap.Outdoor(scene)){Assert(UnityEngine.Object.FindObjectsByType<InteriorOrbitDefinition>().Length==0,"Exterior remains open sky");return;}
                    var definitions=UnityEngine.Object.FindObjectsByType<InteriorOrbitDefinition>();Assert(definitions.Length==1&&definitions[0].scene==scene,"Exactly one correct360 surface definition "+scene);
                    bool sky=scene==SceneKind.ItalianCourtyard||scene==SceneKind.ChocolateTerrace;Assert(definitions[0].openSky==sky,"Open sky policy "+scene);
                    Assert(definitions[0].size.x>=16&&definitions[0].size.y>=12,"Original room bounds recorded");
                    if(!sky)Assert(Root.OcclusionManager.GroupCount>=4,"Separate wall and ceiling groups "+scene);
                    Assert(!Root.OcclusionManager.RoofOnlyFallback,"Dither shader available "+scene);
                });
                for(int heading=0;heading<8;heading++)
                {
                    int index=heading;Add(()=>Root.CameraController.SetExplorePose(index*45,38,Root.CameraController.Profile.size,true),.8f);
                    Add(()=>CaptureInterior(scene,index),.1f);
                }
            }
            Add(()=>
            {
                Assert(count==(SessionState.GetBool(Key+"World",false)?27:SessionState.GetBool(Key+"ArtRevision",false)?6:18),"Every requested context visited");File.WriteAllLines(ArtFolder+"/scene-evidence.txt",evidence);
                File.WriteAllText(ArtFolder+"/result.json","{\"runtimePass\":true,\"assertions\":"+assertions+",\"contexts\":"+count+",\"anglesPerContext\":8,\"artAccepted\":false,\"publicControlsReleased\":false,\"pixel8Accessed\":false}");
                ExplorationConfiguration.Load().completeInteriorSurfaces=false;SessionState.SetBool(Key+"Art",false);SessionState.SetBool(Key+"ArtRevision",false);SessionState.SetBool(Key+"World",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
        static void CaptureInterior(SceneKind scene,int heading)
        {
            if(scene==SceneKind.OldTown)
            {
                var crowns=UnityEngine.Object.FindObjectsByType<ChapterBillboard>().Where(b=>b.name=="pixel canopy").ToArray();
                Assert(crowns.Length==7,"All seven legacy Rynok crowns retain camera-facing behavior after prepared loading");
                foreach(var crown in crowns)Assert(Quaternion.Angle(crown.transform.rotation,Root.worldCamera.transform.rotation)<.1f,"Legacy crown remains readable at yaw "+heading*45);
            }
            string prefix=ArtFolder+"/"+scene+"-yaw"+(heading*45).ToString("000");var rt=Root.worldCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=rt;
            var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=previous;
            File.WriteAllBytes(prefix+"-world.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(prefix+"-ui.png");
            if(!ChapterTwoMap.Outdoor(scene)&&scene!=SceneKind.ChocolateTerrace)Assert(Root.OcclusionManager.MaterialVariantCount>0,"Prewarmed dither variants remain available "+scene);
        }
    }
}
