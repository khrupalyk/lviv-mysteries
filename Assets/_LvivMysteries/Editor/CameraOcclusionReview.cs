using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class CameraOcclusionReview
    {
        const string Key="LvivCAM03OcclusionReview";
        public const string Folder="Builds/QA/camera-upgrade-v070/cam03";
        static int assertions;static bool failed;
        static CameraOcclusionReview(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){assertions=0;failed=false;new GameObject("Occlusion acceptance runner").AddComponent<OcclusionReviewRunner>().StartCoroutine(Guard(Tests()));}};}
        public static void Run(){Directory.CreateDirectory(Folder);if(File.Exists(Folder+"/occlusion-result.json"))File.Delete(Folder+"/occlusion-result.json");SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;}
        static void Check(bool value,string message){if(!value)throw new Exception(message);assertions++;}
        static IEnumerator Guard(IEnumerator sequence)
        {
            while(true)
            {
                object current=null;bool next=false;
                try{next=sequence.MoveNext();if(next)current=sequence.Current;}
                catch(Exception e){failed=true;File.WriteAllText(Folder+"/occlusion-failure.txt",e.ToString());}
                if(failed||!next)break;yield return current;
            }
            SessionState.SetBool(Key,false);
            if(!failed)File.WriteAllText(Folder+"/occlusion-result.json","{\"pass\":true,\"assertions\":"+assertions+",\"test\":\"PlayMode query ownership, protection, overflow, dither, fallback and restoration\",\"artAccepted\":false,\"pixel8Accessed\":false}");
            EditorApplication.Exit(failed?1:0);
        }
        static GameObject Box(string name,Transform parent,Vector3 p,Vector3 scale,Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.position=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.Destroy(g.GetComponent<Collider>());return g;
        }
        static IEnumerator Tests()
        {
            bool originalRule=Physics.GetIgnoreLayerCollision(9,0);
            var shader=Resources.Load<Shader>("Exploration/WorldDither");Check(shader&&shader.isSupported,"URP dither resource included and supported");
            foreach(var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))Check(message.severity!=UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error,"Shader compiled: "+message.message);
            var world=new GameObject("Visibility ownership fixture").transform;var material=new Material(Resources.Load<Material>("WorldLit"));material.color=Color.green;
            var owner=new GameObject("West wall").AddComponent<OcclusionPart>();owner.transform.SetParent(world,false);
            var wall=Box("wall section",owner.transform,new Vector3(0,1,0),new Vector3(4,2,.2f),material);
            var second=new GameObject("Shared ornament").AddComponent<OcclusionPart>();second.transform.SetParent(world,false);second.sharedOwner=owner;
            var ornament=Box("attached ornament",second.transform,new Vector3(.5f,1,-.1f),new Vector3(.3f,1,.3f),material);
            var clue=Box("protected clue",owner.transform,new Vector3(0,1,-.5f),Vector3.one*.2f,material);clue.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            var entrance=Box("protected door",owner.transform,new Vector3(1,1,-.1f),Vector3.one*.4f,material);entrance.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            var roof=new GameObject("Roof quarter").AddComponent<OcclusionPart>();roof.transform.SetParent(world,false);roof.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Roof;
            var roofMesh=Box("roof underside",roof.transform,new Vector3(0,3,0),new Vector3(5,.2f,5),material);
            var ground=Box("protected ground",roof.transform,new Vector3(0,0,0),new Vector3(5,.1f,5),material);ground.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            Check(OcclusionOwnership.Owner(second)==owner,"Shared ornament resolves to wall owner");
            var manager=world.gameObject.AddComponent<CameraOcclusionManager>();manager.Initialize(world);Check(!manager.RoofOnlyFallback,"Dither path is supported");Check(manager.GroupCount==2,"Shared-owner groups deduplicated");int materials=manager.MaterialVariantCount;Check(materials==8,"Variants shared across all groups, prewarmed");
            yield return null;Physics.SyncTransforms();
            var camera=new GameObject("Query fixture camera").AddComponent<Camera>();camera.transform.rotation=Quaternion.identity;
            var motor=new GameObject("Existing motor fixture").AddComponent<CharacterController>();motor.radius=.45f;motor.height=1.8f;motor.center=Vector3.up*.9f;motor.transform.position=new Vector3(0,.05f,2);
            manager.Explore(camera,motor,1);Check(manager.LastRequestedGroups==1,"Sight probes hit wall and deduplicate shared ornament");
            camera.transform.position=new Vector3(0,1,-6);camera.orthographic=true;camera.orthographicSize=3;
            yield return null;yield return null;
            foreach(var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))Check(message.severity!=UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error,"Dither shader after visible rendering: "+message.message);
            Check(wall.GetComponent<Renderer>().sharedMaterial!=material,"Obstruction swaps to cached dither material");
            Check(clue.GetComponent<Renderer>().enabled&&clue.GetComponent<Renderer>().sharedMaterial==material,"Clue remains opaque and enabled");Check(entrance.GetComponent<Renderer>().sharedMaterial==material,"Door stays opaque");Check(ground.GetComponent<Renderer>().sharedMaterial==material,"Ground stays opaque");
            for(int i=0;i<300;i++)manager.Explore(camera,motor,1/30f);Check(manager.MaterialVariantCount==materials,"First and repeated obstruction create no new material variants");
            long allocated=MeasuredAllocations.RequireZero(()=>manager.Explore(camera,motor,1/30f),300,"Visibility");Check(allocated==0,"Steady managed allocation in300 visibility updates: "+allocated);
            manager.Protect(owner.transform);manager.Request(0);manager.Tick(1);Check(wall.GetComponent<Renderer>().sharedMaterial==material,"Selected facade restores opacity immediately");
            manager.Protect(null);owner.Obstruct();manager.Tick(1);manager.Protect(owner.transform);manager.Tick(1/30f);Check(wall.GetComponent<Renderer>().sharedMaterial==material,"Protected facade cannot re-fade during a short-frame restoration");
            manager.RestoreAll();manager.RoofOnlyFallback=true;owner.Obstruct();roof.Obstruct();manager.Tick(1);Check(wall.GetComponent<Renderer>().enabled,"Fallback retains wall rendering");Check(!roofMesh.GetComponent<Renderer>().enabled,"Fallback hides only roof");Check(ground.GetComponent<Renderer>().enabled,"Fallback never hides ground");
            manager.RestoreAll();Check(roofMesh.GetComponent<Renderer>().enabled,"Fallback restores roof");manager.RoofOnlyFallback=false;
            owner.Obstruct();manager.Tick(1);yield return new WaitForSeconds(.4f);manager.Tick(1);Check(wall.GetComponent<Renderer>().sharedMaterial==material,"Unobstructed group restores after hysteresis");
            motor.enabled=false;motor.transform.position=new Vector3(0,.05f,-2);motor.enabled=true;Physics.SyncTransforms();motor.Move(Vector3.forward*4);Check(Mathf.Abs(motor.transform.position.z-2)<.1f,"Query meshes do not block CharacterController movement or alter target: "+motor.transform.position);
            var roomWorld=new GameObject("Active room ceiling fixture").transform;roomWorld.gameObject.AddComponent<OcclusionPart>();roomWorld.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Roof;
            roomWorld.gameObject.AddComponent<RoomCeilingVisibility>().worldRoom=new Bounds(new Vector3(0,2,0),new Vector3(10,4,10));
            var roomRoof=Box("room roof",roomWorld,new Vector3(0,3,0),new Vector3(10,.2f,10),material);var roomGround=Box("room ground",roomWorld,Vector3.zero,new Vector3(10,.1f,10),material);roomGround.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            var roomManager=roomWorld.gameObject.AddComponent<CameraOcclusionManager>();roomManager.Initialize(roomWorld);yield return null;Physics.SyncTransforms();roomManager.Explore(camera,motor,.1f);Check(roomRoof.GetComponent<Renderer>().enabled,"Room ceiling transitions before hiding");roomManager.Explore(camera,motor,1);Check(!roomRoof.GetComponent<Renderer>().enabled,"Whole active-room ceiling clears away from player ray: player="+motor.transform.position+" requested="+roomManager.LastRequestedGroups+" groups="+roomManager.GroupCount);Check(roomGround.GetComponent<Renderer>().enabled,"Active-room rule retains ground");
            long roomBytes=MeasuredAllocations.RequireZero(()=>roomManager.Explore(camera,motor,1/30f),300,"Room visibility");Check(roomBytes==0,"Active room visibility has zero steady managed allocation");
            motor.transform.position=new Vector3(12,.05f,2);yield return new WaitForSeconds(.4f);roomManager.Explore(camera,motor,1);Check(roomRoof.GetComponent<Renderer>().enabled,"Leaving room restores ceiling after hysteresis");UnityEngine.Object.Destroy(roomWorld.gameObject);motor.transform.position=new Vector3(0,.05f,2);
            // A sealed mesh ring has a genuine opening: proxies must not substitute its AABB.
            var holeWorld=new GameObject("Opening fixture").transform;var holePart=holeWorld.gameObject.AddComponent<OcclusionPart>();
            Box("left opening wing",holeWorld,new Vector3(-2,1,10),new Vector3(1,2,.2f),material);Box("right opening wing",holeWorld,new Vector3(2,1,10),new Vector3(1,2,.2f),material);
            WorldOptimization.Combine(holeWorld);yield return null;var holeManager=holeWorld.gameObject.AddComponent<CameraOcclusionManager>();holeManager.Initialize(holeWorld);yield return null;Physics.SyncTransforms();motor.transform.position=new Vector3(0,.05f,12);holeManager.Explore(camera,motor,1);Check(holeManager.LastRequestedGroups==0,"Batched mesh opening remains clear to visibility query");
            // Force all three nonalloc buffer capacities to saturate with real ray hits.
            var overflowWorld=new GameObject("Overflow fixture").transform;overflowWorld.gameObject.AddComponent<OcclusionPart>();
            for(int i=0;i<1030;i++)Box("thin nonphysical view sheet",overflowWorld,new Vector3(30,1,-120+i*.1f),new Vector3(2,2,.01f),material);
            yield return null;var overflow=overflowWorld.gameObject.AddComponent<CameraOcclusionManager>();overflow.Initialize(overflowWorld);yield return null;Physics.SyncTransforms();motor.transform.position=new Vector3(30,.05f,2);overflow.Explore(camera,motor,1);Check(overflow.OverflowCount>0,"Saturated query buffers take explicit conservative cached-bounds path");Check(overflow.LastRequestedGroups==1,"Overflow preserves obstruction request");
            UnityEngine.Object.Destroy(ornament);yield return null;manager.RestoreAll();Check(manager.MaterialVariantCount==materials,"Destroyed cached renderer cleanup does not create variants");
            UnityEngine.Object.Destroy(owner.gameObject);yield return null;manager.Protect(roof.transform);manager.Tick(1/30f);manager.RestoreAll();Check(manager.LastRequestedGroups==0,"Destroyed owner cleanup tolerates new inspection protection");
            var crownWorld=new GameObject("Sprite crown compatibility fixture").transform;crownWorld.gameObject.AddComponent<OcclusionPart>();
            var canopy=new GameObject("Painted linden canopy").AddComponent<SpriteRenderer>();canopy.transform.SetParent(crownWorld,false);canopy.transform.position=new Vector3(60,1,0);
            var leafTexture=new Texture2D(8,8);var pixels=new Color[64];for(int i=0;i<64;i++)pixels[i]=Color.green;leafTexture.SetPixels(pixels);leafTexture.Apply();var leafSprite=Sprite.Create(leafTexture,new Rect(0,0,8,8),Vector2.one*.5f,4);canopy.sprite=leafSprite;canopy.color=new Color(.6f,.7f,.8f,.8f);
            var crownManager=crownWorld.gameObject.AddComponent<CameraOcclusionManager>();crownManager.Initialize(crownWorld);yield return null;Physics.SyncTransforms();motor.transform.position=new Vector3(60,.05f,2);crownManager.Explore(camera,motor,1);
            Check(crownManager.LastRequestedGroups==1,"Sprite-only crown has an effective query proxy");Check(Mathf.Abs(canopy.color.a-.2f)<.001f,"Canopy retains original tint and quarter alpha");Check(canopy.enabled,"Canopy fade retains renderer");
            long crownBytes=MeasuredAllocations.RequireZero(()=>crownManager.Explore(camera,motor,1/30f),300,"Canopy visibility");Check(crownBytes==0,"Sprite crown updates allocate zero steady managed bytes");
            crownManager.Protect(crownWorld);Check(Mathf.Abs(canopy.color.a-.8f)<.001f,"Protected crown restores original alpha");crownManager.RestoreAll();Check(Mathf.Abs(canopy.color.a-.8f)<.001f,"Canopy restoration retains original alpha");UnityEngine.Object.Destroy(crownWorld.gameObject);UnityEngine.Object.Destroy(leafSprite);UnityEngine.Object.Destroy(leafTexture);
            UnityEngine.Object.Destroy(overflowWorld.gameObject);UnityEngine.Object.Destroy(holeWorld.gameObject);UnityEngine.Object.Destroy(world.gameObject);UnityEngine.Object.Destroy(motor.gameObject);UnityEngine.Object.Destroy(camera.gameObject);yield return null;yield return null;UnityEngine.Object.Destroy(material);
            Check(Physics.GetIgnoreLayerCollision(9,0)==originalRule,"Reserved query-layer collision rules restored after last manager");
        }
    }
    public sealed class OcclusionReviewRunner:MonoBehaviour{}
}
