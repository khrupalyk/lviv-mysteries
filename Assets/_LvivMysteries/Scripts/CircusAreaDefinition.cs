using System;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public sealed class CircusPath
    {
        public string id; public float width; public bool driving; public float[] points;
        public Vector3 Point(int i)=>new(points[i*2],0,points[i*2+1]);
        public int Count=>points.Length/2;
        public float Length { get { float n=0;for(int i=1;i<Count;i++)n+=Vector3.Distance(Point(i-1),Point(i));return n; } }
        public float Distance(Vector3 local)
        {
            local.y=0;float best=float.PositiveInfinity;
            for(int i=1;i<Count;i++){var a=Point(i-1);var v=Point(i)-a;float t=Mathf.Clamp01(Vector3.Dot(local-a,v)/Mathf.Max(.0001f,v.sqrMagnitude));best=Mathf.Min(best,(local-a-v*t).sqrMagnitude);}
            return Mathf.Sqrt(best);
        }
    }
    [Serializable] public sealed class CircusBuilding
    {
        public string id;public float x,z,width,depth,height,yaw;public int family;
        public Vector3 Position=>new(x,0,z);
    }
    [Serializable] public sealed class CircusAreaDefinition
    {
        public int schema;public string fiction;public float[] origin,bounds,arrival,parking,returnPoint,hall,plaza,pond,checkpoints,beds;
        public CircusPath[] paths;public CircusBuilding[] buildings;
        static CircusAreaDefinition current;
        public static CircusAreaDefinition Current
        {
            get
            {
                if(current!=null)return current;
                var asset=Resources.Load<TextAsset>("Circus/area");if(!asset)throw new InvalidOperationException("Circus area definition missing");
                var value=JsonUtility.FromJson<CircusAreaDefinition>(asset.text);
                if(value.schema!=1||value.paths==null||value.paths.Length!=6||value.buildings.Length!=8||value.checkpoints.Length!=6)throw new InvalidOperationException("Invalid Circus area definition");
                current=value;return value;
            }
        }
        public Vector3 Origin=>new(origin[0],.05f,origin[1]);
        public Vector3 At(float[] p)=>Origin+new Vector3(p[0],0,p[1]);
        public Vector3 Arrival=>At(arrival);
        public Vector3 Parking=>At(parking);
        public Vector3 Checkpoint(int i)=>Origin+new Vector3(checkpoints[i*2],0,checkpoints[i*2+1]);
        public bool Contains(float x,float z,float margin=0)
        {x-=origin[0];z-=origin[1];return x>=bounds[0]+margin&&x<=bounds[1]-margin&&z>=bounds[2]+margin&&z<=bounds[3]-margin;}
        public bool InPond(Vector3 local,float margin=0)
        {float x=(local.x-pond[0])/(pond[2]+margin),z=(local.z-pond[1])/(pond[3]+margin);return x*x+z*z<1;}
        // Open road ends get a generous turning apron shared by paving and driving limits.
        public const float JunctionRadius=8.5f;
        public bool InJunction(Vector3 local,float radius=0)
        {
            local.y=0;
            foreach(var path in paths)if(path.driving&&(path.Point(0)-path.Point(path.Count-1)).sqrMagnitude>.01f)
                if(Vector3.Distance(local,path.Point(0))<=JunctionRadius-radius||Vector3.Distance(local,path.Point(path.Count-1))<=JunctionRadius-radius)return true;
            return false;
        }
        public bool Driveable(Vector3 world,float radius)
        {
            if(!Contains(world.x,world.z,radius))return false;var p=world-Origin;
            if(InPond(p,radius))return false;
            for(int i=0;i<(beds?.Length??0);i+=4)if(p.x>beds[i]-radius&&p.x<beds[i+1]+radius&&p.z>beds[i+2]-radius&&p.z<beds[i+3]+radius)return false;
            if(p.x>=plaza[0]+radius&&p.x<=plaza[1]-radius&&p.z>=plaza[2]+radius&&p.z<=plaza[3]-radius)return true;
            if(InJunction(p,radius))return true;
            foreach(var path in paths)if(path.driving&&path.Distance(p)<=path.width*.5f-radius)return true;
            return false;
        }
        public GeoWorld CreateMap()
        {
            // The city anchor stays geographic; this local inset is explicitly fictional.
            var map=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("ChapterTwo/circus_world").text);
            map.bounds=new[]{origin[0]+bounds[0],origin[0]+bounds[1],origin[1]+bounds[2],origin[1]+bounds[3]};
            map.roads=new GeoRoad[paths.Length];
            for(int i=0;i<paths.Length;i++){var path=paths[i];var points=(float[])path.points.Clone();for(int j=0;j<points.Length;j+=2){points[j]+=origin[0];points[j+1]+=origin[1];}map.roads[i]=new GeoRoad{id=path.id,name="Авторська паркова доріжка",highway="footway",width=path.width,points=points};}
            map.buildings=new GeoBuilding[buildings.Length+1];
            for(int i=0;i<buildings.Length;i++)
            {
                var b=buildings[i];var q=Quaternion.Euler(0,b.yaw,0);var points=new float[8];
                var corners=new[]{new Vector3(-b.width/2,0,-b.depth/2),new Vector3(b.width/2,0,-b.depth/2),new Vector3(b.width/2,0,b.depth/2),new Vector3(-b.width/2,0,b.depth/2)};
                for(int k=0;k<4;k++){var p=Origin+b.Position+q*corners[k];points[k*2]=p.x;points[k*2+1]=p.z;}
                map.buildings[i]=MapBuilding(b.id,points,b.height);
            }
            var ring=new float[64];for(int i=0;i<32;i++){float a=i*Mathf.PI/16;ring[i*2]=origin[0]+hall[0]+Mathf.Cos(a)*hall[2];ring[i*2+1]=origin[1]+hall[1]+Mathf.Sin(a)*hall[2];}
            map.buildings[^1]=MapBuilding("circus.authored.silhouette",ring,12);return map;
        }
        static GeoBuilding MapBuilding(string id,float[] points,float height)=>new(){id=id,points=points,height=height,hero=true,roofVertices=Array.Empty<float>(),roofTriangles=Array.Empty<int>(),holes=Array.Empty<GeoRing>()};
    }
}
