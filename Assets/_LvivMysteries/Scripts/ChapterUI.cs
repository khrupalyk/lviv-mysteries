using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        ChapterQuest Quest=>new ChapterQuest(GameState.Current);
        static readonly string[] FountainNames={"Діана","Нептун","Адоніс","Амфітріта"};
        static readonly string[] PhotoNames={"Фасад","Дах","Сажотрус","Дракон"};
        public void ChapterAction(string id)
        {
            if(id=="LAMP"||id=="MIRROR"||id=="STENCIL"){Quest.Rotate(id=="LAMP"?0:id=="MIRROR"?1:2);game.SavePosition();ShowRotations("Механізм повернуто на 90°.");return;}
            if(id=="PROJECTION"){ShowRotations();return;}
            if(id=="SECRET_CABINET"&&!Quest.Has("YEAR_1775")){ShowDates();return;}
            var message=Quest.Inspect(id);game.SavePosition();RefreshHud();
            if(id=="BOOK_ARCHIVE"&&Quest.Has("BOOK_COMPLETE")){ShowChapterEnding();return;}
            if(id.StartsWith("PHOTO_")&&Quest.Has("DRAGON_LOCATION"))
            {
                int i=Array.IndexOf(ChapterQuest.PhotoOrder,id.Substring(6));var p=Modal(PhotoNames[i]);
                var art=UI("Original archival illustration",p,new Vector2(.10f,.24f),new Vector2(.38f,.80f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();art.sprite=ChapterArt.Archival(i);art.preserveAspect=true;
                Label(p.gameObject,message,28,ink,TextAnchor.MiddleLeft,new Vector2(.43f,.3f),new Vector2(.91f,.76f));
                Button("СКЛАСТИ ПОСЛІДОВНІСТЬ",p,new Vector2(.40f,.07f),new Vector2(.92f,.21f),accent,()=>ShowOrder(5),23);return;
            }
            ShowNotice(id=="LEVKO"?"ПАН ЛЕВКО":id=="ORYSIA"?"ОРИСЯ · ФОТОГРАФКА":id=="HALYNA"?"ГАЛИНА · ДОГЛЯДАЧКА":id=="DRAGON_KEEPER"?"ДОГЛЯДАЧ АРХІВУ":"ЗАПИС У НОТАТНИКУ",message);
        }
        public void ShowCases()
        {
            GameState.Current.trackChocolate=false;GameState.Save();RefreshHud();
            var p=Modal("П’ЯТЬ СПРАВ · КНИГА ЛЕГЕНД");
            string[] titles={"1 · Чотири фонтани","2 · Копальня кави","3 · Три дати","4 · Світло 1853 року","5 · Архів міста"};
            string[] complete={"Q01_FOUNTAIN_SEQUENCE_SOLVED","COFFEE_CASE_COMPLETE","PAGE_03","PAGE_04","BOOK_COMPLETE"};
            for(int i=0;i<5;i++){int k=i;float top=.81f-i*.125f;Button((Quest.Has(complete[i])?"✓ ":"○ ")+titles[i],p,new Vector2(.08f,top-.105f),new Vector2(.92f,top),Quest.Has(complete[i])?accent:dark,()=>{if(k==0)ShowOrder(1);else if(k==1)ShowNotice("КОПАЛЬНЯ КАВИ",Quest.Has(complete[1])?"Ключ і сторінка збережені. Прямуй до аптеки на Друкарській, 2.":"Після справи фонтанів увійди до кафе на східному боці площі. Прояви чек, спустися до копальні та повернись на площу з ключем і сторінкою.");else if(k==2)ShowDates();else if(k==3)ShowRotations();else ShowOrder(5);},26);}
            Button("РОЗДІЛ II",p,new Vector2(.08f,.04f),new Vector2(.47f,.15f),accent,()=>ShowChapterTwoCases(),22);
            Button("МАПА РАЙОНУ",p,new Vector2(.53f,.04f),new Vector2(.92f,.15f),gold,ShowDistrictMap,22);
        }
        void ShowOrder(int mission,string message=null)
        {
            bool fountains=mission==1;var order=fountains?GameState.Current.fountainOrder:GameState.Current.photoOrder;
            var ids=fountains?ChapterQuest.FountainOrder:ChapterQuest.PhotoOrder;var names=fountains?FountainNames:PhotoNames;
            bool solved=Quest.Has(fountains?"Q01_FOUNTAIN_SEQUENCE_SOLVED":"P5_PHOTOS_SOLVED");
            var p=Modal(fountains?"ШИФР ФОНТАНІВ":"АРХІВНІ ІЛЮСТРАЦІЇ");
            Label(p.gameObject,message??(solved?"Порядок збережено. Механізм уже розгадано.":fountains?"Поговори з Левком та Орисею. Оглянь чотири таблички біля фонтанів.":"Поговори з доглядачем та оглянь чотири ілюстрації."),24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.71f),new Vector2(.94f,.82f));
            for(int i=0;i<4;i++)
            {
                int k=i;float left=.065f+i*.225f;bool found=Quest.Has((fountains?"M01_FOUND_":"M05_PHOTO_")+ids[i]);
                var image=UI("Evidence pictogram",p,new Vector2(left+.035f,.48f),new Vector2(left+.17f,.68f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();image.sprite=fountains?ChapterArt.Emblem(i):ChapterArt.Archival(i);image.preserveAspect=true;image.color=found?Color.white:new Color(.25f,.25f,.25f,.5f);
                var b=Button(found?names[i]:"Не знайдено",p,new Vector2(left,.34f),new Vector2(left+.20f,.46f),dark,()=>{if(order.Count<4&&!order.Contains(ids[k]))order.Add(ids[k]);game.SavePosition();ShowOrder(mission);},21);b.interactable=found&&!solved;
            }
            Label(p.gameObject,string.Join(" → ",order.Select(x=>names[Array.IndexOf(ids,x)])),26,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.22f),new Vector2(.94f,.33f));
            Button("ПІДКАЗКА",p,new Vector2(.07f,.06f),new Vector2(.32f,.19f),dark,()=>ShowOrder(mission,ChapterHint(mission)),22);
            Button("СКИНУТИ",p,new Vector2(.37f,.06f),new Vector2(.61f,.19f),gold,()=>{Quest.Reset(mission);game.SavePosition();ShowOrder(mission);},22).interactable=!solved;
            Button("ПЕРЕВІРИТИ",p,new Vector2(.66f,.06f),new Vector2(.93f,.19f),accent,()=>{bool ok=fountains?Quest.SubmitFountains():Quest.SubmitPhotos();game.SavePosition();RefreshHud();ShowOrder(mission,ok?(fountains?"Слово «кава» відкрило новий слід: площа Ринок, 10.":"Ілюстрації впорядковано. Увійди до архіву."):"Бракує свідчень або порядок хибний. Усі докази збережено.");},22);
        }
        void ShowDates(string message=null)
        {
            var p=Modal(WorldDisplayNames.Pharmacy.ToUpperInvariant());
            Label(p.gameObject,message??(Quest.Has("YEAR_1775")?"1775. Шафу відчинено — оглянь її у виставковій кімнаті.":"Оглянь вивіску, торговий запис і музейну табличку. Який рік стосується торгівлі?"),29,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.56f),new Vector2(.92f,.79f));
            int[] years={1735,1775,1966};string[] flags={"M03_SIGN","M03_REGISTER","M03_MUSEUM"};
            for(int i=0;i<3;i++){int k=i;float x=.08f+i*.295f;Button(years[i].ToString(),p,new Vector2(x,.32f),new Vector2(x+.25f,.5f),Quest.Has(flags[i])?accent:dark,()=>{bool ok=Quest.SubmitYear(years[k]);game.SavePosition();ShowDates(ok?"Замок відчинився. Тепер оглянь таємну шафу.":"Порівняй три свідчення. Записи залишаються у нотатнику.");},35);}
            Button("ПІДКАЗКА",p,new Vector2(.1f,.07f),new Vector2(.45f,.21f),dark,()=>ShowDates(ChapterHint(3)),23);
            Button("ПОВЕРНУТИСЯ",p,new Vector2(.55f,.07f),new Vector2(.9f,.21f),gold,ClearModal,23);
        }
        void ShowRotations(string message=null)
        {
            var s=GameState.Current;var p=Modal("ЛАМПА · ДЗЕРКАЛО · ТРАФАРЕТ");
            bool solved=Quest.Has("P4_PROJECTION_SOLVED");
            Label(p.gameObject,message??(solved?"Дракон проявився. Сторінка 4 та адреса архіву збережені.":"Оглянь панель про 1853 рік та позначки на рамах."),27,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.64f),new Vector2(.94f,.81f));
            string[] names={"Лампа","Дзеркало","Трафарет"};int[] rotations={s.lampRotation,s.mirrorRotation,s.stencilRotation};
            for(int i=0;i<3;i++){int k=i;float x=.07f+i*.30f;Button(names[i]+"\n"+(rotations[i]*90)+"° ↻",p,new Vector2(x,.35f),new Vector2(x+.26f,.59f),dark,()=>{Quest.Rotate(k);game.SavePosition();ShowRotations();},27).interactable=!solved&&Quest.CanEnter(SceneKind.GasLamp)&&game.sceneKind==SceneKind.GasLamp;}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.08f),new Vector2(.32f,.23f),dark,()=>ShowRotations(ChapterHint(4)),22);
            Button("СКИНУТИ",p,new Vector2(.37f,.08f),new Vector2(.61f,.23f),gold,()=>{Quest.Reset(4);game.SavePosition();ShowRotations();},22).interactable=!solved;
            Button("ПРОЄКЦІЯ",p,new Vector2(.66f,.08f),new Vector2(.93f,.23f),accent,()=>{bool ok=game.sceneKind==SceneKind.GasLamp&&Quest.SubmitProjection();game.SavePosition();RefreshHud();ShowRotations(ok?"Проєкція дракона вказує на Староєврейську, 48.":"Світло не збігається. Перевір історичну панель та три кути.");},22);
        }
        string ChapterHint(int mission)
        {
            var s=GameState.Current;s.chapterHints[mission]=Mathf.Min(3,s.chapterHints[mission]+1);game.SavePosition();int h=s.chapterHints[mission];
            if(mission==1)return h==1?"Орися знає, як читати емблеми.":h==2?"Лук, тризуб, пагін, хвиля.":"Діана → Нептун → Адоніс → Амфітріта. Потрібні обидві розмови та 4 огляди.";
            if(mission==3)return h==1?"Дати стосуються різних подій.":h==2?"Шукай торговий запис, а не вивіску.":"Оглянь усі три свідчення; обери 1775. Потім оглянь шафу.";
            if(mission==4)return h==1?"Спершу оглянь панель про 1853 рік.":h==2?"Лампа — один, дзеркало — два, трафарет — три повороти.":"Постав 90° / 180° / 270° та натисни «Проєкція».";
            return h==1?"Доглядач розповідає шлях погляду вгору.":h==2?"Фасад веде на дах. Хто чекає поруч із драконом?":"Фасад → Дах → Сажотрус → Дракон. Спершу розмова й усі 4 огляди.";
        }
        void ShowChapterEnding()
        {
            var p=Modal("КНИГУ ЛЕГЕНД ВІДНОВЛЕНО");
            Label(p.gameObject,"П’ять справ. Один Львів.\n\nСторінки «Книги загублених легенд» знову на місці. Та в нотатках Марти є ще один слід.\n\nЗнайди Остапа на книжковому ринку біля Федорова. Новий розділ «Голоси міста» починається з трьох обкладинок.",31,ink,TextAnchor.MiddleCenter,new Vector2(.1f,.25f),new Vector2(.9f,.78f));
            Button("ПРОДОВЖИТИ ПРОГУЛЯНКУ",p,new Vector2(.22f,.07f),new Vector2(.78f,.2f),accent,ClearModal,24);
        }
        void ShowDistrictMap(){DrawDistrictMap(0);trafficPause=TrafficPauseReason.Map;var map=modal.GetComponentInChildren<DistrictMapGraphic>();if(map)map.Fit();}
        void DrawDistrictMap(int page)
        {
            var s=GameState.Current;bool all=s.mapArea=="AllLviv",opera=s.mapArea=="OperaPlaza",west=s.mapArea=="WesternCenter",circus=s.mapArea=="CircusPlaza",hill=s.mapArea==HighCastleMap.Scene,museum=s.mapArea==FolkMuseumMap.Area,park=s.mapArea==StryiskyiParkMap.Scene,lychakiv=s.mapArea==LychakivArchiveMap.Area;var p=Modal(s.scene==LychakivArchiveMap.Scene?"АРХІВ · НА МАПІ ВХІД":s.scene==FolkMuseumMap.Scene?"ЕКСПОЗИЦІЯ · НА МАПІ ВХІД":"МАПА ЛЬВОВА · 20 ЛОКАЦІЙ");
            var viewport=UI("OSM vector map",p,new Vector2(.045f,.343f),new Vector2(.60f,.73f),Vector2.zero,Vector2.zero);var map=viewport.gameObject.AddComponent<DistrictMapGraphic>();map.color=ink;
            // Full-width area selector keeps future district buttons large and labels readable.
            var areas=new[]{("УСІ","AllLviv",.8f),("СТАРЕ МІСТО","OldTown",1.7f),("ОПЕРА","OperaPlaza",1f),("ЗАХІД","WesternCenter",1f),("ЦИРК","CircusPlaza",.8f),("ЗАМОК",HighCastleMap.Scene,1f),("ГАЙ",FolkMuseumMap.Area,1f),("ПАРК",StryiskyiParkMap.Scene,1f),("ЛИЧАКІВ",LychakivArchiveMap.Area,1.3f)};
            float total=areas.Sum(a=>a.Item3),left=.045f,available=.91f-(areas.Length-1)*.007f;
            foreach(var area in areas){float width=available*area.Item3/total;string selected=area.Item2;Button(area.Item1,p,new Vector2(left,.75f),new Vector2(left+width,.84f),s.mapArea==selected?accent:dark,()=>{s.mapArea=selected;GameState.Save();DrawDistrictMap(0);},17);left+=width+.007f;}
            var info=Label(p.gameObject,(string.IsNullOrEmpty(s.mapDestination)?"Обери позначку або назву локації":"Обрано: "+ChapterTwoMap.DestinationTitle(s.mapDestination)),14,ink,TextAnchor.MiddleCenter,new Vector2(.04f,.175f),new Vector2(.60f,.219f));info.gameObject.name="Map selection legend";
            Label(p.gameObject,"© OpenStreetMap contributors · ODbL",13,ink,TextAnchor.MiddleCenter,new Vector2(.04f,.14f),new Vector2(.60f,.174f));
            void Select(string id){var place=ChapterTwoMap.Place(id);if(place!=null&&!place.enabled){map.Focus(new Vector2(place.x,place.z));info.text=place.title+" · готується";return;}if(place!=null)map.Focus(new Vector2(place.x,place.z));s.mapDestination=id;GameState.Save();RefreshHud();DrawDistrictMap(page);}
            map.Pick=Select;
            var ids=ChapterTwoMap.Locations.Where(x=>DistrictMapGraphic.InArea(x,s.mapArea)).Select(x=>x.id).ToList();
            if(all||!opera&&!west&&!circus&&!hill&&!museum&&!park&&!lychakiv)ids.AddRange(new[]{"coffee.venue","pharmacy.venue","gaslamp.venue","archive.venue"});
            if(!all&&!opera&&!west&&!circus&&!hill&&!museum&&!park&&!lychakiv){ids.Add("LV_OPERA");ids.Add("western.route");}if(opera)ids.Add("oldtown.return");if(west)ids.Add("western.oldtown.return");if(circus)ids.Add("oldtown.return");if(hill)ids.Add("highcastle.oldtown.return");if(museum)ids.Add("museum.oldtown.return");if(park)ids.Add("park.oldtown.return");if(lychakiv)ids.Add("lychakiv.oldtown.return");
            int pages=Mathf.Max(1,(ids.Count+2)/3);page=Mathf.Clamp(page,0,pages-1);
            for(int row=0;row<3;row++){
                int index=page*3+row;if(index>=ids.Count)break;string id=ids[index];float top=.73f-row*.123f;var place=ChapterTwoMap.Place(id);bool planned=place!=null&&!place.enabled;
                string prefix=s.mapDestination==id?"→ ":s.discoveries.Contains(id)?"✓ ":planned?"· ":"○ ";string title=!all&&!opera&&!west&&!circus&&!hill&&!museum&&!park&&!lychakiv&&id=="LV_OPERA"?"До Опери · перехід":ChapterTwoMap.DestinationTitle(id);
                Button(prefix+title,p,new Vector2(.63f,top-.116f),new Vector2(.96f,top),planned?new Color(.48f,.47f,.46f):s.mapDestination==id?accent:dark,()=>Select(id),21);
            }
            Button("−",p,new Vector2(.05f,.22f),new Vector2(.13f,.30f),dark,()=>map.ZoomBy(.65f),26);
            Button("+",p,new Vector2(.14f,.22f),new Vector2(.22f,.30f),dark,()=>map.ZoomBy(1.55f),26);
            Button("Я ТУТ",p,new Vector2(.23f,.22f),new Vector2(.40f,.30f),gold,()=>{if(s.mapArea!="AllLviv"){s.mapArea="AllLviv";GameState.Save();DrawDistrictMap(page);var replacement=modal.GetComponentInChildren<DistrictMapGraphic>();replacement.FocusPlayer();}else map.FocusPlayer();},20);
            Button("ВСЯ МАПА",p,new Vector2(.41f,.22f),new Vector2(.60f,.30f),dark,map.Fit,18);
            Button("‹",p,new Vector2(.64f,.27f),new Vector2(.72f,.35f),dark,()=>DrawDistrictMap(page-1),26).interactable=page>0;
            Label(p.gameObject,(page+1)+" / "+pages,21,ink,TextAnchor.MiddleCenter,new Vector2(.73f,.27f),new Vector2(.86f,.35f));
            Button("›",p,new Vector2(.87f,.27f),new Vector2(.95f,.35f),dark,()=>DrawDistrictMap(page+1),26).interactable=page+1<pages;
            Label(p.gameObject,circus?"Авторський парк · ігрова схема, не реальний план":"Обери місце · Натисни «ПЕРЕЙТИ СЮДИ» · Мапу можна тягнути",12,ink,TextAnchor.MiddleCenter,new Vector2(.04f,.301f),new Vector2(.60f,.339f)).gameObject.name="Map instructions";
            Button("ПЕРЕЙТИ СЮДИ",p,new Vector2(.63f,.15f),new Vector2(.96f,.25f),accent,()=>game.JumpToMapLocation(s.mapDestination),22,primary:true).interactable=MapQuickTravel.TryResolve(s.mapDestination,out _);
            Button("СПРАВИ",p,new Vector2(.06f,.035f),new Vector2(.32f,.13f),accent,ShowCases,21);
            Button("ПРИБРАТИ ЦІЛЬ",p,new Vector2(.36f,.035f),new Vector2(.64f,.13f),gold,()=>{s.mapDestination="";GameState.Save();RefreshHud();DrawDistrictMap(page);},20);
            Button("ДО МІСТА",p,new Vector2(.68f,.035f),new Vector2(.94f,.13f),dark,ClearModal,21);
        }
    }
}
