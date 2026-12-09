using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public sealed class RynokBuildingArt
    {
        public string osmId,address,style,plaster,roofMaterial,reference;
        public bool enabled;
        public int frontEdge,family,bays;
        public float[] roofRidges;
        public int[] authoredEdges;
        public float roofRise=3.5f,roofDepth;
    }
    [Serializable] public sealed class RynokArtManifest
    {
        public int schema=1;
        public string stage;
        public RynokBuildingArt[] buildings;
    }
    public static class RynokArtCatalog
    {
        static RynokArtManifest manifest;
        static readonly Dictionary<string,RynokBuildingArt> byId=new();
        public static RynokArtManifest Manifest
        {
            get
            {
                if(manifest!=null)return manifest;
                var text=Resources.Load<TextAsset>("RynokArt/BuildingCatalog");
                if(!text)throw new InvalidOperationException("Authored square manifest missing");
                manifest=JsonUtility.FromJson<RynokArtManifest>(text.text);
                if(manifest==null||manifest.schema!=1||manifest.buildings==null)throw new InvalidOperationException("Invalid square art manifest");
                foreach(var b in manifest.buildings)if(!byId.TryAdd(b.osmId,b))throw new InvalidOperationException("Duplicate square art OSM ID "+b.osmId);
                return manifest;
            }
        }
        public static RynokBuildingArt Find(string id){_ = Manifest;return byId.TryGetValue(id,out var b)&&b.enabled?b:null;}
        public static bool HasEdge(RynokBuildingArt b,int edge)=>b!=null&&Array.IndexOf(b.authoredEdges,edge)>=0;
        public static Color Color(string hex)=>PixelArt.Hex(hex);
    }
    public static partial class PixelArt
    {
        static readonly Texture2D[] rynokTiles=new Texture2D[6];
        public static Texture2D RynokSurface(int tile)
        {
            if(rynokTiles[tile])return rynokTiles[tile];
            var master=Resources.Load<Texture2D>("RynokArt/materials-master");
            if(!master)throw new InvalidOperationException("Rynok original material master missing");
            const int n=128;var pixels=new Color32[n*n];int cell=master.width/3,ox=tile%3*cell,oy=(1-tile/3)*cell;
            var source=master.GetPixels32();
            // Import sampling keeps the source artwork's clusters, without sharpening
            // its high-frequency master pixels or baking directional light into tiles.
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                var c=Color.black;for(int yy=0;yy<4;yy++)for(int xx=0;xx<4;xx++)c+=(Color)source[(oy+y*cell/n+yy)*master.width+ox+x*cell/n+xx];c/=16;c.a=1;
                Color mean=tile==0?Hex("58636c"):tile==1?Hex("9b6550"):tile==2?Hex("68706a"):tile==3?Hex("d0bea0"):tile==4?Hex("e7dcc3"):Hex("69503d");
                c=Color.Lerp(mean,c,tile<3?.62f:tile==4?.40f:.72f);
                if(tile==4)c=Color.Lerp(Color.white,c,.35f);
                c.r=Mathf.Round(c.r*47)/47;c.g=Mathf.Round(c.g*47)/47;c.b=Mathf.Round(c.b*47)/47;pixels[y*n+x]=c;
            }
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Rynok painted surface "+tile,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,anisoLevel=0};
            texture.SetPixels32(pixels);texture.Apply(true,false);return rynokTiles[tile]=texture;
        }
    }
}
