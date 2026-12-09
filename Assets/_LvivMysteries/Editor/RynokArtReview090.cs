using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        static string RynokFolder=>"Builds/QA/rynok-v090/"+SessionState.GetString(Key+"RynokStage","before");
        static string rynokQuest;
        public static void RunRynokBaseline(){RunRynok("before");}
        public static void RunRynokSample(){RunRynok("sample");}
        public static void RunRynokFinal(){RunRynok("final");}
        static void RunRynok(string stage)
        {
            SessionState.SetString(Key+"RynokStage",stage);SessionState.SetBool(Key+"RynokArt",true);
            Directory.CreateDirectory(RynokFolder);Directory.CreateDirectory(RynokFolder+"/orbit");Run();
        }
        static void RynokShot(string name,bool ui=true)
        {
            var rt=Root.worldCamera.targetTexture;var prior=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=prior;
            File.WriteAllBytes(RynokFolder+"/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);
            if(ui)ScreenCapture.CaptureScreenshot(RynokFolder+"/"+name+"-ui.png");
        }
        static Transform RynokObject(string name)=>UnityEngine.Object.FindObjectsByType<Transform>().First(t=>t.name==name&&t.gameObject.activeInHierarchy&&t.GetComponentsInChildren<MeshRenderer>().Length>0);
        static void RynokWalk(Vector3 at,float yaw,float pitch,float zoom)
        {
            Clear();StreetPlace(at);Root.CameraController.Preferences.streetAssist=false;Root.CameraController.SetStreetAssistance(60,1,0);Root.CameraController.SetExplorePose(yaw,pitch,zoom,true);
        }
        static void RynokDetail(Transform target,Vector3 focus,float size,float yaw,float pitch)
        {
            Clear();Root.StartLandmarkView(target,"ОГЛЯД ДЕТАЛЕЙ ПЛОЩІ");Assert(Root.overview,"Diagnostic inspection entered for "+target.name);Root.CameraController.SetViewRotation(Quaternion.Euler(pitch,yaw,0));Root.CameraController.SetClipping(.3f,700);Root.CameraController.SetView(focus,size,150,true);
        }
        static void BuildRynokArtSteps()
        {
            if(SessionState.GetBool(Key+"RynokLighting",false)){BuildRynokLightingSteps();return;}
            if(SessionState.GetBool(Key+"RynokLightPreview",false)){BuildRynokLightPreviewSteps();return;}
            if(SessionState.GetBool(Key+"RynokRear",false)){BuildRynokRearSteps();return;}
            steps=new();Add(Clear);Add(Baseline);Add(()=>
            {
                rynokQuest=QuestSignature();
                File.WriteAllText(RynokFolder+"/actions.txt",ActionSignature());
                File.WriteAllText(RynokFolder+"/collision.txt",CollisionSignature());
                Assert(LvivBuild.ProductionPaths().Length==27,"Rynok art preserves scene catalog");
                if(SessionState.GetString(Key+"RynokStage","before")!="before")RynokPreparedChecks();
            });
            Add(()=>Root.StartOverview(),1.5f);Add(()=>RynokShot("square-overview"));Add(Clear);
            Add(()=>RynokDetail(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,new Vector3(27,10,-6),19,250,38),1);
            Add(()=>RynokShot("ratusha-east-corner"));Add(Clear);
            Add(()=>RynokDetail(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,new Vector3(3,7,-27),14,345,32),1);
            Add(()=>RynokShot("ratusha-entrance"));Add(Clear);
            foreach(var id in new[]{"diana","neptune","adonis","amphitrite"})
            {
                string name=id;Add(()=>{var target=RynokObject("fountain."+name);var poi=ChapterTwoMap.Geography("OldTown").pois.First(p=>p.id=="fountain."+name);RynokDetail(target,new Vector3(poi.x,2,poi.z),6,45,38);},.7f);
                Add(()=>RynokShot("fountain-"+name));Add(Clear);
            }
            foreach(float yaw in new[]{75f,45f,110f,255f})
            {
                float angle=yaw;Add(()=>RynokDetail(RynokObject("OSM building 40887647"),new Vector3(96,8,-5),13,angle,38),.7f);Add(()=>RynokShot("coffee-angle-"+angle));Add(Clear);
            }
            foreach(float pitch in new[]{15f,38f,55f,85f})
            {
                float angle=pitch;Add(()=>RynokWalk(new Vector3(71,.05f,-7),75,angle,14),1);Add(()=>RynokShot("walking-p"+angle));
            }
            Add(()=>RynokDetail(RynokObject("OSM building 40887648"),new Vector3(88,8,10),15,75,55),1);Add(()=>RynokShot("three-facades"));Add(Clear);
            if(SessionState.GetString(Key+"RynokStage","")=="final")
            {
                var geography=ChapterTwoMap.Geography("OldTown");
                foreach(var art in RynokArtCatalog.Manifest.buildings.Where(b=>b.enabled&&b.osmId!="relation/3578153"))
                {
                    var b=geography.buildings.Single(g=>g.id==art.osmId);int edge=art.frontEdge,j=(edge+1)%(b.points.Length/2);
                    var a=new Vector3(b.points[edge*2],0,b.points[edge*2+1]);var c=new Vector3(b.points[j*2],0,b.points[j*2+1]);var mid=(a+c)/2;var normal=Quaternion.Euler(0,90,0)*(c-a).normalized;
                    // Determine the exterior half-plane from the footprint centre.
                    Vector3 centre=Vector3.zero;for(int i=0;i<b.points.Length;i+=2)centre+=new Vector3(b.points[i],0,b.points[i+1]);centre/=b.points.Length/2;if(Vector3.Dot(normal,centre-mid)>0)normal=-normal;
                    float baseYaw=Mathf.Atan2(-normal.x,-normal.z)*Mathf.Rad2Deg;string id=art.osmId;float size=Mathf.Max(10,Vector3.Distance(a,c)*.68f);
                    foreach(float offset in new[]{-35f,0f,35f,180f}){float yaw=baseYaw+offset;string suffix=offset.ToString();Add(()=>RynokDetail(RynokObject("OSM building "+id),mid+Vector3.up*8,size,yaw,38),.15f);Add(()=>RynokShot("building-"+id+"-"+suffix,false),.05f);Add(Clear,.05f);}
                    Add(()=>RynokDetail(RynokObject("OSM building "+id),centre,Mathf.Max(size,20),baseYaw,85),.15f);Add(()=>RynokShot("building-"+id+"-roof",false),.05f);Add(Clear,.05f);
                }
            }
            Add(()=>RynokWalk(new Vector3(71,.05f,-7),0,55,14),1);
            for(int frame=0;frame<120;frame++)
            {
                int n=frame;Add(()=>Root.CameraController.SetExplorePose(n*3,55,14,true),.07f);Add(()=>RynokShot("orbit/"+n.ToString("D3"),false),.01f);
            }
            Add(()=>
            {
                Assert(QuestSignature()==rynokQuest,"Art capture does not change quest progress");
                var c=Root.worldCamera;Assert(c.targetTexture.height==360&&c.targetTexture.filterMode==FilterMode.Point,"Native point-filtered360 world");
                File.WriteAllText(RynokFolder+"/result.json",JsonUtility.ToJson(new RynokCaptureResult{status="CAPTURED",stage=SessionState.GetString(Key+"RynokStage","before"),assertions=assertions,worldWidth=c.targetTexture.width,worldHeight=c.targetTexture.height,scenes=27,orbitFrames=120,questUnchanged=true,pixel8Accessed=false},true));
                SessionState.SetBool(Key+"RynokArt",false);SessionState.SetBool(Key,false);ExitQaReview(0);
            });
        }
        static void RynokPreparedChecks()
        {
            Assert(ActionSignature()==File.ReadAllText("Builds/QA/rynok-v090/before/actions.txt"),"All action IDs, portals, ranges and positions match baseline");
            var prepared=UnityEngine.Object.FindAnyObjectByType<PreparedEnvironment>();Assert(prepared,"Prepared sample loaded");
            Assert(Root.worldCamera.targetTexture.depth>=24,"World target retains stencil for nonoverlapping static shadows");
            int localized=0,protectedCount=0;
            foreach(var data in prepared.visibilityChunks)
            {
                Assert(data.Valid&&data.schema==2,"Explicit cutaway metadata survives export");
                foreach(var group in data.groups)
                {
                    foreach(var renderer in group.renderers)Assert(!OcclusionOwnership.Protected(renderer.transform),"Protected gameplay geometry excluded from cutaway");
                    if(!group.localizedCutaway)continue;localized++;
                    foreach(var index in group.materialSets)foreach(var material in data.library.materialSets[index].levels[8].materials)Assert(material.shader.name=="Lviv Mysteries/Painted Architecture"&&material.GetFloat("_RynokCutaway")>.5f,"Localized prepared shader survives export");
                }
            }
            foreach(var renderer in prepared.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.name.Contains("protected entrance")){protectedCount++;Assert(OcclusionOwnership.Protected(renderer.transform),"Authored portal remains protected after batching");}
                if(renderer.sharedMaterials.Any(m=>m&&m.HasProperty("_RynokVertexColors")&&m.GetFloat("_RynokVertexColors")>.5f))Assert(renderer.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color),"Ambient vertex colors survive static preparation: "+renderer.name);
            }
            Assert(localized>=10&&protectedCount>=6,"Sample wall/roof groups and protected entries retained");
            var manager=Root.OcclusionManager;var camera=Root.worldCamera;var motor=Root.player;
            int variants=manager.MaterialVariantCount;
            var alloc=MeasuredAllocations.RequireZero(()=>manager.Explore(camera,motor,1/30f),300,"Rynok localized visibility");
            Assert(alloc==0&&Root.OcclusionManager.MaterialVariantCount==variants,"Steady cutaway performs no managed allocations or material creation");
            Root.OcclusionManager.RestoreAll();Assert(Shader.GetGlobalFloat("_RynokCutawayCount")==0,"Cutaway clears on restoration");
            File.WriteAllText(RynokFolder+"/integration-checks.json","{\"pass\":true,\"localizedGroups\":"+localized+",\"protectedEntranceRenderers\":"+protectedCount+",\"steadyManagedAllocations\":0,\"newRuntimeMaterials\":0,\"actionBindingsMatchBaseline\":true}");
        }
        [Serializable] sealed class RynokCaptureResult {public string status,stage;public int assertions,worldWidth,worldHeight,scenes,orbitFrames;public bool questUnchanged,pixel8Accessed;}
    }
}
