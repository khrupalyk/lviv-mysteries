#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
namespace LvivMysteries.Trams
{
    // Explicit, bounded performance fixtures in development builds. These never
    // alter player position, preferences, quest fields, production cadence or assets.
    public sealed class TramDiagnosticWorkload:MonoBehaviour
    {
        [Serializable] public sealed class Request {public string mode;public float seconds=120;}
        [Serializable] public sealed class Status {public string mode,phase;public float elapsed;public int loops;public bool productionCadence;}
        [Serializable] public sealed class Inventory {public float clock;public int models,renderers,audioSources,materials;}
        GameRoot root;string folder,path;float next,started,deadline;Request request;float a,b;int loops;
        public bool Active=>request!=null;
        public void StopWorkload(){if(request!=null){Write("cancelled");request=null;}if(root&&root.Trams)root.Trams.EndDiagnostics();}
        void Start(){root=GetComponent<GameRoot>();folder=Path.GetDirectoryName(GameState.PathName);path=Path.Combine(folder,"qa-tram-request.json");}
        void LateUpdate()
        {
            if(!root||!root.WorldReady||!root.Trams)return;
            if(request==null)
            {
                if(Time.unscaledTime<next)return;next=Time.unscaledTime+1;if(!File.Exists(path))return;
                try{if(new FileInfo(path).Length>1024)throw new InvalidDataException();var candidate=JsonUtility.FromJson<Request>(File.ReadAllText(path));File.Delete(path);
                    if(candidate?.mode=="inventory"){File.WriteAllText(Path.Combine(folder,"qa-tram-inventory.json"),JsonUtility.ToJson(new Inventory{clock=root.Trams.ActiveSeconds,models=root.Trams.GetComponentsInChildren<TramModel>(true).Length,renderers=root.Trams.GetComponentsInChildren<MeshRenderer>(true).Length,audioSources=root.Trams.GetComponentsInChildren<AudioSource>(true).Length,materials=Resources.FindObjectsOfTypeAll<Material>().Length}));return;}
                    if(candidate==null||(candidate.mode!="passing"&&candidate.mode!="stops"&&candidate.mode!="two-vehicle")||!float.IsFinite(candidate.seconds)||candidate.seconds<1||candidate.seconds>360)throw new InvalidDataException();
                    request=candidate;started=root.Trams.ActiveSeconds;deadline=started+request.seconds;loops=0;
                    var routes=TramNetworkCatalog.Load().routes;float center=routes[0].NearestDistance(root.player.transform.position);a=request.mode=="stops"?Array.Find(routes[0].stops,s=>s.name=="Площа Ринок").distance-28.8f:center-12;
                    a=Mathf.Clamp(a,12,routes[0].length-60);b=Mathf.Clamp(routes[1].NearestDistance(routes[0].Sample(center))-12,12,routes[1].length-60);root.Trams.ReviewDispatchEnabled=false;ResetCars();Write("running");
                }catch(Exception e){File.Delete(path);Debug.LogWarning("Rejected tram diagnostic request: "+e.GetType().Name);request=null;}return;
            }
            if(root.Trams.ActiveSeconds>=deadline){root.Trams.EndDiagnostics();Write("complete");request=null;return;}
            float limit=request.mode=="stops"?48:request.mode=="two-vehicle"?26:50;
            if(root.Trams.Phase(0)==TramPhase.Inactive||root.Trams.VehicleDistance(0)>a+limit||(request.mode=="two-vehicle"&&(root.Trams.Phase(1)==TramPhase.Inactive||root.Trams.VehicleDistance(1)>b+26)))ResetCars();
        }
        void ResetCars(){if(request.mode=="two-vehicle")root.Trams.PreviewBoth(a,b);else root.Trams.Preview(0,a);loops++;}
        void Write(string phase){File.WriteAllText(Path.Combine(folder,"qa-tram-status.json"),JsonUtility.ToJson(new Status{mode=request.mode,phase=phase,elapsed=root.Trams.ActiveSeconds-started,loops=loops,productionCadence=false}));}
    }
}
#endif
