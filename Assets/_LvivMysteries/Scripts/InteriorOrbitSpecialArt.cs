using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Transform OrbitSpecialContainer(Transform parent,SceneKind scene,float width,float depth,float height,bool sky)
        {
            var t=new GameObject("Original360 special surfaces · "+scene).transform;t.SetParent(parent,false);root=t;
            var d=t.gameObject.AddComponent<InteriorOrbitDefinition>();d.scene=scene;d.size=new Vector2(width,depth);d.height=height;d.openSky=sky;return t;
        }
        static void CompleteMineOrbit(Transform parent)
        {
            var previous=root;var container=OrbitSpecialContainer(parent,SceneKind.CoffeeMine,25,48,8.2f,false);
            var stone=Mat("Orbit mine original vault stone",PixelArt.Hex("80777b"),PixelArt.Painted(1));
            var timber=Mat("Orbit mine aged arch timber",PixelArt.Hex("644b3e"),PixelArt.ChapterPaint(1));
            // Three vaulted bays follow the existing mine's48m floor and three rooms.
            // Facets, not a flat box lid, give the ceiling a readable pixel silhouette.
            for(int room=0;room<3;room++)for(int facet=0;facet<8;facet++)
            {
                var section=new GameObject("Mine vault underside bay "+room+" facet "+facet).transform;section.SetParent(container,false);section.gameObject.AddComponent<OcclusionPart>();section.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Roof;
                section.gameObject.AddComponent<RoomCeilingVisibility>().worldRoom=new Bounds(new Vector3(0,4.1f,1+room*16),new Vector3(25,8.2f,16.4f));
                float x0=-12+facet*3,x1=x0+3,y0=5.7f+2.5f*Mathf.Sin(facet*Mathf.PI/8),y1=5.7f+2.5f*Mathf.Sin((facet+1)*Mathf.PI/8);
                float angle=Mathf.Atan2(y1-y0,3)*Mathf.Rad2Deg,length=new Vector2(3,y1-y0).magnitude;
                Vector3 center=new((x0+x1)/2,(y0+y1)/2,1+room*16);
                var slab=Cube("original stone vault underside",center,new Vector3(length+.04f,.24f,16),stone,false,section);slab.transform.rotation=Quaternion.Euler(0,0,angle);
                foreach(float z in new[]{-7.6f,0,7.6f}){var rib=Cube("restrained vaulted timber rib",center+new Vector3(0,-.20f,z),new Vector3(length+.1f,.20f,.24f),timber,false,section);rib.transform.rotation=Quaternion.Euler(0,0,angle);}
            }
            root=previous;
        }
        static void CompleteTerraceOrbit(Transform parent)
        {
            var previous=root;var container=OrbitSpecialContainer(parent,SceneKind.ChocolateTerrace,16,12,1.2f,true);
            var stone=Mat("Orbit terrace original pale limestone",PixelArt.Hex("cbbfa9"),PixelArt.Painted(1));var iron=Mat("Orbit terrace charcoal iron",PixelArt.Hex("504948"));
            var rails=new GameObject("Protected terrace rails and stair opening").transform;rails.SetParent(container,false);rails.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            foreach(int side in new[]{-1,1})
            {
                for(float z=-5.5f;z<=5.5f;z+=1.1f)Cube("terrace side stone baluster",new Vector3(side*8,.82f,z),new Vector3(.14f,.6f,.14f),stone,false,rails);
                Cube("terrace side continuous handrail",new Vector3(side*8,1.15f,0),new Vector3(.2f,.15f,12),stone,false,rails);
                // Keep the3.2m down-stair approach completely open.
                float center=side*4.8f;Cube("terrace southern parapet wing",new Vector3(center,.3f,-6),new Vector3(6.4f,.6f,.28f),stone,false,rails);
                Cube("terrace southern iron handrail",new Vector3(center,1.05f,-6),new Vector3(6.4f,.1f,.12f),iron,false,rails);
                for(float x=1.8f;x<7.8f;x+=.65f)Cube("terrace southern iron spindle",new Vector3(side*x,.77f,-6),new Vector3(.06f,.55f,.06f),iron,false,rails);
            }
            var backdrop=parent.GetComponentsInChildren<SpriteRenderer>();
            foreach(var sprite in backdrop)if(sprite.name=="Original atmospheric rooftop backdrop")sprite.gameObject.AddComponent<ExplorationBackdrop>();
            root=previous;
        }
        static void CourtyardCutaway(Transform wing,Vector3 foregroundNormal)
        {
            var owner=wing.GetComponent<OcclusionPart>();if(!owner)owner=wing.gameObject.AddComponent<OcclusionPart>();
            foreach(var child in wing.GetComponentsInChildren<OcclusionPart>())if(child!=owner)child.sharedOwner=owner;
            var cutaway=wing.gameObject.AddComponent<RoomCeilingVisibility>();cutaway.worldRoom=new Bounds(new Vector3(0,2,0),new Vector3(25,6,21));cutaway.foregroundNormal=foregroundNormal;
            // These are decorative niches, not functional entrances. The actual
            // exit, lion target and puzzle markers remain separate protected objects.
            foreach(var mesh in wing.GetComponentsInChildren<MeshRenderer>())if(mesh.name.Contains("door")||mesh.name.Contains("doorway"))
            {var role=mesh.GetComponent<OcclusionSemantic>();if(!role)role=mesh.gameObject.AddComponent<OcclusionSemantic>();role.surface=OcclusionSurface.Wall;}
        }
        static void CompleteCourtyardOrbit(Transform parent)
        {
            var previous=root;var container=OrbitSpecialContainer(parent,SceneKind.ItalianCourtyard,24,20,12.3f,true);
            var stone=C2Stone;var dark=C2Dark;
            // Finish the two previously cutaway wings. Upper galleries are decorative;
            // every added architectural element is render-only, retaining the ground route.
            OrbitArcadeWing(container,new Vector3(0,0,-6),180,24,5,stone,dark);
            OrbitArcadeWing(container,new Vector3(-8,0,0),-90,16,4,stone,dark);
            FinishOrbitPerimeter(parent,container,24,20,12.8f,C2Wood,dark,stone);
            foreach(Transform wing in container)if(wing.name.StartsWith("North masonry"))CourtyardCutaway(wing,Vector3.forward);else if(wing.name.StartsWith("East reverse"))CourtyardCutaway(wing,Vector3.right);
            root=previous;
        }
        static void OrbitArcadeWing(Transform parent,Vector3 p,float yaw,float width,int bays,Material stone,Material dark)
        {
            var q=Quaternion.Euler(0,yaw,0);float step=width/bays;
            for(int tier=0;tier<3;tier++)
            {
                var part=new GameObject("Courtyard completed arcade tier "+tier).transform;part.SetParent(parent,false);part.gameObject.AddComponent<OcclusionPart>();
                GameObject Detail(string name,Vector3 at,Vector3 size,Material mat){var g=Cube(name,p+q*at,size,mat,false,part);g.transform.rotation=q;return g;}
                float y=tier*4.1f;
                // No extra ground slab or collision. Upper floors provide undersides.
                if(tier>0)Detail("decorative upper gallery painted underside",new Vector3(0,y+.12f,1.7f),new Vector3(width,.24f,3.4f),stone);
                for(int bay=0;bay<bays;bay++)
                {
                    float x=-width/2+(bay+.5f)*step,radius=step/2-.3f;
                    // The gallery extends OUTWARD from the inner arcade. Close its
                    // outer elevation while keeping the existing central arrival clear.
                    if(tier==0&&Mathf.Abs(x)<.01f)
                    {
                        float wing=(step-3.2f)/2;
                        foreach(int side in new[]{-1,1})Detail("courtyard entry-clear outer masonry",new Vector3(side*(1.6f+wing/2),y+2.05f,3.8f),new Vector3(wing,4.1f,.3f),stone);
                        Detail("courtyard outer entrance lintel",new Vector3(0,y+3.8f,3.8f),new Vector3(3.2f,.6f,.3f),stone);
                    }
                    else
                    {
                        Detail("courtyard outer finished masonry",new Vector3(x,y+2.05f,3.8f),new Vector3(step+.02f,4.1f,.3f),stone);
                        OrbitWindow(p+q*new Vector3(x,y+1.15f,3.99f),yaw,part,C2Wood,dark,stone);
                        OrbitWindow(p+q*new Vector3(x,y+1.15f,3.61f),yaw+180,part,C2Wood,dark,stone);
                    }
                    for(int segment=0;segment<10;segment++)
                    {
                        float a=segment*Mathf.PI/10,b=(segment+1)*Mathf.PI/10;
                        var start=new Vector3(x+Mathf.Cos(a)*radius,y+1.8f+Mathf.Sin(a)*radius,0);var end=new Vector3(x+Mathf.Cos(b)*radius,y+1.8f+Mathf.Sin(b)*radius,0);
                        var arch=Detail("original stone arch voussoir",(start+end)/2,new Vector3(Vector3.Distance(start,end)+.06f,.40f,.55f),stone);arch.transform.rotation=q*Quaternion.Euler(0,0,Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg);
                    }
                    OrbitArcadeSpandrel(part,p,q,x,y,step,stone);
                }
                for(int i=0;i<=bays;i++)
                {
                    float x=-width/2+i*step;Detail("arcade finished column shaft",new Vector3(x,y+.95f,0),new Vector3(.42f,1.9f,.42f),stone);Detail("arcade layered stone capital",new Vector3(x,y+1.85f,0),new Vector3(.65f,.22f,.65f),stone);Detail("arcade column square plinth",new Vector3(x,y+.13f,0),new Vector3(.60f,.26f,.60f),stone);
                }
                foreach(float h in new[]{3.65f,3.9f})Detail("arcade full return cornice",new Vector3(0,y+h,0),new Vector3(width,.14f,.6f),stone);
                if(tier>0)
                {
                    Detail("upper gallery balustrade coping",new Vector3(0,y+1.05f,0),new Vector3(width,.15f,.35f),stone);
                    for(float x=-width/2+.4f;x<width/2;x+=.8f){Detail("upper gallery carved baluster",new Vector3(x,y+.65f,0),new Vector3(.13f,.72f,.13f),stone);Detail("upper baluster collar",new Vector3(x,y+.65f,0),new Vector3(.21f,.19f,.21f),stone);}
                }
                CourtyardCutaway(part,q*Vector3.forward);
            }
        }
        static void OrbitArcadeSpandrel(Transform parent,Vector3 origin,Quaternion rotation,float x,float y,float step,Material stone)
        {
            var vertices=new System.Collections.Generic.List<Vector3>();var indices=new System.Collections.Generic.List<int>();var uv=new System.Collections.Generic.List<Vector2>();
            float radius=step/2-.16f;
            for(int side=-1;side<=1;side+=2)for(int segment=0;segment<12;segment++)
            {
                float a=segment*Mathf.PI/12,b=(segment+1)*Mathf.PI/12;int n=vertices.Count;
                var points=new[]{new Vector3(x+Mathf.Cos(a)*radius,y+1.8f+Mathf.Sin(a)*radius,side*.28f),new Vector3(x+Mathf.Cos(b)*radius,y+1.8f+Mathf.Sin(b)*radius,side*.28f),new Vector3(x+Mathf.Cos(b)*radius,y+4.1f,side*.28f),new Vector3(x+Mathf.Cos(a)*radius,y+4.1f,side*.28f)};
                foreach(var point in points){vertices.Add(origin+rotation*point);uv.Add(new Vector2(point.x,point.y)*.24f);}
                if(side>0)indices.AddRange(new[]{n+2,n+1,n,n+3,n+2,n});else indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            var mesh=new Mesh{name="Original complete courtyard arch masonry"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=stone;
        }
    }
}
