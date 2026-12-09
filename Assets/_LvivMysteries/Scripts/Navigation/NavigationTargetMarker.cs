using UnityEngine;

namespace LvivMysteries
{
    // One small original pixel ring. It is feedback, never an interaction or collider.
    public sealed class NavigationTargetMarker:MonoBehaviour
    {
        static Sprite ring;
        TapToWalkController navigation;SpriteRenderer art;
        public void Bind(TapToWalkController owner)
        {
            navigation=owner;
            if(!ring)
            {
                const int n=32;var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    float r=new Vector2(x-15.5f,y-15.5f).magnitude;
                    if(r>=11&&r<14)pixels[y*n+x]=PixelArt.Hex("e7bd75");
                    else if(r>=9&&r<11)pixels[y*n+x]=PixelArt.Hex("584437");
                    else if(Mathf.Abs(x-15.5f)<2&&Mathf.Abs(y-15.5f)<2)pixels[y*n+x]=PixelArt.Hex("fff0c0");
                }
                var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Original navigation pixel ring",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave};
                texture.SetPixels32(pixels);texture.Apply(false,true);ring=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),40);ring.name=texture.name;ring.hideFlags=HideFlags.DontSave;
            }
            art=gameObject.AddComponent<SpriteRenderer>();art.sprite=ring;art.enabled=false;
            transform.rotation=Quaternion.Euler(90,0,0);
        }
        void LateUpdate()
        {
            bool visible=navigation&&navigation.Active;
            if(art.enabled!=visible)art.enabled=visible;
            if(visible)transform.position=navigation.Destination+Vector3.up*.12f;
        }
    }
}
