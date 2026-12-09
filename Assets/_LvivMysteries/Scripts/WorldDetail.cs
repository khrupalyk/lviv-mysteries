using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material Surface(string key,Color tint,int tile)
        {
            return Mat(key,tint,PixelArt.Tile(tile));
        }
        static GameObject Round(string name,Vector3 p,Vector3 size,Material m,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(parent??root);g.transform.position=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
            var collider=g.GetComponent<CapsuleCollider>();if(collider!=null){collider.enabled=false;UnityEngine.Object.Destroy(collider);}return g;
        }
        static GameObject Picture(string name,Sprite sprite,Vector3 pos,float size,Quaternion rotation,Transform parent=null)
        {
            var g=new GameObject(name);g.transform.SetParent(parent??root);g.transform.position=pos;g.transform.rotation=rotation;g.transform.localScale=Vector3.one*size;g.AddComponent<SpriteRenderer>().sprite=sprite;
            return g;
        }
        static void RoofMesh(string name,float[] coords,int[] triangles,float y,Material mat,Transform parent,GeoBuilding hip=null)
        {
            if(coords==null||triangles==null)return;
            if(hip!=null&&RynokRoof(hip,y,mat,parent))return;
            var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            float RoofHeight(Vector2 p)
            {
                if(hip==null)return y;
                float d=1000;var rings=new List<float[]>{hip.points};foreach(var h in hip.holes)rings.Add(h.points);
                foreach(var ring in rings)for(int j=0;j<ring.Length;j+=2){var a=new Vector2(ring[j],ring[j+1]);int k=(j+2)%ring.Length;var b=new Vector2(ring[k],ring[k+1]);var v=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);d=Mathf.Min(d,Vector2.Distance(p,a+v*t));}
                return y+Mathf.Min(3,d*.55f);
            }
            void Tri(Vector2 a,Vector2 b,Vector2 c,int depth)
            {
                if(depth>0){var ab=(a+b)/2;var bc=(b+c)/2;var ca=(c+a)/2;Tri(a,ab,ca,depth-1);Tri(ab,b,bc,depth-1);Tri(ca,bc,c,depth-1);Tri(ab,bc,ca,depth-1);return;}
                int n=vertices.Count;foreach(var p in new[]{a,b,c}){vertices.Add(new Vector3(p.x,RoofHeight(p),p.y));uv.Add(p*.15f);}indices.AddRange(new[]{n,n+1,n+2});
            }
            for(int i=0;i<triangles.Length;i+=3){Vector2 P(int ix)=>new Vector2(coords[ix*2],coords[ix*2+1]);Tri(P(triangles[i]),P(triangles[i+1]),P(triangles[i+2]),hip==null?0:hip.id=="relation/3578153"?3:1);}
            var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent);
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<Renderer>().sharedMaterial=mat;
            g.AddComponent<MeshCollider>().sharedMesh=mesh;g.AddComponent<OcclusionPart>();
        }
        static void RingWalls(float[] points,float height,Material material,Transform parent,bool ornament,RynokBuildingArt authored=null)
        {
            var trim=Mat("hall stone trim",PixelArt.Hex("e2d1b3"),PixelArt.Painted(1));var glass=Mat("hall window recess",PixelArt.Hex("3c5159"));
            for(int i=0;i<points.Length;i+=2)
            {
                int j=(i+2)%points.Length;var a=new Vector3(points[i],0,points[i+1]);var b=new Vector3(points[j],0,points[j+1]);var d=b-a;float len=d.magnitude;var q=Quaternion.LookRotation(new Vector3(-d.z,0,d.x));var mid=(a+b)/2;
                var part=new GameObject("Facade section").transform;part.SetParent(parent);
                var wall=Cube("stone masonry",mid+Vector3.up*height/2,new Vector3(len,height,.45f),material,true,part);wall.transform.rotation=q;
                using var drawing=new FacadeGeometry(part);
                if(RynokArtCatalog.HasEdge(authored,i/2)||authored!=null&&authored.style=="ratusha"&&ornament)
                {
                    wall.GetComponent<MeshRenderer>().sharedMaterial=RynokMat("Ratusha ivory plaster",authored.plaster,4);
                    int pi=(i-2+points.Length)%points.Length,ni=(j+2)%points.Length;
                    var previous=a-new Vector3(points[pi],0,points[pi+1]);var nextEdge=new Vector3(points[ni],0,points[ni+1])-b;
                    RynokHallFace(mid,len,height,q,part,drawing,Vector3.Dot(previous.normalized,d.normalized)<.98f,Vector3.Dot(nextEdge.normalized,d.normalized)<.98f);continue;
                }
                if(ornament)
                {
                    SquareFacade(mid,len,height,q,part,1,true,drawing);
                    for(int floor=0;floor<4;floor++)
                    {
                        drawing.Box("stone belt",mid+Vector3.up*(1+floor*3.6f),new Vector3(len,.18f,.7f),trim,q);
                        int count=Mathf.FloorToInt(len/3.6f);
                        for(int k=0;k<count;k++)
                        {
                            var pos=mid+d*((k+.5f)/count-.5f)+Vector3.up*(2.6f+floor*3.55f);
                            foreach(int side in new[]{-1,1})
                            {
                                drawing.Box("window stone frame",pos+q*Vector3.forward*.29f*side,new Vector3(1.55f,2.1f,.16f),trim,q);
                                drawing.Box("recessed window",pos+q*Vector3.forward*.4f*side,new Vector3(1.15f,1.75f,.08f),glass,q);
                                SquareWindow(pos+q*Vector3.forward*.47f*side,side==1?q:q*Quaternion.Euler(0,180,0),part,0,true,drawing);
                                drawing.Box("window mullion",pos+q*Vector3.forward*.47f*side,new Vector3(.09f,1.75f,.1f),trim,q);
                            }
                        }
                    }
                }
                if(ornament){drawing.Box("painted rusticated ground storey",mid+Vector3.up*.8f,new Vector3(len,1.6f,.49f),Mat("hall painted ashlar",Color.white,PixelArt.Painted(1)),q);}
                part.gameObject.AddComponent<OcclusionPart>();
            }
        }
        public static void HallGeometry(Transform parent)
        {
            var geo=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("rynok_world").text);var b=Array.Find(geo.buildings,x=>x.id=="relation/3578153");
            var stone=RynokMat("Ratusha ivory plaster","eee6d1",4);RingWalls(b.points,15,stone,parent,true,RynokArtCatalog.Find(b.id));foreach(var hole in b.holes)RingWalls(hole.points,15,stone,parent,true,RynokArtCatalog.Find(b.id));
            RoofMesh("Ratusha hipped roof",b.roofVertices,b.roofTriangles,15.4f,Mat("Ratusha painted slate",Color.white,PixelArt.Painted(3)),parent,b);
            var tower=Array.Find(geo.buildings,x=>x.id=="683613329");var wingParent=parent;var towerRoot=new GameObject("65m Ratusha tower").transform;towerRoot.SetParent(parent);parent=towerRoot;RingWalls(tower.points,46,stone,parent,false);
            Vector3 center=new(-9.2f,0,1.4f);var upper=new GameObject("Aligned gallery and lantern").transform;upper.SetParent(parent);upper.position=center;parent=upper;var trim=RynokMat("tower carved limestone","e5dac0");var dark=RynokMat("tower metal cap","ffffff",2);
            Cube("tower gallery",center+Vector3.up*45,new Vector3(16,1.2f,16),trim,false,parent);
            for(int i=0;i<12;i++)foreach(int side in new[]{-1,1})
            {
                Cube("gallery baluster",center+new Vector3(-7+i*1.27f,46.1f,side*7),new Vector3(.3f,1.3f,.3f),dark,false,parent);
                Cube("gallery baluster",center+new Vector3(side*7,46.1f,-7+i*1.27f),new Vector3(.3f,1.3f,.3f),dark,false,parent);
            }
            Cube("tower lantern",center+Vector3.up*49,new Vector3(9,6,9),stone,false,parent);
            Profile("tower hipped metal cap",center,new[]{new Vector2(8,52.1f),new Vector2(8,52.5f),new Vector2(3.4f,54.5f),new Vector2(0,54.5f)},dark,parent,4).transform.rotation=Quaternion.Euler(0,45,0);
            Cube("tower upper cap",center+Vector3.up*53.5f,new Vector3(6,1.2f,6),dark,false,parent);
            Cube("flagpole",center+Vector3.up*57,new Vector3(.25f,6,.25f),dark,false,parent);
            Cube("Ukraine blue flag",center+new Vector3(2,59,0),new Vector3(4,1,.15f),Mat("flag blue",PixelArt.Hex("477bba")),false,parent);
            Cube("Ukraine gold flag",center+new Vector3(2,58,0),new Vector3(4,1,.15f),Mat("flag gold",PixelArt.Gold),false,parent);
            for(int side=0;side<4;side++){var q=Quaternion.Euler(0,side*90,0);var opening=Cube("lantern arched opening",center+Vector3.up*49+q*new Vector3(0,0,-4.55f),new Vector3(2.5f,3.4f,.1f),dark,false,parent);opening.transform.rotation=q;}
            RynokGalleryTrim(center,upper);upper.rotation=Quaternion.Euler(0,-16.4f,0);parent=towerRoot;
            int[] corners={0,3,4,6};
            for(int side=0;side<4;side++)
            {
                int a=corners[side]*2,c=corners[(side+1)%4]*2;var start=new Vector3(tower.points[a],0,tower.points[a+1]);var end=new Vector3(tower.points[c],0,tower.points[c+1]);var delta=end-start;var normal=new Vector3(-delta.z,0,delta.x).normalized;var q=Quaternion.LookRotation(normal);var mid=(start+end)/2+normal*.36f;
                foreach(float bandY in new[]{17f,34f,43.5f}){var band=Cube("tower stringcourse",mid+Vector3.up*bandY,new Vector3(delta.magnitude+.4f,.25f,.55f),trim,false,parent);band.transform.rotation=q;}
                foreach(int sideEdge in new[]{-1,1}){var pil=Cube("tower corner pilaster",mid+delta.normalized*sideEdge*(delta.magnitude*.5f-.35f)+Vector3.up*30,new Vector3(.65f,26,.35f),trim,false,parent);pil.transform.rotation=q;}
                RynokClockSurround(mid+Vector3.up*39,q,parent);Picture("tower clock",PixelArt.ClockFace(),mid+Vector3.up*39+normal*.20f,5.4f,q,parent);
                for(int y=20;y<=31;y+=5){var w=Cube("tower tall window",mid+Vector3.up*y,new Vector3(1.6f,2.7f,.1f),dark,false,parent);w.transform.rotation=q;SquareWindow(mid+Vector3.up*y,q,parent,0,true);}
            }
            RynokTowerTrim(towerRoot,tower.points);
            towerRoot.localScale=new Vector3(1,tower.height/59.5f,1);parent=wingParent;
            // A stone entrance on the measured south wing; no invented clock plaque.
            var door=Cube("Ratusha entry portal",new Vector3(10,2,-26),new Vector3(4,4,.7f),Mat("entry shadow",PixelArt.Ink),false,parent);door.transform.rotation=Quaternion.Euler(0,-16,0);
            var entrance=new GameObject("Ratusha stone arcade entrance").transform;entrance.SetParent(parent);entrance.position=new Vector3(10,0,-26.5f);Arch(entrance.position,entrance);
            var timberDoor=Mat("hall walnut door",PixelArt.Hex("53483d"));
            Cube("closed timber entrance",entrance.position+new Vector3(0,1.2f,-.45f),new Vector3(2.75f,2.4f,.18f),timberDoor,false,entrance);
            foreach(int panelSide in new[]{-1,1}){Cube("recessed door panel",entrance.position+new Vector3(panelSide*.66f,1.15f,-.56f),new Vector3(1.1f,1.8f,.06f),Mat("hall door panels",PixelArt.Hex("76604b")),false,entrance);Cube("door brass handle",entrance.position+new Vector3(panelSide*.16f,1.2f,-.62f),new Vector3(.09f,.35f,.12f),Mat("hall door brass",PixelArt.Gold),false,entrance);}
            PaintedPanel("painted Ratusha walnut doors",entrance.position+new Vector3(0,1.2f,-.64f),Quaternion.identity,new Vector2(2.75f,2.4f),PixelArt.Painted(7),entrance);
            // Original seated guardians: broad mane, muzzle, paws and a plain shield.
            foreach(int side in new[]{-1,1})
            {
                var lp=entrance.position+new Vector3(side*2.8f,0,-1.3f);
                Cube("guardian stone base",lp+Vector3.up*.2f,new Vector3(1.3f,.4f,1.65f),trim,true,entrance);
                Carved("seated lion body",lp+new Vector3(0,1,.1f),new Vector3(.85f,1.35f,1.1f),trim,entrance);
                Carved("lion mane",lp+new Vector3(0,1.75f,-.15f),new Vector3(1.02f,1.05f,.8f),Mat("lion mane shadow",PixelArt.Hex("b4aa91")),entrance);
                Carved("lion face",lp+new Vector3(0,1.85f,-.43f),new Vector3(.63f,.64f,.55f),trim,entrance);
                Carved("lion muzzle",lp+new Vector3(0,1.65f,-.67f),new Vector3(.5f,.25f,.32f),trim,entrance);
                foreach(int paw in new[]{-1,1}){Carved("lion ear",lp+new Vector3(paw*.29f,2.12f,-.25f),new Vector3(.24f,.25f,.19f),trim,entrance);Limb("lion foreleg",lp+new Vector3(paw*.36f,1.3f,-.3f),lp+new Vector3(paw*.38f,.5f,-.65f),.28f,trim,entrance);Carved("lion paw",lp+new Vector3(paw*.38f,.47f,-.75f),new Vector3(.35f,.24f,.4f),trim,entrance);}
                var shield=Carved("original plain guardian shield",lp+new Vector3(0,.88f,-.83f),new Vector3(.65f,.9f,.16f),trim,entrance);
            }
            entrance.rotation=Quaternion.Euler(0,-16,0);
            C2TownHallLion(entrance);
        }
        static void FountainDetail(GeoPoi poi,int variant)
        {
            var parent=new GameObject(poi.id).transform;parent.SetParent(root);var p=new Vector3(poi.x,0,poi.z);var stone=Surface("fountain marble",PixelArt.Hex("d2ccba"),0);var bronze=Mat("weathered sculpture",PixelArt.Hex("667c70"));
            DetailedFountain(p,poi.id,parent);
            string[] names={"Амфітріта","Адоніс","Нептун","Діана"};
            var action=Action(poi.id,ActionKind.Fountain,"Оглянути: "+names[variant],p,5);action.stableId=poi.id;
            // Ring collision preserves the water surface without trapping a player on the rim.
            var collider=parent.gameObject.AddComponent<SphereCollider>();collider.center=p+Vector3.up*.5f;collider.radius=3.1f;
        }
        static void DressSquare()
        {
            var wood=Surface("street wood",Color.white,2);
            foreach(var p in new[]{new Vector3(55,0,-18),new Vector3(65,0,4),new Vector3(76,0,11)})
            {Cube("bench seat",p+Vector3.up*.65f,new Vector3(3,.2f,1),wood);Cube("bench back",p+new Vector3(0,1.2f,.45f),new Vector3(3,.9f,.2f),wood,false);StreetLight(p+Vector3.right*2.8f);}
        }
        static void Arch(Vector3 p,Transform parent)
        {
            var stone=Surface("arch stone",PixelArt.Cream,0);
            for(int i=0;i<9;i++){float a=i*Mathf.PI/8;var g=Cube("arch voussoir",p+new Vector3(Mathf.Cos(a)*1.7f,2.5f+Mathf.Sin(a)*1.7f,0),new Vector3(.72f,.48f,.6f),stone,false,parent);g.transform.rotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);}
            foreach(int side in new[]{-1,1})Cube("arch pier",p+new Vector3(side*1.7f,1.2f,0),new Vector3(.6f,2.5f,.65f),stone,false,parent);
        }
        public static void Cafe(Transform parent)
        {
            root=parent;var wood=Surface("cafe walnut",Color.white,2);var brass=Mat("cafe brass",PixelArt.Gold);var plaster=Surface("cafe stone",Color.white,0);var floor=Surface("cafe patterned tile",Color.white,3);var dark=Mat("cafe dark",PixelArt.Ink);
            Cube("cafe floor",new Vector3(0,-.2f,0),new Vector3(22,.35f,16),floor);
            // Individual tiles carry a consistent, restrained pattern at walk scale.
            for(int x=-10;x<11;x+=2)for(int z=-7;z<8;z+=2)Cube("ceramic tile",new Vector3(x,.005f,z),new Vector3(1.98f,.02f,1.98f),floor,false);
            Cube("north stone wall",new Vector3(0,2.5f,8),new Vector3(22,5,.4f),plaster);
            Cube("east stone wall",new Vector3(11,2.5f,0),new Vector3(.4f,5,16),plaster);
            Cube("west cutaway wall",new Vector3(-11,.5f,0),new Vector3(.4f,1,16),plaster);
            Cube("south cutaway wall",new Vector3(0,.4f,-8),new Vector3(22,.8f,.4f),plaster);
            for(int x=-8;x<=8;x+=4)Arch(new Vector3(x,0,7.7f),root);
            Cube("counter",new Vector3(0,1.1f,4.6f),new Vector3(8,2.2f,1.8f),wood);
            Cube("counter brass lip",new Vector3(0,2.3f,4.6f),new Vector3(8.3f,.18f,2),brass,false);
            for(int x=-3;x<=3;x+=2){Round("counter cup",new Vector3(x,2.6f,4.5f),new Vector3(.35f,.25f,.35f),plaster);Cube("counter inset",new Vector3(x,1.2f,3.65f),new Vector3(1.4f,1.5f,.12f),dark,false);}
            for(int y=1;y<=4;y++)
            {Cube("shop shelf",new Vector3(-7,y,6.7f),new Vector3(5,.16f,1),wood,false);for(int x=-9;x<=-5;x++){Round("coffee jar",new Vector3(x,y+.35f,6.7f),new Vector3(.55f,.3f,.55f),x%2==0?brass:plaster);}}
            foreach(var p in new[]{new Vector3(-4,0,-3),new Vector3(0,0,-3),new Vector3(-3,0,.6f)})
            {
                var authoredTable=CWModel("CafeTable",p);authoredTable.transform.localScale=new Vector3(1.8f,1.2f,1.8f);
                var col=new GameObject("table collision").transform;col.SetParent(root);col.position=p;var c=col.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*.7f;c.size=new Vector3(2,1.4f,2);
                foreach(int side in new[]{-1,1})CWModel("BentwoodChair",p+new Vector3(side*1.3f,0,0),-side*90,1.15f);
                Round("cup saucer",p+Vector3.up*1.37f,new Vector3(.55f,.04f,.55f),plaster);Round("table coffee",p+Vector3.up*1.56f,new Vector3(.3f,.17f,.3f),plaster);
            }
            var copper=Surface("roaster hammered copper",Color.white,5);
            Cube("roaster base",new Vector3(7,.8f,5.5f),new Vector3(3.4f,1.6f,2.7f),dark);
            var drum=Round("copper roaster drum",new Vector3(7,2.3f,5.6f),new Vector3(2.6f,1.4f,2.6f),copper);drum.transform.rotation=Quaternion.Euler(90,0,0);
            Round("cooling pan",new Vector3(7,1.5f,3.8f),new Vector3(3,.25f,2.5f),copper);
            Round("coffee beans",new Vector3(7,1.77f,3.8f),new Vector3(2.7f,.04f,2.2f),Mat("roasted beans",PixelArt.Hex("593e32")));
            Round("roaster chimney",new Vector3(8.5f,3.5f,6.2f),new Vector3(.65f,2,.65f),copper);
            Cube("roaster collision",new Vector3(7,1,5),new Vector3(4,2,3),dark);
            Picture("pressure dial",PixelArt.ClockFace(),new Vector3(8.8f,3,4.5f),1.2f,Quaternion.Euler(38,45,0));
            Cube("receipt tray",new Vector3(4.7f,1.5f,3.5f),new Vector3(1.5f,.18f,1),brass,false);
            Picture("Marta receipt",PixelArt.Receipt(false),new Vector3(-5,1.7f,4),.8f,Quaternion.Euler(38,45,0));
            for(int i=0;i<3;i++){var puff=Round("steam puff",new Vector3(8.5f,5.5f+i*.25f,6.2f),Vector3.one*.2f,Mat("steam cream",PixelArt.Paper));puff.AddComponent<SteamMotion>();}
            Cube("stair shadow",new Vector3(8,.02f,-5),new Vector3(4,.1f,5),dark,false);
            for(int i=0;i<7;i++)Cube("descending stair tread",new Vector3(8,.32f-i*.04f,-3.4f-i*.55f),new Vector3(3,.15f,.5f),plaster,false);
            foreach(int side in new[]{-1,1})for(int i=0;i<5;i++)Cube("stair railing",new Vector3(8+side*1.8f,.8f,-3.3f-i*.7f),new Vector3(.16f,1.4f,.16f),brass,false);
            Picture("helmet stair sign",PixelArt.Receipt(true),new Vector3(10.5f,2.6f,-4),1.2f,Quaternion.Euler(0,90,0));
            foreach(var p in new[]{new Vector3(-8,0,-5),new Vector3(4,0,6),new Vector3(9,0,-1)})StreetLight(p);
            foreach(int side in new[]{-1,1})Cube("street doorway jamb",new Vector3(-10.5f,1.7f,-3+side*1.5f),new Vector3(.4f,3.4f,.4f),wood,false);
            Cube("street doorway lintel",new Vector3(-10.5f,3.5f,-3),new Vector3(.5f,.4f,3.5f),brass,false);
            Cube("entry welcome mat",new Vector3(-9,.03f,-3),new Vector3(2,.03f,2.5f),Mat("entry mat",PixelArt.Brick),false);
            Portal("cafe.exit",ActionKind.CafeExit,"Повернутися на площу",new Vector3(-9,0,-3),"OldTown","town.coffee",2.8f);
            Portal("cafe.stairs",ActionKind.Stairs,"Спуститися в копальню",new Vector3(8,0,-3),"CoffeeMine","mine.entry",2.6f);
            Action("cafe.orysia",ActionKind.Orysia,"Поговорити із Соломією",new Vector3(2,0,2.7f),3);
            Action("cafe.receipt",ActionKind.Receipt,"Оглянути чек Марти",new Vector3(-5,0,3.5f),2.7f);
            Action("cafe.roaster",ActionKind.Roaster,"Налаштувати ростер",new Vector3(5.5f,0,2),3);
        }
        static void Portal(string id,ActionKind kind,string prompt,Vector3 pos,string scene,string spawn,float range)
        {var a=Action(id,kind,prompt,pos,range);a.destinationScene=scene;a.destinationSpawn=spawn;}
        static void MineDetails()
        {
            foreach(Transform child in root)if(child.name.Contains("vault wall"))child.gameObject.AddComponent<OcclusionPart>();
            var helmet=Mat("station helmets",PixelArt.Gold);Cube("helmet station bench",new Vector3(-6,.8f,0),new Vector3(4,.25f,1.2f),Mat("station wood",PixelArt.Ink));
            for(int i=0;i<3;i++){Round("miner helmet dome",new Vector3(-7+i,1.25f,0),new Vector3(.65f,.27f,.65f),helmet);Cube("helmet brim",new Vector3(-7+i,1,0),new Vector3(.8f,.12f,.8f),helmet,false);}

            for(int i=0;i<3;i++)Picture("cart symbol "+i,PixelArt.Icon(i),new Vector3(-6+i*6,2.4f,21),1.6f,Quaternion.Euler(38,45,0));
            for(int i=0;i<5;i++)Cube("mine entry stairs",new Vector3(0,.15f+i*.1f,-5+i*.6f),new Vector3(4,.2f,.6f),Mat("step stone",PixelArt.Stone),false);
            for(int z=0;z<37;z+=2)foreach(int side in new[]{-1,1})Cube("mine rail",new Vector3(side*2,.08f,z),new Vector3(.12f,.12f,2),Mat("rail iron",PixelArt.Slate),false);
        }
    }
}
