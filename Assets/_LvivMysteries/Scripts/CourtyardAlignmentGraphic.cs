using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LvivMysteries
{
    public static class CourtyardOverlaySnap
    {
        public const float Tolerance=12;
        public static bool Try(float degrees,out int quarter)
        {
            quarter=0;if(float.IsNaN(degrees)||float.IsInfinity(degrees))return false;float angle=Mathf.Repeat(degrees,360);quarter=Mathf.RoundToInt(angle/90)%4;return Mathf.Abs(Mathf.DeltaAngle(angle,quarter*90))<=Tolerance+.001f;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CourtyardAlignmentGraphic:MaskableGraphic,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        readonly float[] values=new float[3];readonly float[] offsets={270,180,90};public int selected;public bool editable;public Action<int,int> Snapped;public Action Missed;float startAngle,initial,preview;bool dragging;
        public void Configure(List<string> angles,int layer,bool allow){for(int i=0;i<3;i++)values[i]=angles!=null&&angles.Count>i&&float.TryParse(angles[i],out float a)?a:0;selected=layer;editable=allow;raycastTarget=allow;SetVerticesDirty();}
        static float PointerAngle(PointerEventData e,RectTransform rect){RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var p);p-=rect.rect.center;return Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg;}
        public void OnBeginDrag(PointerEventData e){if(!editable)return;dragging=true;startAngle=PointerAngle(e,rectTransform);initial=values[selected];preview=initial;}
        public void OnDrag(PointerEventData e){if(!dragging)return;preview=initial+Mathf.DeltaAngle(startAngle,PointerAngle(e,rectTransform));SetVerticesDirty();}
        public void OnEndDrag(PointerEventData e){if(!dragging)return;OnDrag(e);dragging=false;if(CourtyardOverlaySnap.Try(preview,out int quarter))Snapped?.Invoke(selected,quarter);else Missed?.Invoke();SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=rectTransform.rect;var center=rect.center;float unit=Mathf.Min(rect.width,rect.height)*.64f;
            void Segment(Vector2 a,Vector2 b,float angle,Color tint,float thickness)
            {
                float r=angle*Mathf.Deg2Rad;Vector2 Rotate(Vector2 p)=>new(p.x*Mathf.Cos(r)-p.y*Mathf.Sin(r),p.x*Mathf.Sin(r)+p.y*Mathf.Cos(r));a=center+Rotate(a)*unit;b=center+Rotate(b)*unit;var n=new Vector2(-(b-a).y,(b-a).x).normalized*thickness/2;int k=vh.currentVertCount;vh.AddVert(a+n,tint,Vector2.zero);vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);vh.AddVert(a-n,tint,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
            }
            void Shape(int layer,float angle,Color tint,float thickness)
            {
                if(layer==0){var p=new[]{new Vector2(0,.72f),new Vector2(.14f,.56f),new Vector2(0,.40f),new Vector2(-.14f,.56f),new Vector2(0,.72f)};for(int i=1;i<p.Length;i++)Segment(p[i-1],p[i],angle,tint,thickness);}
                else if(layer==1){foreach(int side in new[]{-1,1}){Segment(new Vector2(side*.4f,-.43f),new Vector2(side*.4f,0),angle,tint,thickness);Segment(new Vector2(side*.28f,-.43f),new Vector2(side*.5f,-.43f),angle,tint,thickness);}}
                else for(int i=0;i<16;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Segment(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.4f,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*.4f,angle,tint,thickness);}
            }
            for(int i=0;i<3;i++)Shape(i,0,new Color(.98f,.92f,.76f,.28f),Mathf.Max(2,unit*.018f));var colors=new Color[]{PixelArt.Gold,new Color(.48f,.78f,.60f),new Color(.91f,.52f,.40f)};
            for(int i=0;i<3;i++)Shape(i,offsets[i]+(dragging&&selected==i?preview:values[i]),colors[i],Mathf.Max(3,unit*(selected==i?.034f:.026f)));
        }
    }
}
