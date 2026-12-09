using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string FacadeFolder="Builds/QA/camera-upgrade-v070/cam04";
        static readonly string[] FacadeIds={"chocolate.venue","coffee.venue","pharmacy.venue","LV_VIRMENKA","LV_DZYGA"};
        static string facadeQuestSignature,facadePreferences;static Vector3 facadePlayer;static WorldAction distantDoor;
        public static void RunFacades(){Directory.CreateDirectory(FacadeFolder);if(File.Exists(FacadeFolder+"/result.json"))File.Delete(FacadeFolder+"/result.json");SessionState.SetBool(Key+"Facade",true);SessionState.SetBool(Key+"Art",false);Run();}
        static string QuestSignature(){var s=GameState.Current;return string.Join("|",s.chapterFlags)+";"+string.Join("|",s.chocolateFlags)+";"+string.Join("|",s.evidence)+";"+string.Join("|",s.discoveries)+";"+JsonUtility.ToJson(s.chapterTwo);}
        static void BuildFacadeSteps()
        {
            steps=new();Add(Clear);Add(Baseline);
            Add(()=>
            {
                Assert(Root.Facades&&Root.Selection,"One facade registry and selection adapter");Assert(Root.Facades.Targets.Count(t=>t.dedicated)==5,"Five dedicated facade targets");
                foreach(var id in FacadeIds){var t=Root.Facades.Find(id);Assert(t&&t.anchors.Length==4,"Four controlled anchors "+id);Near(t.normal.magnitude,1,"Normalized wall normal");Assert(t.protectedRenderers.Any(r=>r&&r.enabled),"Actual facade artwork bound "+id);}
                var pharmacy=Root.Facades.Find("pharmacy.venue");Assert(pharmacy.buildingId=="40955749","Pharmacy venue bound to its containing OSM building, not the opposite street wall");
                Root.CameraController.SetExplorePose(237,61,8.1f,true);Root.CameraController.SetClipping(.61f,777);
            },1);
            foreach(var id in FacadeIds)
            {
                string location=id;
                Add(()=>{Clear();facadePlayer=Root.player.transform.position;Root.CameraController.FlushPreferences();facadePreferences=JsonUtility.ToJson(Root.CameraController.Preferences);facadeQuestSignature=QuestSignature();before=Root.CameraController.Capture();Root.StartFacadeView(Root.Facades.Find(location));Assert(Root.ActiveFacade&&Root.overview,"Facade entered "+location);});
                for(int i=0;i<4;i++)
                {
                    int anchor=i;Add(()=>Root.SelectFacadeAnchor(anchor),.3f);
                    Add(()=>
                    {
                        var target=Root.ActiveFacade;Assert(target&&Root.FacadeAnchorIndex==anchor,"Anchor selected");Assert(!Root.ExplorationInputAllowed,"Movement locked during facade inspection");Assert((Root.player.transform.position-facadePlayer).sqrMagnitude<.0001f,"Player location unchanged");
                        Assert(Vector3.Dot(Root.worldCamera.transform.position-target.anchors[anchor].focus,target.normal)>0,"Anchor remains outside selected wall plane");
                        foreach(var r in target.protectedRenderers)if(r&&r.enabled&&r is MeshRenderer)foreach(var m in r.sharedMaterials)Assert(m.shader.name!="Lviv Mysteries/World Pixel Dither","Selected facade stays opaque");
                        var rotation=Root.worldCamera.transform.rotation;Root.CameraController.Orbit(new Vector2(90,30));Assert(Quaternion.Angle(rotation,Root.worldCamera.transform.rotation)<.01f,"Explore orbit cannot enter facade");
                        var rt=Root.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=old;File.WriteAllBytes(FacadeFolder+"/"+location+"-anchor"+anchor+"-world.png",tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);ScreenCapture.CaptureScreenshot(FacadeFolder+"/"+location+"-anchor"+anchor+"-ui.png");
                    },.1f);
                }
                Add(()=>{float size=Root.worldCamera.orthographicSize;Root.ZoomFacade(.5f);Assert(Root.worldCamera.orthographicSize<size,"Facade zoom works");Root.ZoomFacade(2);Root.EndOverview();Restored("Facade "+location);Assert(Root.ActiveFacade==null,"Facade session cleared on Back");Assert(facadePreferences==JsonUtility.ToJson(Root.CameraController.Preferences),"Inspection does not overwrite Explore preferences");Assert(facadeQuestSignature==QuestSignature(),"Architecture does not grant quest rewards");});
            }
            Add(()=>
            {
                var generic=Root.Facades.Targets.First(t=>!t.dedicated&&t.footprint.points.Length>=8);FacadeMath.GetEdge(generic.footprint,1,out var a,out var b);Root.Facades.AlignFallback(generic,(a+b)*.5f);Assert(Vector3.Angle(generic.normal,FacadeMath.Outward(generic.footprint,1))<.1f,"Ordinary building fallback follows actual selected wall edge");EnterRestore(()=>Root.StartFacadeView(generic),"Ordinary building fallback");
                var ccw=new GeoBuilding{points=new float[]{0,0,4,0,4,3,0,3}};var cw=new GeoBuilding{points=new float[]{0,0,0,3,4,3,4,0}};Assert(Vector3.Angle(FacadeMath.Outward(ccw,0),Vector3.back)<.01f,"CCW normal points outside");Assert(Vector3.Angle(FacadeMath.Outward(cw,3),Vector3.back)<.01f,"CW normal points outside");
            });
            Add(()=>{distantDoor=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.stableId=="town.pharmacy");Root.Selection.Select(distantDoor);Assert(!Root.Selection.InReach,"Distant portal remains out of reach");Root.CameraController.PublicControlsEnabled=true;keyboard=InputSystem.AddDevice<Keyboard>();facadeQuestSignature=QuestSignature();Keys(UnityEngine.InputSystem.Key.F);},.3f);
            Add(()=>{Keys();Assert(Root.sceneKind==SceneKind.OldTown&&!Root.overview,"F cannot remotely enter a selected distant portal");Assert(facadeQuestSignature==QuestSignature(),"Distant selection grants no evidence or rewards");InputSystem.RemoveDevice(keyboard);Root.CameraController.PublicControlsEnabled=false;});
            Add(()=>{var target=Root.Facades.Find("chocolate.venue");Root.StartFacadeView(target);Assert(!string.IsNullOrEmpty(target.architecturalHotspot),"Non-quest portal hotspot exists");var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="ПРО ПОРТАЛ");facadeQuestSignature=QuestSignature();button.onClick.Invoke();Assert(facadeQuestSignature==QuestSignature(),"Architectural hotspot changes no quest state");Root.EndOverview();});
            Add(()=>{var source=Root.Facades.Find("coffee.venue");temporary=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;var target=temporary.gameObject.AddComponent<FacadeInspectionTarget>();target.title="TEMP";target.normal=source.normal;target.facadeBounds=source.facadeBounds;target.anchors=source.anchors;target.protectedRenderers=temporary.GetComponentsInChildren<Renderer>();Remember();Root.StartFacadeView(target);UnityEngine.Object.Destroy(temporary.gameObject);},1);
            Add(()=>{Assert(!Root.overview&&Root.ActiveFacade==null,"Destroyed facade target returns to walking");Restored("Destroyed facade");});
            Add(()=>{Root.Selection.Clear();Root.CameraController.SetExplorePose(45,38,14,true);},1);
            Add(()=>
            {
                Root.Selection.SelectAt(new Vector2(Screen.width*.10f,Screen.height*.92f));Assert(!Root.Selection.HasSelection,"Native notebook button owns its world-space tap");
                var action=UnityEngine.Object.FindObjectsByType<WorldAction>().First(a=>a.kind==ActionKind.Levko);Assert(action,"Levko is available at the square spawn");var v=Root.worldCamera.WorldToViewportPoint(action.transform.position+Vector3.up*.9f);var point=new Vector2(v.x*Screen.width,v.y*Screen.height);
                Root.Selection.SelectAt(point);if(Root.Selection.Action!=action)
                {
                    var rayProbe=Root.worldCamera.ViewportPointToRay(v);var lines=Physics.RaycastAll(rayProbe,v.z,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore).Select(h=>h.collider.name+" layer="+h.collider.gameObject.layer+" distance="+h.distance+" part="+h.collider.GetComponentInParent<OcclusionPart>());
                    File.WriteAllLines(FacadeFolder+"/picker-probe.txt",new[]{"expected="+action.stableId+" selected="+Root.Selection.Action?.stableId+" viewport="+v+" overUI="+Root.ui.PointerOverUI(point)}.Concat(lines));
                }
                Assert(Root.Selection.Action==action,"A visible projected interactable can be selected: "+action.stableId+" at "+v+" selected="+Root.Selection.Action?.stableId);Root.Selection.Clear();
                var ray=Root.worldCamera.ViewportPointToRay(v);var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="QA opaque selection blocker";blocker.transform.position=ray.GetPoint((v.z-Root.worldCamera.nearClipPlane)*.5f);blocker.transform.localScale=Vector3.one*3;Physics.SyncTransforms();Root.Selection.SelectAt(point);Assert(Root.Selection.Action!=action,"Opaque geometry blocks interaction selection");UnityEngine.Object.Destroy(blocker);
            });
            Add(()=>{File.WriteAllText(FacadeFolder+"/result.json","{\"pass\":true,\"assertions\":"+assertions+",\"dedicatedTargets\":5,\"anchorsEach\":4,\"remoteRewardsBlocked\":true,\"preferencesPreserved\":true,\"questSaveVersion\":"+GameState.Current.saveVersion+",\"pixel8Accessed\":false}");SessionState.SetBool(Key+"Facade",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
    }
}
