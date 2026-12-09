using UnityEngine;
using UnityEngine.UI;

namespace LvivMysteries
{
    /// <summary>Inexpensive fictional camera/marker diagram;does not move the walking camera or render reflections.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ScientistsPerspectiveGraphic:MaskableGraphic
    {
        public float displayedAngle,targetAngle;
        public RectTransform[] markerLabels;
        public void Configure(float from,float target){displayedAngle=from;targetAngle=target;raycastTarget=false;SetVerticesDirty();}
        void Update()
        {
            if(Mathf.Abs(Mathf.DeltaAngle(displayedAngle,targetAngle))>.01f){displayedAngle=Mathf.MoveTowardsAngle(displayedAngle,targetAngle,400*Time.unscaledDeltaTime);SetVerticesDirty();}
            UpdateLabels();
        }
        public Vector2 MarkerPoint(string id)
        {
            var r=rectTransform.rect;return r.center+new Vector2(ScientistsPotockiEvidence.ProjectedX(id,displayedAngle)*r.width*.205f,r.height*.08f);
        }
        public void UpdateLabels()
        {
            if(markerLabels==null)return;for(int i=0;i<markerLabels.Length&&i<3;i++)if(markerLabels[i])markerLabels[i].anchoredPosition=MarkerPoint(ScientistsPotockiEvidence.Data.markers[i].id)-Vector2.up*rectTransform.rect.height*.29f;
        }
        static void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color shade)
        {
            int n=vh.currentVertCount;foreach(var p in new[]{a,b,c,d})vh.AddVert(p,shade,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
        static void Stroke(VertexHelper vh,Vector2 a,Vector2 b,float width,Color shade)
        {
            var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Quad(vh,a-n,b-n,b+n,a+n,shade);
        }
        static void Ring(VertexHelper vh,Vector2 center,float radius,float width,Color shade)
        {
            for(int i=0;i<20;i++){float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;Stroke(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,width,shade);}
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float size=Mathf.Min(r.width*.075f,r.height*.16f);var line=new Color(.29f,.27f,.28f);var cream=new Color(.94f,.87f,.72f);var brass=new Color(.72f,.52f,.28f);
            Vector2 P(float x,float y)=>r.center+new Vector2(x*r.width,y*r.height);
            Quad(vh,P(-.49f,-.46f),P(.49f,-.46f),P(.49f,.46f),P(-.49f,.46f),new Color(.29f,.24f,.23f));
            foreach(float y in new[]{-.43f,.43f})Stroke(vh,P(-.46f,y),P(.46f,y),5,brass);
            foreach(float x in new[]{-.46f,.46f})Stroke(vh,P(x,-.43f),P(x,.43f),5,brass);
            Stroke(vh,P(-.43f,-.04f),P(.43f,-.04f),2,new Color(.61f,.51f,.4f));
            foreach(var marker in ScientistsPotockiEvidence.Data.markers)
            {
                var p=MarkerPoint(marker.id);Ring(vh,p,size*1.24f,size*.13f,brass);
                Vector2 V(float x,float y)=>p+new Vector2(x,y)*size;
                void L(float x,float y,float a,float b,float width=.13f)=>Stroke(vh,V(x,y),V(a,b),size*width,cream);
                if(marker.id=="book")
                {
                    Quad(vh,V(-.85f,-.5f),V(-.05f,-.7f),V(-.05f,.65f),V(-.85f,.82f),cream);
                    Quad(vh,V(.05f,-.7f),V(.85f,-.5f),V(.85f,.82f),V(.05f,.65f),cream);
                    L(0,-.7f,0,.65f,.07f);foreach(float y in new[]{-.18f,.12f,.42f})Stroke(vh,V(-.67f,y+.12f),V(-.21f,y),size*.04f,line);
                }
                else if(marker.id=="key")
                {
                    Ring(vh,V(-.36f,.35f),size*.42f,size*.16f,cream);L(-.1f,.08f,.8f,-.78f,.19f);L(.4f,-.4f,.68f,-.12f,.18f);L(.65f,-.65f,.92f,-.4f,.18f);
                }
                else
                {
                    int center=vh.currentVertCount;vh.AddVert(p,cream,Vector2.zero);for(int i=0;i<=10;i++){float a=Mathf.PI*.5f+i*Mathf.PI/5;float radius=i%2==0?size:size*.45f;vh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,cream,Vector2.zero);if(i>0)vh.AddTriangle(center,center+i,center+i+1);}
                }
            }
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PotockiBrushStudyGraphic:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float width=r.width*.12f;var shade=new Color(.68f,.39f,.17f);
            for(int i=0;i<3;i++){var a=r.center+new Vector2((i-1)*r.width*.28f-width*.45f,-r.height*.29f);var b=a+new Vector2(width*1.05f,r.height*.58f);var n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.38f;int at=vh.currentVertCount;foreach(var p in new[]{a-n,b-n,b+n,a+n})vh.AddVert(p,shade,Vector2.zero);vh.AddTriangle(at,at+1,at+2);vh.AddTriangle(at,at+2,at+3);}
        }
    }
}
