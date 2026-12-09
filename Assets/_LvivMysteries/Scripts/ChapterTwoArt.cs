using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] chapterPaint=new Texture2D[14];
        public static Texture2D ChapterPaint(int tile)
        {
            if(chapterPaint[tile]!=null)return chapterPaint[tile];bool gallery=tile>=8;int columns=gallery?3:4,index=gallery?tile-8:tile;var source=Resources.Load<Texture2D>(gallery?"ChapterTwo/gallery-atlas":"ChapterTwo/painted-atlas");var raw=source.GetPixels32();int n=96;var pixels=new Color[n*n];float w=source.width/(float)columns,h=source.height/2f;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int sx=(int)((index%columns+(x+.5f)/n)*w),sy=(int)((1-index/columns+(y+.5f)/n)*h);Color c=Color.clear;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)c+=(Color)raw[Mathf.Clamp(sy+a,0,source.height-1)*source.width+Mathf.Clamp(sx+b,0,source.width-1)];c/=9;
                c.r=Mathf.Round(c.r*31)/31;c.g=Mathf.Round(c.g*31)/31;c.b=Mathf.Round(c.b*31)/31;c.a=1;pixels[y*n+x]=c;
            }
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Original painted architecture ChapterTwo "+tile,filterMode=FilterMode.Point,wrapMode=tile<4?TextureWrapMode.Repeat:TextureWrapMode.Clamp,anisoLevel=0};t.SetPixels(pixels);t.Apply();return chapterPaint[tile]=t;
        }
    }
}
