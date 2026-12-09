using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static Texture2D atlas;
        static readonly Texture2D[] tiles=new Texture2D[16];
        public static Texture2D Tile(int tile)
        {
            if(tiles[tile]!=null)return tiles[tile];var colors=Atlas().GetPixels32();var pixels=new Color32[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)pixels[y*32+x]=colors[(tile/4*32+y)*128+tile%4*32+x];
            tiles[tile]=new Texture2D(32,32,TextureFormat.RGBA32,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,anisoLevel=0};tiles[tile].SetPixels32(pixels);tiles[tile].Apply(true,false);return tiles[tile];
        }
        public static Texture2D Atlas()
        {
            if(atlas!=null)return atlas;
            var p=new Color32[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                int tile=x/32+(y/32)*4,u=x%32,v=y%32;Color32 c=Paper;
                switch(tile)
                {
                    case 0:c=(v%8==0||(u+(v/8%2)*8)%16==0)?Hex("d2cabc"):((u*3+v*7)%97==0?Hex("e0d7c7"):Hex("eee8da"));break;
                    case 1:c=v%8==0?Hex("596a7d"):(u+(v/8%2)*8)%16==0?Hex("617286"):Hex("718094");break;
                    case 6:c=v%8==0?Hex("995f50"):(u+(v/8%2)*8)%16==0?Hex("a66b56"):Hex("b57b60");break;
                    case 2:c=u%8==0?Hex("594330"):(u+v*3)%19==0?Hex("927451"):Hex("b08b60");break;
                    case 3:c=(u==0||v==0)?Hex("aa8e72"):(Mathf.Abs(u-16)+Mathf.Abs(v-16)<5?Hex("b55b48"):Hex("ead9b7"));break;
                    case 4:c=v%8==0||(u+(v/8%2)*8)%16==0?Hex("604c50"):Hex("b6775b");break;
                    case 5:c=(u<3||v<3)?Hex("815130"):(u<7?Hex("f1c378"):u>25?Hex("94613d"):Hex("c48c54"));break;
                    default:c=(u+v)%23==0?Cream:Paper;break;
                }
                p[y*128+x]=c;
            }
            atlas=Texture(128,128,p);return atlas;
        }
        public static Sprite ClockFace()
        {
            int w=32;var p=new Color32[w*w];
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f));p[y*w+x]=d>15?new Color32(0,0,0,0):d>13?Gold:Ink;}
            for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Box(p,w,w,Mathf.RoundToInt(15+Mathf.Sin(a)*11),Mathf.RoundToInt(15+Mathf.Cos(a)*11),2,2,Paper);}
            Box(p,w,w,15,15,2,10,Paper);Box(p,w,w,15,15,8,2,Paper);
            return Sprite.Create(Texture(w,w,p),new Rect(0,0,w,w),new Vector2(.5f,.5f),32);
        }
        public static Sprite Receipt(bool revealed)
        {
            int w=48,h=64;var p=new Color32[w*h];Box(p,w,h,2,0,44,64,Ink);Box(p,w,h,4,2,40,60,Paper);
            for(int y=9;y<56;y+=7)Box(p,w,h,9,y,30,1,Hex("baa486"));
            Color32 c=revealed?Ink:Hex("c9b795");
            Box(p,w,h,13,31,23,3,c);Box(p,w,h,16,34,17,8,c);Box(p,w,h,20,42,9,3,c);Box(p,w,h,23,36,5,5,Paper);
            Box(p,w,h,23,18,3,10,c);Box(p,w,h,20,18,9,3,c);Box(p,w,h,22,15,5,3,c);
            return Sprite.Create(Texture(w,h,p),new Rect(0,0,w,h),new Vector2(.5f,.5f),48);
        }
    }


}
