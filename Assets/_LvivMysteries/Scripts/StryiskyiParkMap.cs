using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class ParkWaterRings {public GeoRing[] outer,holes;}
    [Serializable] public class StryiskyiParkDetails
    {
        public DistrictPoint gate,arrival,outside,townGate,townReturn;
        public GeoRing[] parkBoundary;public ParkWaterRings pond;public GeoBuilding greenhouse;
        public float yaw,transferLengthMetres,arcadeWidthScale;public string fiction;public GeoArea[] pondSurfaces;public float[] greenhouseRoofVertices,greenhouseRoofBasis,greenhouseRoofLines;public int[] greenhouseRoofTriangles;
    }
    public static class StryiskyiParkMap
    {
        public const string Scene="StryiskyiPark",Location="LV_STRYISKYI";
        static StryiskyiParkDetails details;
        public static StryiskyiParkDetails Details=>details??=JsonUtility.FromJson<StryiskyiParkDetails>(Resources.Load<TextAsset>("ChapterTwo/stryiskyi_details").text);
        public static readonly Vector3[] Specimens={new(-104,0,-1690),new(-116,0,-1740),new(-175,0,-1730),new(-240,0,-1715),new(-247,0,-1665),new(-260,0,-1765),new(-230,0,-1780),new(-190,0,-1790),new(-285,0,-1775),new(-275,0,-1820)};
        public static readonly Vector3[] SwanPositions={new(-160,.14f,-1690),new(-177,.14f,-1708)};
        public static bool Contains(GeoRing[] rings,float x,float z)
        {
            foreach(var ring in rings??Array.Empty<GeoRing>()){bool inside=false;var p=ring.points;for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;if((p[i+1]>z)!=(p[j+1]>z)&&x<(p[j]-p[i])*(z-p[i+1])/(p[j+1]-p[i+1])+p[i])inside=!inside;}if(inside)return true;}return false;
        }
        public static float RoofY(float x,float z){var b=Details.greenhouseRoofBasis;float v=-(x-b[0])*b[3]+(z-b[1])*b[2];return 4.4f+2.2f*(1-Mathf.Abs(v-b[4])/b[5]);}
        public static bool InPond(float x,float z)=>Contains(Details.pond.outer,x,z)&&!Contains(Details.pond.holes,x,z);
        public static void RecoverWater(SaveData s)
        {
            if(s.scene!=Scene||!InPond(s.x,s.z))return;
            var p=Details.arrival;s.x=p.x;s.y=p.y;s.z=p.z;s.spawnId="ch2.entry";s.positionHasHeight=true;
        }
    }
    [Serializable] public class ParkPlantRectangle {public int index;public int[] topLeftPixels;}
    [Serializable] public class ParkPlantAtlas {public int[] dimensions;public ParkPlantRectangle[] spriteRects;}
    public static partial class PixelArt
    {
        static Texture2D parkWater;
        public static Texture2D ParkWater(){if(parkWater)return parkWater;var t=SampleArchitecture("ChapterTwo/stryiskyi-water-v1",new Rect(0,0,1,1),128,128);t.wrapMode=TextureWrapMode.Repeat;return parkWater=t;}
        static readonly Texture2D[] parkGlass=new Texture2D[2];
        public static Texture2D ParkGlass(int i){if(parkGlass[i])return parkGlass[i];var t=SampleArchitecture("ChapterTwo/stryiskyi-glass-atlas-v1",new Rect(i*.5f,0,.5f,1),64,64);t.wrapMode=TextureWrapMode.Repeat;return parkGlass[i]=t;}
        static readonly Sprite[] parkPlants=new Sprite[10];static ParkPlantAtlas plantAtlas;
        public static Sprite ParkPlant(int i)
        {
            if(parkPlants[i])return parkPlants[i];plantAtlas??=JsonUtility.FromJson<ParkPlantAtlas>(Resources.Load<TextAsset>("ChapterTwo/stryiskyi_plant_rects").text);
            var p=plantAtlas.spriteRects[i].topLeftPixels;float w=plantAtlas.dimensions[0],h=plantAtlas.dimensions[1];var rect=new Rect(p[0]/w,1-p[3]/h,(p[2]-p[0])/w,(p[3]-p[1])/h);
            var t=SampleArchitecture("ChapterTwo/stryiskyi-plant-atlas-v2",rect,Mathf.RoundToInt(80*rect.width*w/(rect.height*h)),80,true);
            return parkPlants[i]=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.02f),48);
        }
    }
}
