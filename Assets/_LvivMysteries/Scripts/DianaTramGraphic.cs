using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DianaTramGraphic:MaskableGraphic
    {
        public string symbol;public int hour=15,minute;public bool clock;
        void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color shade){int at=vh.currentVertCount;foreach(var p in new[]{a,b,c,d})vh.AddVert(p,shade,Vector2.zero);vh.AddTriangle(at,at+1,at+2);vh.AddTriangle(at,at+2,at+3);}
        void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color shade){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Quad(vh,a-n,b-n,b+n,a+n,shade);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float unit=Mathf.Min(r.width,r.height);Vector2 P(float x,float y)=>r.center+new Vector2(x,y)*unit;void L(float x,float y,float a,float b,float w=.055f)=>Stroke(vh,P(x,y),P(a,b),unit*w,color);
            void Ring(float x,float y,float radius,float width,int stops=20){for(int i=0;i<stops;i++){float a=i*Mathf.PI*2/stops,b=(i+1)*Mathf.PI*2/stops;L(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius,width);}}
            if(clock){Ring(0,0,.44f,.035f,24);for(int i=0;i<12;i++){float a=i*Mathf.PI/6;L(Mathf.Sin(a)*.35f,Mathf.Cos(a)*.35f,Mathf.Sin(a)*.39f,Mathf.Cos(a)*.39f,.025f);}float h=(hour%12+minute/60f)*Mathf.PI/6,m=minute*Mathf.PI/30;L(0,0,Mathf.Sin(h)*.21f,Mathf.Cos(h)*.21f,.05f);L(0,0,Mathf.Sin(m)*.32f,Mathf.Cos(m)*.32f,.028f);return;}
            switch(symbol){
                case "leaf":{var points=new[]{P(-.30f,-.20f),P(-.35f,.06f),P(-.16f,.28f),P(.34f,.34f),P(.27f,-.10f),P(.04f,-.28f)};int first=vh.currentVertCount;foreach(var point in points)vh.AddVert(point,color,Vector2.zero);for(int i=1;i<points.Length-1;i++)vh.AddTriangle(first,first+i,first+i+1);Stroke(vh,P(-.24f,-.18f),P(.22f,.22f),unit*.026f,new Color(.93f,.86f,.72f));L(-.37f,-.35f,-.21f,-.18f,.05f);break;}
                case "key":Ring(-.18f,.13f,.18f,.07f);L(-.06f,.02f,.30f,-.32f,.085f);L(.17f,-.2f,.29f,-.08f,.08f);L(.28f,-.31f,.39f,-.2f,.08f);break;
                case "bridge":L(-.42f,.10f,.42f,.10f,.08f);L(-.42f,.26f,.42f,.26f,.04f);foreach(float x in new[]{-.37f,-.18f,0,.18f,.37f})L(x,.1f,x,.28f,.04f);foreach(float x in new[]{-.34f,.34f})L(x,.1f,x,-.30f,.10f);L(-.34f,-.10f,0,.02f,.06f);L(0,.02f,.34f,-.1f,.06f);break;
                case "arch":L(-.34f,-.35f,-.34f,.15f,.1f);L(.34f,-.35f,.34f,.15f,.1f);for(int i=0;i<8;i++){float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;L(Mathf.Cos(a)*.34f,.15f+Mathf.Sin(a)*.23f,Mathf.Cos(b)*.34f,.15f+Mathf.Sin(b)*.23f,.09f);}break;
                case "garden":L(-.34f,-.28f,.34f,-.28f,.09f);foreach(float x in new[]{-.25f,0,.25f}){L(x,-.28f,x,.23f,.055f);L(x,0,x-.13f,.14f,.07f);L(x,.09f,x+.12f,.23f,.07f);}break;
            }
        }
    }
}
