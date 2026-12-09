using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public sealed class StreetCameraZoneDefinition
    {
        public string id,title;public string[] wayIds;
        public float halfWidth=3.8f,exitMargin=.7f,minY=-.5f,maxY=3,pitch=60,zoomMultiplier=.94f,blendSeconds=.45f;
    }
    [Serializable] public sealed class StreetCameraZoneCatalog
    {
        public int version;public string source;public StreetCameraZoneDefinition[] zones;
        public static StreetCameraZoneCatalog Load()
        {
            var text=Resources.Load<TextAsset>("Exploration/NarrowStreetZones");if(!text)throw new InvalidOperationException("Missing street camera zone catalog");
            var catalog=JsonUtility.FromJson<StreetCameraZoneCatalog>(text.text);
            if(catalog==null||catalog.version!=1||catalog.zones==null||catalog.zones.Length!=5)throw new InvalidOperationException("Invalid street camera zone catalog");
            var ids=new HashSet<string>();
            foreach(var z in catalog.zones)
                if(z==null||string.IsNullOrEmpty(z.id)||!ids.Add(z.id)||z.wayIds==null||z.wayIds.Length==0||!float.IsFinite(z.halfWidth)||z.halfWidth<=0||!float.IsFinite(z.exitMargin)||z.exitMargin<0||!float.IsFinite(z.pitch)||z.pitch<30||z.pitch>75||!float.IsFinite(z.zoomMultiplier)||z.zoomMultiplier<.8f||z.zoomMultiplier>1.2f||!float.IsFinite(z.blendSeconds)||z.blendSeconds<=0||z.maxY<=z.minY)throw new InvalidOperationException("Invalid street camera zone definition");
            return catalog;
        }
    }
    public struct StreetCameraSegment{public Vector2 a,b;}
    // Authored trigger corridors reference existing OSM polylines, never inferred
    // building geometry. Polling the cached segments also works with the CC motor.
    public sealed class NarrowStreetCameraZone:MonoBehaviour
    {
        public StreetCameraZoneDefinition definition;public StreetCameraSegment[] segments;
        public bool Contains(Vector3 point,bool exiting=false)
        {
            if(point.y<definition.minY||point.y>definition.maxY)return false;
            var p=new Vector2(point.x,point.z);float radius=definition.halfWidth+(exiting?definition.exitMargin:0),limit=radius*radius;
            for(int i=0;i<segments.Length;i++)
            {
                var s=segments[i];var d=s.b-s.a;float t=d.sqrMagnitude>.0001f?Mathf.Clamp01(Vector2.Dot(p-s.a,d)/d.sqrMagnitude):0;
                if((p-s.a-d*t).sqrMagnitude<=limit)return true;
            }
            return false;
        }
        public void Initialize(StreetCameraZoneDefinition data,GeoWorld geography)
        {
            definition=data;var list=new List<StreetCameraSegment>();
            foreach(string id in data.wayIds)
            {
                var road=Array.Find(geography.roads,r=>r.id==id);if(road==null||road.points==null||road.points.Length<4)throw new InvalidOperationException("Missing street camera source way "+id);
                for(int i=0;i<road.points.Length-2;i+=2)
                {
                    var a=new Vector2(road.points[i],road.points[i+1]);var b=new Vector2(road.points[i+2],road.points[i+3]);if((b-a).sqrMagnitude<.001f)continue;
                    list.Add(new StreetCameraSegment{a=a,b=b});
                    var volume=new GameObject("Camera assistance trigger · OSM "+id);volume.layer=2;volume.transform.SetParent(transform,false);
                    volume.transform.position=new Vector3((a.x+b.x)/2,(data.minY+data.maxY)/2,(a.y+b.y)/2);
                    var direction=new Vector3(b.x-a.x,0,b.y-a.y);volume.transform.rotation=Quaternion.LookRotation(direction);
                    var trigger=volume.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(data.halfWidth*2,data.maxY-data.minY,direction.magnitude+data.halfWidth*2);
                }
            }
            segments=list.ToArray();
        }
    }
}
