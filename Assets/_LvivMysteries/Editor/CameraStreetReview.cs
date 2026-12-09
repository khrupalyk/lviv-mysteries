using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string StreetFolder="Builds/QA/camera-upgrade-v070/cam06";
        static string streetQuest;static float manualPitch,manualZoom;static long streetBytes;
        static Vector3 streetWalkStart;static Renderer[] protectedRoomArtwork;static Vector3 edgeInside,edgeOutside;
        [Serializable] sealed class StreetResult{public bool pass,pixel8Accessed;public int assertions,zones,sourceWays,portalTransitions;public long steadyCameraAndAssistBytes;}
        public static void RunStreetAssistance()
        {
            Directory.CreateDirectory(StreetFolder);if(File.Exists(StreetFolder+"/result.json"))File.Delete(StreetFolder+"/result.json");
            SessionState.SetBool(Key+"Street",true);Run();
        }
        public static void RunStreetViews(){Directory.CreateDirectory(StreetFolder);SessionState.SetBool(Key+"StreetViews",true);Run();}
        static void BuildStreetViewSteps()
        {
            steps=new();Add(Clear);Add(()=>{Root.CameraController.PublicControlsEnabled=true;Root.CameraController.SetExplorePose(213,47,15,true);StreetPlace(new Vector3(103.454f,.05f,-70.553f));},6.5f);
            Add(()=>{Assert(Root.CameraController.AssistanceWeight==1,"Overview begins from active assistance");Root.CameraController.SetClipping(.61f,777);before=Root.CameraController.Capture();Root.StartOverview();Near(Root.worldCamera.transform.eulerAngles.x,38,"Rynok overview uses authored pitch");Near(Root.worldCamera.transform.eulerAngles.y,45,"Rynok overview uses authored yaw");StreetShot("rynok-fixed-overview");},.3f);
            Add(()=>{Root.EndOverview();Restored("Rynok overview from assisted street");Root.CameraController.SetExplorePose(333,69,11.5f,true);},.8f);
            Add(()=>{before=Root.CameraController.Capture();Root.StartOverview();Near(Root.worldCamera.transform.eulerAngles.x,38,"Reused overview retains authored pitch");Near(Root.worldCamera.transform.eulerAngles.y,45,"Reused overview matches its prepared geometry");},.3f);
            Add(()=>{Root.EndOverview();Restored("Repeated Rynok overview from arbitrary pose");File.WriteAllText(StreetFolder+"/overview-result.json","{\"pass\":true,\"assertions\":"+assertions+",\"controlledPitch\":38,\"controlledYaw\":45,\"exactAssistanceAndManualRestore\":true,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"StreetViews",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void StreetPlace(Vector3 p)
        {
            Root.player.enabled=false;Root.player.transform.position=p;Root.player.enabled=true;Physics.SyncTransforms();
        }
        static void StreetShot(string name)
        {
            var rt=Root.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();RenderTexture.active=old;
            File.WriteAllBytes(StreetFolder+"/"+name+"-world.png",texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);ScreenCapture.CaptureScreenshot(StreetFolder+"/"+name+"-ui.png");
        }
        static void OneScene(SceneKind scene,string spawn=null)
        {
            Assert(Root.sceneKind==scene,"Matching scene after portal "+scene);
            Assert(UnityEngine.Object.FindObjectsByType<CharacterController>().Length==1,"One motor after portal");Assert(UnityEngine.Object.FindObjectsByType<ExplorationCameraController>().Length==1,"One camera authority after portal");
            Assert(UnityEngine.Object.FindObjectsByType<Camera>().Count(c=>c.cullingMask!=0)==1,"One world camera after portal");
            Assert(Root.worldCamera.targetTexture.height==360&&Root.worldCamera.targetTexture.filterMode==FilterMode.Point,"Point360 world after portal");
            Assert(scene==SceneKind.OldTown?Root.StreetAssistance!=null:Root.StreetAssistance==null,"Street targets are scene owned");
            if(spawn!=null){var expected=SpawnPoints.Get(scene.ToString(),spawn);Assert(new Vector2(Root.player.transform.position.x-expected.x,Root.player.transform.position.z-expected.z).magnitude<.3f,"Valid matching return spawn "+spawn);}
        }
        static void Portal(string id)
        {
            Clear();var action=UnityEngine.Object.FindObjectsByType<WorldAction>().Single(a=>a.stableId==id);var p=action.transform.position+Vector3.up*.05f;
            if(Root.sceneKind==SceneKind.OldTown)p=SpawnPoints.Get("OldTown",id=="town.chocolate"?"town.chocolate":"town.coffee");
            if(Root.sceneKind==SceneKind.CoffeeCafe&&id=="cafe.stairs")p=new Vector3(7,.05f,-2);
            if(Root.sceneKind==SceneKind.CoffeeMine)p=new Vector3(0,.05f,-2);
            StreetPlace(p);Assert(Vector3.Distance(Root.player.transform.position,action.transform.position)<action.range,"Portal in ordinary interaction range "+id);Root.InteractWith(action);
        }
        static void CacheProtectedRoom()
        {
            protectedRoomArtwork=UnityEngine.Object.FindObjectsByType<Renderer>().Where(r=>r.enabled&&OcclusionOwnership.Protected(r.transform)).ToArray();
        }
        static void RoomCheck(bool sky=false)
        {
            var ceilings=UnityEngine.Object.FindObjectsByType<RoomCeilingVisibility>();
            Assert(sky?ceilings.Length==0:ceilings.Length>=4,"Explicit room/floor ceiling policy "+Root.sceneKind);
            var center=Root.player.transform.position+Root.player.center;
            foreach(var c in ceilings)if(c.worldRoom.Contains(center))foreach(var r in c.GetComponentsInChildren<MeshRenderer>())Assert(!r.enabled,"Active room ceiling is hidden "+c.name);
            foreach(var r in protectedRoomArtwork)if(r)Assert(r.enabled,"Floor/stair/clue artwork stays enabled "+r.name);
            Assert(Physics.Raycast(Root.player.transform.position+Vector3.up*.8f,Vector3.down,2,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore),"Navigable floor/collision remains active");
            Assert(QuestSignature()==streetQuest,"Travel/visibility grants no rewards");
        }
        static void BuildStreetSteps()
        {
            steps=new();Add(Clear);Add(()=>
            {
                var assist=Root.StreetAssistance;Assert(assist&&assist.Zones.Length==5,"Five authored street zones");
                foreach(var zone in assist.Zones)
                {
                    Assert(zone.segments.Length>0,"Existing geography segments "+zone.definition.id);
                    foreach(var c in zone.GetComponentsInChildren<BoxCollider>())Assert(c.isTrigger&&c.gameObject.layer==2,"Non-physical, ray-ignored camera trigger");
                    foreach(string id in zone.definition.wayIds)Assert(ChapterTwoMap.Geography("OldTown").roads.Any(r=>r.id==id),"Source way preserved "+id);
                }
                Root.CameraController.PublicControlsEnabled=true;Root.CameraController.Preferences.streetAssist=true;Root.CameraController.SetExplorePose(137,38,14,true);streetQuest=QuestSignature();
            },5.5f);
            var locations=new[]{("street.serbska",new Vector3(103.454f,.05f,-70.553f)),("street.virmenska",new Vector3(40.321f,.05f,158.852f)),("street.staroievreiska",new Vector3(170.502f,.05f,-97.757f)),("street.krakivska",new Vector3(-83,.05f,92)),("street.andreolli",new Vector3(-103,.05f,-4.2f))};
            foreach(var item in locations)
            {
                var spot=item;Add(()=>StreetPlace(spot.Item2),1.5f);
                Add(()=>{var c=Root.CameraController;Assert(Root.StreetAssistance.ActiveZone&&Root.StreetAssistance.ActiveZone.definition.id==spot.Item1,"Geographic zone chosen "+spot.Item1);Near(c.AssistanceWeight,1,"Assistance blended in");Near(c.Yaw,137,"Assistance never changes yaw");Near(c.Output.transform.eulerAngles.x,60,"Street pitch",.1f);Near(c.Output.orthographicSize,13.16f,"Modest assisted zoom",.04f);Near(c.Pitch,38,"Automatic pitch does not alter base");Near(c.Zoom,14,"Automatic zoom does not alter preference");StreetShot(spot.Item1);});
                Add(()=>StreetPlace(new Vector3(55,.05f,-28)),1.5f);Add(()=>{Near(Root.CameraController.Output.transform.eulerAngles.x,38,"Leaving restores base pitch",.1f);Near(Root.worldCamera.orthographicSize,14,"Leaving restores base lens",.04f);});
            }
            Add(()=>
            {
                var zone=Root.StreetAssistance.Zones.First(z=>z.definition.id=="street.serbska");var segment=zone.segments[1];var middle=(segment.a+segment.b)/2;var d=(segment.b-segment.a).normalized;var n=new Vector2(-d.y,d.x);var p=middle+n*(zone.definition.halfWidth+.3f);edgeInside=new Vector3(p.x,.05f,p.y);p=middle+n*(zone.definition.halfWidth+1.2f);edgeOutside=new Vector3(p.x,.05f,p.y);StreetPlace(new Vector3(middle.x,.05f,middle.y));
            },1.5f);
            Add(()=>StreetPlace(edgeInside),.3f);Add(()=>Assert(Root.StreetAssistance.ActiveZone&&Root.CameraController.AssistanceWeight==1,"Exit margin prevents boundary flutter"));
            Add(()=>StreetPlace(edgeOutside),1.5f);Add(()=>Near(Root.CameraController.AssistanceWeight,0,"Outside margin releases zone"));
            Add(()=>StreetPlace(locations[0].Item2),1.5f);
            Add(()=>{before=Root.CameraController.Capture();Assert(before.assistWeight==1,"Inspection begins with active street assistance");Root.StartFacadeView(Root.Facades.Find("coffee.venue"));},.3f);
            Add(()=>{Root.EndOverview();Restored("Active street assistance inspection");});
            Add(()=>StreetPlace(locations[0].Item2),1.5f);Add(()=>{var c=Root.CameraController;manualPitch=c.Output.transform.eulerAngles.x+4;manualZoom=c.Output.orthographicSize;c.Orbit(new Vector2(45,4));Near(c.AssistanceWeight,0,"Manual input immediately takes control");Near(c.Pitch,manualPitch,"Manual pitch starts from visible framing",.1f);Near(c.Zoom,manualZoom,"Manual takeover keeps visible lens",.04f);},1);
            Add(()=>{Near(Root.CameraController.AssistanceWeight,0,"Assistance suppressed after manual input");Near(Root.CameraController.Yaw,182,"Manual yaw wins");before=Root.CameraController.Capture();Root.StartFacadeView(Root.Facades.Find("chocolate.venue"));},.2f);
            Add(()=>{Root.EndOverview();Restored("Street manual inspection");},2.8f);
            Add(()=>Near(Root.CameraController.AssistanceWeight,0,"Five-second manual cooldown has not expired"),1.7f);
            Add(()=>{Near(Root.CameraController.AssistanceWeight,1,"Assistance resumes after five seconds");Near(Root.CameraController.Pitch,manualPitch,"Resume preserves user's new base");Near(Root.CameraController.Yaw,182,"Resume never rotates yaw");StreetPlace(new Vector3(55,.05f,-28));},1.5f);
            Add(()=>{Near(Root.worldCamera.transform.eulerAngles.x,manualPitch,"Exit restores latest manual pitch",.1f);Near(Root.worldCamera.orthographicSize,manualZoom,"Exit restores latest manual zoom",.04f);Root.CameraController.FlushPreferences();var pref=CameraPreferences.Read().scenes.Single(p=>p.scene=="OldTown");Near(pref.pitch,manualPitch,"Only user base persisted",.1f);Near(pref.size,manualZoom,"Automatic zoom is not saved",.04f);StreetPlace(locations[0].Item2);},1.5f);
            Add(()=>{typeof(GameUI).GetMethod("ShowCameraSettings",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(Root.ui,null);UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name.StartsWith("ДОПОМОГА НА ВУЛИЦЯХ:")).onClick.Invoke();Clear();},1.5f);
            Add(()=>{Assert(!CameraPreferences.Read().streetAssist,"Assistance toggle persists separately");Near(Root.CameraController.AssistanceWeight,0,"Toggle disables modifier");Root.CameraController.Preferences.streetAssist=true;CameraPreferences.Save(Root.CameraController.Preferences);},1.5f);
            Add(()=>{touchScreen=InputSystem.AddDevice<Touchscreen>("Street pinch touchscreen");Root.InputRouter.TouchInputForTests=true;Root.Selection.Clear();playerBefore=Root.player.transform.position;Pair(UnityEngine.InputSystem.TouchPhase.Began,.45f,.55f);},.1f);
            Add(()=>Pair(UnityEngine.InputSystem.TouchPhase.Moved,.30f,.70f),.2f);
            Add(()=>{Near(Root.CameraController.Zoom,Root.CameraController.MinZoom,"Street pinch respects modest near limit");Near(Root.CameraController.AssistanceWeight,0,"Actual pinch takes priority over street modifier");Pair(UnityEngine.InputSystem.TouchPhase.Ended,.30f,.70f);},.2f);
            Add(()=>{Assert(new Vector2(Root.player.transform.position.x-playerBefore.x,Root.player.transform.position.z-playerBefore.z).magnitude<.05f,"Street pinch never walks");Assert(!Root.Selection.HasSelection,"Street pinch never selects or grants interactions");Assert(!Root.InputRouter.GestureActive,"Street pinch releases both contacts");Near(Root.CameraController.AssistanceWeight,0,"Street pinch retains manual cooldown");InputSystem.RemoveDevice(touchScreen);Root.InputRouter.TouchInputForTests=false;},5.5f);
            Add(()=>
            {
                Near(Root.CameraController.AssistanceWeight,1,"Re-enable restores local assistance");Root.CameraController.FlushPreferences();for(int i=0;i<10;i++){Root.StreetAssistance.Tick(.016f,Time.unscaledTimeAsDouble);Root.CameraController.Tick(.016f,false);}var measuredAssist=Root.StreetAssistance;var measuredCamera=Root.CameraController;streetBytes=MeasuredAllocations.RequireZero(()=>{measuredAssist.Tick(.016f,Time.unscaledTimeAsDouble);measuredCamera.Tick(.016f,false);},300,"Camera and street assistance");Assert(streetBytes==0,"Camera and street assistance allocate zero warmed managed bytes");Root.CameraController.SetExplorePose(345,38,14,true);StreetPlace(locations[0].Item2);keyboard=InputSystem.AddDevice<Keyboard>("Street walk QA keyboard");
            },5.5f);
            Add(()=>{streetWalkStart=Root.player.transform.position;Keys(UnityEngine.InputSystem.Key.W);},.8f);Add(()=>{Keys();Assert(Vector3.Distance(streetWalkStart,Root.player.transform.position)>3.5f,"Motor walks through assisted Serbska");Near(Root.CameraController.Yaw,345,"Walking assistance preserves manual yaw");var p=Root.worldCamera.WorldToViewportPoint(Root.player.transform.position+Vector3.up);Assert(p.x>.05f&&p.x<.95f&&p.y>.08f&&p.y<.9f,"Walking actor stays framed");StreetShot("serbska-walking");InputSystem.RemoveDevice(keyboard);Root.CameraController.FlushPreferences();});
            Add(()=>Portal("town.coffee"),3);Add(Clear);Add(()=>{OneScene(SceneKind.CoffeeCafe,"cafe.entry");CacheProtectedRoom();},.8f);Add(()=>{RoomCheck();StreetShot("cafe-room");});
            Add(()=>Portal("cafe.stairs"),3);Add(Clear);Add(()=>{OneScene(SceneKind.CoffeeMine,"mine.entry");CacheProtectedRoom();},.8f);Add(()=>RoomCheck());
            foreach(float z in new[]{17f,34f,1f}){float bay=z;Add(()=>StreetPlace(new Vector3(0,.05f,bay)),.9f);Add(()=>{RoomCheck();foreach(var room in UnityEngine.Object.FindObjectsByType<RoomCeilingVisibility>())if(!room.worldRoom.Contains(Root.player.transform.position+Root.player.center))Assert(room.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),"Previous mine bay ceiling restored");StreetShot("mine-bay-"+bay);});}
            Add(()=>Portal("mine.exit"),3);Add(Clear);Add(()=>{OneScene(SceneKind.CoffeeCafe,"cafe.stairs");CacheProtectedRoom();},.8f);Add(()=>RoomCheck());Add(()=>Portal("cafe.exit"),3);Add(Clear);Add(()=>{OneScene(SceneKind.OldTown,"town.coffee");Near(Root.CameraController.Yaw,345,"Exterior camera preference survives café/mine return");});
            Add(()=>Portal("town.chocolate"),3);Add(Clear);
            foreach(var route in new[]{(SceneKind.ChocolateShop,"chocolate.shop.up"),(SceneKind.ChocolateWorkshop,"chocolate.workshop.up"),(SceneKind.ChocolateCafe,"chocolate.cafe.up"),(SceneKind.ChocolateTerrace,"")})
            {
                var step=route;Add(()=>{OneScene(step.Item1);CacheProtectedRoom();},.8f);Add(()=>{RoomCheck(step.Item1==SceneKind.ChocolateTerrace);StreetShot(step.Item1.ToString());});if(step.Item2!=""){Add(()=>Portal(step.Item2),3);Add(Clear);}
            }
            foreach(var route in new[]{("chocolate.terrace.down",SceneKind.ChocolateCafe,"chocolate.cafe.up"),("chocolate.cafe.down",SceneKind.ChocolateWorkshop,"chocolate.workshop.up"),("chocolate.workshop.down",SceneKind.ChocolateShop,"chocolate.shop.stairs"),("chocolate.shop.exit",SceneKind.OldTown,"town.chocolate")})
            {
                var step=route;Add(()=>Portal(step.Item1),3);Add(Clear);Add(()=>{OneScene(step.Item2,step.Item3);if(step.Item2!=SceneKind.OldTown)CacheProtectedRoom();},.8f);Add(()=>{if(step.Item2!=SceneKind.OldTown)RoomCheck();});
            }
            Add(()=>{Assert(streetQuest==QuestSignature(),"Room returns and camera assistance preserve mission state");File.WriteAllText(StreetFolder+"/result.json",JsonUtility.ToJson(new StreetResult{pass=true,assertions=assertions,zones=5,sourceWays=15,portalTransitions=12,steadyCameraAndAssistBytes=streetBytes,pixel8Accessed=false},true));SessionState.SetBool(Key+"Street",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
    }
}
