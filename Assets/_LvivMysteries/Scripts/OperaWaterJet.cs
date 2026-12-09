using UnityEngine;
namespace LvivMysteries
{
    // Optional visual presentation. The dry deck and all interactions remain available.
    public class OperaWaterJet:MonoBehaviour
    {
        static readonly Sprite[] frames=new Sprite[4];SpriteRenderer art;public int phase;
        public static void SetWater(bool active){foreach(var jet in FindObjectsByType<OperaWaterJet>()){jet.enabled=active;jet.art.enabled=active;}}
        void Awake(){art=gameObject.AddComponent<SpriteRenderer>();gameObject.AddComponent<ChapterBillboard>();art.sprite=Frame(0);art.enabled=enabled=GameState.Current?.fountainWater??false;}
        void Update(){art.sprite=Frame(((int)(Time.time*7)+phase)%4);}
        static Sprite Frame(int index)
        {
            if(frames[index])return frames[index];const int w=12,h=40;var pixels=new Color32[w*h];
            for(int y=0;y<34;y++){int half=y<10?3:y<25?2:1,shift=(y/6+index)%3-1;for(int x=6-half+shift;x<=6+half+shift;x++){if(y>28&&(x+y+index)%3==0)continue;pixels[y*w+x]=PixelArt.Hex(x==6+shift?"e2eeed":"81b5c7");}}
            for(int i=0;i<9;i++){int x=(i*7+index*3)%12,y=(i*11+index*5)%40;pixels[y*w+x]=PixelArt.Hex("aacfd7");}
            var t=PixelArt.Texture(w,h,pixels);t.wrapMode=TextureWrapMode.Clamp;return frames[index]=Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,0),24);
        }
    }
}
