using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static Material ChocolateMaterial=>Mat("workshop original painted atlas",Color.white,Resources.Load<Texture2D>("Chocolate/workshop_atlas"));
        static GameObject CWModel(string name,Vector3 p,float yaw=0,float scale=1,Transform parent=null,bool collider=false)
        {
            var asset=Resources.Load<GameObject>("Chocolate/Models/"+name);if(asset==null)throw new System.Exception("Missing authored chocolate mesh "+name);
            var go=UnityEngine.Object.Instantiate(asset,parent??root);go.name="Authored "+name;go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=Vector3.one*scale;
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=ChocolateMaterial;
            if(collider){var shadow=new GameObject("painted contact shadow");shadow.transform.SetParent(go.transform,false);shadow.transform.localPosition=new Vector3(0,.035f,0);shadow.transform.localRotation=Quaternion.Euler(90,0,0);shadow.transform.localScale=new Vector3(.85f,.4f,1);shadow.AddComponent<SpriteRenderer>().sprite=PixelArt.SoftDisc(new Color(.13f,.09f,.10f,.5f));var c=go.AddComponent<BoxCollider>();var bounds=new Bounds(Vector3.zero,Vector3.zero);foreach(var f in go.GetComponentsInChildren<MeshFilter>())bounds.Encapsulate(f.sharedMesh.bounds);c.center=bounds.center;c.size=bounds.size;}
            return go;
        }
        static GameObject CWBox(string name,Vector3 pos,Vector3 size,int tile,bool collision=false,Transform parent=null)
        {
            var g=Cube(name,pos,size,ChocolateMaterial,collision,parent);var f=g.GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);var uv=mesh.uv;
            for(int i=0;i<uv.Length;i++)uv[i]=new Vector2((tile%8+.04f+uv[i].x*.92f)/8,1-(tile/8+.04f+uv[i].y*.92f)/4);mesh.uv=uv;f.sharedMesh=mesh;return g;
        }
        static void CWPicture(string name,string texture,Vector3 pos,Vector2 size,float yaw=0)
        {
            var m=Mat("chocolate original illustration "+texture,Color.white,Resources.Load<Texture2D>("Chocolate/"+texture));var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root);g.transform.position=pos;g.transform.rotation=Quaternion.Euler(0,yaw,0);
            var mesh=new Mesh{name="Explicit upright illustration UV"};float w=size.x*.5f,h=size.y*.5f;mesh.vertices=new[]{new Vector3(-w,-h,0),new Vector3(w,-h,0),new Vector3(w,h,0),new Vector3(-w,h,0)};mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=m;
        }
        static void CWGlass(Vector3 position,Vector3 size)
        {
            var m=Mat("workshop glass",Color.white);var template=Resources.Load<Material>("WorldFade");m.CopyPropertiesFromMaterial(template);m.color=new Color(.67f,.82f,.82f,.13f);Cube("subtle reflective glass",position,size,m,false);
        }
        static void CWTable(Vector3 p,float yaw=0)
        {
            CWModel("CafeTable",p,yaw,1.15f,collider:true);CWModel("CafeCup",p+new Vector3(.32f,1.18f,0),0,.8f);
            CWModel("BentwoodChair",p+new Vector3(-.85f,0,.12f),90,1.1f,collider:true);CWModel("BentwoodChair",p+new Vector3(.85f,0,.12f),-90,1.1f,collider:true);
        }
        static void ChocolateFront(GeoWorld geo)
        {
            // Exact OSM street edge 498891005 -> 498891011; interior of footprint remains generated.
            var front=new GameObject("Serbska 3 authored three-axis frontage OSM40955733").transform;front.SetParent(root);front.position=new Vector3(108.725f,0,-71.635f);front.rotation=Quaternion.Euler(0,73.55f,0);front.gameObject.AddComponent<OcclusionPart>();var frontageCollision=front.gameObject.AddComponent<BoxCollider>();frontageCollision.center=new Vector3(0,2,.22f);frontageCollision.size=new Vector3(8.05f,4,.35f);
            GameObject D(string n,Vector3 p,Vector3 size,int tile){var g=CWBox(n,front.TransformPoint(p),size,tile,false,front);g.transform.rotation=front.rotation;return g;}
            D("three-axis plaster upper facade",new Vector3(0,9.4f,0),new Vector3(8.05f,10.8f,.32f),0);
            D("historic stone base behind arch",new Vector3(0,2,.18f),new Vector3(8,4,.3f),1);
            D("arch deep passage recess",new Vector3(-1.85f,1.7f,-.03f),new Vector3(3.5f,3.4f,.25f),24);
            CWModel("StoneArch",new Vector3(-1.85f,0,-.42f),0,1,front);
            for(int floor=0;floor<3;floor++)for(int bay=0;bay<3;bay++)CWModel("Window",new Vector3(-2.6f+bay*2.6f,4.4f+floor*3.25f,-.3f),0,.84f,front);
            foreach(float y in new[]{4.2f,7.4f,10.65f,14.7f})D("profiled limestone course",new Vector3(0,y,-.14f),new Vector3(8.1f,.16f,.5f),1);
            D("deep eaves",new Vector3(0,15,-.1f),new Vector3(8.35f,.27f,.65f),0);
            CWModel("Window",new Vector3(2.9f,.5f,-.4f),0,.8f,front);
            D("welcoming shop threshold",new Vector3(1.2f,1.5f,-.4f),new Vector3(1.35f,3,.28f),4);D("amber glass shop door",new Vector3(1.2f,1.6f,-.57f),new Vector3(1.05f,2.45f,.05f),9);
            D("shop door cross rail",new Vector3(1.2f,1.3f,-.62f),new Vector3(1.1f,.11f,.10f),4);
            CWModel("HeritageKey",new Vector3(-3.1f,2.6f,-1.15f),0,1.6f,front);CWModel("Lantern",new Vector3(.1f,2.4f,-.7f),0,.75f,front);
            CWModel("FlowerPlanter",new Vector3(3.4f,0,-.85f),0,.85f,front);
            CWModel("DisplayCase1",new Vector3(2.7f,.35f,-.75f),0,.5f,front);
            D("original shop fascia",new Vector3(2.2f,3.55f,-.5f),new Vector3(3.5f,.55f,.14f),4);
            var sign=new GameObject("Original plain chocolate lettering");sign.transform.SetParent(front,false);sign.transform.localPosition=new Vector3(2.1f,3.55f,-.61f);sign.transform.localRotation=Quaternion.identity;var caption=sign.AddComponent<TMPro.TextMeshPro>();caption.font=Resources.Load<TMPro.TMP_FontAsset>("Fonts/LvivUI");caption.text="ШОКОЛАД";caption.fontSize=3.7f;caption.alignment=TMPro.TextAlignmentOptions.Center;caption.color=PixelArt.Gold;caption.rectTransform.sizeDelta=new Vector2(3.4f,.55f);
            Portal("town.chocolate",ActionKind.DoorIn,"Увійти до шоколадної майстерні",new Vector3(107.4f,0,-73.3f),"ChocolateShop","chocolate.shop.street",3);
            ChapterAction("CW_HERITAGE_KEY","Оглянути залізний ключ",front.TransformPoint(new Vector3(-2.8f,0,-1.7f)),2.4f);
        }
        public static void ChocolateInterior(Transform parent,SceneKind scene)
        {
            root=parent;bool shop=scene==SceneKind.ChocolateShop;bool workshop=scene==SceneKind.ChocolateWorkshop;bool cafeRoom=scene==SceneKind.ChocolateCafe;bool terrace=scene==SceneKind.ChocolateTerrace;
            CWBox("quiet warm stone floor",new Vector3(0,-.15f,0),new Vector3(16,.3f,12),21,true);
            for(int x=-7;x<=7;x+=2)for(int z=-5;z<=5;z+=2)CWBox("individually mapped paving",new Vector3(x,.012f,z),new Vector3(2,.018f,2),21);
            if(!terrace)
            {
                CWBox("lime plaster rear wall",new Vector3(0,2.6f,6),new Vector3(16,5.2f,.3f),0,true);
                var side=CWBox("west cutaway plaster",new Vector3(-8,.38f,0),new Vector3(.3f,.76f,12),0,true);side.AddComponent<OcclusionPart>();
                var east=CWBox("east cutaway plaster",new Vector3(8,2.6f,0),new Vector3(.3f,5.2f,12),0,true);east.AddComponent<OcclusionPart>();
                foreach(float y in new[]{.12f,1.05f,4.8f,5.05f})CWBox("fitted walnut cornice",new Vector3(0,y,5.76f),new Vector3(16,.10f,.22f),4);
                for(int i=0;i<12;i++)CWBox("wall wainscot panel",new Vector3(-7.35f+i*1.34f,.55f,5.78f),new Vector3(1.18f,.8f,.1f),3);
                CWModel("Window",new Vector3(-5,1.4f,5.7f),0,1);CWModel("Window",new Vector3(1.3f,1.4f,5.7f),0,1);
                CWModel("ArchedNiche",new Vector3(7.68f,.5f,1.6f),90,1.1f);
                CWModel("Window",new Vector3(7.72f,1.5f,-2.1f),90,1.1f);
                CWModel("UpholsteredBench",new Vector3(6.7f,0,-1.8f),90,1.1f,collider:true);
                CWPicture("original botanical still life","stilllife0",new Vector3(7.62f,3.3f,4.4f),new Vector2(.95f,1.3f),90);
                CWModel("Lantern",new Vector3(-1,3,5.2f),0,.65f);CWModel("Lantern",new Vector3(5.7f,3,5.2f),0,.65f);
                var daylight=Mat("painted skylight light",Color.white);daylight.CopyPropertiesFromMaterial(Resources.Load<Material>("WorldFade"));daylight.color=new Color(1,.85f,.62f,.19f);
                for(int a=0;a<2;a++)for(int b=0;b<3;b++){var patch=Cube("static window light patch",new Vector3(4.6f+a*1.2f,.042f,-2.2f+b*1.4f),new Vector3(1.05f,.003f,1.2f),daylight,false);patch.transform.rotation=Quaternion.Euler(0,22,0);}
                CWBox("woven seating textile",new Vector3(3.3f,.03f,-1.6f),new Vector3(4.2f,.014f,2.8f),11);
                var lamp=new GameObject("Static amber preparation light");lamp.transform.SetParent(root);lamp.transform.position=new Vector3(0,3.6f,3.5f);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.75f,.48f);light.intensity=1.6f;light.range=7;light.shadows=LightShadows.None;
                CWBox("entry carpet",new Vector3(0,.035f,-4),new Vector3(2.8f,.04f,3.8f),10);
            }
            if(shop)
            {
                CWModel("FittedCabinet0",new Vector3(-6,0,5.2f),0,1.12f,collider:true);CWModel("FittedCabinet1",new Vector3(-3.3f,0,5.2f),0,1.12f,collider:true);
                CWModel("GiftStack",new Vector3(-5.6f,1.58f,1.5f),0,1.1f);CWModel("ChocolateTray",new Vector3(-3.5f,1.58f,1.5f));
                CWModel("ServiceCounter",new Vector3(-4.7f,0,1.5f),0,1.15f,collider:true);
                CWModel("DisplayCase0",new Vector3(-4.6f,0,-1.3f),0,1.15f,collider:true);CWModel("DisplayCase1",new Vector3(-1.8f,0,.8f),90,1.15f,collider:true);
                CWModel("KitchenFrame",new Vector3(.3f,0,3),0,1.1f);CWGlass(new Vector3(.3f,2,3.02f),new Vector3(3.5f,1.7f,.025f));CWModel("PreparationBench",new Vector3(.1f,0,4.35f),0,.9f,collider:true);CWModel("CopperBowl",new Vector3(-.3f,1.12f,4.35f),0,1);CWModel("ChocolateTray",new Vector3(.65f,1.12f,4.35f),0,.55f);
                CWModel("WindingStair",new Vector3(5,0,3.6f),40,.86f);CWModel("SkylightFrame",new Vector3(5,5.1f,3.6f));
                CWModel("FlowerPlanter",new Vector3(-6.6f,0,-3.6f),0,1.2f);CWTable(new Vector3(3.1f,0,-1.5f));
                ChapterNpc("CW_CHOCOLATIER","Поговорити з майстринею",new Vector3(1.4f,0,3.7f),3);
                ChapterAction("CW_SHOP_DISPLAY","Оглянути солодощі",new Vector3(-4.6f,0,-2.5f),2.4f);
                ChapterAction("CW_STAIRCASE","Оглянути дерев’яні сходи",new Vector3(3.5f,0,2.1f),2.1f);
                Portal("chocolate.shop.up",ActionKind.DoorIn,"Піднятися до майстерні",new Vector3(5.8f,0,2.0f),"ChocolateWorkshop","chocolate.workshop.down",2);
                Portal("chocolate.shop.exit",ActionKind.DoorOut,"Повернутися на Сербську",new Vector3(0,0,-5.3f),"OldTown","town.chocolate",2);
            }
            else if(workshop)
            {
                CWModel("FittedCabinet2",new Vector3(-5,0,5.15f),0,1.15f,collider:true);CWModel("FittedCabinet0",new Vector3(-2.3f,0,5.15f),0,1.05f,collider:true);
                CWModel("PreparationBench",new Vector3(0,0,1),0,1.25f,collider:true);CWModel("CopperBowl",new Vector3(-.6f,1.5f,1),0,1);
                for(int stage=1;stage<=3;stage++){var visual=CWModel(stage==1?"MeltedBatch":stage==2?"TemperedBatch":"FinishedMould",stage==3?new Vector3(.65f,1.5f,1):new Vector3(-.6f,1.71f,1),0,1);visual.AddComponent<ChocolateVisual>().stage=stage;}
                CWModel("PreparationTools",new Vector3(4.5f,1.3f,-1.0f),90,.9f);CWModel("GiftStack",new Vector3(-4.7f,1.23f,-1.5f),0,.8f);
                CWModel("PreparationBench",new Vector3(1.4f,0,4.9f),0,1.05f,collider:true);CWModel("PreparationTools",new Vector3(1.4f,1.3f,4.9f));CWModel("CopperUrn",new Vector3(2,1.3f,4.9f),0,.65f);CWPicture("original still life","stilllife1",new Vector3(3,3,5.75f),new Vector2(1.2f,1.6f));
                CWModel("DisplayCase1",new Vector3(-5,0,-1.5f),0,1.1f,collider:true);CWModel("ServiceCounter",new Vector3(4.5f,0,-1.2f),90,.9f,collider:true);
                CWPicture("fictional wrapper","wrapper",new Vector3(-5,1.8f,-1.3f),new Vector2(1.3f,.9f));CWPicture("fictional recipe","recipe",new Vector3(4.2f,1.8f,-1),new Vector2(1.3f,.9f));
                CWModel("WindingStair",new Vector3(5,0,3.6f),40,.86f);CWModel("FlowerPlanter",new Vector3(-7,0,1));
                ChapterAction("CW_WRAPPER","Оглянути обгортку",new Vector3(-5,0,-2.7f),2.5f);ChapterAction("CW_RECIPE_NOTE","Прочитати записку майстра",new Vector3(3.8f,0,-2.5f),2.5f);ChapterAction("CW_CHOCOLATE_TABLE","Відтворити шоколадний рецепт",new Vector3(0,0,-.6f),2.4f);
                Portal("chocolate.workshop.down",ActionKind.DoorOut,"Спуститися до крамниці",new Vector3(0,0,-5.3f),"ChocolateShop","chocolate.shop.stairs",2);
                Portal("chocolate.workshop.up",ActionKind.DoorIn,"Піднятися до кав’ярні",new Vector3(5.8f,0,2),"ChocolateCafe","chocolate.cafe.down",2);
            }
            else if(cafeRoom)
            {
                CWModel("ServiceCounter",new Vector3(-4.7f,0,3),0,1.2f,collider:true);CWModel("DisplayCase1",new Vector3(-5.4f,1.5f,3),0,.55f);CWModel("FittedCabinet1",new Vector3(-4.5f,0,5.2f),0,1.1f,collider:true);
                CWModel("CopperUrn",new Vector3(-3.3f,1.65f,3),0,.9f);CWModel("CafeCup",new Vector3(-4.4f,1.65f,2.8f));CWPicture("cafe original painting","stilllife2",new Vector3(-1.4f,3.1f,5.75f),new Vector2(1.4f,1.8f));CWTable(new Vector3(-4,0,-1.5f));CWTable(new Vector3(1.5f,0,1.8f));CWTable(new Vector3(3.7f,0,-1.7f));
                CWModel("FlowerPlanter",new Vector3(6.8f,0,4),0,1.2f);CWModel("WindingStair",new Vector3(5,0,4.3f),40,.65f);
                CWPicture("original postcard","postcard",new Vector3(1.5f,2,2),new Vector2(1.6f,1.1f));
                ChapterNpc("CW_BARISTA","Поговорити з баристою",new Vector3(-4.4f,0,1.5f),2);ChapterAction("CW_CAFE_PHOTO","Оглянути листівку",new Vector3(1.5f,0,.5f),2.5f);
                Portal("chocolate.cafe.down",ActionKind.DoorOut,"Спуститися до майстерні",new Vector3(0,0,-5.3f),"ChocolateWorkshop","chocolate.workshop.up",2);
                Portal("chocolate.cafe.up",ActionKind.DoorIn,"Вийти на терасу",new Vector3(5.8f,0,2.5f),"ChocolateTerrace","chocolate.terrace.stairs",2);
            }
            else
            {
                var backdrop=new GameObject("Original atmospheric rooftop backdrop");backdrop.transform.SetParent(root);var rotation=Quaternion.Euler(38,45,0);backdrop.transform.rotation=rotation;backdrop.transform.position=new Vector3(0,0,1.5f)+rotation*Vector3.up*10.2f+rotation*Vector3.forward*35;var tex=Resources.Load<Texture2D>("Chocolate/terrace_sky");var sky=backdrop.AddComponent<SpriteRenderer>();sky.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),tex.width/48f,0,SpriteMeshType.FullRect);sky.sortingOrder=-50;
                CWBox("rooftop stone fascia",new Vector3(0,-.55f,0),new Vector3(16.4f,.8f,12.4f),1);
                foreach(int side in new[]{-1,1})CWBox("low terrace parapet",new Vector3(side*8,.28f,0),new Vector3(.25f,.55f,12),1);
                for(int i=0;i<5;i++)CWModel("IronRailing",new Vector3(-6+i*3,0,5.6f));
                foreach(float x in new[]{-6f,6f})foreach(float z in new[]{-2f,4f})CWModel("FlowerPlanter",new Vector3(x,0,z),0,1.25f);
                CWTable(new Vector3(-3.5f,0,1));CWTable(new Vector3(3.5f,0,1));CWModel("TerraceUmbrella",new Vector3(-4,0,1.8f),0,1);CWModel("TerraceLights",new Vector3(0,0,5.5f));
                CWModel("UpholsteredBench",new Vector3(-1.5f,0,4.5f),0,1.15f,collider:true);
                ChapterAction("CW_TERRACE_VIEW","Порівняти листівку з краєвидом",new Vector3(0,0,3.5f),2.5f);ChapterAction("CW_SECRET_NOTE","Оглянути нішу",new Vector3(5.5f,0,3.3f),2.3f);
                CWPicture("hidden card niche","wrapper",new Vector3(6.3f,1.15f,4),new Vector2(.6f,.4f));
                C2Group("visible terrace down-stair landing",new Vector3(0,0,-5.15f),()=>{
                    Cube("recessed stair landing outline",new Vector3(0,.018f,0),new Vector3(2.7f,.035f,1.65f),C2Dark,false);
                    for(int i=0;i<4;i++)CWBox("visible wooden descending tread",new Vector3(0,.045f,-.58f+i*.37f),new Vector3(2.35f,.04f,.19f),1);
                    foreach(int side in new[]{-1,1}){foreach(float z in new[]{-.6f,.6f})CWBox("stair landing rail post",new Vector3(side*1.45f,.45f,z),new Vector3(.12f,.9f,.12f),1);Limb("warm brass stair handrail",new Vector3(side*1.45f,.9f,-.6f),new Vector3(side*1.45f,.9f,.6f),.045f,C2Brass,root);}
                });
                Portal("chocolate.terrace.down",ActionKind.DoorOut,"Повернутися до кав’ярні",new Vector3(0,0,-5.3f),"ChocolateCafe","chocolate.cafe.up",2);
            }
        }
    }
    public class ChocolateVisual:MonoBehaviour
    {
        public int stage;Renderer[] renderers;
        void Start(){renderers=GetComponentsInChildren<Renderer>();}
        void Update(){var s=GameState.Current;if(s==null||renderers==null)return;int shown=s.chocolateFlags.Contains("RECIPE_COMPLETED")?3:s.chocolateSequence.Count;foreach(var r in renderers)r.enabled=stage==shown;}
    }
}
