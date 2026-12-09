using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public sealed class FacadeDefinitions {public FacadeDefinition[] targets;}
    [Serializable] public sealed class FacadeDefinition
    {public string id,title,buildingId,frontageName;public int edge=-1;public float entryX,entryZ,outwardSign;public string hotspot;public bool useEntryLocal;public Vector3 entryLocal;}
    public sealed class FacadeSceneRegistry:MonoBehaviour
    {
        readonly Dictionary<string,FacadeInspectionTarget> locations=new();
        readonly List<FacadeInspectionTarget> all=new();public IReadOnlyList<FacadeInspectionTarget> Targets=>all;
        public FacadeInspectionTarget Find(string id)=>!string.IsNullOrEmpty(id)&&locations.TryGetValue(id,out var target)?target:null;
        public void Initialize(Transform world,SceneKind scene)
        {
            if(!ChapterTwoMap.Outdoor(scene))return;
            var resource=Resources.Load<TextAsset>("Exploration/FacadeAnchors");var definitions=JsonUtility.FromJson<FacadeDefinitions>(resource.text);
            var geo=ChapterTwoMap.Geography(scene.ToString());
            foreach(var building in geo.buildings)
            {
                var objectRoot=GameObject.Find("OSM building "+building.id);if(!objectRoot)continue;
                var definition=Array.Find(definitions.targets,d=>d.buildingId==building.id);
                Vector3 entry=definition!=null?new Vector3(definition.entryX,0,definition.entryZ):objectRoot.transform.position;
                int edge=definition!=null&&definition.edge>=0?definition.edge:FacadeMath.ClosestEdge(building,entry);if(edge<0)continue;
                var owner=objectRoot.transform;Transform frontage=null;
                if(definition!=null&&!string.IsNullOrEmpty(definition.frontageName))
                {
                    var authored=GameObject.Find(definition.frontageName);if(authored)frontage=authored.transform;
                    if(frontage&&!frontage.IsChildOf(owner))
                    {var bundle=new GameObject("Facade view ownership · "+definition.id).transform;bundle.SetParent(world,false);owner.SetParent(bundle,true);frontage.SetParent(bundle,true);owner=bundle;}
                }
                FacadeMath.GetEdge(building,edge,out var a,out var b);var normal=FacadeMath.Outward(building,edge);
                if(frontage&&definition.outwardSign!=0)normal=frontage.forward*Mathf.Sign(definition.outwardSign);
                var renderers=owner.GetComponentsInChildren<Renderer>();float height=building.height;
                foreach(var r in renderers)if(r.enabled)height=Mathf.Max(height,r.bounds.max.y);
                var bounds=new Bounds((a+b)*.5f+Vector3.up*height*.5f,new Vector3(Mathf.Abs(b.x-a.x)+1.2f,height,Mathf.Abs(b.z-a.z)+1.2f));
                if(frontage){bool first=true;foreach(var r in frontage.GetComponentsInChildren<Renderer>())if(r.enabled){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}}
                var target=owner.gameObject.AddComponent<FacadeInspectionTarget>();target.locationId=definition?.id??"osm:"+building.id;target.buildingId=building.id;target.title=definition?.title??"Кам’яниця Старого міста";target.normal=normal;target.facadeBounds=bounds;target.entrance=entry;target.dedicated=definition!=null;target.architecturalHotspot=definition?.hotspot;target.protectedRenderers=renderers;target.footprint=building;target.facadeHeight=height;
                float yaw=Quaternion.LookRotation(-normal).eulerAngles.y;
                var direction=(b-a).normalized;float along=Mathf.Clamp(Vector3.Dot(entry-a,direction),0,(b-a).magnitude);var portal=frontage&&definition.useEntryLocal?frontage.TransformPoint(definition.entryLocal):a+direction*along+Vector3.up*2.0f;
                target.anchors=new[]{Anchor("ФАСАД",bounds.center,yaw,22,bounds),Anchor("ЛІВИЙ КУТ",bounds.center,yaw-25,24,bounds),Anchor("ПРАВИЙ КУТ",bounds.center,yaw+25,24,bounds),new FacadeViewAnchor{title="ВХІД",focus=portal,yaw=yaw,pitch=12,size=4.2f}};
                locations[target.locationId]=target;all.Add(target);
            }
            foreach(var metadata in world.GetComponentsInChildren<MapInspection>())if(Find(metadata.poiId) is FacadeInspectionTarget facade)metadata.facade=facade;
        }
        static FacadeViewAnchor Anchor(string title,Vector3 focus,float yaw,float pitch,Bounds bounds)=>new(){title=title,focus=focus,yaw=CameraMath.Wrap(yaw),pitch=pitch,size=FacadeMath.FrameSize(bounds,Quaternion.Euler(pitch,yaw,0),16f/9)};
        public void AlignFallback(FacadeInspectionTarget target,Vector3 hit)
        {
            if(!target||target.dedicated||target.footprint==null)return;var building=target.footprint;int edge=FacadeMath.ClosestEdge(building,hit);if(edge<0)return;
            FacadeMath.GetEdge(building,edge,out var a,out var b);target.normal=FacadeMath.Outward(building,edge);
            var bounds=new Bounds((a+b)*.5f+Vector3.up*target.facadeHeight*.5f,new Vector3(Mathf.Abs(b.x-a.x)+1.2f,target.facadeHeight,Mathf.Abs(b.z-a.z)+1.2f));target.facadeBounds=bounds;
            float yaw=Quaternion.LookRotation(-target.normal).eulerAngles.y;target.anchors=new[]{Anchor("ФАСАД",bounds.center,yaw,22,bounds),Anchor("ЛІВИЙ КУТ",bounds.center,yaw-25,24,bounds),Anchor("ПРАВИЙ КУТ",bounds.center,yaw+25,24,bounds),new FacadeViewAnchor{title="ВХІД",focus=(a+b)*.5f+Vector3.up*2,yaw=yaw,pitch=12,size=4.2f}};
        }
        public FacadeInspectionTarget ForAction(WorldAction action)
        {
            var metadata=action.GetComponent<MapInspection>();if(metadata&&metadata.facade)return metadata.facade;
            string id=action.destinationScene switch{"CoffeeCafe"=>"coffee.venue","ChocolateShop"=>"chocolate.venue","Pharmacy"=>"pharmacy.venue","VirmenkaCafe"=>"LV_VIRMENKA","DzygaGallery"=>"LV_DZYGA",_=>null};return Find(id);
        }
    }
}
