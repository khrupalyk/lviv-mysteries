using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] circusSurfaces=new Texture2D[4];
        public static Texture2D CircusSurface(int tile)
        {
            if(circusSurfaces[tile])return circusSurfaces[tile];
            var source=Resources.Load<Texture2D>("Circus/materials-master");var raw=source.GetPixels32();const int n=128;int cell=source.width/2,ox=tile%2*cell,oy=(1-tile/2)*cell;
            var pixels=new Color32[n*n];var mean=tile==0?Hex("e2d4b9"):tile==1?Hex("687781"):tile==2?Hex("baac95"):Hex("6b8260");
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                var c=Color.black;for(int v=0;v<3;v++)for(int u=0;u<3;u++)c+=(Color)raw[Mathf.Min(source.height-1,oy+y*cell/n+v)*source.width+Mathf.Min(source.width-1,ox+x*cell/n+u)];
                c=Color.Lerp(mean,c/9,tile==3?.28f:tile==2?.42f:.68f);c.r=Mathf.Round(c.r*47)/47;c.g=Mathf.Round(c.g*47)/47;c.b=Mathf.Round(c.b*47)/47;c.a=1;pixels[y*n+x]=c;
            }
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Circus original painted surface "+tile,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat,anisoLevel=0};texture.SetPixels32(pixels);texture.Apply(true,false);return circusSurfaces[tile]=texture;
        }
    }
    public static partial class WorldBuilder
    {
        static Material CircusMat(string name,string color,int tile=-1)
        {
            string key="Circus091/"+color+"/"+tile;if(mats.TryGetValue(key,out var m)&&m)return m;
            m=new Material(Resources.Load<Shader>("RynokArt/Architecture")){name="Circus painted "+name,color=PixelArt.Hex(color),enableInstancing=true};
            if(tile>=0)m.mainTexture=PixelArt.CircusSurface(tile);m.SetFloat("_RynokVertexColors",1);mats[key]=m;return m;
        }
        static GameObject CircusBox(string name,Vector3 at,Vector3 size,Material material,bool collision=false,float texelSize=4)
        {
            var g=Cube(name,at,size,material,collision);var f=g.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name=name;var uv=mesh.uv;var normals=mesh.normals;var colors=new Color[uv.Length];
            for(int i=0;i<uv.Length;i++)
            {
                var normal=normals[i];uv[i]=Vector2.Scale(uv[i],Mathf.Abs(normal.y)>.9f?new Vector2(size.x,size.z)/texelSize:Mathf.Abs(normal.x)>.9f?new Vector2(size.z,size.y)/texelSize:new Vector2(size.x,size.y)/texelSize);
                float a=normal.y<-.1f?.70f:normal.y>.5f?1:.90f;colors[i]=new Color(a,a,a,1);
            }
            mesh.uv=uv;mesh.colors=colors;f.sharedMesh=mesh;return g;
        }
        static Transform CircusSection(string name,Vector3 at,Action build,OcclusionSurface surface=OcclusionSurface.Wall,float yaw=0)
        {
            var t=C2Group(name,at,build,yaw);t.gameObject.AddComponent<OcclusionPart>();t.gameObject.AddComponent<OcclusionSemantic>().surface=surface;return t;
        }
        static void CircusGroundShadow(Transform owner)
        {
            var vertices=new List<Vector3>();var indices=new List<int>();var direction=Quaternion.Euler(45,-35,0)*Vector3.forward;
            foreach(var filter in owner.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.sharedMesh||filter.name.Contains("shadow")||!filter.GetComponent<Renderer>().enabled)continue;
                // Structural silhouettes supply static shadows; tiny ornaments do not need duplicate triangles.
                if(!(filter.name.Contains("wall")||filter.name.Contains("roof")||filter.name.Contains("canopy")||filter.name.Contains("dome")))continue;
                int at=vertices.Count;foreach(var p in filter.sharedMesh.vertices){var v=root.InverseTransformPoint(filter.transform.TransformPoint(p));v+=direction*((.105f-v.y)/direction.y);v.y=.105f;vertices.Add(v);}foreach(int index in filter.sharedMesh.triangles)indices.Add(at+index);
            }
            if(vertices.Count==0)return;var mesh=new Mesh{name="Circus authored static silhouette shade",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            var g=new GameObject("Circus ground shadow",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;
            const string key="Circus nonoverlapping static shadow";if(!mats.TryGetValue(key,out var material)||!material)mats[key]=material=new Material(Resources.Load<Shader>("RynokArt/StaticShadow")){name=key};g.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
        static Transform CircusHall()
        {
            var d=CircusAreaDefinition.Current;float radius=d.hall[2];var stone=CircusMat("ivory panels","ffffff",0);var dark=CircusMat("window recess","37464e");var glass=CircusMat("blue reflected glazing","78959e");var trim=CircusMat("pale concrete edges","e8ddc6");
            var building=C2Group("Circus authored glazed drum and shallow dome",new Vector3(d.hall[0],0,d.hall[1]),()=>
            {
                // A decorative arena remains when foreground geometry fades. It is not an enterable interior.
                var inside=C2Group("Circus fictional cutaway arena",Vector3.zero,()=>
                {
                    Profile("circus interior floor",Vector3.up*.16f,new[]{new Vector2(radius-.15f,0),new Vector2(0,0)},CircusMat("arena floor","654e45",2),root,48);
                    Profile("circus original sand ring",Vector3.up*.18f,new[]{new Vector2(6.4f,0),new Vector2(0,0)},CircusMat("arena sand","c6a878",2),root,48);
                    for(int tier=0;tier<4;tier++)
                    {
                        float inner=10+tier*1.7f,height=.35f+tier*.48f;
                        Profile("circus decorative seating tier",Vector3.zero,new[]{new Vector2(inner+1.5f,0),new Vector2(inner+1.5f,height),new Vector2(inner,height),new Vector2(inner,0)},CircusMat("arena seats",tier%2==0?"985c52":"79534e"),root,48);
                    }
                    foreach(int side in new[]{-1,1})CircusBox("circus radial aisle floor",new Vector3(side*11.6f,.2f,0),new Vector3(10.4f,.12f,1.4f),CircusMat("arena aisle","a38a6c",0));
                });inside.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
                var collision=Profile("circus hall solid collision",Vector3.zero,new[]{new Vector2(0,0),new Vector2(radius,0),new Vector2(radius,8.8f),new Vector2(0,8.8f)},stone,root,32);collision.GetComponent<Renderer>().enabled=false;collision.AddComponent<MeshCollider>().sharedMesh=collision.GetComponent<MeshFilter>().sharedMesh;
                for(int bay=0;bay<32;bay++)
                {
                    int n=bay;float angle=bay*360f/32;var radial=Quaternion.Euler(0,angle,0);float span=2*radius*Mathf.Tan(Mathf.PI/32);
                    CircusSection("Circus glazing bay "+bay,radial*new Vector3(0,0,-radius),()=>
                    {
                        CircusBox("circus stone base wall",new Vector3(0,.65f,0),new Vector3(span,1.3f,.42f),stone,true,4);
                        CircusBox("circus deep glazing wall",new Vector3(0,4.7f,.10f),new Vector3(span-.12f,6.9f,.22f),dark);
                        for(int y=0;y<3;y++)for(int x=-1;x<=1;x++)CircusBox("circus inset glazed pane",new Vector3(x*span*.30f,2.3f+y*2.05f,-.06f),new Vector3(span*.27f,1.75f,.10f),y==2&&n%3==0?CircusMat("warm foyer pane","b9ac82"):glass);
                        foreach(int side in new[]{-1,1})CircusBox("circus vertical concrete mullion",new Vector3(side*span*.48f,4.7f,-.20f),new Vector3(.20f,7.7f,.42f),trim);
                        for(int y=0;y<4;y++)CircusBox("circus glazing crossbar",new Vector3(0,1.32f+y*2.05f,-.17f),new Vector3(span,.14f,.20f),trim);
                        CircusBox("circus double cornice lower",new Vector3(0,8.45f,-.1f),new Vector3(span+.12f,.23f,.65f),trim);
                        CircusBox("circus cornice shade",new Vector3(0,8.2f,-.12f),new Vector3(span,.12f,.52f),dark);
                    },OcclusionSurface.Wall,angle);
                }
                CircusSection("Circus roof dome",Vector3.zero,()=>
                {
                    var roof=CircusMat("seamed zinc dome","ffffff",1);
                    var dome=Profile("circus broad shallow dome roof",Vector3.up*8.6f,new[]{new Vector2(18.45f,0),new Vector2(17.5f,1),new Vector2(14.6f,2.8f),new Vector2(10,4.1f),new Vector2(5,4.8f),new Vector2(0,5)},roof,root,64);var domeMesh=dome.GetComponent<MeshFilter>().sharedMesh;var domeUV=domeMesh.uv;for(int i=0;i<domeUV.Length;i++)domeUV[i].x*=10;domeMesh.uv=domeUV;
                    var rings=new[]{new Vector2(18.45f,8.62f),new Vector2(17.5f,9.62f),new Vector2(14.6f,11.42f),new Vector2(10,12.72f),new Vector2(5,13.42f),new Vector2(.6f,13.62f)};
                    for(int ray=0;ray<40;ray++){float a=ray*Mathf.PI/20;for(int k=1;k<rings.Length;k++)Limb("circus raised radial roof seam",new Vector3(Mathf.Sin(a)*rings[k-1].x,rings[k-1].y,Mathf.Cos(a)*rings[k-1].x),new Vector3(Mathf.Sin(a)*rings[k].x,rings[k].y,Mathf.Cos(a)*rings[k].x),.14f,CircusMat("seam highlight","859298"),root);}
                    Profile("circus roof ridge cap",Vector3.up*13.5f,new[]{new Vector2(.8f,0),new Vector2(.8f,.18f),new Vector2(0,.3f)},trim,root,16);
                },OcclusionSurface.Roof);
                CircusSection("Circus layered entrance canopy",new Vector3(0,0,-18),()=>
                {
                    CircusBox("circus wide entrance canopy",new Vector3(0,3.8f,-2.1f),new Vector3(22,.65f,6),stone);
                    CircusBox("circus canopy copper fascia",new Vector3(0,4.2f,-5.05f),new Vector3(22.3f,.22f,.22f),CircusMat("canopy brass","b49a6f"));
                    for(int i=-3;i<=3;i++){var col=CircusBox("circus angled entrance pier",new Vector3(i*3.1f,1.85f,-3.5f),new Vector3(.42f,3.7f,.62f),trim,true);col.transform.localRotation=Quaternion.Euler(-9,0,0);}
                });
                var doorway=C2Group("Circus protected entrance glazing",new Vector3(0,0,-18.35f),()=>
                {
                    for(int i=-2;i<=2;i++){CircusBox("circus entrance door shadow",new Vector3(i*1.5f,1.55f,0),new Vector3(1.3f,3.1f,.14f),dark);CircusBox("circus entrance reflective door",new Vector3(i*1.5f,1.65f,-.12f),new Vector3(1.06f,2.6f,.10f),glass);CircusBox("circus entrance brass handle",new Vector3(i*1.5f+.35f,1.3f,-.24f),new Vector3(.09f,.65f,.10f),C2Brass);}
                });doorway.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
                var letters=new GameObject("Circus original typographic landmark",typeof(TMPro.TextMeshPro));letters.transform.SetParent(root,false);letters.transform.localPosition=new Vector3(0,10.4f,-18.8f);var text=letters.GetComponent<TMPro.TextMeshPro>();text.font=Resources.Load<TMPro.TMP_FontAsset>("Fonts/LvivUI");text.text="Ц И Р К";text.fontSize=32;text.alignment=TMPro.TextAlignmentOptions.Center;text.color=PixelArt.Hex("ac564c");text.rectTransform.sizeDelta=new Vector2(18,2.8f);letters.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
                // Original abstract posters, never advertisements copied from reference photography.
                foreach(int side in new[]{-1,1})C2Group("Original circus poster frame",new Vector3(side*8,5.9f,-17.3f),()=>
                {CircusBox("poster walnut frame",Vector3.zero,new Vector3(4.2f,2.9f,.2f),C2Wood);CircusBox("original poster dark blue",Vector3.back*.13f,new Vector3(3.8f,2.5f,.12f),CircusMat("poster blue","405565"));Profile("original poster golden sun",new Vector3(-.8f,.3f,-.23f),new[]{new Vector2(0,0),new Vector2(.55f,0)},C2Brass,root,16).transform.localRotation=Quaternion.Euler(90,0,0);for(int k=0;k<3;k++){var ribbon=CircusBox("original acrobat ribbon",new Vector3(.5f+k*.35f,-.3f+k*.2f,-.24f),new Vector3(.3f,1.5f,.08f),CircusMat("poster coral","bd745c"));ribbon.transform.localRotation=Quaternion.Euler(0,0,-25);}});
            });
            CircusGroundShadow(building);C2ContactShadow(new Vector3(d.hall[0],0,d.hall[1]-19.5f),new Vector2(24,7));return building;
        }
        static void CircusFacade(CircusBuilding b)
        {
            string[] colors={"e3d3ae","d9aa8b","c4ab72","a8b6a0","cf9d94","b5abb4"};var wall=RynokMat("Circus surrounding plaster",colors[b.family],4,true);var stone=RynokMat("Circus limestone trim","ddd1b6",3,true);var wood=RynokMat("Circus carved doors","ffffff",5,true);var dark=CircusMat("deep window reveal","455159");var glass=CircusMat("quiet window reflection","80969b");
            var house=C2Group("Circus surrounding facade "+b.id,b.Position,()=>
            {
                CircusBox("building interior floor",new Vector3(0,.13f,0),new Vector3(b.width-.2f,.2f,b.depth-.2f),CircusMat("house cutaway floor","8a7561",2)).AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
                CircusBox("building solid collision wall",new Vector3(0,b.height/2,0),new Vector3(b.width,b.height,b.depth),wall,true);
                for(int side=0;side<4;side++)
                {
                    float yaw=side*90,width=side%2==0?b.width:b.depth,depth=side%2==0?b.depth:b.width;var q=Quaternion.Euler(0,yaw,0);
                    CircusSection("Circus facade complete edge "+side,q*new Vector3(0,0,-depth/2-.02f),()=>
                    {
                        CircusBox("plaster wall",new Vector3(0,b.height/2,0),new Vector3(width,b.height,.35f),wall);
                        CircusBox("stone masonry",new Vector3(0,.75f,-.21f),new Vector3(width,1.5f,.45f),stone);
                        for(int level=0;level<3;level++)CircusBox("layered roof cornice",new Vector3(0,b.height-.3f+level*.19f,-.18f-level*.13f),new Vector3(width+.45f+level*.15f,.16f,.45f+level*.18f),stone);
                        int bays=Mathf.Max(2,Mathf.FloorToInt(width/3.4f)),floors=Mathf.FloorToInt(b.height/3.3f);float span=width/bays;
                        for(int floor=0;floor<floors;floor++)for(int bay=0;bay<bays;bay++)
                        {
                            float x=(bay-(bays-1)/2f)*span,y=2.35f+floor*3.3f;
                            if(floor==0&&bay==bays/2&&side==0){CircusBox("entrance deep portal",new Vector3(x,1.65f,-.24f),new Vector3(2.1f,3.3f,.18f),dark);CircusBox("entrance carved walnut door",new Vector3(x,1.5f,-.38f),new Vector3(1.65f,3,.17f),wood);continue;}
                            CircusBox("window recess",new Vector3(x,y,-.24f),new Vector3(1.8f,2.35f,.14f),dark);
                            CircusBox("window reflected panes",new Vector3(x,y,-.34f),new Vector3(1.43f,1.99f,.08f),glass);
                            foreach(int sign in new[]{-1,1})CircusBox("window stone jamb",new Vector3(x+sign*.88f,y,-.44f),new Vector3(.17f,2.44f,.35f),stone);
                            CircusBox("window crossbar",new Vector3(x,y+.17f,-.42f),new Vector3(1.5f,.12f,.10f),wood);
                            CircusBox("window vertical mullion",new Vector3(x,y,-.42f),new Vector3(.10f,2.02f,.10f),wood);
                            CircusBox("window projecting sill",new Vector3(x,y-1.22f,-.50f),new Vector3(2.08f,.20f,.75f),stone);
                            CircusBox("window hood moulding",new Vector3(x,y+1.28f,-.40f),new Vector3(2.05f,.20f,.48f),stone);
                            if(floor>0&&bay%2==0)
                            {
                                foreach(int sign in new[]{-1,1}){var hood=CircusBox("window angled pediment",new Vector3(x+sign*.49f,y+1.52f,-.43f),new Vector3(1.12f,.16f,.40f),stone);hood.transform.localRotation=Quaternion.Euler(0,0,-sign*17);}
                                CircusBox("window keystone",new Vector3(x,y+1.32f,-.56f),new Vector3(.27f,.44f,.20f),stone);
                            }
                            if(floor==1&&bay==bays/2&&side==0)
                            {
                                CircusBox("balcony stone slab",new Vector3(x,y-1.15f,-.95f),new Vector3(2.75f,.22f,1.4f),stone);
                                for(int rail=-4;rail<=4;rail++)CircusBox("balcony iron baluster",new Vector3(x+rail*.28f,y-.68f,-1.58f),new Vector3(.09f,.8f,.10f),dark);
                                CircusBox("balcony iron handrail",new Vector3(x,y-.25f,-1.58f),new Vector3(2.6f,.12f,.14f),dark);
                            }
                            if(b.family%2==1&&floor>0)foreach(int sign in new[]{-1,1})CircusBox("painted timber shutter",new Vector3(x+sign*1.12f,y,-.3f),new Vector3(.30f,2.05f,.12f),CircusMat("sage shutter","667a68"));
                        }
                        for(int floor=1;floor<floors;floor++)CircusBox("facade horizontal string course",new Vector3(0,floor*3.3f+.7f,-.25f),new Vector3(width,.18f,.42f),stone);
                        for(int sign=-1;sign<=1;sign+=2){for(float y=.4f;y<b.height-.5f;y+=.65f)CircusBox("corner alternating stone quoin",new Vector3(sign*(width/2-.24f),y,-.32f),new Vector3(.54f,.3f,.28f),stone);CircusBox("rainwater downpipe",new Vector3(sign*(width/2-.65f),b.height/2,-.54f),new Vector3(.13f,b.height,.13f),CircusMat("drain iron","586763"));}
                    },OcclusionSurface.Wall,yaw);
                }
                CircusSection("Circus house complete roof",Vector3.zero,()=>
                {
                    var material=RynokMat("circus roof tiles","ffffff",b.family%3==1?1:0,true);float rise=2.4f+b.family*.15f;
                    var v=new List<Vector3>{new(-b.width/2-.5f,b.height,-b.depth/2-.5f),new(b.width/2+.5f,b.height,-b.depth/2-.5f),new(b.width/2-2,b.height+rise,0),new(-b.width/2+2,b.height+rise,0),new(-b.width/2-.5f,b.height,b.depth/2+.5f),new(b.width/2+.5f,b.height,b.depth/2+.5f)};
                    var mesh=HillMesh("circus hipped roof slopes",v,new List<int>{0,3,2,0,2,1,4,5,2,4,2,3,0,4,3,1,2,5},new List<Vector2>{new(0,0),new(b.width/3,0),new((b.width-2)/3,b.depth/6),new(2f/3,b.depth/6),new(0,b.depth/3),new(b.width/3,b.depth/3)},material,false);var colors=new Color[v.Count];Array.Fill(colors,Color.white);mesh.GetComponent<MeshFilter>().sharedMesh.colors=colors;
                    CircusBox("roof ridge cap",new Vector3(0,b.height+rise,0),new Vector3(b.width-3.7f,.23f,.35f),stone);
                    foreach(int sign in new[]{-1,1}){CircusBox("roof chimney brickwork",new Vector3(sign*b.width*.28f,b.height+rise*.8f,-.7f),new Vector3(1.1f,2.1f,.9f),CircusMat("chimney brick","a17864",0));CircusBox("roof chimney cap",new Vector3(sign*b.width*.28f,b.height+rise*.8f+1.1f,-.7f),new Vector3(1.35f,.2f,1.2f),stone);}
                },OcclusionSurface.Roof);
            },b.yaw);
            // The core collider stays, but the rendered shell belongs to individual wall sections.
            house.Find("building solid collision wall").GetComponent<Renderer>().enabled=false;CircusGroundShadow(house);
        }
    }
}
