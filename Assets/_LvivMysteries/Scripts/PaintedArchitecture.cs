using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] painted=new Texture2D[8];
        public static Texture2D Painted(int tile)
        {
            if(painted[tile]!=null)return painted[tile];var atlas=Resources.Load<Texture2D>("SquarePaint/painted-atlas");if(atlas==null)throw new System.InvalidOperationException("Painted square atlas missing");
            var sourcePixels=atlas.GetPixels32();int n=64;var pixels=new Color[n*n];int source=tile==6?2:tile==7?5:tile;int col=source%3,row=1-source/3;float cw=atlas.width/3f,ch=atlas.height/2f;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n;
                if(tile==6){u=.32f+u*.36f;v=.28f+v*.52f;}
                if(tile==7){u=.22f+u*.58f;v=.03f+v*.63f;}
                var c=Color.black;int sx=(int)((col+u)*cw),sy=(int)((row+v)*ch);for(int ay=-3;ay<=3;ay++)for(int ax=-3;ax<=3;ax++)c+=(Color)sourcePixels[Mathf.Clamp(sy+ay,0,atlas.height-1)*atlas.width+Mathf.Clamp(sx+ax,0,atlas.width-1)];c/=49;c.a=1;
                if(tile==3||tile==4){string[] palette=tile==3?new[]{"3d485a","48576b","5b6c7d","71818b","828f91"}:new[]{"76504a","885a4d","9b6753","af795c","bf8b68"};float best=100;Color selected=c;foreach(var hex in palette){Color pc=Hex(hex);float d=(c.r-pc.r)*(c.r-pc.r)+(c.g-pc.g)*(c.g-pc.g)+(c.b-pc.b)*(c.b-pc.b);if(d<best){best=d;selected=pc;}}c=selected;}
                if(tile==1)c=Color.Lerp(new Color(.76f,.70f,.59f),c,.55f);
                if(tile==0)c=Color.Lerp(new Color(.91f,.87f,.76f),c,.38f);
                c.r=Mathf.Round(c.r*31)/31;c.g=Mathf.Round(c.g*31)/31;c.b=Mathf.Round(c.b*31)/31;pixels[y*n+x]=c;
            }
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Original painted architecture "+tile,filterMode=FilterMode.Point,wrapMode=tile==2||tile>=5?TextureWrapMode.Clamp:TextureWrapMode.Repeat,anisoLevel=0};t.SetPixels(pixels);t.Apply(true,false);painted[tile]=t;return t;
        }
    }
    public static partial class WorldBuilder
    {
        static void PaintedPanel(string name,Vector3 p,Quaternion q,Vector2 size,Texture2D texture,Transform parent)
        {
            var m=new Mesh{name=name};m.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};m.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};m.triangles=new[]{0,2,1,0,3,2,0,1,2,0,2,3};m.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward,Vector3.forward};
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent);g.transform.position=p;g.transform.rotation=q;g.transform.localScale=new Vector3(size.x,size.y,1);g.GetComponent<MeshFilter>().sharedMesh=m;
            var mat=Mat("painted facade "+texture.name,Color.white,texture);if(mat.HasProperty("_SpecColor"))mat.SetColor("_SpecColor",Color.black);g.GetComponent<Renderer>().sharedMaterial=mat;
        }
    }
}
