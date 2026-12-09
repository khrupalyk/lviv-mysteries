using UnityEngine;

namespace LvivMysteries
{
    public static partial class PixelArt
    {
        public static readonly Color32 Ink = Hex("302b39"), Paper = Hex("eee0be"), Gold = Hex("d9a35f"),
            Cream = Hex("e3cfa4"), Peach = Hex("c9856e"), Green = Hex("789184"), Pink = Hex("a67786"),
            Slate = Hex("4c5665"), Stone = Hex("8f8b80"), Brick = Hex("91594c"), Light = Hex("f5cf89");

        public static Color32 Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        public static Texture2D Texture(int w, int h, Color32[] pixels)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Repeat;
            t.SetPixels32(pixels);
            t.Apply(false, false);
            return t;
        }

        static void Box(Color32[] p, int w, int h, int x, int y, int bw, int bh, Color32 c)
        {
            for (int iy = Mathf.Max(0, y); iy < Mathf.Min(h, y + bh); iy++)
                for (int ix = Mathf.Max(0, x); ix < Mathf.Min(w, x + bw); ix++) p[iy*w+ix] = c;
        }

        public static Texture2D Paving()
        {
            const int n=64;var p=new Color32[n*n];
            string[] colors={"b8ae98","c1b49b","aaa592","b8aa94","c6b69b","b3ad9a"};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int row=y/16,sx=(x+(row%2)*8)%n,col=sx/16,lx=sx%16,ly=y%16;
                int shade=(row*7+col*11)%colors.Length;bool seam=lx<2||ly<2;
                var c=Hex(seam?"8d8a80":lx==2||ly==15?"c9bea5":lx==15||ly==2?"aaa08e":colors[shade]);
                // Isolated broad chips, rather than per-pixel noise.
                if(!seam&&lx>5&&lx<9&&ly==5&&(row+col)%3==0)c=Hex("c6b69b");p[y*n+x]=c;
            }
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Original hand clustered cobble setts",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,mipMapBias=-.35f};t.SetPixels32(p);t.Apply(true,false);return t;
        }

        public static Texture2D Brickwork()
        {
            int w=32,h=32; var p=new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                int stagger=((y/6)%2)*8;
                bool joint=y%6==0 || (x+stagger)%16==0;
                int v=((x/16)*3+(y/6)*5)%4;
                p[y*w+x]=joint?Hex("514047"):v==0?Hex("a96753"):v==1?Hex("8b514b"):Hex("99594a");
            }
            return Texture(w,h,p);
        }

        public static Sprite Character(int role, int direction, int frame)
        {
            int w=24,h=32; var p=new Color32[w*h];
            var coat=role==0?Hex("a83f45"):role==1?Hex("546f70"):role==3?Hex("487f72"):Hex("9b7044");
            var dark=role==0?Hex("702e3a"):role==1?Hex("354c56"):Hex("62483d");
            var skin=role==2?Hex("b98461"):Hex("d3a178");
            // The broad outline and stepped highlights are designed on the pixel grid.
            Box(p,w,h,8,0,3,5,Ink); Box(p,w,h,13,0,3,5,Ink);
            int stride=frame==0?0:1;
            Box(p,w,h,8-stride,1,3,4,Slate); Box(p,w,h,13+stride,1,3,4,Slate);
            Box(p,w,h,6,7,12,13,Ink); Box(p,w,h,7,8,10,11,coat);
            Box(p,w,h,8,8,2,9,Hex("c77971")); Box(p,w,h,15,9,2,9,dark);
            Box(p,w,h,4,10,3,9,Ink); Box(p,w,h,5,10,2,8,coat);
            Box(p,w,h,17,10,3,9,Ink); Box(p,w,h,17,10,2,8,coat);
            Box(p,w,h,5,8,2,3,skin); Box(p,w,h,17,8,2,3,skin);
            Box(p,w,h,8,19,8,4,dark); Box(p,w,h,9,21,6,2,Gold);
            Box(p,w,h,7,22,10,8,Ink); Box(p,w,h,8,23,8,6,skin);
            Box(p,w,h,8,28,8,2,Hex("775044"));
            if(role==1) { Box(p,w,h,7,26,10,2,Hex("d8d3bf")); Box(p,w,h,6,30,12,2,Ink); }
            else if(role==2) { Box(p,w,h,8,25,8,4,Hex("4f3e37")); Box(p,w,h,6,30,12,2,Ink); }
            else { Box(p,w,h,6,29,12,2,Hex("7b302f")); Box(p,w,h,5,30,14,2,Ink); }
            if(role==3){Box(p,w,h,8,8,8,10,Paper);Box(p,w,h,6,27,3,5,Ink);Box(p,w,h,15,27,3,5,Ink);Box(p,w,h,9,30,6,2,Ink);}
            if(role==0)
            {
                Box(p,w,h,9,5,3,4,Hex("4f4750"));Box(p,w,h,13,5,3,4,Hex("4f4750"));
                Box(p,w,h,7-stride,0,4,2,Hex("463b36"));Box(p,w,h,13+stride,0,4,2,Hex("463b36"));
                Box(p,w,h,8,7,8,2,dark);Box(p,w,h,10,9,1,10,Hex("cc8a75"));
                Box(p,w,h,11,15,3,4,Hex("e4c393"));Box(p,w,h,9,18,3,2,Hex("d28d75"));
                for(int y=10;y<16;y+=3)Box(p,w,h,12,y,1,1,Gold);
                for(int y=10;y<20;y++)Box(p,w,h,8+(y-10)/3,y,1,1,Hex("72513e"));
                Box(p,w,h,16,8,5,6,Ink);Box(p,w,h,17,9,3,4,Hex("a57c50"));Box(p,w,h,18,11,1,1,Gold);
                Box(p,w,h,8,28,8,3,Hex("774b3c"));Box(p,w,h,9,31,6,1,Hex("a46f4e"));Box(p,w,h,5,28,14,1,Ink);
            }
            // Visible face details vary by facing, so the sprites read as directional.
            if(direction>=2 && direction<=6)
            {
                int eyeX=direction<4?10:direction>4?13:10;
                Box(p,w,h,eyeX,25,1,1,Ink);
                if(direction==4) Box(p,w,h,13,25,1,1,Ink);
                Box(p,w,h,direction<4?8:direction>4?15:12,23,1,2,Hex("e7b184"));
            }
            else Box(p,w,h,9,25,6,1,Hex("624b49"));
            var tex=Texture(w,h,p); tex.wrapMode=TextureWrapMode.Clamp;
            return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,0),18);
        }

        public static Sprite Portrait(int role)
        {
            int w=64,h=64; var p=new Color32[w*h];
            Box(p,w,h,0,0,w,h,role==0?Hex("789184"):role==1?Hex("927b68"):Hex("77605a"));
            Box(p,w,h,3,3,58,58,Paper); Box(p,w,h,6,6,52,52,role==0?Hex("9aa899"):Hex("b5a28a"));
            Color32 coat=role==0?Hex("a83f45"):role==1?Hex("546f70"):role==3?Hex("487f72"):Hex("9b7044");
            Box(p,w,h,10,2,44,25,Ink); Box(p,w,h,13,5,38,24,coat);
            Box(p,w,h,18,21,28,31,Ink); Box(p,w,h,20,23,24,27,Hex("d3a178"));
            Box(p,w,h,19,46,26,9,Hex("5a423b"));
            Box(p,w,h,22,37,7,3,Ink); Box(p,w,h,36,37,7,3,Ink);
            Box(p,w,h,29,28,7,7,Hex("ba805e")); Box(p,w,h,26,24,12,2,Hex("a46357"));
            if(role==1) { Box(p,w,h,17,46,30,4,Hex("ddd4bd")); Box(p,w,h,18,52,28,5,Ink); }
            if(role==2) { Box(p,w,h,16,47,32,9,Hex("4e3d37")); Box(p,w,h,15,55,34,3,Ink); }
            if(role==3){Box(p,w,h,16,33,6,21,Ink);Box(p,w,h,42,33,6,21,Ink);Box(p,w,h,21,6,22,14,Paper);Box(p,w,h,24,52,16,5,Ink);}
            return Sprite.Create(Texture(w,h,p),new Rect(0,0,w,h),new Vector2(.5f,.5f),64);
        }

        public static Sprite Ledger()
        {
            int w=64,h=64; var p=new Color32[w*h];
            Box(p,w,h,2,1,60,62,Ink); Box(p,w,h,4,3,56,58,Hex("b78b66"));
            Box(p,w,h,8,5,48,54,Paper); Box(p,w,h,11,5,2,54,Brick);
            Box(p,w,h,17,49,34,3,Ink); Box(p,w,h,20,44,28,2,Hex("8a6c5c"));
            for(int y=12;y<=38;y+=6) Box(p,w,h,18,y,32,1,Hex("aa9477"));
            // Pictograms in the margin: sprout, ember, cup.
            Box(p,w,h,21,32,2,7,Green); Box(p,w,h,17,36,4,2,Green); Box(p,w,h,23,35,4,2,Green);
            Box(p,w,h,31,30,6,8,Brick); Box(p,w,h,33,33,3,6,Gold);
            Box(p,w,h,42,31,7,7,Ink); Box(p,w,h,43,33,5,4,Light);
            Box(p,w,h,18,17,19,2,Ink); Box(p,w,h,18,13,26,2,Hex("8a6c5c"));
            return Sprite.Create(Texture(w,h,p),new Rect(0,0,w,h),new Vector2(.5f,.5f),64);
        }

        public static Sprite Icon(int kind)
        {
            int w=32,h=32; var p=new Color32[w*h];
            Box(p,w,h,0,0,32,32,Ink); Box(p,w,h,2,2,28,28,Paper);
            if(kind==0) // Two distinct leaves and a stem over dark soil.
            {
                Box(p,w,h,7,6,18,3,Brick); Box(p,w,h,10,9,12,2,Hex("9c7754"));
                Box(p,w,h,15,10,3,15,Hex("476655"));
                Box(p,w,h,7,19,8,3,Hex("476655")); Box(p,w,h,9,21,6,4,Green);
                Box(p,w,h,18,17,7,3,Hex("476655")); Box(p,w,h,18,19,5,4,Green);
                Box(p,w,h,13,25,6,2,Light);
            }
            else if(kind==1) // Jagged orange flame with a bright center.
            {
                Box(p,w,h,10,7,13,5,Brick); Box(p,w,h,8,12,17,8,Brick);
                Box(p,w,h,11,20,12,4,Brick); Box(p,w,h,13,24,5,3,Brick);
                Box(p,w,h,11,13,12,8,Gold); Box(p,w,h,15,20,6,4,Gold);
                Box(p,w,h,14,12,6,8,Light); Box(p,w,h,16,22,2,3,Light);
            }
            else // Coffee cup, handle, saucer and steam.
            {
                Box(p,w,h,7,7,18,2,Ink); Box(p,w,h,9,9,15,3,Gold);
                Box(p,w,h,9,12,14,11,Ink); Box(p,w,h,11,14,10,7,Hex("eee0be"));
                Box(p,w,h,21,16,5,5,Ink); Box(p,w,h,23,17,2,2,Paper);
                Box(p,w,h,11,23,2,4,Hex("90705c")); Box(p,w,h,17,24,2,4,Hex("90705c"));
            }
            return Sprite.Create(Texture(w,h,p),new Rect(0,0,w,h),new Vector2(.5f,.5f),32);
        }
    }
}
