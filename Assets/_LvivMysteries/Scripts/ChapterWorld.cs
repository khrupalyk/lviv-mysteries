using UnityEngine;
using TMPro;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static WorldAction ChapterAction(string id,string title,Vector3 position,float range=3.3f)
        {
            var action=Action(id,ActionKind.Chapter,title,position,range);
            var interactable=action.gameObject.AddComponent<LMInteractable>();interactable.actionId=id;interactable.displayName=title;interactable.interactRange=range;return action;
        }
        static void ChapterNpc(string id,string title,Vector3 position,int role)
        {
            var a=ChapterAction(id,title,position);var art=new GameObject("Fictional character");art.transform.SetParent(a.transform,false);art.transform.localScale=Vector3.one*1.3f;art.AddComponent<SpriteRenderer>().sprite=PixelArt.Character(role,4,0);art.AddComponent<ChapterBillboard>();
        }
        static void IllustratedPanel(string id,Vector3 p,Sprite sprite,Transform parent=null,float scale=1)
        {
            var g=new GameObject(id);g.transform.SetParent(parent??root);g.transform.position=p;g.transform.localScale=Vector3.one*scale;g.transform.rotation=Quaternion.Euler(12,0,0);g.AddComponent<SpriteRenderer>().sprite=sprite;
        }
        static void WorldCaption(string text,Vector3 pos,float width=4)
        {
            var g=new GameObject("Caption "+text);g.transform.SetParent(root);g.transform.position=pos;g.transform.rotation=Quaternion.Euler(20,0,0);
            var t=g.AddComponent<TextMeshPro>();t.font=Resources.Load<TMP_FontAsset>("Fonts/LvivUI");t.text=char.IsDigit(text[0])?text.Substring(0,4):text;t.fontSize=char.IsDigit(text[0])?10:3.6f;t.alignment=TextAlignmentOptions.Center;t.color=char.IsDigit(text[0])?PixelArt.Ink:PixelArt.Light;t.rectTransform.sizeDelta=new Vector2(width,1.2f);
        }
        static void CarvedCabinet(Vector3 p,float width=3,bool exhibit=true)
        {
            if(exhibit&&Resources.Load<GameObject>("Chocolate/Models/PharmacyCabinet0")!=null){int variant=Mathf.Abs(Mathf.RoundToInt(p.x/4))%3;CWModel("PharmacyCabinet"+variant,p,0,1.2f,collider:true);return;}
            var wood=Surface("chapter carved walnut",PixelArt.Hex("93613e"),2);var dark=Mat("cabinet recess",PixelArt.Hex("322d34"));var trim=Mat("cabinet brass",PixelArt.Gold);
            Cube("carved cabinet body",p+Vector3.up*2,new Vector3(width,4,.85f),wood);
            Cube("cabinet dark recess",p+new Vector3(0,2.6f,-.47f),new Vector3(width-.35f,2.3f,.1f),dark,false);
            foreach(float y in new[]{.25f,1.35f,2.25f,3.1f,3.85f,4.05f})Cube("cabinet shelf cornice",p+new Vector3(0,y,-.25f),new Vector3(width+.16f,.14f,1.05f),wood,false);
            foreach(int side in new[]{-1,1}){Cube("fluted pilaster",p+new Vector3(side*(width*.5f-.12f),2,-.52f),new Vector3(.23f,3.6f,.22f),trim,false);for(int j=0;j<3;j++)Cube("carved capital",p+new Vector3(side*(width*.5f-.12f),3.75f+j*.09f,-.53f),new Vector3(.45f-j*.07f,.09f,.3f),wood,false);}
            for(int x=0;x<3;x++)for(int y=0;y<2;y++){float at=(x-1)*width*.28f;Cube("apothecary drawer",p+new Vector3(at,.45f+y*.45f,-.5f),new Vector3(width*.25f,.35f,.12f),wood,false);Cube("drawer brass pull",p+new Vector3(at,.45f+y*.45f,-.58f),new Vector3(.18f,.07f,.09f),trim,false);}
            if(exhibit)for(int x=0;x<5;x++)for(int y=0;y<3;y++)
            {
                float at=(x-2)*width*.16f;var jar=Mat("glass jar "+(x+y)%3,PixelArt.Hex((x+y)%3==0?"a7c4bb":(x+y)%3==1?"b58956":"d9c9a2"));
                Round("apothecary jar",p+new Vector3(at,1.65f+y*.86f,-.7f),new Vector3(.23f,.23f,.23f),jar,root);
                Cube("jar label",p+new Vector3(at,1.65f+y*.86f,-.84f),new Vector3(.15f,.15f,.035f),Mat("chapter parchment",PixelArt.Paper),false);
                Round("jar stopper",p+new Vector3(at,1.92f+y*.86f,-.7f),new Vector3(.19f,.04f,.19f),trim,root);
            }
        }
        static void LampProp(Vector3 p,int variant,Transform parent=null)
        {
            parent??=root;var brass=Mat("chapter lamp brass",PixelArt.Gold);var glass=Mat("chapter lamp amber",PixelArt.Hex("efd9a0"));
            Round("lamp foot",p+Vector3.up*.12f,new Vector3(.9f,.12f,.9f),brass,parent);Round("lamp reservoir",p+Vector3.up*.4f,new Vector3(.7f,.2f,.7f),brass,parent);Round("lamp chimney",p+Vector3.up*1.1f,new Vector3(.32f,.6f,.32f),glass,parent);
            Round("lamp crown",p+Vector3.up*1.7f,new Vector3(.55f,.06f,.55f),brass,parent);
            if(variant==1)Round("lamp shade",p+Vector3.up*1.5f,new Vector3(1.1f,.14f,1.1f),brass,parent);
            if(variant==2)foreach(int side in new[]{-1,1})Cube("lantern handle",p+new Vector3(side*.33f,1,0),new Vector3(.08f,1.3f,.08f),brass,false,parent);
        }
        public static void ChapterInterior(Transform parent,SceneKind kind)
        {
            root=parent;float w=kind==SceneKind.Pharmacy?23:kind==SceneKind.GasLamp?22:20;float depth=kind==SceneKind.Pharmacy?17:kind==SceneKind.GasLamp?16:15;
            var wood=Surface("chapter walnut",Color.white,2);var floor=Surface("chapter interior tile "+kind,PixelArt.Hex("c5b697"),3);var plaster=Surface("chapter ivory plaster",PixelArt.Cream,0);var gold=Mat("chapter lamp brass",PixelArt.Gold);
            floor.mainTextureScale=new Vector2(w/2,depth/2);
            Cube("fictional room floor",new Vector3(0,-.16f,0),new Vector3(w,.3f,depth),floor);

            Cube("north exhibition wall",new Vector3(0,2.6f,depth/2),new Vector3(w,5.2f,.4f),plaster);
            foreach(int side in new[]{-1,1}){var g=Cube("foreground wall section",new Vector3(side*w/2,2.5f,0),new Vector3(.4f,5,depth),plaster);g.AddComponent<OcclusionPart>();}
            Cube("front cutaway wall",new Vector3(0,.35f,-depth/2),new Vector3(w,.7f,.3f),wood);
            foreach(float y in new[]{.4f,4.5f,4.9f})Cube("carved room cornice",new Vector3(0,y,depth/2-.25f),new Vector3(w,.18f,.35f),wood,false);
            for(int x=-8;x<=8;x+=4){CarvedCabinet(new Vector3(x,0,depth/2-.9f),3,kind==SceneKind.Pharmacy);}
            WorldCaption("ВИСТАВКОВА ЗАЛА",new Vector3(0,4.2f,depth/2-.7f),12);
            string place=kind==SceneKind.Pharmacy?"pharmacy":kind==SceneKind.GasLamp?"gaslamp":"archive";
            Portal(place+".exit",ActionKind.DoorOut,"Повернутися на вулицю",new Vector3(0,0,-6),"OldTown","town."+place,2.6f);
            Cube("entry runner",new Vector3(0,.025f,-4.7f),new Vector3(2.4f,.03f,4),Mat("chapter burgundy",PixelArt.Brick),false);
            if(kind==SceneKind.Pharmacy)
            {
                ChapterNpc("HALYNA","Поговорити з Галиною",new Vector3(-6,0,-3),3);
                string[] ids={"SIGN","REGISTER","MUSEUM_LABEL"};string[] labels={"1735 · ВИВІСКА","1775 · ТОРГІВЛЯ","1966 · МУЗЕЙ"};
                for(int i=0;i<3;i++)
                {
                    var p=new Vector3(-6+i*5.5f,0,1);Cube("date exhibition counter",p+Vector3.up*.8f,new Vector3(2.5f,1.6f,1.2f),wood);Cube("brass exhibit rim",p+Vector3.up*1.65f,new Vector3(2.7f,.12f,1.4f),gold,false);
                    Cube("date evidence parchment",p+new Vector3(0,1.75f,-.12f),new Vector3(1.8f,.1f,.8f),Mat("chapter parchment",PixelArt.Paper),false);
                    ChapterAction(ids[i],"Оглянути: "+labels[i],p+Vector3.back*1.4f);WorldCaption(labels[i],p+new Vector3(0,2.5f,-.7f),4);
                }
                var scales=new Vector3(-7,1.75f,1);Cube("scales upright",scales+Vector3.up*.5f,new Vector3(.1f,1,.1f),gold,false);Cube("scales crossbar",scales+Vector3.up*.9f,new Vector3(1.3f,.1f,.1f),gold,false);foreach(int side in new[]{-1,1}){Cube("scale chain",scales+new Vector3(side*.55f,.6f,0),new Vector3(.04f,.6f,.04f),gold,false);Round("scale pan",scales+new Vector3(side*.55f,.3f,0),new Vector3(.6f,.04f,.6f),gold,root);}
                ChapterAction("SECRET_CABINET","Оглянути таємну шафу",new Vector3(7,0,4.4f));
                var page=Cube("revealed cabinet page",new Vector3(7,2.3f,6.65f),new Vector3(1.2f,1.5f,.08f),Mat("chapter parchment",PixelArt.Paper),false);page.AddComponent<ChapterVisual>().part=-2;
            }
            else if(kind==SceneKind.GasLamp)
            {
                ChapterNpc("LAMP_KEEPER","Поговорити з майстром",new Vector3(-7,0,-3),2);
                ChapterAction("HISTORY_PANEL","Оглянути панель про 1853 рік",new Vector3(-7,0,2));WorldCaption("1853 · ГАСОВА ЛАМПА",new Vector3(-7,3,3),5);
                for(int i=0;i<3;i++)LampProp(new Vector3(-7+i*2,1.5f,5.4f),i);
                string[] ids={"LAMP","MIRROR","STENCIL"};string[] labels={"Лампа","Дзеркало","Трафарет"};
                for(int i=0;i<3;i++)
                {
                    var p=new Vector3(-3.5f+i*3.5f,0,i==1?2:0);Cube("rotation pedestal",p+Vector3.up*.6f,new Vector3(1.6f,1.2f,1.6f),wood);
                    var rotating=new GameObject("Visible rotation "+ids[i]).transform;rotating.SetParent(root);rotating.position=p+Vector3.up*1.3f;rotating.gameObject.AddComponent<ChapterVisual>().part=i;
                    if(i==0){LampProp(rotating.position,0,rotating);Cube("asymmetric lamp nozzle",rotating.position+new Vector3(.6f,.35f,0),new Vector3(.7f,.13f,.2f),gold,false,rotating);}
                    else {Cube("rotation brass frame",rotating.position+Vector3.up*.8f,new Vector3(1.6f,1.8f,.15f),gold,false,rotating);Cube(i==1?"polished mirror":"fictional stencil",rotating.position+new Vector3(0,.8f,-.1f),new Vector3(1.3f,1.5f,.1f),Mat(i==1?"mirror blue":"stencil dark",i==1?PixelArt.Hex("9bbbc2"):PixelArt.Ink),false,rotating);}
                    for(int j=0;j<=i;j++)Cube("target quarter-turn notch",p+new Vector3(-.3f+j*.3f,1.15f,-.83f),new Vector3(.12f,.2f,.08f),gold,false);
                    ChapterAction(ids[i],labels[i]+" · повернути",p+Vector3.back*1.5f,2.8f);
                }
                Cube("projection screen",new Vector3(2.5f,2.9f,6.7f),new Vector3(5,3.6f,.2f),Mat("projection vellum",PixelArt.Paper),false);
                var projection=new GameObject("Restored dragon projection");projection.transform.SetParent(root);projection.transform.position=new Vector3(2.5f,3,6.5f);projection.transform.rotation=Quaternion.Euler(0,180,0);projection.transform.localScale=Vector3.one*1.3f;projection.AddComponent<SpriteRenderer>().sprite=ChapterArt.Archival(3);projection.AddComponent<ChapterVisual>().part=-1;
                ChapterAction("PROJECTION","Перевірити проєкцію",new Vector3(5.5f,0,3.8f));
            }
            else
            {
                Cube("archive oak table",new Vector3(0,1,1.5f),new Vector3(6,.3f,2.8f),wood);foreach(int x in new[]{-2,2})foreach(int z in new[]{1,2})Cube("archive turned legs",new Vector3(x,.5f,z),new Vector3(.25f,1,.25f),wood);
                Cube("book leather cover",new Vector3(0,1.23f,1.3f),new Vector3(2.4f,.18f,1.8f),Mat("book leather",PixelArt.Brick),false);
                var pages=Cube("restored golden book pages",new Vector3(0,1.36f,1.3f),new Vector3(2.2f,.08f,1.6f),gold,false);pages.AddComponent<ChapterVisual>().part=-3;
                ChapterAction("BOOK_ARCHIVE","Відкрити Книгу легенд",new Vector3(0,0,-.5f));
                for(int i=0;i<4;i++)IllustratedPanel("archival collection "+i,new Vector3(-6+i*4,3.1f,6.25f),ChapterArt.Archival(i),null,1.2f);
                LampProp(new Vector3(-2.5f,1.2f,1.5f),1);LampProp(new Vector3(2.5f,1.2f,1.5f),2);
            }
        }
        static void ChapterFront(Vector3 origin,float yaw,float width,int variant)
        {
            var parent=new GameObject("Authored mission frontage "+variant).transform;parent.SetParent(root);parent.position=origin;parent.rotation=Quaternion.Euler(0,yaw,0);parent.gameObject.AddComponent<OcclusionPart>();
            var pale=Surface("mission stone "+variant,PixelArt.Hex(variant==0?"bdb6a1":variant==1?"d5c5aa":"c18476"),0);var trim=Mat("mission limestone",PixelArt.Cream);var dark=Mat("mission oak portal",PixelArt.Hex("483638"));
            GameObject D(string name,Vector3 pos,Vector3 size,Material mat){var g=Cube(name,parent.TransformPoint(pos),size,mat,false,parent);g.transform.rotation=parent.rotation;return g;}
            D("authored wall skin",new Vector3(0,6,-.18f),new Vector3(width,12,.2f),pale);
            foreach(float y in new[]{.5f,3.6f,7.7f,11.8f})D("sculpted stone course",new Vector3(0,y,-.35f),new Vector3(width+.2f,.22f,.4f),trim);
            for(int floor=0;floor<(variant==2?4:3);floor++)for(float x=-width/2+1.4f;x<width/2-1;x+=variant==2?2.1f:3.2f)
            {if(floor==0&&Mathf.Abs(x)<2)continue;D("frontage window casing",new Vector3(x,2+floor*(variant==2?3.1f:4),-.37f),new Vector3(1.8f,2.5f,.24f),trim);D("dark timber window",new Vector3(x,2+floor*(variant==2?3.1f:4),-.54f),new Vector3(1.45f,2.15f,.15f),dark);D("warm glass",new Vector3(x,2+floor*(variant==2?3.1f:4),-.65f),new Vector3(1.12f,1.8f,.06f),Mat("mission window amber",PixelArt.Hex("c3a779")));D("window transom",new Vector3(x,2.2f+floor*(variant==2?3.1f:4),-.72f),new Vector3(1.18f,.13f,.08f),trim);}
            D("deep oak entry",new Vector3(0,1.8f,-.51f),new Vector3(2.5f,3.6f,.25f),dark);foreach(int side in new[]{-1,1})D("stone portal pier",new Vector3(side*1.55f,1.8f,-.61f),new Vector3(.5f,3.6f,.55f),trim);D("portal lintel",new Vector3(0,3.7f,-.66f),new Vector3(3.8f,.5f,.6f),trim);
            D("inviting doorway light",new Vector3(.28f,1.7f,-.7f),new Vector3(1.1f,2.9f,.08f),Mat("doorway candle",PixelArt.Hex("bb985c")));
            if(variant==0){foreach(int side in new[]{-1,1}){var p=parent.TransformPoint(new Vector3(side*2.3f,3,-.72f));var g=Round("original pharmacy medallion",p,new Vector3(.85f,.12f,.85f),trim,parent);g.transform.rotation=parent.rotation*Quaternion.Euler(90,0,0);}}
            if(variant==1){LampProp(parent.TransformPoint(new Vector3(-2.1f,.5f,-1)),2,parent);D("lantern sign bracket",new Vector3(2.4f,3.5f,-1),new Vector3(.12f,.15f,1.8f),dark);}
            if(variant==2)IllustratedPanel("original dragon relief",parent.TransformPoint(new Vector3(0,7,-.7f)),ChapterArt.Archival(3),parent,1.4f);
        }
        static void ChapterStreets(GeoWorld geo)
        {
            ChapterFront(new Vector3(68,0,96.6f),-14,18,0);ChapterFront(new Vector3(13,0,152.2f),172,13,1);ChapterFront(new Vector3(210,0,-88.4f),166,7,2);
            Portal("town.pharmacy",ActionKind.DoorIn,"Увійти до аптеки-музею",new Vector3(68,0,91),"Pharmacy","pharmacy.entry",4);
            Portal("town.gaslamp",ActionKind.DoorIn,"Увійти до Гасової лямпи",new Vector3(13,0,157),"GasLamp","gaslamp.entry",4);
            Portal("town.archive",ActionKind.DoorIn,"Увійти до архіву",new Vector3(210,0,-83),"DragonArchive","archive.entry",3.5f);
            ChapterNpc("ORYSIA","Поговорити з фотографкою Орисею",new Vector3(52,0,8),3);
            ChapterNpc("DRAGON_KEEPER","Поговорити з доглядачем",new Vector3(191,0,-92),2);
            ChapterAction("FORMER_SITE","Оглянути колишній Дім легенд",new Vector3(211,0,-85),3);
            for(int i=0;i<4;i++){var p=new Vector3(195+i*3.8f,0,-90+i);Cube("original archive exhibit stand",p+Vector3.up*.8f,new Vector3(.15f,1.6f,.15f),Mat("exhibit bronze",PixelArt.Ink),false);IllustratedPanel("original archival illustration "+i,p+Vector3.up*2,ChapterArt.Archival(i));ChapterAction("PHOTO_"+ChapterQuest.PhotoOrder[i],"Оглянути ілюстрацію",p,2.8f);}
            var wood=Surface("chapter walnut",Color.white,2);var cart=new Vector3(49,0,-21);Cube("bookseller cart",cart+Vector3.up*.85f,new Vector3(2.8f,1.1f,1.6f),wood);for(int i=0;i<6;i++)Cube("secondhand book stack",cart+new Vector3(-1+i*.37f,1.55f+(i%3)*.08f,0),new Vector3(.3f,.3f,.9f),Mat("book color "+i,PixelArt.Hex(i%2==0?"8a6557":"718776")),false);
            foreach(var poi in geo.pois)if(poi.id.StartsWith("fountain.")){string n=poi.id.Substring(9);int index=System.Array.FindIndex(ChapterQuest.FountainOrder,x=>x.ToLowerInvariant()==n);IllustratedPanel("Fictional fountain emblem",new Vector3(poi.x+2,1.4f,poi.z-2.5f),ChapterArt.Emblem(index),null,.65f);}
        }
    }
}
