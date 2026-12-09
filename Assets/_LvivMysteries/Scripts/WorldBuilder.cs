using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries
{
    public enum ActionKind { Levko, Taras, DoorIn, DoorOut, Ledger, Carts, Reward, Fountain, CoffeeOre, Portrait, Orysia, Receipt, Roaster, Stairs, CafeExit, Overview, Chapter }


    public static partial class WorldBuilder
    {
        const float PavingUvPerMeter=.45f;
        static Transform root;
        static GeoWorld activeGeography;
        static readonly Dictionary<string,Material> mats = new();
        static Texture2D paving, brick;
        public static readonly Vector3 CoffeeDoor = new(86, 0, -10);

        static Material Mat(string key, Color color, Texture2D texture = null)
        {
            if (mats.TryGetValue(key,out var material) && material != null) return material;
            mats.Remove(key);
            // The serialized resource keeps URP/Lit in Android player builds.
            var template = Resources.Load<Material>("WorldLit");
            var shader = template != null ? template.shader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("WorldLit shader is missing from the build");
            material = new Material(shader) { name = key, color = color, enableInstancing = true };
            if (texture != null)
            {
                material.mainTexture = texture;
                if(texture.name.StartsWith("Original painted architecture")&&material.HasProperty("_SpecColor"))material.SetColor("_SpecColor",Color.black);
                material.SetTextureScale("_BaseMap", new Vector2(1,1));
            }
            mats.Add(key, material);
            return material;
        }

        static GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat, bool collision=true, Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name; g.transform.SetParent(parent??root); g.transform.position=pos; g.transform.localScale=scale;
            g.GetComponent<MeshRenderer>().sharedMaterial=mat;
            if(mat.mainTexture!=null&&(name=="plaster wall"||name=="stone masonry"||name=="painted rusticated ground storey"||name.StartsWith("OSM road")))
            {
                var filter=g.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var uv=mesh.uv;
                var normals=mesh.normals;
                for(int i=0;i<uv.Length;i++){
                    var n=normals[i];var tile=Mathf.Abs(n.y)>.9f?new Vector2(scale.x/3,scale.z/3):Mathf.Abs(n.x)>.9f?new Vector2(scale.z/3,scale.y/3):new Vector2(scale.x/3,scale.y/3);
                    uv[i]=Vector2.Scale(uv[i],tile);
                }mesh.uv=uv;filter.sharedMesh=mesh;
            }
            if(!collision){var c=g.GetComponent<Collider>();c.enabled=false;UnityEngine.Object.Destroy(c);}
            return g;
        }

        static WorldAction Action(string name, ActionKind kind, string prompt, Vector3 pos, float range=4)
        {
            var g=new GameObject(name); g.transform.SetParent(root); g.transform.position=pos;
            var a=g.AddComponent<WorldAction>(); a.kind=kind; a.prompt=prompt; a.range=range;a.stableId=name;
            return a;
        }

        static void StreetLight(Vector3 pos)
        {
            var iron=Mat("iron",PixelArt.Hex("38433f"));var glow=Mat("lamp",PixelArt.Light);
            Round("lamp stone foot",pos+Vector3.up*.15f,new Vector3(.65f,.15f,.65f),Mat("lamp footing",PixelArt.Stone));
            Cube("cast iron lamp post",pos+Vector3.up*1.65f,new Vector3(.15f,3.3f,.15f),iron);
            Round("lamp stem collar",pos+Vector3.up*.55f,new Vector3(.28f,.2f,.28f),iron);
            Cube("lantern amber panes",pos+Vector3.up*3.5f,new Vector3(.55f,.8f,.55f),glow,false);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Cube("lantern iron corner",pos+new Vector3(x*.28f,3.5f,z*.28f),new Vector3(.07f,.86f,.07f),iron,false);
            Cube("lantern base",pos+Vector3.up*3.06f,new Vector3(.65f,.13f,.65f),iron,false);
            Cube("lantern cap",pos+Vector3.up*3.94f,new Vector3(.75f,.16f,.75f),iron,false);
            Cube("lantern finial",pos+Vector3.up*4.13f,new Vector3(.2f,.3f,.2f),iron,false);
        }

        static void CreateRoad(GeoRoad road)
        {
            for(int i=0;i+3<road.points.Length;i+=2)
            {
                Vector3 a=new(road.points[i],.035f,road.points[i+1]);
                Vector3 b=new(road.points[i+2],.035f,road.points[i+3]);
                if((a-b).sqrMagnitude<.01f) continue;
                Vector3 mid=(a+b)*.5f, dir=b-a;
                var g=Cube("OSM road "+road.id,mid,new Vector3(road.width,.07f,dir.magnitude+.25f),
                    Mat(road.name=="проспект Свободи"?"Svobody cobbled carriageway":"paved street",road.name=="проспект Свободи"?new Color(.66f,.69f,.7f):Color.white,paving),false);
                g.transform.rotation=Quaternion.LookRotation(dir);
                // World-space paving coordinates keep every road segment at the same stone scale.
                var roadMesh=g.GetComponent<MeshFilter>().mesh;var roadVertices=roadMesh.vertices;var roadUV=new Vector2[roadVertices.Length];
                for(int vi=0;vi<roadUV.Length;vi++){var wp=g.transform.TransformPoint(roadVertices[vi]);roadUV[vi]=new Vector2(wp.x,wp.z)*PavingUvPerMeter;}roadMesh.uv=roadUV;
            }
        }

        static void CreateBuilding(GeoBuilding b, int index)
        {
            if(b.styleIndex>=0)index=b.styleIndex;
            int count=b.points.Length/2;
            if(count<3 || count>100 || b.id=="683613329" || b.id=="relation/3578153" || b.id=="459807007") return;
            if(b.id=="relation/8706513"){C2Korniakt(b);return;}
            if(b.id=="40793097"){C2Boim(b);return;}
            if(b.id=="41265856"){C2ArsenalExterior(b);return;}
            if(b.id=="987794107"){C2ArsenalRemnant(b);return;}
            if(b.id=="165709572"){C2ScientistsExterior(b);return;}
            if(b.id=="170023137"){C2PalaceExterior(b);return;}
            if(b.id=="160741190"){C2BookForumExterior(b);return;}
            var ps=new Vector2[count];
            for(int i=0;i<count;i++) ps[i]=new Vector2(b.points[i*2],b.points[i*2+1]);
            var colors=new[]{PixelArt.Hex("eee3c9"),PixelArt.Hex("e5b195"),PixelArt.Hex("d9bf87"),PixelArt.Hex("a6b8a0"),PixelArt.Hex("d8a296"),PixelArt.Hex("b7abc3")};
            var facade=b.id=="40887647"?Surface("coffee palace ivory",Color.white,0):Mat("facade plaster "+index%6,colors[index%6],PixelArt.SquarePlaster());
            if(b.id=="40887654")facade=Mat("Kornyakt palace pale masonry",Color.white,PixelArt.Painted(0));
            var roof=Mat("painted roof "+index%3,Color.white,PixelArt.Painted(index%3==0?3:4));
            var trim=Mat("stone trim",PixelArt.Hex("d8c7a5"));
            var window=Mat("window",PixelArt.Hex("4b6270"));
            var parent=new GameObject("OSM building "+b.id).transform;
            parent.SetParent(root);
            var authored=RynokArtCatalog.Find(b.id);
            float height=b.id=="40887647"||b.id=="40955733"?15:b.height;
            float area=0;for(int i=0;i<count;i++)area+=ps[i].x*ps[(i+1)%count].y-ps[(i+1)%count].x*ps[i].y;float outward=area>0?-1:1;
            for(int i=0;i<count;i++)
            {
                var section=new GameObject("Facade section").transform;section.SetParent(parent);section.gameObject.AddComponent<OcclusionPart>();
                if(b.id=="40955733"&&i==0){UnityEngine.Object.Destroy(section.gameObject);continue;}
                Vector2 a=ps[i], c=ps[(i+1)%count];
                Vector3 A=new(a.x,0,a.y), B=new(c.x,0,c.y), d=B-A;
                float len=d.magnitude;
                if(len<.25f) continue;
                Vector3 mid=(A+B)*.5f;
                var orientation=Quaternion.LookRotation(new Vector3(-d.z,0,d.x)*outward);
                var wall=PassageWall(A,B,height,facade,orientation,section,out bool passage);
                using var drawing=new FacadeGeometry(section);
                if(RynokArtCatalog.HasEdge(authored,i))
                {
                    wall.GetComponent<MeshRenderer>().sharedMaterial=RynokMat("plaster "+authored.plaster,authored.plaster,4);
                    RynokFacade(authored,mid,len,height,orientation,section,drawing,i==authored.frontEdge);
                    var preservedPlace=ChapterTwoMap.Frontage(b.id,i);
                    if(preservedPlace!=null)section.name=i==preservedPlace.edge?"Authored frontage "+preservedPlace.id:"Authored frontage continuation "+preservedPlace.id;
                    continue;
                }
                drawing.Box("cornice",mid+Vector3.up*(height-.3f),new Vector3(len,.3f,.35f),trim,orientation);
                if(b.id=="40887647"&&i==CoffeeFrontEdge(b))
                {
                    // One authored frontage on the real wall plane; do not layer generic shops behind it.
                    section.name="Coffee Mine authored frontage";
                    CoffeeFront(mid,len,wall.transform.rotation,section);
                    continue;
                }
                var place=ChapterTwoMap.Frontage(b.id,i);
                if(place!=null){if(i==place.edge)ChapterTwoFrontage(place,place.Wall,place.width,height,orientation,section);else section.name="Authored frontage continuation "+place.id;continue;}
                if(b.id=="40955749"||b.id=="41054237"||b.id=="179263767")continue;
                int family=index%6;
                bool marketFacing=(mid-new Vector3(237.905f,0,84.016f)).sqrMagnitude<1900&&Vector3.Dot(wall.transform.forward,new Vector3(237.905f,0,84.016f)-mid)>0;
                bool squareDetail=(mid.magnitude<115||marketFacing) && len>5;
                if(squareDetail)SquareFacade(mid,len,height,wall.transform.rotation,section,family,false,drawing);
                if(marketFacing&&len>7)drawing.Panel("market carved stone cartouche",mid+wall.transform.rotation*new Vector3(0,4.65f,.42f),wall.transform.rotation,new Vector2(1.1f,1.35f),PixelArt.StoneRelief(1));
                if(family==4)for(int band=0;band<4;band++)
                {drawing.Box("rusticated base course",mid+Vector3.up*(.4f+band*.55f)+wall.transform.forward*.15f,new Vector3(len,.15f,.2f),trim,orientation);}
                if(family==5)foreach(int side in new[]{-1,1})
                {drawing.Box("lavender facade pilaster",mid+wall.transform.right*side*(len*.5f-.3f)+Vector3.up*height*.5f+wall.transform.forward*.2f,new Vector3(.45f,height,.25f),trim,orientation);}
                if(len>5&&!passage)
                {
                    if(squareDetail)drawing.Panel("painted shop portal",mid+Vector3.up*1.6f+wall.transform.forward*.4f,wall.transform.rotation,new Vector2(2.3f,3.2f),PixelArt.Painted(5));
                    drawing.Box("shop doorway",mid+Vector3.up*1.2f+wall.transform.forward*.2f,new Vector3(1.4f,2.4f,.15f),Mat("shop timber",PixelArt.Ink),orientation);
                    if(family==2){drawing.Box("ochre shop awning",mid+Vector3.up*2.8f+wall.transform.forward*.9f,new Vector3(3,.18f,1.5f),Mat("shop awning",PixelArt.Brick),orientation);}
                }
                int windows=Mathf.Min(6,Mathf.FloorToInt(len/4f));
                int floors=Mathf.Min(3,Mathf.FloorToInt(height/3.3f));
                if(len>4 && windows>0)
                {
                    Vector3 outNormal=wall.transform.forward;
                    for(int f=passage?2:1;f<=floors;f++) for(int w=0;w<windows;w++)
                    {
                        float at=(w+.5f)/windows-.5f;
                        var p=mid+d*at+Vector3.up*(f*3.2f-.35f)+outNormal*.3f;
                        if(squareDetail)SquareWindow(p,wall.transform.rotation,section,family,false,drawing);
                        if(!squareDetail){
                        drawing.Box("window limestone surround",p-outNormal*.1f,new Vector3(1.35f,1.95f,.18f),trim,orientation);
                        drawing.Box("blue glass",p,new Vector3(1.04f,1.65f,.08f),window,orientation);
                        drawing.Box("window cross mullion",p+outNormal*.08f,new Vector3(.09f,1.65f,.08f),trim,orientation);
                        drawing.Box("window transom",p+outNormal*.08f+Vector3.up*.2f,new Vector3(1.04f,.09f,.08f),trim,orientation);
                        }
                        if(f==1&&w%3==0&&(mid.magnitude<120||marketFacing))FlowerBox(p-Vector3.up*.95f,wall.transform.rotation,section);
                        drawing.Box("stone sill",p-Vector3.up*.75f,new Vector3(1.1f,.13f,.23f),trim,orientation);
                        if(family==0){drawing.Box("classical window lintel",p+Vector3.up*.8f,new Vector3(1.25f,.2f,.2f),trim,orientation);}
                        if(family==3&&f==2){drawing.Box("sage balcony rail",p-Vector3.up*.55f+outNormal*.5f,new Vector3(1.2f,.2f,.18f),Mat("iron",PixelArt.Ink),orientation);}

                        if(index%6==1||index%6==3)foreach(int side in new[]{-1,1})
                        {drawing.Box("painted shutter",p+wall.transform.right*side*.65f,new Vector3(.32f,1.4f,.13f),Mat("shutter "+index%6,index%6==1?PixelArt.Green:PixelArt.Peach),orientation);}

                    }
                }
            }
            MergeAuthoredFrontage(parent,b.id);
            RoofMesh("hipped district roof",b.roofVertices,b.roofTriangles,height+.2f,roof,parent,b);
            foreach(var hole in b.holes ?? Array.Empty<GeoRing>()) RingWalls(hole.points,height,facade,parent,false);
            if(authored==null&&index%3==0){var center=Vector2.zero;foreach(var point in ps)center+=point;center/=count;var cp=Vector2.MoveTowards(ps[0],center,3);Cube("chimney shaft",new Vector3(cp.x,height+2,cp.y),new Vector3(.9f,3,1.1f),trim,false,parent);Cube("chimney cap",new Vector3(cp.x,height+3.6f,cp.y),new Vector3(1.3f,.3f,1.5f),Mat("chimney soot",PixelArt.Slate),false,parent);}
        }

        static List<int> Triangulate(Vector2[] p)
        {
            var result=new List<int>(); var remaining=new List<int>();
            float area=0; for(int i=0;i<p.Length;i++) {var a=p[i];var b=p[(i+1)%p.Length];area+=a.x*b.y-b.x*a.y;}
            if(area>0) for(int i=0;i<p.Length;i++) remaining.Add(i);
            else for(int i=p.Length-1;i>=0;i--) remaining.Add(i);
            int guard=0;
            while(remaining.Count>2 && guard++<p.Length*p.Length)
            {
                bool found=false;
                for(int i=0;i<remaining.Count;i++)
                {
                    int a=remaining[(i+remaining.Count-1)%remaining.Count],b=remaining[i],c=remaining[(i+1)%remaining.Count];
                    float cross=(p[b].x-p[a].x)*(p[c].y-p[a].y)-(p[b].y-p[a].y)*(p[c].x-p[a].x);
                    if(cross<=.0001f) continue;
                    bool inside=false;
                    for(int j=0;j<remaining.Count;j++)
                    {
                        int q=remaining[j]; if(q==a||q==b||q==c) continue;
                        float c1=Cross(p[a],p[b],p[q]),c2=Cross(p[b],p[c],p[q]),c3=Cross(p[c],p[a],p[q]);
                        if(c1>=0&&c2>=0&&c3>=0){inside=true;break;}
                    }
                    if(inside) continue;
                    result.Add(a);result.Add(b);result.Add(c);remaining.RemoveAt(i);found=true;break;
                }
                if(!found) break;
            }
            return result;
        }
        static float Cross(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);

        public static void Exterior(Transform parent)
        {
            root=parent; paving=PixelArt.Paving();
            var geo=ChapterTwoMap.Geography();activeGeography=geo;
            var plazaMat=Mat("cobblestone",Color.white,paving);
            plazaMat.mainTextureScale=Vector2.one;
            var ground=Cube("paved neighborhood",new Vector3(25,-.13f,-20),new Vector3(950,.25f,640),plazaMat);
            var pavingMesh=ground.GetComponent<MeshFilter>().mesh;var pavingVertices=pavingMesh.vertices;var pavingUV=new Vector2[pavingVertices.Length];
            for(int vi=0;vi<pavingUV.Length;vi++){var wp=ground.transform.TransformPoint(pavingVertices[vi]);pavingUV[vi]=new Vector2(wp.x,wp.z)*PavingUvPerMeter;}pavingMesh.uv=pavingUV;
            for(int i=0;i<geo.roads.Length;i++) CreateRoad(geo.roads[i]);
            ChapterTwoAreas(geo);C2StreetEdges(geo);
            for(int i=0;i<geo.buildings.Length;i++) CreateBuilding(geo.buildings[i],i);
            var hall=Resources.Load<GameObject>("RatushaLandmark");
            if(hall!=null) UnityEngine.Object.Instantiate(hall,root); else HallGeometry(root);
            int fountainIndex=0;
            foreach(var poi in geo.pois) if(poi.id.StartsWith("fountain.")) FountainDetail(poi,fountainIndex++);
            CoffeeStreetProps();
            DressSquare();
            ExteriorFinishing(geo);
            ChapterStreets(geo);
            ChocolateFront(geo);
            ChapterTwoStreets(geo);C2Boulevard(false);
            StreetLight(new Vector3(26,0,-25)); StreetLight(new Vector3(48,0,25));
            StreetLight(new Vector3(72,0,-4));
            Action("Pan Levko",ActionKind.Levko,"Поговорити з паном Левком",new Vector3(53,0,-26),5);
            Portal("town.coffee",ActionKind.DoorIn,"Увійти до кавової копальні",CoffeeDoor,"CoffeeCafe","cafe.entry",6);
            Action("town.overview",ActionKind.Overview,"Оглянути площу",new Vector3(58,0,-28),4);

            Cube("photographer easel",new Vector3(54,.7f,8),new Vector3(1.5f,1.4f,.2f),Mat("easel",PixelArt.Paper));
        }

        static int CoffeeFrontEdge(GeoBuilding building)
        {
            int edge=0;float best=float.PositiveInfinity;
            for(int i=0;i<building.points.Length/2;i++)
            {
                int next=(i+1)%(building.points.Length/2);
                var a=new Vector3(building.points[i*2],0,building.points[i*2+1]);
                var b=new Vector3(building.points[next*2],0,building.points[next*2+1]);
                var d=b-a;if(d.sqrMagnitude<.01f)continue;
                float distance=(a+d*Mathf.Clamp01(Vector3.Dot(CoffeeDoor-a,d)/d.sqrMagnitude)-CoffeeDoor).sqrMagnitude;
                if(distance<best){best=distance;edge=i;}
            }
            return edge;
        }

        static void CoffeeFront(Vector3 origin,float width,Quaternion q,Transform section)
        {
            var pale=Surface("palace sandstone",PixelArt.Cream,0);var trim=Mat("palace trim",PixelArt.Hex("e5d4ae"));var dark=Mat("coffee wood",PixelArt.Hex("543c39"));var gold=Mat("coffee brass",PixelArt.Gold);
            GameObject Detail(string name,Vector3 local,Vector3 size,Material material)
            {var g=Cube(name,origin+q*local,size,material,false,section);g.transform.rotation=q;return g;}
            for(int floor=1;floor<=3;floor++)
            {
                Detail("palace cornice",new Vector3(0,floor*4.5f,.35f),new Vector3(width,.28f,.65f),trim);
                // Ground-floor shop windows and the portal have their own layout below.
                if(floor==1)continue;
                for(int x=-6;x<=6;x+=3)
                {
                    float y=floor*4.2f-.4f;
                    Detail("palace window surround",new Vector3(x,y,.36f),new Vector3(1.7f,2.6f,.22f),trim);
                    Detail("palace window recess",new Vector3(x,y,.5f),new Vector3(1.3f,2.2f,.12f),dark);
                    PaintedPanel("palace painted window",origin+q*new Vector3(x,y,.59f),q,new Vector2(1.3f,2.2f),PixelArt.Painted(6),section);
                }
            }
            foreach(int side in new[]{-1,1})Detail("portal carved pier",new Vector3(side*2.1f,2,.65f),new Vector3(.85f,4,1),pale);
            Detail("inviting door shadow",new Vector3(0,2,.7f),new Vector3(3.4f,4,.2f),dark);
            Detail("door amber light",new Vector3(0,1.9f,.85f),new Vector3(2.6f,3.5f,.1f),Mat("lamp",PixelArt.Light));
            for(int i=0;i<9;i++){float a=i*Mathf.PI/8;var g=Detail("portal arch stone",new Vector3(Mathf.Cos(a)*2.1f,3.7f+Mathf.Sin(a)*1.6f,.8f),new Vector3(.8f,.6f,.8f),trim);g.transform.rotation=q*Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);}
            Detail("original coffee mining sign",new Vector3(0,6.15f,.6f),new Vector3(6.5f,1,.3f),dark);
            Detail("cup sign body",new Vector3(-.5f,6.15f,.82f),new Vector3(1.1f,.65f,.1f),gold);Detail("cup sign handle",new Vector3(.2f,6.25f,.82f),new Vector3(.4f,.35f,.1f),gold);
            var pick=Detail("mining pick sign",new Vector3(1.5f,6.15f,.82f),new Vector3(.17f,.75f,.1f),gold);pick.transform.rotation=q*Quaternion.Euler(0,0,-30);Detail("pick head",new Vector3(1.3f,6.45f,.82f),new Vector3(1,.15f,.1f),gold);
            foreach(int side in new[]{-1,1}){Detail("warm ground window",new Vector3(side*6,2,.75f),new Vector3(2.2f,2.5f,.1f),Mat("lamp",PixelArt.Light));Detail("window crossbar",new Vector3(side*6,2,.85f),new Vector3(.15f,2.5f,.1f),dark);}
        }

        static void CoffeeStreetProps()
        {
            var dark=Mat("coffee wood",PixelArt.Hex("543c39"));
            Cube("coffee bean cart",new Vector3(83,.7f,-14),new Vector3(2,1.2f,1.5f),dark);Cube("coffee sacks",new Vector3(83,1.5f,-14),new Vector3(1.5f,.6f,1.2f),Mat("sack",PixelArt.Hex("b79870")),false);
            StreetLight(new Vector3(86,0,-4));
        }

        public static void Mine(Transform parent)
        {
            root=parent; brick=PixelArt.Brickwork();
            var wall=Mat("mine brick",Color.white,brick); var floor=Mat("mine flagstone",Color.white,PixelArt.Paving());
            var timber=Mat("timber",PixelArt.Hex("59453a")); var brass=Mat("mine brass",PixelArt.Gold);
            Cube("mine floor",new Vector3(0,-.2f,17),new Vector3(25,.35f,48),floor);
            Cube("left vault wall",new Vector3(-12,3,17),new Vector3(1,6,48),wall);
            Cube("right vault wall",new Vector3(12,3,17),new Vector3(1,6,48),wall);
            Cube("rear vault wall",new Vector3(0,3,41),new Vector3(25,6,1),wall);
            Cube("entrance vault wall left",new Vector3(-8,3,-7),new Vector3(8,6,1),wall);
            Cube("entrance vault wall right",new Vector3(8,3,-7),new Vector3(8,6,1),wall);
            for(int z=0;z<=35;z+=7)
            {
                Cube("vault rib left",new Vector3(-11,5.2f,z),new Vector3(1,1.2f,1.2f),timber,false);
                Cube("vault rib right",new Vector3(11,5.2f,z),new Vector3(1,1.2f,1.2f),timber,false);
            }
            // Floor thresholds and side piers separate the entrance, cart room and niche.
            foreach(int z in new[]{12,30})
            {
                Cube("mine room threshold",new Vector3(0,.02f,z),new Vector3(23,.08f,.65f),brass,false);
                foreach(int side in new[]{-1,1})
                {
                    Cube("stone room pier",new Vector3(side*8.3f,1.3f,z),new Vector3(1.1f,2.6f,1.2f),wall,false);
                    Cube("pier brass capital",new Vector3(side*8.3f,2.75f,z),new Vector3(1.5f,.28f,1.5f),brass,false);
                }
            }
            Cube("sample shelf",new Vector3(8,1,33),new Vector3(4,2,1),timber);
            for(int i=0;i<3;i++) Cube("roasted coffee sample",new Vector3(6.8f+i*1.2f,2.2f,33),new Vector3(.8f,.4f,.75f),Mat("beans",PixelArt.Hex("664535")),false);
            Cube("helmet rack",new Vector3(-8,1,-2),new Vector3(4,2,.7f),timber);
            for(int i=0;i<3;i++) Cube("miner helmet",new Vector3(-9.2f+i*1.2f,2.3f,-2),new Vector3(.8f,.4f,.8f),brass,false);
            Cube("ledger desk",new Vector3(-7,.8f,8),new Vector3(3.5f,1.6f,2),timber);
            Cube("ledger",new Vector3(-7,1.66f,8),new Vector3(2,.12f,1.3f),Mat("ledger paper",PixelArt.Paper),false);
            for(int i=0;i<3;i++)
            {
                float x=-6+i*6;
                Cube("coffee cart "+i,new Vector3(x,.75f,22),new Vector3(2.6f,1.3f,2.1f),timber);
                Cube("cart beans "+i,new Vector3(x,1.5f,22),new Vector3(1.8f,.5f,1.5f),
                    Mat("beans",i==0?PixelArt.Green:i==1?PixelArt.Brick:PixelArt.Hex("664535")),false);
                Cube("brass plate "+i,new Vector3(x,.08f,30),new Vector3(3,.12f,3),brass,false);
            }
            MineDetails();
            Cube("secret niche",new Vector3(0,2,40.3f),new Vector3(4,3,.2f),Mat("door shadow",PixelArt.Ink),false);
            Cube("brass hatch",new Vector3(0,2,40.15f),new Vector3(4.2f,3.2f,.2f),brass,false);
            Portal("mine.exit",ActionKind.DoorOut,"Піднятися до кав’ярні",new Vector3(0,0,-4),"CoffeeCafe","cafe.stairs",4.5f);
            Action("Taras",ActionKind.Taras,"Поговорити з Тарасом",new Vector3(5,0,6),5);
            Action("Coffee ledger",ActionKind.Ledger,"Прочитати журнал",new Vector3(-7,0,8),5);
            Action("Coffee carts",ActionKind.Carts,"Розставити вагонетки",new Vector3(0,0,22),9);
            Action("Marta's note",ActionKind.Reward,"Взяти записку й ключ",new Vector3(0,0,37),5);
            Action("Coffee ore",ActionKind.CoffeeOre,"Оглянути кавову руду",new Vector3(8,0,17),5);
            Cube("coffee ore display",new Vector3(8,.7f,17),new Vector3(2,1.4f,2),Mat("beans",PixelArt.Hex("664535")));
            for(int i=0;i<5;i++)
            {
                var lamp=Cube("amber wall lantern",new Vector3(i%2==0?-11:11,3,2+i*8),new Vector3(.35f,.8f,.6f),Mat("lamp",PixelArt.Light),false);
                var light=lamp.AddComponent<Light>(); light.type=LightType.Point;light.color=new Color(1,.53f,.25f);light.intensity=.35f;light.range=7;
            }
        }
    }
}
