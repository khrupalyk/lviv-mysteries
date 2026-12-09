using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{

    public static partial class WorldBuilder
    {
        struct C2FootprintBounds {public GeoBuilding building;public float minX,maxX,minZ,maxZ;}
        static GeoWorld clearWorld;
        static C2FootprintBounds[] clearBounds;
        static readonly Vector2[] clearOffsets={Vector2.zero,new Vector2(1,1),new Vector2(-1,1),new Vector2(1,-1),new Vector2(-1,-1)};
        static bool C2Inside(float x,float z,float[] p)
        {
            bool inside=false;for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;if((p[i+1]>z)!=(p[j+1]>z)&&x<(p[j]-p[i])*(z-p[i+1])/(p[j+1]-p[i+1])+p[i])inside=!inside;}return inside;
        }
        static bool C2Clear(Vector3 p,float margin=1)
        {
            if(clearWorld!=activeGeography){
                clearWorld=activeGeography;clearBounds=new C2FootprintBounds[clearWorld.buildings.Length];
                for(int i=0;i<clearBounds.Length;i++){var b=clearWorld.buildings[i];var bounds=new C2FootprintBounds{building=b,minX=float.MaxValue,minZ=float.MaxValue,maxX=float.MinValue,maxZ=float.MinValue};
                    for(int v=0;v<b.points.Length;v+=2){bounds.minX=Mathf.Min(bounds.minX,b.points[v]);bounds.maxX=Mathf.Max(bounds.maxX,b.points[v]);bounds.minZ=Mathf.Min(bounds.minZ,b.points[v+1]);bounds.maxZ=Mathf.Max(bounds.maxZ,b.points[v+1]);}clearBounds[i]=bounds;
                }
            }
            foreach(var bounds in clearBounds){
                if(p.x+margin<bounds.minX||p.x-margin>bounds.maxX||p.z+margin<bounds.minZ||p.z-margin>bounds.maxZ)continue;
                var b=bounds.building;
                foreach(var offset in clearOffsets){float x=p.x+offset.x*margin,z=p.z+offset.y*margin;if(!C2Inside(x,z,b.points))continue;
                    bool hole=false;foreach(var ring in b.holes??Array.Empty<GeoRing>())if(C2Inside(x,z,ring.points)){hole=true;break;}if(!hole)return false;
                }
            }return true;
        }
        static void ChapterTwoStreets(GeoWorld geo)
        {
            var place=ChapterTwoMap.Place("LV_FEDOROV_MARKET");var center=place.Position;center.y=0;
            var fedorovLandmark=C2Group("Fedorov original bronze landmark",center,C2Fedorov);
            var occupied=new List<Vector3>();
            for(int i=0;i<12;i++){
                float angle=i*Mathf.PI/6;var desired=center+new Vector3(Mathf.Cos(angle)*10,0,Mathf.Sin(angle)*9);var selected=desired;float score=float.PositiveInfinity;
                for(int x=-24;x<=24;x+=3)for(int z=-24;z<=24;z+=3){var p=center+new Vector3(x,0,z);if(new Vector2(x,z).magnitude<6.2f||!C2Clear(p,2)||occupied.Exists(o=>Vector3.Distance(o,p)<5))continue;float d=(desired-p).sqrMagnitude;if(d<score){selected=p;score=d;}}
                if(float.IsPositiveInfinity(score))throw new Exception("No clear market stall position "+i);occupied.Add(selected);int variant=i;C2Group("Fedorov market stall "+i,selected,()=>C2Stall(variant),i%2==0?0:90);
            }
            var trees=new List<Vector3>();
            for(int i=0;i<3;i++){var desired=center+new Vector3(i==0?-11:10,0,i==2?-10:7);var selected=Vector3.zero;float score=float.PositiveInfinity;
                for(int x=-18;x<=18;x+=2)for(int z=-18;z<=18;z+=2){var p=center+new Vector3(x,0,z);if(new Vector2(x,z).magnitude<8||!C2Clear(p,1.2f)||occupied.Exists(o=>Vector3.Distance(o,p)<3.4f)||trees.Exists(o=>Vector3.Distance(o,p)<7))continue;float cost=(p-desired).sqrMagnitude;if(cost<score){score=cost;selected=p;}}
                if(!float.IsPositiveInfinity(score)){trees.Add(selected);C2Tree(selected,i,.88f);}
            }
            var fedorovInspection=C2Inspect("map.fedorov","LV_FEDOROV_MARKET",WorldDisplayNames.BookMarket,"Біля пам’ятника — книжкові столи, платівки та листівки. Остап знає, де шукати обкладинки зі спільним листком.",center+new Vector3(0,0,-4)).GetComponent<MapInspection>();
            fedorovInspection.viewTarget=fedorovLandmark;fedorovInspection.viewYawOffset=180;fedorovInspection.viewButtonTitle="ОГЛЯНУТИ ПАМ’ЯТНИК";
            for(int i=0;i<3;i++)C2Npc("map.bookseller."+i,"LV_FEDOROV_MARKET",new[]{"Остап · букініст","Дарина · продавчиня","Мирон · колекціонер і фотограф"}[i],occupied[i*4]+new Vector3(0,0,-2),i+1,"У кожної старої книжки — своя подорож. Придивись до обкладинок: маленька деталь може поєднати три різні історії.");
            C2MarketMissions(occupied);
            for(int i=0;i<4;i++){var p=center+new Vector3(-18+i*12,0,20);if(C2Clear(p,1))CWModel("FlowerPlanter",p,0,1.1f);}
            foreach(var loc in ChapterTwoMap.Locations){
                if(!loc.enabled||loc.area!="OldTown"||!ChapterTwoMap.IsScene(loc.scene)||loc.scene=="OperaPlaza")continue;
                var threshold=loc.id=="LV_ARSENAL"?loc.Wall+Quaternion.Euler(0,loc.yaw,0)*Vector3.forward*.85f+Vector3.up*1.4f:loc.Position;
                Portal("entry."+loc.id,ActionKind.DoorIn,"Увійти: "+loc.title,threshold,loc.scene,"ch2.entry",3.5f);
            }
            Portal("ch2.lychakiv.depart",ActionKind.DoorIn,"Перейти до Личакова · публічний вхід",LychakivArchiveMap.Details.townGate.Position,LychakivArchiveMap.Area,"ch2.entry",4);C2Wayfinding(LychakivArchiveMap.Details.townGate.Position+Vector3.right*3);
            Portal("ch2.park.depart",ActionKind.DoorIn,"Перейти до Стрийського парку",StryiskyiParkMap.Details.townGate.Position,StryiskyiParkMap.Scene,"ch2.entry",4);C2Wayfinding(StryiskyiParkMap.Details.townGate.Position+Vector3.right*3);
            Portal("ch2.museum.depart",ActionKind.DoorIn,"Перейти до Шевченківського гаю",FolkMuseumMap.Details.townGate.Position,FolkMuseumMap.Area,"ch2.entry",4);C2Wayfinding(FolkMuseumMap.Details.townGate.Position+Vector3.right*3);
            Portal("ch2.highcastle.depart",ActionKind.DoorIn,"До парку Високий Замок",HighCastleMap.Details.townGate.Position,HighCastleMap.Scene,"ch2.entry",4);C2Wayfinding(HighCastleMap.Details.townGate.Position+Vector3.right*3);
            Portal("ch2.west.depart",ActionKind.DoorIn,"До Будинку вчених · західні вулиці",ChapterTwoMap.TownWestGate,"WesternCenter","ch2.entry",4);C2Wayfinding(ChapterTwoMap.TownWestGate+Vector3.forward*3);
            var diana=ChapterTwoMap.Place("LV_DIANA_CAFE").Position;
            for(int i=0;i<3;i++){var p=diana+new Vector3(8+i*4,0,-1);p.y=0;C2ContactShadow(p,new Vector2(4,3.5f));CWTable(p);}
            C2Npc("map.diana.barista","LV_DIANA_CAFE","Ірина · бариста",diana+new Vector3(9,0,-3),3,"Зупинися біля Діани на філіжанку. Ірина помітила дещо на одному з трьох столиків.");
            C2DianaMissions(diana);
            var koliy=ChapterTwoMap.Place("LV_KOLIY").Position;
            C2Group("Koliy contextual reading stand",koliy+new Vector3(4,0,0),()=>{Cube("archive reading stand",new Vector3(0,.9f,0),new Vector3(2,1.8f,.65f),C2Wood);C2Picture("fictional archive illustration",new Vector3(0,1.7f,-.38f),new Vector2(1.5f,1),7,180);});
            C2Inspect("map.koliy","LV_KOLIY","Площа Коліївщини","Місце пам’яті й історії єврейського кварталу. Меморіальні об’єкти лишаються недоторканими. Ігрові листи та персонажі — вигадані.",koliy+new Vector3(4,0,-1.7f));
            C2KoliyMissions();
            C2Mytna();
            C2Inspect("map.andreolli.east","LV_ANDREOLLI","Пасаж · вхід із Ринку","Пасаж Андреоллі з’єднує дві вулиці. Усередині проходу знайдеш вхід до кафе «На бамбетлі».",new Vector3(-63.4f,0,7.6f),2.5f);
            C2Inspect("map.andreolli.west","LV_ANDREOLLI","Пасаж · західний вихід","Цим проходом можна повернутися до площі Ринок. Вхід до кафе — усередині пасажу.",new Vector3(-145,0,-16.8f),2.5f);
            Portal("ch2.opera.depart",ActionKind.DoorIn,"Прогулятися до Опери",ChapterTwoMap.TownOperaGate,"OperaPlaza","ch2.entry",4);
            StreetLight(ChapterTwoMap.TownOperaGate+Vector3.right*3);
            C2Wayfinding(ChapterTwoMap.TownOperaGate+Vector3.right*2.8f);
        }
        static void C2Mytna()
        {
            var nozzle=Array.Find(activeGeography.pois,x=>x.id=="mytna.fountain");var p=new Vector3(nozzle.x,0,nozzle.z);
            C2Group("Mytna dry fountain",p,()=>{
                Cube("dry fountain granite paving",new Vector3(0,.1f,0),new Vector3(10,.12f,10),Mat("Mytna warm paving",PixelArt.Hex("b6aca0")),false);
                for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){Profile("dry flush nozzle",new Vector3(x*1.6f,.17f,z*1.6f),new[]{new Vector2(.16f,0),new Vector2(0,0)},C2Brass,root,8);}
                foreach(int side in new[]{-1,1}){C2StreetBench(new Vector3(side*7,0,0),side*90,1.1f);CWModel("FlowerPlanter",new Vector3(side*7,0,5),0,1.4f);}
            });
            C2Inspect("map.mytna","LV_MYTNA","Митна · сухий фонтан","Поглянь на сухий фонтан. Його ритм можна відтворити й без води.",p+Vector3.back*6,3);
            C2MytnaMission();
        }
        static void C2RoomShell(float width,float depth,bool brick)
        {
            C2Floor(width,depth,!brick);C2ContactShadow(new Vector3(0,0,depth/2-.3f),new Vector2(width*1.2f,3));
            var plaster=Mat("ChapterTwo warm lime plaster",PixelArt.Cream,PixelArt.Painted(0));var masonry=Mat("ChapterTwo painted brick",Color.white,PixelArt.ChapterPaint(0));
            Cube("plaster wall",new Vector3(0,2.8f,depth/2),new Vector3(width,5.6f,.3f),brick?masonry:plaster);
            var east=Cube("plaster wall",new Vector3(width/2,2.8f,0),new Vector3(.3f,5.6f,depth),plaster);east.AddComponent<OcclusionPart>();
            var saved=root;root=east.transform;
            // Parent with worldPositionStays avoids inheriting the wall cube scale.
            var trim=new GameObject("east wall trim").transform;trim.SetParent(saved,false);root=trim;
            foreach(float y in new[]{.15f,1.5f,5.12f,5.45f})Cube("east carved cornice",new Vector3(width/2-.2f,y,0),new Vector3(.3f,.14f,depth),C2Wood,false);
            for(int i=0;i<(int)(depth/2);i++)PaintedPanel("east walnut panelling",new Vector3(width/2-.19f,.8f,-depth/2+1+i*2),Quaternion.Euler(0,-90,0),new Vector2(1.92f,1.4f),PixelArt.ChapterPaint(1),root);
            trim.SetParent(east.transform,true);root=saved;if(brick)C2InteriorWindowWall(east.transform,width,depth);
            Cube("front cutaway skirting",new Vector3(0,.3f,-depth/2),new Vector3(width,.6f,.3f),C2Wood);Cube("side cutaway skirting",new Vector3(-width/2,.3f,0),new Vector3(.3f,.6f,depth),C2Wood);
            for(int i=0;i<Mathf.FloorToInt(width/2);i++)PaintedPanel("carved walnut wall panelling",new Vector3(-width/2+1+i*2,.8f,depth/2-.19f),Quaternion.Euler(0,180,0),new Vector2(1.92f,1.4f),PixelArt.ChapterPaint(1),root);
            foreach(float y in new[]{.15f,1.5f,5.12f,5.45f})Cube("room carved cornice",new Vector3(0,y,depth/2-.2f),new Vector3(width,.14f,.3f),C2Wood,false);
            for(int i=-1;i<=1;i++)CWModel("Lantern",new Vector3(i*(width/2-1.5f),3.5f,depth/2-.5f),0,.7f);
            foreach(int side in new[]{-1,1})CWModel("FlowerPlanter",new Vector3(side*(width/2-1),0,-depth/2+1),0,1.1f);
            var lamp=new GameObject("Static amber room fill");lamp.transform.SetParent(root);lamp.transform.position=new Vector3(0,3,2);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.69f,.37f);light.intensity=1.3f;light.range=11;light.shadows=UnityEngine.LightShadows.None;
        }
        static void C2Virmenka()
        {
            C2RoomShell(20,14,true);C2RoomFinishing(20,14,true);
            for(int i=0;i<3;i++)CWModel("FittedCabinet"+(i%3),new Vector3(-7+i*2.65f,0,6),0,1.15f,collider:true);
            C2Group("sand brewing walnut counter",new Vector3(-4.5f,0,3.6f),()=>{
                Cube("carved counter body",new Vector3(0,.8f,0),new Vector3(7,1.6f,1.5f),C2Wood);
                Cube("counter stone lip",new Vector3(0,1.65f,0),new Vector3(7.2f,.16f,1.65f),C2Stone,false);
                C2CounterCarving();
                Cube("copper sand tray rim",new Vector3(.8f,1.77f,0),new Vector3(2.2f,.15f,1.1f),C2Brass,false);
                Cube("warm sand",new Vector3(.8f,1.86f,0),new Vector3(1.95f,.04f,.85f),Mat("golden coffee sand",PixelArt.Hex("c3a273")),false);
                for(int i=0;i<3;i++){var p=new Vector3(.2f+i*.6f,1.9f,0);Profile("copper cezve",p,new[]{new Vector2(.16f,0),new Vector2(.2f,.1f),new Vector2(.12f,.38f),new Vector2(.17f,.42f)},C2Brass,root,10);Limb("cezve handle",p+new Vector3(.13f,.32f,0),p+new Vector3(.52f,.53f,0),.06f,C2Dark,root);}
                CWModel("CopperUrn",new Vector3(-2.5f,1.73f,0),0,.85f);CWModel("CafeCup",new Vector3(2.7f,1.73f,0),0,.8f);
            });
            for(int row=0;row<2;row++)for(int col=0;col<3;col++)C2Table(new Vector3(-5.8f+col*5.6f,0,-3.5f+row*3.3f));
            for(int row=0;row<2;row++){
                float y=2.6f+row*1.5f;Limb("photo wall cord",new Vector3(.3f,y+.6f,6.62f),new Vector3(8.7f,y+.6f,6.62f),.035f,C2Dark,root);
                for(int i=0;i<4;i++){float x=1.3f+i*2.1f;C2Picture("Virmenka fictional illustrated memory "+row+"."+i,new Vector3(x,y,6.72f),new Vector2(1.45f,1.05f),(i+row)%3==0?12:i%2==0?7:4,180,row==0&&i<3?VirmenkaMissionArt.Texture(i):null);Cube("wooden picture peg",new Vector3(x,y+.6f,6.56f),new Vector3(.12f,.28f,.1f),C2Wood,false);}
            }
            C2Npc("map.virmenka.barista","LV_VIRMENKA","Софія · бариста",new Vector3(-2.5f,0,2.15f),3,"Кава поволі гріється в піску. Поглянь на ілюстрації на стіні, а потім розпитай Романа про його візит.");
            C2Npc("map.virmenka.regular","LV_VIRMENKA","Роман · відвідувач",new Vector3(7.8f,0,-.5f),2,"На стіні — спогади про місто. Придивись до арок і старих дахів.");
            C2Inspect("map.virmenka.photos","LV_VIRMENKA","Ілюстровані спогади", "Ілюстровані спогади до справи. Чашки, пара й погода допоможуть відновити порядок візитів.",new Vector3(5.5f,0,4.8f));
            C2VirmenkaArt14();C2VirmenkaMissions();
        }
        static void C2Dzyga()
        {
            C2RoomShell(20,14,false);C2RoomFinishing(20,14,false);
            for(int i=0;i<6;i++){int tile=8+i;C2Picture("Dzyga original work "+i,new Vector3(-8+i*3.15f,3,6.78f),new Vector2(2.15f,2.4f),tile);Cube("gallery track spotlight",new Vector3(-8+i*3.15f,5,6.1f),new Vector3(.3f,.3f,.55f),C2Dark,false);C2Inspect("map.gallery.art."+i,"LV_DZYGA","Авторська робота "+(i+1),"Придивись до кольорів і ліній. Поряд із картинами є порожня рама.",new Vector3(-8+i*3.15f,0,4.5f),2);}
            for(int i=0;i<6;i++)C2Arch(new Vector3(-8+i*3.15f,0,6.38f),1.3f,3.8f,.22f,root,C2Stone);
            Cube("gallery track rail",new Vector3(0,5.2f,5.8f),new Vector3(19,.1f,.1f),C2Dark,false);
            C2Group("empty exhibition frame",new Vector3(9.72f,3,1),()=>{
                Cube("empty linen backing",Vector3.zero,new Vector3(2.1f,2.5f,.08f),Mat("unpainted canvas",PixelArt.Hex("c4bbab")),false);
                foreach(int side in new[]{-1,1}){Cube("empty frame vertical rail",new Vector3(side*1.15f,0,.07f),new Vector3(.2f,2.9f,.2f),C2Wood,false);Cube("empty frame horizontal rail",new Vector3(0,side*1.35f,.07f),new Vector3(2.5f,.2f,.2f),C2Wood,false);}
            },-90);
            CWModel("ServiceCounter",new Vector3(-7,0,-2),0,1,collider:true);CWModel("UpholsteredBench",new Vector3(1,0,0),0,1.25f,collider:true);CWModel("UpholsteredBench",new Vector3(5,0,0),0,1.25f,collider:true);
            C2Npc("map.dzyga.curator","LV_DZYGA","Леся · кураторка",new Vector3(-5,0,-1.5f),3,"Мистецтво починається з уважного погляду. Порожня рама теж може щось підказати.");
            C2DzygaArt14();C2DzygaMissions();
        }
        static void C2Courtyard()
        {
            C2Floor(24,20,true);var stucco=Mat("courtyard warm plaster",PixelArt.Hex("ddcfb0"),PixelArt.Painted(0));
            var rear=Cube("courtyard rear masonry",new Vector3(0,6.4f,10),new Vector3(24,12.8f,.5f),stucco);CourtyardCutaway(rear.transform,Vector3.forward);
            for(int tier=0;tier<3;tier++){
                var previousTierRoot=root;var layer=new GameObject("courtyard rear arcade cutaway "+tier).transform;layer.SetParent(root,false);root=layer;
                float y=tier*4.1f;Cube("arcade projecting walkway",new Vector3(0,y+(tier==0?.035f:.15f),7.8f),new Vector3(24,tier==0?.07f:.3f,3.9f),C2Stone);
                for(int bay=0;bay<6;bay++){float x=-10+bay*4;C2Arch(new Vector3(x,y,6),1.65f,2.1f,.55f,root,C2Stone);C2ArcadeSpandrel(new Vector3(x,y,6));C2Column(new Vector3(x-1.9f,y,6),2.1f,.23f);PaintedPanel("courtyard recessed door",new Vector3(x,y+1.4f,9.69f),Quaternion.Euler(0,180,0),new Vector2(1.5f,2.7f),PixelArt.Painted(7),root);C2CourtyardBayArt14(x,y);}
                C2Column(new Vector3(11.9f,y,6),2.1f,.23f);
                if(tier>0)for(int i=0;i<30;i++)Profile("stone arcade baluster",new Vector3(-11.6f+i*.8f,y+.3f,5.85f),new[]{new Vector2(.13f,0),new Vector2(.09f,.22f),new Vector2(.14f,.5f),new Vector2(.07f,.8f)},C2Stone,root,6);
                if(tier>0)for(int pot=0;pot<6;pot++)CWModel("FlowerPlanter",new Vector3(-10+pot*4,y+.35f,6.4f),0,.55f);
                if(tier>0)Cube("balustrade coping",new Vector3(0,y+1.15f,5.85f),new Vector3(24,.15f,.35f),C2Stone,false);CourtyardCutaway(root,Vector3.forward);root=previousTierRoot;
            }
            C2Inspect("map.courtyard.rear-gallery","LV_ITALIAN_COURTYARD","Нижня аркова галерея","Пройди під аркадами. З рівня подвір’я добре видно ритм усіх трьох ярусів.",new Vector3(2,0,8),1.8f);
            C2Inspect("map.courtyard.east-gallery","LV_ITALIAN_COURTYARD","Галерея вздовж подвір’я","Балюстради й рослини обрамляють верхні галереї. Прогулянка триває на рівні подвір’я.",new Vector3(10,0,0),1.2f);
            // Second arcade wing is authored as a matching rotated module.
            C2Group("courtyard east arcade",new Vector3(8,0,0),()=>{
                for(int tier=0;tier<3;tier++){var previousTierRoot=root;var layer=new GameObject("courtyard east arcade cutaway "+tier).transform;layer.SetParent(root,false);root=layer;float y=tier*4.1f;Cube("side gallery floor",new Vector3(0,y+(tier==0?.035f:.15f),1.8f),new Vector3(14,tier==0?.07f:.3f,3.9f),C2Stone);for(int bay=0;bay<3;bay++){float x=-4+bay*4;C2Arch(new Vector3(x,y,0),1.65f,2.1f,.55f,root,C2Stone);C2ArcadeSpandrel(new Vector3(x,y,0));C2Column(new Vector3(x-1.9f,y,0),2.1f,.23f);}C2Column(new Vector3(5.9f,y,0),2.1f,.23f);C2CourtyardEastArt14(y);CourtyardCutaway(root,Vector3.right);root=previousTierRoot;}
            },90);
            // One perimeter seating area leaves the entrance-to-viewpoint lane open.
            C2Table(new Vector3(-8.5f,0,-3.8f));
            C2Group("courtyard lion sculpture",new Vector3(-7,0,2.5f),()=>{Cube("lion display plinth",new Vector3(0,.4f,0),new Vector3(1.8f,.8f,2),C2Stone);Carved("lion reclining torso",new Vector3(0,1.4f,0),new Vector3(1.1f,.9f,1.8f),C2Stone,root);Carved("lion mane",new Vector3(0,1.9f,-.65f),new Vector3(1.2f,1.3f,1),C2Stone,root);Carved("lion muzzle",new Vector3(0,1.75f,-1.16f),new Vector3(.6f,.5f,.4f),C2Stone,root);foreach(int s in new[]{-1,1})Carved("lion forepaw",new Vector3(s*.4f,.95f,-.75f),new Vector3(.4f,.4f,.9f),C2Stone,root);});
            CWModel("FlowerPlanter",new Vector3(-10.5f,0,4),0,1.05f);
            C2Inspect("map.courtyard","LV_ITALIAN_COURTYARD","Три яруси аркад","Аркади над подвір’ям формують три видимі яруси. Зістав їхні лінії на світлині, не сходячи з подвір’я.",new Vector3(0,0,3));
            C2CourtyardGroundArt14();C2CourtyardMissions();
        }
        static void C2Bambetli()
        {
            C2RoomShell(16,14,true);C2RoomFinishing(16,14,true);CWModel("FittedCabinet1",new Vector3(-5,0,6),0,1.2f,collider:true);CWModel("ServiceCounter",new Vector3(-5,0,3.8f),0,1.1f,collider:true);
            C2StorageBench(new Vector3(4.5f,0,5.4f));
            for(int i=0;i<3;i++)C2Picture("passage original postcard "+i,new Vector3(-1+i*2.5f,3.5f,6.77f),new Vector2(1.5f,1.8f),i%2==0?7:4);
            C2Table(new Vector3(-4,0,-1));C2Table(new Vector3(3,0,-1));C2Table(new Vector3(3,0,2.4f));
            C2Npc("map.bambetli.host","LV_ANDREOLLI","Марко · господар",new Vector3(-3,0,2),2,"Бамбетль — лавка для відпочинку. Придивись до різьби: там є слід до листівки.");
            C2Inspect("map.bambetli.bench","LV_ANDREOLLI","Різьблена лавка","Дерев’яні панелі й м’яка оббивка приховують маленький механізм. Оглянь обидва фіксатори.",new Vector3(4.5f,0,3.8f));
            C2BambetliMissions();C2BambetliLion();
        }
        public static void ChapterTwoEnvironment(Transform parent,SceneKind kind)
        {
            root=parent;
            if(kind==SceneKind.CircusPlaza){C2CircusPlaza();return;}
            if(kind==SceneKind.LychakivApproach){C2LychakivApproach();return;}
            if(kind==SceneKind.LychakivArchive){C2LychakivArchive();return;}
            if(kind==SceneKind.StryiskyiPark){C2StryiskyiPark();return;}
            if(kind==SceneKind.MuseumApproach){C2MuseumApproach();return;}
            if(kind==SceneKind.FolkMuseum){C2FolkMuseum();return;}
            if(kind==SceneKind.HighCastleViewpoint){C2HighCastleWorld();return;}
            if(kind==SceneKind.OperaPlaza){C2OperaWorld();return;}
            if(kind==SceneKind.WesternCenter){C2WesternWorld();return;}
            if(kind==SceneKind.BookForumFestival)C2BookForumHall();else if(kind==SceneKind.PotockiGallery)C2PalaceGallery();else if(kind==SceneKind.ScientistsHall)C2ScientistsHall();else if(kind==SceneKind.ArsenalExhibit)C2ArsenalHall();else if(kind==SceneKind.VirmenkaCafe)C2Virmenka();else if(kind==SceneKind.DzygaGallery)C2Dzyga();else if(kind==SceneKind.ItalianCourtyard)C2Courtyard();else C2Bambetli();
            var place=ChapterTwoMap.ForScene(kind.ToString());Portal("exit."+place.id,ActionKind.DoorOut,"Повернутися на вулицю",new Vector3(0,0,kind==SceneKind.ScientistsHall||kind==SceneKind.PotockiGallery||kind==SceneKind.BookForumFestival?-8:kind==SceneKind.ArsenalExhibit?-7f:-5.6f),place.area,place.spawnId,2.2f);
        }
    }
}
