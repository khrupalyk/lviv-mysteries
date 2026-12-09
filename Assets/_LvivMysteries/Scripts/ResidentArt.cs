using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Sprite[] residents=new Sprite[6];
        static Color32[] residentPixels;static Texture2D residentSource;
        public static Sprite Resident(int index)
        {
            if(residents[index])return residents[index];
            if(!residentSource){residentSource=Resources.Load<Texture2D>("ChapterTwo/residents-atlas-v2");residentPixels=residentSource.GetPixels32();}
            int cw=residentSource.width/3,ch=residentSource.height/2,x0=index%3*cw,y0=(1-index/3)*ch,minX=x0+cw,minY=y0+ch,maxX=x0,maxY=y0;
            for(int y=y0;y<y0+ch;y++)for(int x=x0;x<x0+cw;x++)if(residentPixels[y*residentSource.width+x].a>180){minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            const int w=32,h=48;float stride=(maxY-minY+1)/46f,cx=(minX+maxX)*.5f;var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int sx=Mathf.RoundToInt(cx+(x-15.5f)*stride),sy=Mathf.RoundToInt(minY+(y-1)*stride);if(sx<x0||sx>=x0+cw||sy<y0||sy>=y0+ch)continue;
                var c=residentPixels[sy*residentSource.width+sx];if(c.a<160)continue;c.a=255;c.r=(byte)(c.r/8*8);c.g=(byte)(c.g/8*8);c.b=(byte)(c.b/8*8);pixels[y*w+x]=c;
            }
            var texture=Texture(w,h,pixels);texture.wrapMode=TextureWrapMode.Clamp;texture.name="Original fictional resident "+index;
            return residents[index]=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,0),27);
        }
        public static Sprite DistrictResident(string id)
        {
            int index=id=="map.bookseller.0"?0:id=="map.bookseller.1"?1:id=="map.dzyga.curator"?4:id.EndsWith(".barista")?3:5;return Resident(index);
        }
    }
}
