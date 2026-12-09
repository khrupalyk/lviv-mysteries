using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    // Small shared meshes, rather than one GameObject for every leaf, stone or carving.
    sealed class ArchitecturalMesh
    {
        sealed class Part {public readonly List<Vector3> v=new();public readonly List<Vector2> uv=new();public readonly List<int> t=new();}
        readonly Dictionary<Material,Part> parts=new();
        public void Quad(Material mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 repeat=default)
        {
            if(!parts.TryGetValue(mat,out var p))parts[mat]=p=new Part();int n=p.v.Count;
            p.v.AddRange(new[]{a,b,c,d});if(repeat==default)repeat=Vector2.one;
            p.uv.AddRange(new[]{Vector2.zero,new Vector2(repeat.x,0),repeat,new Vector2(0,repeat.y)});
            p.t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        public void Box(Material m,Vector3 c,Vector3 s,Quaternion rotation=default)
        {
            if(rotation==default)rotation=Quaternion.identity;
            Vector3 P(float x,float y,float z)=>c+rotation*Vector3.Scale(s,new Vector3(x,y,z))*.5f;
            Quad(m,P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1));Quad(m,P(1,-1,-1),P(-1,-1,-1),P(-1,1,-1),P(1,1,-1));
            Quad(m,P(1,-1,1),P(1,-1,-1),P(1,1,-1),P(1,1,1));Quad(m,P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1));
            Quad(m,P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1));Quad(m,P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1));
        }
        public void Rod(Material m,Vector3 a,Vector3 b,float width)=>Box(m,(a+b)*.5f,new Vector3(width,width,Vector3.Distance(a,b)),Quaternion.LookRotation(b-a));
        public void Crown(Material m,Vector3 p,Vector3 size,int seed)
        {
            // Three stepped rings produce leaf-cluster silhouettes; large colour masses survive 360p.
            Vector3 P(int i,float y,float r)=>p+Vector3.Scale(size,new Vector3(Mathf.Cos(i*Mathf.PI/4+seed*.71f)*r,y,Mathf.Sin(i*Mathf.PI/4+seed*.71f)*r));
            for(int i=0;i<8;i++){
                Quad(m,P(i,-.28f,.48f),P(i,.12f,.53f),P(i+1,.12f,.53f),P(i+1,-.28f,.48f));
                Quad(m,P(i,.12f,.53f),P(i,.4f,.26f),P(i+1,.4f,.26f),P(i+1,.12f,.53f));
                Quad(m,P(i,.4f,.26f),p+Vector3.up*size.y*.5f,p+Vector3.up*size.y*.5f,P(i+1,.4f,.26f));
            }
        }
        public Transform Build(string name,Transform parent)
        {
            var group=new GameObject(name).transform;group.SetParent(parent,false);
            foreach(var entry in parts){var p=entry.Value;var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(p.v);mesh.SetUVs(0,p.uv);mesh.SetTriangles(p.t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var g=new GameObject(entry.Key.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(group,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=entry.Key;}
            return group;
        }
    }
    public static partial class PixelArt
    {
        static Texture2D limestone,walnut,leaf,operaGlass;
        public static Texture2D CarvedLimestone()
        {
            if(limestone)return limestone;int n=64;var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int band=y/16,stone=(x+(band%2)*16)/32;int shade=(band*7+stone*3)%4;p[y*n+x]=Hex(new[]{"cfba96","d8c6a6","e2d2b4","d5c1a0"}[shade]);if(y%16==0)p[y*n+x]=Hex("ac9a83");if(y%16==1)p[y*n+x]=Hex("ece0c4");if((x+band*16)%32==0)p[y*n+x]=Hex("b3a088");}
            limestone=Texture(n,n,p);limestone.name="Original clustered carved limestone";return limestone;
        }
        public static Texture2D CarvedWalnut()
        {
            if(walnut)return walnut;int n=64;var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int edge=Mathf.Min(x,63-x,y,63-y);bool grain=(x/3+y/17)%7==0;p[y*n+x]=Hex(edge<2?"302a2a":edge<4?"a97e4e":edge<7?"67452f":edge<9?"372b27":grain?"735137":"64452f");}
            walnut=Texture(n,n,p);walnut.name="Original carved walnut inlay";return walnut;
        }
        public static Texture2D ClusteredLeaves()
        {
            if(leaf)return leaf;int n=32;var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int bx=(x+(y/5%2)*3)/5,by=y/5;int h=(bx*17+by*31+bx*by*3)%11;int k=(x%5+y%5<3)?1:0;p[y*n+x]=Hex(h<3?(k==1?"e1d373":"acb655"):h<7?(k==1?"8d9f4e":"667c41"):(k==1?"526c40":"3e583b"));}
            leaf=Texture(n,n,p);leaf.name="Original clustered linden leaves";return leaf;
        }
        static readonly Sprite[] treeCanopies=new Sprite[4];
        public static Sprite PaintedCanopy(int variant)
        {
            int tile=((variant%4)+4)%4;if(treeCanopies[tile])return treeCanopies[tile];var source=Resources.Load<Texture2D>("ChapterTwo/foliage-atlas");var raw=source.GetPixels32();const int n=96;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){var region=tile==0?new Rect(0,.5f,.59f,.5f):tile==1?new Rect(.60f,.5f,.40f,.5f):tile==2?new Rect(0,0,.53f,.5f):new Rect(.54f,0,.46f,.5f);int sx=Mathf.Min(source.width-1,(int)((region.x+(x+.5f)/n*region.width)*source.width)),sy=Mathf.Min(source.height-1,(int)((region.y+(y+.5f)/n*region.height)*source.height));var c=raw[sy*source.width+sx];c.a=(byte)(c.a<110?0:255);c.r=(byte)(c.r/8*8);c.g=(byte)(c.g/8*8);c.b=(byte)(c.b/8*8);pixels[y*n+x]=c;}
            var t=Texture(n,n,pixels);t.wrapMode=TextureWrapMode.Clamp;t.name="Original painted linden crown "+tile;return treeCanopies[tile]=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),16);
        }
        static Texture2D cafeTiles;
        public static Texture2D QuietCafeTiles()
        {
            if(cafeTiles)return cafeTiles;int n=64;var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int tx=x/16,ty=y/16,lx=x%16,ly=y%16;bool joint=lx<2||ly<2;p[y*n+x]=Hex(joint?"756952":lx==2||ly==15?"ceb38a":(tx+ty)%3==0?"b39c79":"aa9270");if(tx==1&&ty==1&&((lx>5&&lx<10&&ly>5&&ly<10)||lx==4&&ly==8||ly==4&&lx==8))p[y*n+x]=Hex("756d60");}
            cafeTiles=Texture(n,n,p);cafeTiles.name="Original quiet encaustic cafe tiles";return cafeTiles;
        }
        public static Texture2D OperaIlluminatedGlass()
        {
            if(operaGlass)return operaGlass;int w=48,h=96;var p=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int frame=Mathf.Min(x,w-1-x);bool lead=x%12<2||y%24<2;
                p[y*w+x]=Hex(frame<3?"3b3034":frame<5?"ae864f":lead?"675040":y>66?"9a795a":(x/12+y/24)%3==0?"ecd498":"c49a60");
                if(x>8&&x<39&&y>12&&y<58){p[y*w+x]=Hex(x<11||x>35?"b49256":"743b42");if((x==23||x==24)&&y>22&&y<48)p[y*w+x]=Hex("d7ba78");if(y==25&&x>16&&x<32)p[y*w+x]=Hex("d7ba78");}
            }
            operaGlass=Texture(w,h,p);operaGlass.wrapMode=TextureWrapMode.Clamp;operaGlass.name="Original theatre lyre banner and amber glazing";return operaGlass;
        }
    }
    public static partial class WorldBuilder
    {
        static void C2StreetEdges(GeoWorld geo)
        {
            var mesh=new ArchitecturalMesh();var drain=Mat("street gutter shadow",PixelArt.Hex("777574"));var edge=Mat("pale curb setts",PixelArt.Hex("c8b99b"),PixelArt.CarvedLimestone());
            foreach(var road in geo.roads){if(road.width<4)continue;for(int i=0;i<road.points.Length-2;i+=2){var a=new Vector3(road.points[i],.105f,road.points[i+1]);var b=new Vector3(road.points[i+2],.105f,road.points[i+3]);var d=(b-a).normalized;if(Vector3.Distance(a,b)<3)continue;a+=d*.8f;b-=d*.8f;if(geo.areas!=null&&Array.Exists(geo.areas,area=>C2Inside((a.x+b.x)/2,(a.z+b.z)/2,area.points)))continue;
                if(Vector3.Distance((a+b)/2,new Vector3(237.905f,0,84.016f))<26)continue;
                var side=Vector3.Cross(Vector3.up,d);
                foreach(int sign in new[]{-1,1}){var l=a+side*(road.width*.5f-.24f)*sign;var r=b+side*(road.width*.5f-.24f)*sign;var v=side*.14f;mesh.Quad(drain,l-v,r-v,r+v,l+v,new Vector2(Vector3.Distance(a,b),1));l+=side*.2f*sign;r+=side*.2f*sign;v=side*.1f;mesh.Quad(edge,l-v,r-v,r+v,l+v,new Vector2(Vector3.Distance(a,b)*2,1));}
            }}mesh.Build("Authored street drainage and curb ribbons",root);
        }
        static void C2Tree(Vector3 p,int seed,float scale=1,bool dusk=false,bool grass=false)
        {
            C2Group("Authored linden tree "+seed,p,()=>{
                var m=new ArchitecturalMesh();var bark=Mat("linden bark",PixelArt.Hex("705339"),PixelArt.CarvedWalnut());var dark=Mat("branch shadow",PixelArt.Hex("463d32"));
                m.Rod(bark,Vector3.zero,new Vector3(.15f,5,0),.48f);m.Rod(dark,new Vector3(.1f,.3f,-.18f),new Vector3(.25f,4.8f,-.1f),.13f);
                for(int i=0;i<13;i++){float a=i*2.39996f+seed*.37f,r=i<9?1.7f:.65f;var c=new Vector3(Mathf.Cos(a)*r,4.9f+(i%4)*.62f,Mathf.Sin(a)*r);m.Rod(bark,new Vector3(.1f,2.6f,0),c,.14f);}
                if(!grass){m.Box(C2Stone,new Vector3(0,.17f,0),new Vector3(1.9f,.34f,1.9f));m.Box(Mat("tree bed earth",PixelArt.Hex("625d40")),new Vector3(0,.36f,0),new Vector3(1.55f,.08f,1.55f));
                for(int i=-3;i<=3;i++){m.Box(C2Dark,new Vector3(i*.23f,.41f,0),new Vector3(.07f,.06f,1.55f));m.Box(C2Dark,new Vector3(0,.41f,i*.23f),new Vector3(1.55f,.06f,.07f));}
                }
                var canopy=new GameObject("Painted linden canopy",typeof(SpriteRenderer));canopy.transform.SetParent(root,false);canopy.transform.localPosition=new Vector3(0,6,0);canopy.transform.localScale=Vector3.one*1.05f;var sprite=canopy.GetComponent<SpriteRenderer>();sprite.sprite=PixelArt.PaintedCanopy(seed);if(dusk)sprite.color=new Color(.76f,.78f,.93f);canopy.AddComponent<ChapterBillboard>();
                m.Build("Batched branches and tree grates",root);C2ContactShadow(new Vector3(1,0,-.5f),new Vector2(7,6));
                var fade=root.gameObject.AddComponent<OcclusionPart>();var crownTrigger=root.gameObject.AddComponent<SphereCollider>();crownTrigger.center=new Vector3(0,5.5f,0);crownTrigger.radius=3.1f;crownTrigger.isTrigger=true;
                var collider=new GameObject("tree trunk collision");collider.transform.SetParent(root,false);collider.AddComponent<BoxCollider>().center=new Vector3(0,2,0);collider.GetComponent<BoxCollider>().size=new Vector3(.75f,4,.75f);
            }).localScale=Vector3.one*scale;
        }
        static void C2StallFinishing(int variant)
        {
            var m=new ArchitecturalMesh();var paper=Mat("market original cream paper",PixelArt.Paper);var gilt=Mat("book gilt tooling",PixelArt.Hex("d9b66f"));
            var cloth=Mat("market linen cloth",PixelArt.Hex(variant%2==0?"dbccaa":"879489"));
            m.Box(cloth,new Vector3(0,1.15f,-.12f),new Vector3(3.2f,.035f,1.26f));
            for(int i=0;i<5;i++){float x=-1.15f+i*.53f;var cover=Mat("market cover colour "+i,PixelArt.Hex(new[]{"843d40","3d625d","b18a46","46536d","734b63"}[i]));
                m.Box(cover,new Vector3(x,1.24f,-.43f),new Vector3(.43f,.12f,.52f));m.Box(gilt,new Vector3(x,1.305f,-.43f),new Vector3(.28f,.012f,.34f));m.Box(cover,new Vector3(x,1.315f,-.43f),new Vector3(.24f,.012f,.30f));m.Box(gilt,new Vector3(x,1.33f,-.43f),new Vector3(.08f,.012f,.12f));}
            for(int i=0;i<3;i++){float x=-1.1f+i*1.1f;m.Box(paper,new Vector3(x,1.22f,-.73f),new Vector3(.26f,.04f,.18f));m.Box(C2Dark,new Vector3(x,1.245f,-.73f),new Vector3(.12f,.015f,.025f));}
            foreach(int side in new[]{-1,1}){m.Box(C2Wood,new Vector3(side*1.25f,.45f,.7f),new Vector3(.8f,.8f,.65f));for(int k=0;k<3;k++)m.Box(C2Dark,new Vector3(side*1.25f,.25f+k*.2f,.365f),new Vector3(.72f,.04f,.035f));}
            if(variant%3==0)for(int i=0;i<8;i++)m.Box(cloth,new Vector3(-1.4f+i*.4f,3.04f,-1.03f),new Vector3(.38f,.28f,.055f));
            if(variant%4==0){m.Box(C2Dark,new Vector3(-.4f,1.38f,.35f),new Vector3(.65f,.45f,.55f));m.Rod(C2Brass,new Vector3(-.4f,1.6f,.35f),new Vector3(-.6f,2.05f,.25f),.12f);m.Crown(C2Brass,new Vector3(-.75f,2.04f,.16f),new Vector3(.85f,.65f,.8f),variant);}
            m.Build("Market bindings tooling linen crates and price cards",root);
        }
        static void C2RoomFinishing(float width,float depth,bool cafe)
        {
            var m=new ArchitecturalMesh();var plaster=Mat("room recessed lime plaster",PixelArt.Hex("c9b997"));var glow=Mat("authored amber lamp glass",PixelArt.Hex("f3cf84"));
            if(cafe)for(int i=0;i<2;i++){float x=-width*.37f+i*2.8f;
                m.Box(C2Wood,new Vector3(x,4.15f,depth/2-.46f),new Vector3(2.4f,1.6f,.18f));
                for(int row=0;row<2;row++){float y=3.55f+row*.65f;m.Box(C2Wood,new Vector3(x,y,depth/2-.66f),new Vector3(2.25f,.13f,.63f));for(int cup=0;cup<5;cup++){m.Box(Mat("ivory coffee cups",PixelArt.Hex("e8dac0")),new Vector3(x-.8f+cup*.4f,y+.17f,depth/2-.77f),new Vector3(.23f,.25f,.23f));m.Box(C2Dark,new Vector3(x-.8f+cup*.4f,y+.3f,depth/2-.77f),new Vector3(.17f,.025f,.17f));}}
            }
            foreach(int side in new[]{-1,1})m.Box(C2Wood,new Vector3(side*(width/2-.45f),2.7f,depth/2-.3f),new Vector3(.22f,4.7f,.24f));
            for(int i=0;i<4;i++){float x=-width*.42f+i*width*.28f;
                m.Box(C2Wood,new Vector3(x,4.9f,depth/2-.55f),new Vector3(.24f,.22f,1.2f));m.Rod(C2Dark,new Vector3(x,4.9f,depth/2-1),new Vector3(x,3.8f,depth/2-1),.055f);
                m.Box(glow,new Vector3(x,3.57f,depth/2-1),new Vector3(.4f,.6f,.4f));foreach(int side in new[]{-1,1})m.Box(C2Dark,new Vector3(x+side*.23f,3.57f,depth/2-1),new Vector3(.06f,.7f,.5f));m.Box(C2Dark,new Vector3(x,3.95f,depth/2-1),new Vector3(.63f,.16f,.63f));
            }
            // Shallow coffer brackets and beam ends remain above the player camera sightline.
            for(int i=0;i<8;i++)m.Box(C2Wood,new Vector3(-width/2+.8f+i*(width-1.6f)/7,5.15f,depth/2-.4f),new Vector3(.2f,.45f,.7f));
            m.Build("Room joinery shelving lanterns and carved pilasters",root);
        }
        static void C2TableFinishing(Vector3 p)
        {
            C2Group("Cafe table serving detail",p+Vector3.up*.15f,()=>{var m=new ArchitecturalMesh();var paper=Mat("linen table napkin",PixelArt.Hex("d6c8a9"));
                m.Box(paper,new Vector3(0,1.04f,0),new Vector3(.7f,.015f,.72f));m.Box(C2Dark,new Vector3(-.23f,1.07f,-.14f),new Vector3(.35f,.09f,.46f));m.Box(C2Brass,new Vector3(-.23f,1.125f,-.14f),new Vector3(.22f,.015f,.3f));
                m.Box(C2Brass,new Vector3(.32f,1.12f,.2f),new Vector3(.14f,.18f,.14f));m.Box(Mat("candle wax",PixelArt.Paper),new Vector3(.32f,1.31f,.2f),new Vector3(.09f,.29f,.09f));m.Box(Mat("candle flame",PixelArt.Light),new Vector3(.32f,1.5f,.2f),new Vector3(.07f,.12f,.07f));m.Build("Menu napkin and candle",root);
            });
        }
        static void C2ArchedGlazing(Vector3 p,float radius,float spring,float bottom)
        {
            var vertices=new List<Vector3>{p+new Vector3(-radius,bottom,0),p+new Vector3(radius,bottom,0)};
            for(int i=0;i<=16;i++){float a=i*Mathf.PI/16;vertices.Add(p+new Vector3(Mathf.Cos(a)*radius,spring+Mathf.Sin(a)*radius,0));}
            var uv=new List<Vector2>();foreach(var v in vertices)uv.Add(new Vector2((v.x-p.x+radius)/(radius*2),(v.y-p.y-bottom)/(spring+radius-bottom)));
            var triangles=new List<int>();for(int i=1;i<vertices.Count-1;i++)triangles.AddRange(new[]{0,i,i+1});
            var mesh=new Mesh{name="Opera complete arched glazing"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            var g=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=Mat("Opera original amber arched glazing",Color.white,PixelArt.OperaIlluminatedGlass());
        }
        static void C2OperaFloodlights()
        {
            foreach(float x in new[]{-10f,0,10f}){var g=new GameObject("Stationary amber facade uplight");g.transform.SetParent(root,false);g.transform.localPosition=new Vector3(x,4.5f,5.5f);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.72f,.4f);l.intensity=9;l.range=23;l.shadows=LightShadows.None;}
        }
        static void C2OperaLantern()
        {
            var light=Mat("Opera lantern amber illumination",PixelArt.Hex("f3d9a0"));light.EnableKeyword("_EMISSION");light.SetColor("_EmissionColor",new Color(.55f,.31f,.11f));
            var copper=Mat("Opera cupola copper",PixelArt.Hex("536e69"));
            Profile("Opera open lantern drum",new Vector3(0,37.2f,-38),new[]{new Vector2(2.1f,0),new Vector2(2.1f,.35f),new Vector2(1.65f,.55f)},C2Stone,root,12);
            Profile("Opera lantern lit core",new Vector3(0,37.7f,-38),new[]{new Vector2(1.5f,0),new Vector2(1.5f,3)},light,root,12);
            var m=new ArchitecturalMesh();for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var p=new Vector3(Mathf.Cos(a)*1.7f,39.15f,-38+Mathf.Sin(a)*1.7f);m.Box(copper,p,new Vector3(.24f,3.3f,.24f));}
            m.Build("Opera lantern eight piers",root);
            Profile("Opera lantern copper crown",new Vector3(0,40.7f,-38),new[]{new Vector2(2.1f,0),new Vector2(2.2f,.35f),new Vector2(1.7f,1.15f),new Vector2(.8f,2.1f),new Vector2(.15f,2.5f)},copper,root,12);
            Cube("Opera lantern finial",new Vector3(0,43.8f,-38),new Vector3(.17f,1.3f,.17f),C2Brass,false);
        }
        static void C2PrinterDetails()
        {
            var m=new ArchitecturalMesh();var patina=Mat("printer bronze illuminated edges",PixelArt.Hex("9d9b77"));var bronze=Mat("printer recessed bronze",PixelArt.Hex("535b4a"));
            m.Box(bronze,new Vector3(0,5.21f,-.43f),new Vector3(.18f,.17f,.13f));m.Box(patina,new Vector3(0,5.11f,-.53f),new Vector3(.12f,.23f,.16f));
            foreach(int side in new[]{-1,1}){m.Box(bronze,new Vector3(side*.19f,5.31f,-.43f),new Vector3(.18f,.055f,.06f));m.Box(bronze,new Vector3(side*.36f,1.96f,-.66f),new Vector3(.4f,.3f,.7f));}
            for(int i=0;i<5;i++){m.Box(bronze,new Vector3(0,3.18f+i*.24f,-.6f),new Vector3(.1f,.1f,.08f));m.Rod(patina,new Vector3((i-2)*.13f,2.2f,-.68f),new Vector3((i-2)*.12f,3.35f,-.58f),.075f);}
            m.Box(bronze,new Vector3(0,1.05f,-1.43f),new Vector3(1.8f,.75f,.06f));m.Box(patina,new Vector3(0,1.05f,-1.49f),new Vector3(.95f,.08f,.04f));
            for(int i=0;i<4;i++)m.Box(patina,new Vector3(-1.48f+i*.1f,3.58f,-.4f),new Vector3(.065f,.08f,.34f));
            for(int i=0;i<5;i++)m.Rod(bronze,new Vector3(.46f,4.13f-i*.06f,-.72f+i*.1f),new Vector3(1.18f,4.27f-i*.06f,-.72f+i*.1f),.025f);
            m.Build("Printer face fingers robe folds and engraved folio",root);
        }
        static void C2OperaRelief()
        {
            var m=new ArchitecturalMesh();var shadow=Mat("Opera recess umber",PixelArt.Hex("87745f"));var light=Mat("Opera carved highlights",PixelArt.Hex("e9d3ae"));var bronze=Mat("Opera aged gilding",PixelArt.Hex("ae9161"));
            for(int i=0;i<6;i++){float x=-15.8f+i*6.3f;
                m.Box(shadow,new Vector3(x+.35f,13.5f,.8f),new Vector3(1.7f,13.7f,.16f));
                for(int flute=0;flute<7;flute++){float angle=flute*Mathf.PI/6;m.Rod(shadow,new Vector3(x+Mathf.Cos(angle)*.64f,7.6f,2.3f+Mathf.Sin(angle)*.64f),new Vector3(x+Mathf.Cos(angle)*.55f,20.25f,2.3f+Mathf.Sin(angle)*.55f),.07f);}
                for(int leaf=0;leaf<5;leaf++){float a=leaf*Mathf.PI/2.5f;m.Box(light,new Vector3(x+Mathf.Cos(a)*.66f,20.5f,2.3f+Mathf.Sin(a)*.66f),new Vector3(.4f,.7f,.24f),Quaternion.Euler(0,-a*Mathf.Rad2Deg,leaf%2*12));}
                m.Box(light,new Vector3(x,21.05f,2.3f),new Vector3(1.65f,.33f,1.5f));
            }
            foreach(float y in new[]{1.4f,2.5f,3.6f,4.7f,5.8f})for(int col=-15;col<=15;col+=3){if(Mathf.Abs(col)<14&&Mathf.Abs(col%6)<2)continue;m.Box(shadow,new Vector3(col,y,.84f),new Vector3(2.6f,.07f,.055f));}
            foreach(float y in new[]{17.6f,18.15f,20.9f,21.3f,23.7f}){m.Box(shadow,new Vector3(0,y-.15f,.78f),new Vector3(38,.16f,.16f));m.Box(light,new Vector3(0,y,.9f),new Vector3(38,.22f,.5f));}
            for(int i=-4;i<=4;i++){float x=i*4;
                m.Box(shadow,new Vector3(x,19.4f,.72f),new Vector3(3.4f,1.85f,.18f));m.Box(light,new Vector3(x,19.4f,.88f),new Vector3(3.1f,1.6f,.15f));
                for(int petal=0;petal<8;petal++){float a=petal*Mathf.PI/4;m.Box(bronze,new Vector3(x+Mathf.Cos(a)*.48f,19.4f+Mathf.Sin(a)*.48f,1.04f),new Vector3(.4f,.2f,.12f),Quaternion.Euler(0,0,a*Mathf.Rad2Deg));}
                m.Box(light,new Vector3(x,19.4f,1.14f),new Vector3(.32f,.32f,.2f));
            }
            foreach(int side in new[]{-1,1}){float x=side*12.6f;
                m.Box(shadow,new Vector3(x,10.7f,.5f),new Vector3(3.5f,6.1f,.3f));m.Box(light,new Vector3(x,8.15f,.95f),new Vector3(3.6f,.5f,1.4f));
                m.Crown(light,new Vector3(x,11.85f,.95f),new Vector3(.66f,.85f,.66f),0);m.Box(light,new Vector3(x,10.4f,.91f),new Vector3(.75f,2.2f,.65f));m.Rod(light,new Vector3(x-.4f,11.05f,.9f),new Vector3(x-.85f,10.1f,1.2f),.25f);m.Rod(light,new Vector3(x+.4f,11.05f,.9f),new Vector3(x+.8f,11.6f,1.05f),.25f);
            }
            // Relief figures and flowing drapery, explicitly original sculptural approximations.
            for(int i=-3;i<=3;i++){float x=i*3.5f,y=25.2f+(3-Mathf.Abs(i))*.35f;
                m.Crown(light,new Vector3(x,y+1.1f,1.15f),new Vector3(.55f,.65f,.4f),i);m.Box(light,new Vector3(x,y,1.05f),new Vector3(.6f,1.5f,.4f),Quaternion.Euler(0,0,i*7));m.Rod(light,new Vector3(x-.25f,y+.4f,1),new Vector3(x-1,y-.1f,1),.2f);m.Rod(light,new Vector3(x+.25f,y+.4f,1),new Vector3(x+1,y+.7f,1),.2f);
            }
            m.Build("Opera flutes Corinthian capitals rosettes niches and relief",root);
            foreach(int side in new[]{-1,1})for(int step=0;step<3;step++)Cube("Opera entrance stone steps",new Vector3(side*7,.12f+step*.15f,2.5f-step*.45f),new Vector3(14,.22f,1.8f),C2Stone,false);
        }
    }
}
