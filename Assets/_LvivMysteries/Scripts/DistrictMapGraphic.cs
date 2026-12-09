using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace LvivMysteries
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DistrictMapGraphic:MaskableGraphic,IBeginDragHandler,IDragHandler,IScrollHandler,IPointerClickHandler,IEndDragHandler
    {
        static string viewArea;static Vector2 center;static float zoom=1;
        Vector2 dragPoint;bool dragging;public Action<string> Pick;
        public float ViewZoom=>zoom;
        public int VisibleLocationCount{get;private set;}public bool PlayerVisible{get;private set;}
        GeoWorld World=>GameState.Current.mapArea=="AllLviv"?ChapterTwoMap.OverviewGeography():ChapterTwoMap.Geography(GameState.Current.mapArea);
        public static bool InArea(ChapterTwoLocation p,string area)=>area=="AllLviv"||p.area==area&&p.enabled;
        void EnsureView(){var s=GameState.Current;if(s==null||viewArea==s.mapArea)return;viewArea=s.mapArea;zoom=1;var b=World.bounds;center=new Vector2((b[0]+b[1])/2,(b[2]+b[3])/2);}
        float Scale{get{EnsureView();var b=World.bounds;var r=rectTransform.rect;return Mathf.Min((r.width-24)/(b[1]-b[0]),(r.height-24)/(b[3]-b[2]))*zoom;}}
        public Vector2 Project(float x,float z)=>rectTransform.rect.center+(new Vector2(x,z)-center)*Scale;
        public void ZoomBy(float multiplier){EnsureView();zoom=Mathf.Clamp(zoom*multiplier,.75f,24);SetVerticesDirty();}
        public void Fit(){viewArea=null;EnsureView();SetVerticesDirty();}
        public void Focus(Vector2 point){EnsureView();center=point;var b=World.bounds;zoom=Mathf.Clamp(Mathf.Max(b[1]-b[0],b[3]-b[2])/520,1,24);SetVerticesDirty();}
        public void FocusPlayer(){var p=ChapterTwoMap.DistrictPosition(GameState.Current);Focus(new Vector2(p.x,p.z));}
        public void OnBeginDrag(PointerEventData e){dragging=true;RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out dragPoint);}
        public void OnDrag(PointerEventData e){RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var point);center-=(point-dragPoint)/Scale;dragPoint=point;var b=World.bounds;center=new Vector2(Mathf.Clamp(center.x,b[0]-200,b[1]+200),Mathf.Clamp(center.y,b[2]-200,b[3]+200));SetVerticesDirty();}
        public void OnEndDrag(PointerEventData e){dragging=false;}
        public void OnScroll(PointerEventData e)=>ZoomBy(Mathf.Pow(1.25f,e.scrollDelta.y));
        public void OnPointerClick(PointerEventData e)
        {
            if(dragging){dragging=false;return;}RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var point);
            var nearest=ChapterTwoMap.Locations.Where(p=>InArea(p,GameState.Current.mapArea)).Select(p=>new{id=p.id,distance=Vector2.Distance(point,Project(p.x,p.z))}).Where(p=>p.distance<24).OrderBy(p=>p.distance).FirstOrDefault();if(nearest!=null)Pick?.Invoke(nearest.id);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(GameState.Current==null)return;EnsureView();var s=GameState.Current;var geo=World;var rect=rectTransform.rect;bool basemap=true;VisibleLocationCount=0;PlayerVisible=false;
            bool Clip(ref Vector2 a,ref Vector2 b)
            {
                var d=b-a;float low=0,high=1;
                bool Cut(float p,float q){if(Mathf.Abs(p)<.00001f)return q>=0;float t=q/p;if(p<0){if(t>high)return false;low=Mathf.Max(low,t);}else{if(t<low)return false;high=Mathf.Min(high,t);}return true;}
                if(!Cut(-d.x,a.x-rect.xMin)||!Cut(d.x,rect.xMax-a.x)||!Cut(-d.y,a.y-rect.yMin)||!Cut(d.y,rect.yMax-a.y))return false;var start=a;a=start+d*low;b=start+d*high;return true;
            }
            void Line(Vector2 a,Vector2 b,float width,Color tint)
            {
                // Reserve vertices for destinations and the player even in dense city views.
                if(basemap&&vh.currentVertCount>57000||!Clip(ref a,ref b)||(b-a).sqrMagnitude<.02f)return;
                var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*width/2;int i=vh.currentVertCount;vh.AddVert(a-n,tint,Vector2.zero);vh.AddVert(a+n,tint,Vector2.zero);vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
            }
            foreach(var road in geo.roads){if(road.points.Length<4)continue;var a=Project(road.points[0],road.points[1]);for(int i=2;i<road.points.Length;i+=2){var b=Project(road.points[i],road.points[i+1]);if((b-a).sqrMagnitude<1&&i+2<road.points.Length)continue;Line(a,b,road.width>5?1.8f:1.05f,new Color(.62f,.55f,.45f));a=b;}}
            void Ring(float[] points)
            {
                for(int i=0;i<points.Length;i+=2){int j=(i+2)%points.Length;Line(Project(points[i],points[i+1]),Project(points[j],points[j+1]),.7f,new Color(.36f,.36f,.36f,.8f));}
            }
            foreach(var building in geo.buildings){var points=building.points;if(points.Length<6)continue;float minX=float.MaxValue,maxX=float.MinValue,minZ=float.MaxValue,maxZ=float.MinValue;for(int i=0;i<points.Length;i+=2){minX=Mathf.Min(minX,points[i]);maxX=Mathf.Max(maxX,points[i]);minZ=Mathf.Min(minZ,points[i+1]);maxZ=Mathf.Max(maxZ,points[i+1]);}if((maxX-minX)*Scale<2||(maxZ-minZ)*Scale<2)continue;Ring(points);foreach(var hole in building.holes??Array.Empty<GeoRing>())Ring(hole.points);}
            basemap=false;
            var quest=new ChapterQuest(s);string target=quest.Has("BOOK_COMPLETE")?"":!quest.Has("COFFEE_CASE_COMPLETE")?"coffee.venue":!quest.Has("PAGE_03")?"pharmacy.venue":!quest.Has("PAGE_04")?"gaslamp.venue":"archive.venue";
            if(s.trackChocolate)target="chocolate.venue";if(!string.IsNullOrEmpty(s.mapDestination))target=s.mapDestination;
            void Pin(string id,float x,float z,bool enabled,bool location)
            {
                var p=Project(x,z);if(!rect.Contains(p))return;if(location)VisibleLocationCount++;
                Color tint=id==target?PixelArt.Brick:!enabled?new Color(.53f,.53f,.53f):s.discoveries.Contains(id)?PixelArt.Hex("527b60"):PixelArt.Ink;
                if(!enabled){foreach(int side in new[]{-1,1}){Line(p+new Vector2(-5,0),p+new Vector2(0,side*5),1.5f,tint);Line(p+new Vector2(0,side*5),p+new Vector2(5,0),1.5f,tint);}}
                else Line(p-Vector2.right*4,p+Vector2.right*4,id==target?11:8,tint);
            }
            foreach(var poi in geo.pois)Pin(poi.id,poi.x,poi.z,true,false);
            foreach(var place in ChapterTwoMap.Locations)if(InArea(place,s.mapArea))Pin(place.id,place.x,place.z,place.enabled,true);
            if(s.mapArea!="AllLviv"){
                foreach(var gate in ChapterTwoMap.Gates(s.mapArea)){var p=Project(gate.x,gate.z);if(rect.Contains(p)){var points=new[]{p+Vector2.up*8,p+Vector2.right*8,p-Vector2.up*8,p-Vector2.right*8};for(int i=0;i<4;i++)Line(points[i],points[(i+1)%4],2,PixelArt.Ink);}}
            }
            bool playerArea=s.mapArea=="AllLviv"||ChapterTwoMap.Area(s.scene)==s.mapArea;
            if(playerArea){var pos=ChapterTwoMap.DistrictPosition(s);var p=Project(pos.x,pos.z);if(rect.Contains(p)){PlayerVisible=true;float a=s.facing*Mathf.Deg2Rad;var dir=new Vector2(Mathf.Sin(a),Mathf.Cos(a));var side=new Vector2(-dir.y,dir.x);Line(p-Vector2.right*8,p+Vector2.right*8,16,new Color(.16f,.15f,.18f));int n=vh.currentVertCount;vh.AddVert(p+dir*11,PixelArt.Gold,Vector2.zero);vh.AddVert(p-dir*7+side*7,PixelArt.Gold,Vector2.zero);vh.AddVert(p-dir*7-side*7,PixelArt.Gold,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}}
        }
    }
}
