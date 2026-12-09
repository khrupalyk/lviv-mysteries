using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public static class ChapterArt
    {
        static readonly Dictionary<int,Sprite> cache=new();
        public static Sprite Emblem(int index)=>Paint(index,false);
        public static Sprite Archival(int index)=>Paint(index,true);
        static Sprite Paint(int index,bool archive)
        {
            int key=index+(archive?10:0);if(cache.TryGetValue(key,out var sprite))return sprite;
            int w=64,h=80;var t=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Original chapter illustration "+key};
            var paper=PixelArt.Hex("e6d5ad");var ink=PixelArt.Hex("403940");var stone=PixelArt.Hex("bca883");var gold=PixelArt.Hex("b77c49");var sky=PixelArt.Hex("abbeb7");
            var pixels=new Color[w*h];for(int i=0;i<pixels.Length;i++)pixels[i]=paper;
            void Rect(int x,int y,int rw,int rh,Color c){for(int yy=Mathf.Max(0,y);yy<Mathf.Min(h,y+rh);yy++)for(int xx=Mathf.Max(0,x);xx<Mathf.Min(w,x+rw);xx++)pixels[yy*w+xx]=c;}
            void Line(int x0,int y0,int x1,int y1,int thickness,Color c){int steps=Mathf.Max(Mathf.Abs(x1-x0),Mathf.Abs(y1-y0));for(int i=0;i<=steps;i++){float a=steps==0?0:(float)i/steps;Rect(Mathf.RoundToInt(Mathf.Lerp(x0,x1,a)),Mathf.RoundToInt(Mathf.Lerp(y0,y1,a)),thickness,thickness,c);}}
            Rect(3,10,58,66,ink);Rect(5,12,54,62,archive?sky:stone);Rect(9,4,28,2,gold);Rect(42,4,13,2,gold);
            if(!archive)
            {
                if(index==0){for(int i=0;i<24;i++){float a=(i-12)*.1f;Rect(25+Mathf.RoundToInt(Mathf.Cos(a)*17),40+Mathf.RoundToInt(Mathf.Sin(a)*25),3,3,ink);}Line(31,18,31,64,2,ink);Line(16,40,48,40,2,gold);Line(42,35,48,40,2,gold);Line(42,45,48,40,2,gold);}
                if(index==1){Rect(30,18,4,45,ink);Rect(18,42,27,4,ink);Rect(18,43,4,18,ink);Rect(41,43,4,18,ink);for(int i=0;i<3;i++){int x=18+i*12;Line(x-3,57,x+2,66,2,ink);Line(x+2,66,x+6,57,2,ink);}}
                if(index==2){Line(31,18,31,56,4,ink);for(int i=0;i<3;i++){Line(31,30+i*11,17,37+i*11,5,ink);Line(32,35+i*11,45,43+i*11,5,ink);}Rect(16,17,32,3,gold);}
                if(index==3)for(int y=0;y<3;y++)for(int x=10;x<52;x++){int yy=27+y*12+Mathf.RoundToInt(Mathf.Sin(x*.18f)*5);Rect(x,yy,2,3,ink);}
            }
            else if(index==0)
            {
                Rect(14,16,36,46,ink);Rect(17,18,30,41,stone);Rect(11,60,43,4,gold);for(int y=0;y<3;y++)for(int x=0;x<3;x++){Rect(20+x*9,22+y*13,5,8,ink);Rect(20+x*9,24+y*13,2,4,paper);}Rect(28,16,9,13,ink);Rect(13,44,38,2,paper);
            }
            else if(index==1)
            {
                for(int y=0;y<24;y++)Rect(9+y/2,18+y,46-y,1,ink);for(int y=0;y<18;y++)Rect(14+y/2,20+y,36-y,1,gold);Rect(38,33,8,27,ink);Rect(35,58,14,4,stone);for(int x=0;x<4;x++)Rect(16+x*9,17,3,7,stone);Line(11,46,53,46,2,ink);for(int x=12;x<54;x+=6)Rect(x,36,2,12,ink);
            }
            else if(index==2)
            {
                Rect(15,16,36,7,gold);Rect(29,20,6,25,ink);Line(31,24,21,16,4,ink);Line(33,24,43,16,4,ink);Rect(27,44,12,12,ink);Rect(25,55,17,3,ink);Rect(29,58,9,6,ink);Line(33,42,46,50,4,ink);Line(17,21,45,61,2,ink);Rect(40,59,14,6,stone);Rect(41,62,2,7,ink);Rect(46,62,2,7,ink);Rect(51,62,2,7,ink);
            }
            else
            {
                for(int y=0;y<20;y++){Rect(14+y/2,39+y,14-y/2,1,ink);Rect(37,39+y,14-y/2,1,ink);}Line(20,42,31,28,9,ink);Line(31,28,46,35,6,ink);Rect(31,39,9,21,ink);Rect(35,56,16,9,ink);Rect(46,61,8,4,ink);Rect(41,61,2,2,gold);Line(31,27,16,20,4,ink);Line(17,20,10,27,3,ink);Line(33,57,30,66,3,ink);Line(39,62,37,69,3,ink);Rect(44,51,10,2,gold);
            }
            t.SetPixels(pixels);t.Apply();sprite=Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,.5f),32);cache[key]=sprite;return sprite;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public class ChapterVisual:MonoBehaviour
    {
        public int part;Quaternion basis;Renderer[] renderers;
        void Start(){basis=transform.localRotation;renderers=GetComponentsInChildren<Renderer>();Apply(true);}
        void Update(){Apply(false);}
        void Apply(bool immediate)
        {
            var s=GameState.Current;if(s==null)return;
            if(part>=0&&part<3){int n=part==0?s.lampRotation:part==1?s.mirrorRotation:s.stencilRotation;var target=basis*Quaternion.Euler(0,n*90,0);transform.localRotation=immediate?target:Quaternion.Slerp(transform.localRotation,target,Time.deltaTime*9);}
            else {bool on=s.chapterFlags.Contains(part==-1?"P4_PROJECTION_SOLVED":part==-2?"YEAR_1775":"BOOK_COMPLETE");foreach(var r in renderers)r.enabled=on;}
        }
    }

}
