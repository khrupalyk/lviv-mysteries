using UnityEngine;

namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        // Extend the existing fictional rooms without moving their floor, actors,
        // portal anchors, collision or puzzle props. These are render-only surfaces.
        public static void CompleteOrbitInterior(Transform parent,SceneKind scene)
        {
            if(ChapterTwoMap.Outdoor(scene))return;
            if(scene==SceneKind.CoffeeMine){CompleteMineOrbit(parent);return;}
            if(scene==SceneKind.ChocolateTerrace){CompleteTerraceOrbit(parent);return;}
            if(scene==SceneKind.ItalianCourtyard){CompleteCourtyardOrbit(parent);return;}
            float width,depth,height,westBase;bool addWest;
            switch(scene)
            {
                case SceneKind.CoffeeCafe:width=22;depth=16;height=5;westBase=1;addWest=true;break;
                case SceneKind.Pharmacy:width=23;depth=17;height=5.2f;westBase=0;addWest=false;break;
                case SceneKind.GasLamp:width=22;depth=16;height=5.2f;westBase=0;addWest=false;break;
                case SceneKind.DragonArchive:width=20;depth=15;height=5.2f;westBase=0;addWest=false;break;
                case SceneKind.ChocolateShop:
                case SceneKind.ChocolateWorkshop:
                case SceneKind.ChocolateCafe:width=16;depth=12;height=5.2f;westBase=0;addWest=true;break;
                case SceneKind.VirmenkaCafe:width=20;depth=14;height=5.6f;westBase=.6f;addWest=true;break;
                case SceneKind.DzygaGallery:width=20;depth=14;height=5.6f;westBase=.6f;addWest=true;break;
                case SceneKind.NaBambetli:width=16;depth=14;height=5.6f;westBase=.6f;addWest=true;break;
                case SceneKind.ArsenalExhibit:width=22;depth=16;height=6.4f;westBase=.5f;addWest=true;break;
                case SceneKind.ScientistsHall:width=22;depth=18;height=8.8f;westBase=0;addWest=true;break;
                case SceneKind.PotockiGallery:width=24;depth=18;height=7.8f;westBase=.5f;addWest=true;break;
                case SceneKind.BookForumFestival:width=24;depth=18;height=7.2f;westBase=.5f;addWest=true;break;
                case SceneKind.LychakivArchive:width=24;depth=20;height=7.2f;westBase=.6f;addWest=true;break;
                default:throw new System.ArgumentOutOfRangeException(nameof(scene),scene,"Missing360 surface definition");
            }
            var previous=root;root=parent;
            var container=new GameObject("Original360 view surfaces · "+scene).transform;container.SetParent(parent,false);root=container;
            var definition=container.gameObject.AddComponent<InteriorOrbitDefinition>();definition.scene=scene;definition.size=new Vector2(width,depth);definition.height=height;
            var plaster=Mat("Orbit warm lime plaster",PixelArt.Hex("d7c7ab"),PixelArt.Painted(0));
            if(scene==SceneKind.ScientistsHall)plaster=Mat("Orbit Scientists matching walnut walls",PixelArt.Hex("725137"),PixelArt.CarvedWalnut());
            if(scene==SceneKind.PotockiGallery)plaster=Mat("Orbit Palace matching claret walls",PixelArt.Hex("77454a"),PixelArt.SquarePlaster());
            if(scene==SceneKind.BookForumFestival)plaster=Mat("Orbit BookForum matching sage walls",PixelArt.Hex("a8b7a2"),PixelArt.SquarePlaster());
            if(scene==SceneKind.LychakivArchive)plaster=Mat("Orbit Archive matching warm plaster",PixelArt.Hex("c6ad8d"),PixelArt.SquarePlaster());
            var timber=Mat("Orbit oiled walnut",PixelArt.Hex("8c6647"),PixelArt.ChapterPaint(1));
            var shadow=Mat("Orbit recessed timber shadow",PixelArt.Hex("4c3b36"));
            var stone=Mat("Orbit ivory limestone",PixelArt.Hex("dfd1b6"),PixelArt.Painted(1));
            var ceiling=Mat("Orbit restrained ceiling lime",PixelArt.Hex("c7b99e"),PixelArt.Painted(0));
            float south=-depth/2;
            var front=new GameObject("South entrance wall · independent view section").transform;front.SetParent(container,false);front.gameObject.AddComponent<OcclusionPart>();
            // A3.2m clear portal remains centered on the existing arrival route.
            float opening=3.2f,side=(width-opening)/2;
            foreach(int sign in new[]{-1,1})
            {
                float center=sign*(opening/2+side/2);
                Cube("south finished masonry wing",new Vector3(center,height/2,south),new Vector3(side,height,.28f),plaster,false,front);
                for(float x=opening/2+1.4f;x<width/2-1;x+=3.2f)
                {
                    float px=sign*x;
                    OrbitWindow(new Vector3(px,1.75f,south+.19f),180,front,timber,shadow,stone);
                    OrbitWindow(new Vector3(px,1.75f,south-.19f),0,front,timber,shadow,stone);
                    if(height>7){OrbitWindow(new Vector3(px,5.3f,south+.19f),180,front,timber,shadow,stone);OrbitWindow(new Vector3(px,5.3f,south-.19f),0,front,timber,shadow,stone);}
                }
                OrbitPanelRun(new Vector3(center,.8f,south+.19f),side,0,front,timber,shadow);
                OrbitPanelRun(new Vector3(center,.8f,south-.19f),side,180,front,timber,shadow);
            }
            Cube("south portal upper stone",new Vector3(0,(height+3.65f)/2,south),new Vector3(opening,height-3.65f,.28f),plaster,false,front);
            foreach(float y in new[]{.14f,1.52f,height-.38f,height-.12f})
            {
                if(y>3.65f)Cube("south layered walnut cornice",new Vector3(0,y,south+.18f),new Vector3(width,.12f,.18f),timber,false,front);
                else foreach(int sign in new[]{-1,1})Cube("south entry-clear walnut cornice",new Vector3(sign*(opening/2+side/2),y,south+.18f),new Vector3(side,.12f,.18f),timber,false,front);
            }
            // Entrance trim stays independent of the wall's fade group.
            var portal=new GameObject("Protected entrance arch and reveal").transform;portal.SetParent(container,false);
            portal.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            foreach(int sign in new[]{-1,1})
            {
                Cube("entrance stone reveal",new Vector3(sign*1.69f,1.7f,south),new Vector3(.20f,3.4f,.52f),stone,false,portal);
                Cube("entrance walnut architrave",new Vector3(sign*1.52f,1.65f,south+.21f),new Vector3(.10f,3.3f,.18f),timber,false,portal);
                Cube("entrance carved capital",new Vector3(sign*1.69f,3.35f,south),new Vector3(.36f,.22f,.62f),stone,false,portal);
            }
            Cube("entrance readable lintel",new Vector3(0,3.58f,south),new Vector3(3.6f,.25f,.6f),stone,false,portal);
            Cube("entrance recessed lintel shadow",new Vector3(0,3.43f,south+.25f),new Vector3(3,.08f,.09f),shadow,false,portal);
            if(addWest)
            {
                var west=new GameObject("West finished wall · independent view section").transform;west.SetParent(container,false);west.gameObject.AddComponent<OcclusionPart>();
                Cube("west finished masonry",new Vector3(-width/2,(height+westBase)/2,0),new Vector3(.28f,height-westBase,depth),plaster,false,west);
                for(float z=-depth/2+2;z<depth/2-1;z+=3.2f)
                {
                    OrbitWindow(new Vector3(-width/2+.19f,1.75f,z),-90,west,timber,shadow,stone);
                    OrbitWindow(new Vector3(-width/2-.19f,1.75f,z),90,west,timber,shadow,stone);
                    if(height>7){OrbitWindow(new Vector3(-width/2+.19f,5.3f,z),-90,west,timber,shadow,stone);OrbitWindow(new Vector3(-width/2-.19f,5.3f,z),90,west,timber,shadow,stone);}
                }
                OrbitPanelRun(new Vector3(-width/2+.19f,.8f,0),depth,90,west,timber,shadow);
                OrbitPanelRun(new Vector3(-width/2-.19f,.8f,0),depth,-90,west,timber,shadow);
                foreach(float y in new[]{.14f,1.52f,height-.38f,height-.12f})Cube("west layered walnut cornice",new Vector3(-width/2+.18f,y,0),new Vector3(.18f,.12f,depth),timber,false,west);
            }
            // Independently hidden ceiling quarters retain a real painted underside.
            // Exposed beams/coffers are parented to the same quarter as its slab.
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            {
                var quarter=new GameObject("Ceiling quarter "+x+" "+z).transform;quarter.SetParent(container,false);quarter.gameObject.AddComponent<OcclusionPart>();
                quarter.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Roof;
                quarter.gameObject.AddComponent<RoomCeilingVisibility>().worldRoom=new Bounds(new Vector3(0,height/2,0),new Vector3(width,height,depth));
                Vector3 center=new(x*width/4,height+.08f,z*depth/4);
                Cube("painted ceiling underside",center,new Vector3(width/2,.16f,depth/2),ceiling,false,quarter);
                Cube("ceiling perimeter walnut beam",center+new Vector3(0,-.18f,z*(depth/4-.12f)),new Vector3(width/2,.25f,.22f),timber,false,quarter);
                Cube("ceiling cross beam",center+new Vector3(x*(width/4-.12f),-.18f,0),new Vector3(.22f,.25f,depth/2),timber,false,quarter);
                for(float a=-width/4+1.3f;a<width/4-.6f;a+=2.4f)Cube("ceiling recessed coffer rib",center+new Vector3(a,-.12f,0),new Vector3(.12f,.12f,depth/2-.12f),timber,false,quarter);
                for(float b=-depth/4+1.3f;b<depth/4-.6f;b+=2.4f)Cube("ceiling quiet coffer border",center+new Vector3(0,-.12f,b),new Vector3(width/2-.12f,.12f,.10f),timber,false,quarter);
            }
            FinishOrbitPerimeter(parent,container,width,depth,height,timber,shadow,stone);
            root=previous;
        }
        static void FinishOrbitPerimeter(Transform world,Transform addition,float width,float depth,float height,Material wood,Material dark,Material stone)
        {
            OcclusionOwnership.PrepareSemantics(world,true);
            var north=new GameObject("North masonry and attached trim ·360 ownership").transform;north.SetParent(addition,false);north.gameObject.AddComponent<OcclusionPart>();
            var east=new GameObject("East reverse detail ·360 ownership").transform;east.SetParent(addition,false);east.gameObject.AddComponent<OcclusionPart>();
            // Preserve world transforms and physical colliders. Only previously unowned,
            // non-semantic boundary geometry joins the north visibility group.
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled||r.GetComponentInParent<OcclusionPart>()||OcclusionOwnership.Protected(r.transform))continue;
                if(Mathf.Abs(r.bounds.center.z-depth/2)<.70f&&r.bounds.max.y>.6f)r.transform.SetParent(north,true);
                else if(Mathf.Abs(r.bounds.center.x-width/2)<.70f&&r.bounds.max.y>.6f)r.transform.SetParent(east,true);
            }
            int rows=height>=10?3:height>=7?2:1;
            for(int row=0;row<rows;row++)
            {
                for(float x=-width/2+2;x<width/2-1;x+=3.2f)OrbitWindow(new Vector3(x,1.75f+row*4.1f,depth/2+.22f),180,north,wood,dark,stone);
                for(float z=-depth/2+2;z<depth/2-1;z+=3.2f)OrbitWindow(new Vector3(width/2+.22f,1.75f+row*4.1f,z),-90,east,wood,dark,stone);
            }
            foreach(float y in new[]{.14f,1.52f,height-.38f,height-.12f})
            {
                Cube("north reverse layered cornice",new Vector3(0,y,depth/2+.2f),new Vector3(width,.12f,.22f),stone,false,north);
                Cube("east reverse layered cornice",new Vector3(width/2+.2f,y,0),new Vector3(.22f,.12f,depth),stone,false,east);
            }
            // Match exterior east ornaments to the existing east wall owner when present.
            foreach(var part in world.GetComponentsInChildren<OcclusionPart>())
            {
                if(part==east.GetComponent<OcclusionPart>()||part.transform.IsChildOf(addition))continue;
                var r=part.GetComponent<Renderer>();if(r&&Mathf.Abs(r.bounds.center.x-width/2)<.6f){east.GetComponent<OcclusionPart>().sharedOwner=OcclusionOwnership.Owner(part);break;}
            }
        }
        static void OrbitPanelRun(Vector3 center,float length,float yaw,Transform parent,Material wood,Material dark)
        {
            var q=Quaternion.Euler(0,yaw,0);int count=Mathf.Max(1,Mathf.FloorToInt(length/1.7f));float step=length/count;
            for(int i=0;i<count;i++)
            {
                var p=center+q*new Vector3(-length/2+(i+.5f)*step,0,0);
                var panel=Cube("original recessed walnut panel",p,new Vector3(step-.08f,1.2f,.08f),wood,false,parent);panel.transform.rotation=q;
                var inset=Cube("walnut broad inset shadow",p+q*Vector3.forward*.05f,new Vector3(step-.29f,.91f,.02f),dark,false,parent);inset.transform.rotation=q;
                var inner=Cube("walnut inner broad color cluster",p+q*Vector3.forward*.066f,new Vector3(step-.40f,.79f,.02f),wood,false,parent);inner.transform.rotation=q;
            }
        }
        static void OrbitWindow(Vector3 p,float yaw,Transform parent,Material wood,Material dark,Material stone)
        {
            var q=Quaternion.Euler(0,yaw,0);
            GameObject D(string name,Vector3 local,Vector3 size,Material mat){var value=Cube(name,p+q*local,size,mat,false,parent);value.transform.rotation=q;return value;}
            D("window deep timber recess",new Vector3(0,.65f,0),new Vector3(1.42f,1.85f,.16f),dark);
            D("window muted amber reflection",new Vector3(0,.65f,-.10f),new Vector3(1.12f,1.54f,.04f),Mat("Orbit original warm window glass",PixelArt.Hex("a7a68d")));
            foreach(int side in new[]{-1,1})D("window layered timber jamb",new Vector3(side*.69f,.65f,-.14f),new Vector3(.13f,2,.13f),wood);
            foreach(float y in new[]{-.30f,1.60f})D("window stone sill and head",new Vector3(0,y,-.14f),new Vector3(1.65f,.15f,.29f),stone);
            D("window center mullion",new Vector3(0,.65f,-.18f),new Vector3(.09f,1.72f,.08f),wood);D("window broad crossbar",new Vector3(0,.87f,-.18f),new Vector3(1.30f,.09f,.08f),wood);
        }
    }
}
