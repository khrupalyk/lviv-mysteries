using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    // Native Canvas geometry stays crisp independently of the world's 360-pixel render.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NativeJoystickGraphic:MaskableGraphic
    {
        public bool knob,pressed;
        public void Pressed(bool value){if(pressed==value)return;pressed=value;SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;var center=rect.center;float radius=Mathf.Min(rect.width,rect.height)*.47f;
            void Ring(float inner,float outer,Color tint)
            {
                for(int i=0;i<48;i++){
                    float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;var p=new Vector2(Mathf.Sin(a),Mathf.Cos(a));var q=new Vector2(Mathf.Sin(b),Mathf.Cos(b));int n=vh.currentVertCount;
                    vh.AddVert(center+p*inner,tint,Vector2.zero);vh.AddVert(center+p*outer,tint,Vector2.zero);vh.AddVert(center+q*outer,tint,Vector2.zero);vh.AddVert(center+q*inner,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
                }
            }
            if(knob){Ring(0,radius,new Color(.14f,.12f,.15f,.97f));Ring(0,radius*.88f,PixelArt.Gold);Ring(radius*.72f,radius*.83f,PixelArt.Cream);Ring(0,radius*.55f,new Color(.70f,.43f,.27f));return;}
            Ring(0,radius,new Color(.12f,.13f,.17f,pressed?.85f:.66f));Ring(radius*.91f,radius,pressed?PixelArt.Gold:new Color(.72f,.55f,.34f,.8f));Ring(radius*.66f,radius*.69f,new Color(.87f,.78f,.61f,.30f));
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI/2;var d=new Vector2(Mathf.Sin(a),Mathf.Cos(a));var t=new Vector2(-d.y,d.x);var p=center+d*radius*.80f;int n=vh.currentVertCount;var tint=new Color(.92f,.84f,.67f,.75f);
                vh.AddVert(p+d*radius*.065f,tint,Vector2.zero);vh.AddVert(p-d*radius*.035f+t*radius*.055f,tint,Vector2.zero);vh.AddVert(p-d*radius*.035f-t*radius*.055f,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);
            }
        }
    }
}
