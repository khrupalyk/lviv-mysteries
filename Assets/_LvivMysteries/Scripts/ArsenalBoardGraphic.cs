using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LvivMysteries
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArsenalBoardGraphic:MaskableGraphic,IPointerClickHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public ChapterTwoQuestService quest;
        public int selected;
        public bool editable;
        public Action<int,Vector2> place;
        bool dragging;int dragged;Vector2 preview;float ignoreClickUntil;
        public float CellSize=>Mathf.Min(rectTransform.rect.width/14,rectTransform.rect.height/10);
        public Vector2 CellPoint(float x,float z)=>rectTransform.rect.center+new Vector2(x-6,z-4)*CellSize;
        public bool TryCell(PointerEventData e,out Vector2 cell)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var local);cell=(local-rectTransform.rect.center)/CellSize+new Vector2(6,4);return cell.x>=0&&cell.x<=12&&cell.y>=0&&cell.y<=8;
        }
        public void OnPointerClick(PointerEventData e){if(editable&&Time.unscaledTime>=ignoreClickUntil&&TryCell(e,out var cell))place?.Invoke(selected,cell);}
        public void OnBeginDrag(PointerEventData e)
        {
            if(!editable||!TryCell(e,out preview))return;dragging=true;dragged=selected;float distance=1.3f;
            for(int i=0;i<5;i++){var p=quest.WallPose(i);float d=Vector2.Distance(preview,new Vector2(p.x,p.z));if(p.placed&&d<distance){distance=d;dragged=i;}}
            SetVerticesDirty();
        }
        public void OnDrag(PointerEventData e){if(!dragging)return;if(TryCell(e,out var cell))preview=cell;SetVerticesDirty();}
        public void OnEndDrag(PointerEventData e)
        {
            if(!dragging)return;dragging=false;ignoreClickUntil=Time.unscaledTime+.3f;SetVerticesDirty();if(TryCell(e,out var cell))place?.Invoke(dragged,cell);
        }
        static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color shade)
        {
            int n=vh.currentVertCount;foreach(var p in new[]{a,b,c,d})vh.AddVert(p,shade,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        static void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color shade){var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Quad(vh,a-n,b-n,b+n,a+n,shade);}
        static void Circle(VertexHelper vh,Vector2 center,float radius,Color shade)
        {
            int n=vh.currentVertCount;vh.AddVert(center,shade,Vector2.zero);for(int i=0;i<=20;i++){float a=i*Mathf.PI/10;vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,shade,Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}
        }
        void Shape(VertexHelper vh,string shape,Vector2 center,float angle,Color fill,bool outline=false)
        {
            float size=CellSize;var q=Quaternion.Euler(0,0,angle);Vector2 P(float x,float y)=>center+(Vector2)(q*new Vector3(x*size,y*size,0));
            Color dark=new(.27f,.25f,.25f),light=new(.87f,.79f,.64f),hole=new(.72f,.66f,.54f);if(outline){dark=fill;light=fill;hole=fill;}
            void Box(float x,float y,float w,float h,Color c)=>Quad(vh,P(x-w/2,y-h/2),P(x+w/2,y-h/2),P(x+w/2,y+h/2),P(x-w/2,y+h/2),c);
            void Wall(float x,float y,float w,float h){Box(x,y,w+.10f,h+.10f,dark);Box(x,y,w,h,fill);for(int i=0;i<4;i++)Box(x-w*.36f+i*w*.24f,y+h*.5f+.14f,w*.14f,.30f,fill);Stroke(vh,P(x-w*.45f,y),P(x+w*.45f,y),size*.035f,light);}
            if(shape=="corner"){Wall(0,-.65f,2.2f,.55f);Box(-.8f,.1f,.6f,2.1f,dark);Box(-.8f,.1f,.5f,2.1f,fill);}
            else if(shape=="tower"){Wall(.05f,0,2.6f,.6f);Circle(vh,P(-1.05f,0),size*.68f,dark);Circle(vh,P(-1.05f,0),size*.56f,fill);Circle(vh,P(-1.05f,0),size*.25f,hole);}
            else if(shape=="gate"){Wall(0,0,2.9f,.85f);foreach(int side in new[]{-1,1}){Box(side*1.15f,0,.7f,1.35f,dark);Box(side*1.15f,0,.58f,1.2f,fill);}Box(0,-.16f,.54f,.65f,hole);}
            else if(shape=="passage"){Wall(0,0,2.8f,1);Box(0,.54f,3,.22f,outline?fill:new Color(.59f,.35f,.25f));foreach(int side in new[]{-1,1})Box(side*.65f,-.2f,.48f,.6f,hole);}
            else Wall(0,0,2.9f,.6f);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(quest==null)return;float c=CellSize;Vector2 P(float x,float z)=>CellPoint(x,z);var paper=new Color(.78f,.73f,.62f);Quad(vh,P(-.5f,-.5f),P(12.5f,-.5f),P(12.5f,8.5f),P(-.5f,8.5f),paper);
            var grid=new Color(.34f,.30f,.27f,.27f);for(int x=0;x<=12;x++)Stroke(vh,P(x,-.3f),P(x,8.3f),1,grid);for(int z=0;z<=8;z++)Stroke(vh,P(-.3f,z),P(12.3f,z),1,grid);
            foreach(var target in ArsenalBoimEvidence.Data.pieces)Circle(vh,P(target.x,target.z),c*.18f,new Color(.34f,.31f,.27f,.5f));
            for(int i=0;i<5;i++)
            {
                var pose=quest.WallPose(i);if(!pose.placed||dragging&&i==dragged)continue;var d=ArsenalBoimEvidence.Data.pieces[i];if(i==selected)Circle(vh,P(pose.x,pose.z),c*1.38f,new Color(.69f,.43f,.22f,.25f));Shape(vh,d.shape,P(pose.x,pose.z),pose.rotation,i==selected?new Color(.76f,.58f,.32f):new Color(.54f,.52f,.44f));
            }
            if(dragging){var d=ArsenalBoimEvidence.Data.pieces[dragged];Shape(vh,d.shape,P(preview.x,preview.y),quest.WallPose(dragged).rotation,new Color(.83f,.66f,.39f));}
        }
    }
}
