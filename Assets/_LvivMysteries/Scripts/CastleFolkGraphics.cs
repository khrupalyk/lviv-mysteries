using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LvivMysteries
{
    public static class FolkGameMarks
    {
        public static Vector2[][] Paths(int index)
        {
            Vector2[] Line(params Vector2[] p)=>p;
            if(index==0)return new[]{Line(new(-.7f,-.4f),new(-.35f,.5f),new(0,-.4f)),Line(new(0,-.4f),new(.35f,.5f),new(.7f,-.4f))};
            if(index==1){var circle=new Vector2[25];for(int i=0;i<=24;i++){float a=i*Mathf.PI*2/24;circle[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.65f;}return new[]{circle,Line(new(-.08f,0),new(.08f,0))};}
            if(index==2)return new[]{Line(new(-.65f,-.5f),new(.65f,-.5f)),Line(new(-.65f,0),new(.65f,0)),Line(new(-.65f,.5f),new(.65f,.5f))};
            if(index==3)return new[]{Line(new(-.7f,-.35f),new(-.35f,-.1f),new(0,-.35f),new(.35f,-.1f),new(.7f,-.35f)),Line(new(-.7f,.1f),new(-.35f,.35f),new(0,.1f),new(.35f,.35f),new(.7f,.1f))};
            return new[]{Line(new(0,.75f),new(.75f,0),new(0,-.75f),new(-.75f,0),new(0,.75f)),Line(new(-.35f,0),new(.35f,0)),Line(new(0,-.35f),new(0,.35f))};
        }
    }
    [RequireComponent(typeof(CanvasRenderer))] public class FolkStampGraphic:MaskableGraphic
    {
        public int index;
        public static void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color color)
        {
            var normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int at=vh.currentVertCount;
            foreach(var p in new[]{a-normal,a+normal,b+normal,b-normal})vh.AddVert(p,color,Vector2.zero);
            vh.AddTriangle(at,at+1,at+2);vh.AddTriangle(at,at+2,at+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float scale=Mathf.Min(r.width,r.height)*.45f;
            foreach(var path in FolkGameMarks.Paths(index))for(int i=1;i<path.Length;i++)Stroke(vh,r.center+path[i-1]*scale,r.center+path[i]*scale,Mathf.Max(3,scale*.10f),color);
        }
    }
    [RequireComponent(typeof(CanvasRenderer))] public class CastleAlignmentGraphic:MaskableGraphic,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public int offset;public bool editable,guides;public Action<int> changed;Vector2 dragStart;int oldOffset;
        public Rect PictureRect
        {
            get{var r=rectTransform.rect;float w=Mathf.Min(r.width,r.height*2),h=w/2;return new Rect(r.center-new Vector2(w,h)/2,new Vector2(w,h));}
        }
        Vector2 At(float x,float y)=>PictureRect.position+Vector2.Scale(PictureRect.size,new Vector2(x,y));
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var d=CastleFolkEvidence.Data;float dx=(offset-d.solution)*d.step;
            foreach(var a in d.anchors)
            {
                // Three different openings follow the same offset;the image and walking camera remain fixed.
                var outline=new List<Vector2>();float x=a.x+dx,y=a.y,w=a.w/2,h=a.h/2;
                outline.Add(new(x-w,y-h));outline.Add(new(x-w,y+h*.55f));outline.Add(new(x,y+h));outline.Add(new(x+w,y+h*.55f));outline.Add(new(x+w,y-h));
                for(int i=1;i<outline.Count;i++)FolkStampGraphic.Stroke(vh,At(outline[i-1].x,outline[i-1].y),At(outline[i].x,outline[i].y),3.5f,new Color(1,.86f,.56f,1));
                FolkStampGraphic.Stroke(vh,At(x-w,y-h),At(x+w,y-h),3.5f,new Color(1,.86f,.56f,1));
                if(guides){var target=At(a.x,a.y);FolkStampGraphic.Stroke(vh,target+Vector2.left*7,target+Vector2.right*7,2.5f,Color.white);FolkStampGraphic.Stroke(vh,target+Vector2.down*7,target+Vector2.up*7,2.5f,Color.white);}
            }
        }
        public void OnBeginDrag(PointerEventData e){if(!editable)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.pressPosition,e.pressEventCamera,out dragStart);oldOffset=offset;}
        public void OnDrag(PointerEventData e)
        {
            if(!editable)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p);var d=CastleFolkEvidence.Data;int at=Mathf.Clamp(Mathf.RoundToInt(oldOffset+(p.x-dragStart.x)/(PictureRect.width*d.step)),d.minimum,d.maximum);if(at==offset)return;offset=at;changed?.Invoke(at);SetVerticesDirty();
        }
        public void OnEndDrag(PointerEventData e){}
    }
}
