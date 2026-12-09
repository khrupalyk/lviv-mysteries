using System;
using UnityEngine;
namespace LvivMysteries.Trams
{
    [Serializable] public sealed class TramStopDefinition
    {
        public string id,osmNodeId,name;public float distance,x,z,waitingX,waitingZ,dwell=12;
        public Vector3 Position=>new(x,.05f,z);public Vector3 Waiting=>new(waitingX,.05f,waitingZ);
    }
    [Serializable] public sealed class TramConflictDefinition {public string id;public float minA,maxA,minB,maxB;}
    [Serializable] public sealed class TramRouteDefinition
    {
        public string id,anchorWay;public string[] wayIds,relationIds,serviceNumbers,destinations,nodeIds;public Vector3[] points;public float[] distances;public float length;public float[] gates;public TramStopDefinition[] stops;
        public Vector3 Sample(float metres)
        {
            metres=Mathf.Clamp(metres,0,length);int i=Array.BinarySearch(distances,metres);if(i>=0)return points[i];i=Mathf.Clamp(~i,1,points.Length-1);return Vector3.Lerp(points[i-1],points[i],Mathf.InverseLerp(distances[i-1],distances[i],metres));
        }
        public Vector3 Forward(float metres){var d=Sample(metres+1.1f)-Sample(metres-1.1f);d.y=0;return d.sqrMagnitude>.00001f?d.normalized:Vector3.forward;}
        public Quaternion Rotation(float metres)=>Quaternion.LookRotation(Forward(metres),Vector3.up);
        public float NearestDistance(Vector3 point)
        {
            float best=float.PositiveInfinity,result=0;for(int i=1;i<points.Length;i++){var delta=points[i]-points[i-1];float t=Mathf.Clamp01(Vector3.Dot(point-points[i-1],delta)/Mathf.Max(.0001f,delta.sqrMagnitude));float sq=(point-(points[i-1]+delta*t)).sqrMagnitude;if(sq<best){best=sq;result=Mathf.Lerp(distances[i-1],distances[i],t);}}return result;
        }
        public void Validate()
        {
            if(string.IsNullOrEmpty(id)||points==null||points.Length<2||distances==null||distances.Length!=points.Length||length<40||stops==null)throw new InvalidOperationException("Invalid tram route "+id);
            for(int i=1;i<distances.Length;i++)if(distances[i]<=distances[i-1]||!float.IsFinite(distances[i]))throw new InvalidOperationException("Invalid tram distances "+id);
            foreach(var stop in stops)if(stop.distance<10||stop.distance>length-10||stop.dwell<1)throw new InvalidOperationException("Invalid tram stop "+stop.id);
        }
    }
    [Serializable] public sealed class TramNetworkCatalog
    {
        public int schemaVersion;public string projection,sourceDate,sourceCredit;public double originLatitude,originLongitude;public float[] worldBounds;public TramRouteDefinition[] routes;public TramConflictDefinition[] conflicts;
        static TramNetworkCatalog cached;
        public static TramNetworkCatalog Load()
        {
            if(cached!=null)return cached;var asset=Resources.Load<TextAsset>("Trams/network");if(!asset)throw new InvalidOperationException("Missing offline tram network");var c=JsonUtility.FromJson<TramNetworkCatalog>(asset.text);
            if(c==null||c.schemaVersion!=1||c.projection!="EPSG:32635"||Math.Abs(c.originLatitude-49.8418)>.0000001||Math.Abs(c.originLongitude-24.0315)>.0000001||c.routes?.Length!=2)throw new InvalidOperationException("Tram projection/schema mismatch");foreach(var r in c.routes)r.Validate();cached=c;return c;
        }
    }
}
