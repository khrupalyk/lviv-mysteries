using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class PreparedOcclusionReview
    {
        const string Key="LvivPreparedOcclusionReview",Folder="Builds/QA/camera-upgrade-v070/cam07a";
        static Transform world,opening,roof,crown,overflow;static Camera camera;static CharacterController motor;static Material material;static Texture2D texture;static Sprite sprite;
        static PreparedOcclusionData data;static CameraOcclusionManager manager;static int phase,frame,assertions;static bool originalRule;
        static PreparedOcclusionReview(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){phase=0;frame=Time.frameCount+2;assertions=0;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        public static void Run(){Directory.CreateDirectory(Folder);SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;}
        [Serializable] sealed class MaterialInspection{public bool pass,hostShaderSupported;public string renderer,sourceHash;public int variantCount,materialSets,fadedMaterials,ditherMaterials;}
        public static void InspectPreparedMaterials()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PreparedEnvironmentCatalog>(EnvironmentPreparation.Folder+"/OldTown.asset");
            var expected=Resources.Load<Shader>("Exploration/WorldDither");PreparedOcclusionLibrary library=null;
            foreach(var path in catalog.chunkResources)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_LvivMysteries/Resources/"+path+".prefab");var chunk=prefab.GetComponent<PreparedEnvironmentChunk>();
                if(chunk.visibility){if(library&&library!=chunk.visibility.library)throw new Exception("Prepared material libraries differ");library=chunk.visibility.library;}
            }
            var report=new MaterialInspection{renderer=SystemInfo.graphicsDeviceType.ToString(),sourceHash=catalog.sourceHash,hostShaderSupported=expected&&expected.isSupported,variantCount=library?library.variantCount:0,materialSets=library?library.materialSets.Length:0};
            if(library)foreach(var set in library.materialSets)for(int level=1;level<set.levels.Length;level++)foreach(var value in set.levels[level].materials){report.fadedMaterials++;if(value&&value.shader==expected)report.ditherMaterials++;}
            report.pass=expected&&report.variantCount>0&&report.ditherMaterials==report.fadedMaterials&&report.fadedMaterials>0;
            const string output="Builds/QA/camera-upgrade-v070/cam07b/loading-slot-refill/material-inspection.json";File.WriteAllText(output,JsonUtility.ToJson(report,true));
            if(!report.pass)throw new Exception("Prepared dither material variants missing; inspect "+output);
        }
        static void Check(bool value,string message){if(!value)throw new Exception(message);assertions++;}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)Finish(message+"\n"+stack);}
        static void Finish(string error=null)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            if(error!=null)File.WriteAllText(Folder+"/prepared-query-failure.txt",error);
            else File.WriteAllText(Folder+"/prepared-query-result.json","{\"pass\":true,\"assertions\":"+assertions+",\"scope\":\"Prepared query geometry, shared ownership, material rows, canopy, overflow, destruction and zero warm managed bytes\",\"pixel8Accessed\":false}");
            EditorApplication.Exit(error==null?0:1);
        }
        static Transform Owner(string name,Vector3 position){var t=new GameObject(name).transform;t.SetParent(world,false);t.position=position;t.gameObject.AddComponent<OcclusionPart>();return t;}
        static void Box(Transform parent,Vector3 local,Vector3 scale)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.transform.SetParent(parent,false);go.transform.localPosition=local;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;Object.Destroy(go.GetComponent<Collider>());
        }
        static void Tick()
        {
            if(Time.frameCount<frame)return;
            try
            {
                if(phase==0)
                {
                    originalRule=Physics.GetIgnoreLayerCollision(9,0);world=new GameObject("Prepared query fixture").transform;material=new Material(Resources.Load<Material>("WorldLit"));
                    camera=new GameObject("Fixture camera").AddComponent<Camera>();camera.transform.rotation=Quaternion.identity;camera.enabled=false;
                    motor=new GameObject("Fixture motor").AddComponent<CharacterController>();motor.height=1.8f;motor.radius=.45f;motor.center=Vector3.up*.9f;
                    opening=Owner("Wall opening",Vector3.zero);Box(opening,new Vector3(-2,1,0),new Vector3(1,2,.25f));Box(opening,new Vector3(2,1,0),new Vector3(1,2,.25f));
                    roof=Owner("roof",new Vector3(8,0,0));Box(roof,new Vector3(0,1,0),new Vector3(2,2,.2f));
                    crown=Owner("Sprite crown",new Vector3(16,0,0));var canopy=new GameObject("Painted linden canopy").AddComponent<SpriteRenderer>();canopy.transform.SetParent(crown,false);canopy.transform.localPosition=Vector3.up;
                    texture=new Texture2D(8,8);var pixels=new Color[64];for(int i=0;i<64;i++)pixels[i]=Color.green;texture.SetPixels(pixels);texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,8,8),Vector2.one*.5f,4);canopy.sprite=sprite;canopy.color=new Color(.6f,.7f,.8f,.8f);
                    overflow=new GameObject("Overflow owners").transform;overflow.SetParent(world,false);
                    for(int i=0;i<1030;i++){var owner=Owner("Distinct query owner "+i,new Vector3(30,0,-120+i*.1f));owner.SetParent(overflow,true);Box(owner,Vector3.up,new Vector3(2,2,.01f));}
                    manager=new GameObject("Source visibility manager").AddComponent<CameraOcclusionManager>();manager.Initialize(world);data=manager.ExportPrepared(world,"fixture-v1");Object.Destroy(manager.gameObject);phase=1;frame=Time.frameCount+2;return;
                }
                if(phase==1)
                {
                    Check(data.Valid,"Prepared records valid");Check(data.groups.Length==1033,"Distinct groups preserved");Check(data.library.materialSets.Length==1,"Identical material rows shared");
                    manager=new GameObject("Bound visibility manager").AddComponent<CameraOcclusionManager>();var bind=manager.BindPrepared(data,float.MaxValue);while(bind.MoveNext()){}Physics.SyncTransforms();
                    Check(opening.GetComponentsInChildren<MeshCollider>().Length==1,"Opening combines two renderers into one exact mesh query");
                    motor.transform.position=new Vector3(0,.05f,2);manager.Explore(camera,motor,1);Check(manager.LastRequestedGroups==0,"Combined query preserves the wall opening");
                    motor.transform.position=new Vector3(-2,.05f,2);manager.Explore(camera,motor,1);Check(manager.LastRequestedGroups==1,"Combined query hits the left wall");
                    var renderer=opening.GetComponentInChildren<MeshRenderer>();Check(renderer.sharedMaterial!=material&&renderer.sharedMaterial.shader.name.Contains("Dither"),"Baked material row is used");
                    int variants=manager.MaterialVariantCount;long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<300;i++)manager.Explore(camera,motor,1/30f);Check(GC.GetAllocatedBytesForCurrentThread()-before==0,"Prepared query updates allocate zero managed bytes");Check(manager.MaterialVariantCount==variants,"No new runtime material variants");
                    manager.Protect(opening);Check(renderer.sharedMaterial==material,"Selected owner restores exact source material");manager.RestoreAll();
                    motor.transform.position=new Vector3(8,.05f,2);manager.RoofOnlyFallback=true;manager.Explore(camera,motor,1);Check(!roof.GetComponentInChildren<MeshRenderer>().enabled,"Prepared roof fallback hides roof");manager.Protect(roof);Check(roof.GetComponentInChildren<MeshRenderer>().enabled,"Protected roof restored");manager.RoofOnlyFallback=false;manager.RestoreAll();
                    motor.transform.position=new Vector3(16,.05f,2);manager.Explore(camera,motor,1);var canopy=crown.GetComponentInChildren<SpriteRenderer>();Check(Mathf.Abs(canopy.color.a-.2f)<.001f,"Baked canopy proxy fades to quarter alpha");manager.RestoreAll();Check(Mathf.Abs(canopy.color.a-.8f)<.001f,"Canopy restores original tint");
                    motor.transform.position=new Vector3(30,.05f,2);manager.Explore(camera,motor,1);Check(manager.OverflowCount>0,"Prepared distinct owners saturate all query buffers");Check(manager.LastRequestedGroups==1030,"Overflow cached-bounds fallback retains all owners");manager.RestoreAll();
                    Object.Destroy(opening.gameObject);phase=2;frame=Time.frameCount+2;return;
                }
                if(phase==2)
                {
                    manager.Tick(1/30f);manager.RestoreAll();Check(manager.MaterialVariantCount==data.library.variantCount,"Destroyed owner cleanup preserves shared variants");
                    Object.Destroy(manager.gameObject);Object.Destroy(world.gameObject);Object.Destroy(camera.gameObject);Object.Destroy(motor.gameObject);Object.Destroy(texture);Object.Destroy(sprite);phase=3;frame=Time.frameCount+2;return;
                }
                Check(Physics.GetIgnoreLayerCollision(9,0)==originalRule,"Query layer collision settings restored after prepared unload");
                foreach(var set in data.library.materialSets)for(int level=1;level<9;level++)foreach(var value in set.levels[level].materials)if(value&&value!=material)Object.Destroy(value);
                Object.Destroy(data.library);Object.Destroy(material);Finish();
            }
            catch(Exception error){Finish(error.ToString());}
        }
    }
}
