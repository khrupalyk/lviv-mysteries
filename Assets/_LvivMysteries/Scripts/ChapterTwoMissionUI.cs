using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        int chapterTwoUiRevision;

        ChapterTwoQuestService CityQuest=>new(GameState.Current,()=>{chapterTwoUiRevision++;game.SavePosition();RefreshHud();});

        void RefreshChapterTwoPanelOnReturn(Action draw)
        {
            int revision=chapterTwoUiRevision;
            refreshPanelOnReturn=()=>{if(revision!=chapterTwoUiRevision)draw();};
        }

        RectTransform PuzzleModal(string title,string action,[CallerMemberName]string route=null)
        {
            var panel=Modal(title,route);
            var quests=CityQuest;
            if(!quests.Recorded(action))canRestorePanel=()=>!quests.Recorded(action);
            return panel;
        }
        void MissionImage(Transform parent,Sprite sprite,Vector2 min,Vector2 max)
        {
            var image=UI("Original mission illustration",parent,min,max,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        }
        public void ShowChapterTwoCases()=>ShowChapterTwoCasesPage(-1);
        void ShowChapterTwoCasesPage(int page)
        {
            var p=Modal("РОЗДІЛ II · ГОЛОСИ МІСТА");var q=CityQuest;var rules=ChapterTwoQuestCatalog.Rules.quests;int pages=(rules.Length+2)/3;if(page<0)page=Mathf.Max(0,Array.FindIndex(rules,r=>r.id==GameState.Current.chapterTwo.activeQuest))/3;page=Mathf.Clamp(page,0,pages-1);int current=page,row=0;
            RefreshChapterTwoPanelOnReturn(()=>ShowChapterTwoCasesPage(current));
            foreach(var rule in rules.Skip(page*3).Take(3)){var id=rule.id;float top=.79f-row++*.16f;var def=ChapterTwoQuestCatalog.Definition(id);bool ready=q.Available(id);var progress=q.Progress(id,false);string count=(progress?.actions.Count??0)+"/"+def.actions.Length;
                Button((q.Done(id)?"✓ ":ready?"○ ":"• ")+def.name+" · "+count,p,new Vector2(.07f,top-.13f),new Vector2(.93f,top),q.Done(id)?accent:dark,()=>ShowCityCase(id),23);
            }
            Button("‹ СТОРІНКА",p,new Vector2(.07f,.20f),new Vector2(.29f,.30f),dark,()=>ShowChapterTwoCasesPage(current-1),20).interactable=page>0;
            Label(p.gameObject,(page*3+1)+"–"+Mathf.Min(rules.Length,page*3+3)+" із "+rules.Length,23,ink,TextAnchor.MiddleCenter,new Vector2(.32f,.20f),new Vector2(.68f,.30f));
            Button("ДАЛІ",p,new Vector2(.71f,.20f),new Vector2(.93f,.30f),dark,()=>ShowChapterTwoCasesPage(current+1),20).interactable=page+1<pages;
            Button("КНИГА ЛЕГЕНД",p,new Vector2(.07f,.045f),new Vector2(.35f,.16f),dark,ShowCases,19);Button("СУВЕНІРИ",p,new Vector2(.37f,.045f),new Vector2(.65f,.16f),accent,ShowCitySouvenirs,19);Button("МАПА",p,new Vector2(.67f,.045f),new Vector2(.93f,.16f),gold,ShowDistrictMap,19);
        }
        void MissionDestination(string quest)
        {
            var s=GameState.Current;s.mapDestination=ChapterTwoQuestCatalog.Definition(quest).place;s.mapArea=ChapterTwoMap.Place(s.mapDestination)?.area??"OldTown";game.SavePosition();ShowDistrictMap();
        }
        void ShowCityCase(string id,string message=null)
        {
            var q=CityQuest;var def=ChapterTwoQuestCatalog.Definition(id);var rule=ChapterTwoQuestCatalog.Rule(id);bool available=q.Available(id),done=q.Done(id);var p=Modal(def.name);
            RefreshChapterTwoPanelOnReturn(()=>ShowCityCase(id,done==q.Done(id)&&available==q.Available(id)?message:null));
            string body=done?rule.completion:!available?(id=="CH2_MAIN_02"?"Спершу склади покажчик трьох книг на ринку. Пісочну каву можна приготувати окремо.":"Новий розділ відкриється після відновлення Книги загублених легенд. Додаткові справи ринку доступні окремо."):id=="CH2_MAIN_01"?"Остап помітив спільний листок на трьох обкладинках. Знайди всі три книги, прочитай клаптики покажчика й склади адресу.":id=="SIDE_BOOK_001"?"Порівняй обкладинки, друкарські записи й вставки трьох видань. Який примірник складено з різних років?":id=="CH2_MAIN_02"?"Поговори із Софією та Романом, оглянь ілюстровані спогади й розстав три чашки від найранішого гостя до найпізнішого.":id=="SIDE_VIRMENKA_001"?"Біля пісочної станції налаштуй тепло. Заверши настоювання, коли шкала ввійде в зелену смугу. Докази залишаться після помилки.":"Мирон зробить для тебе газетний сувенір. Домовся про ціну, обери тло й позу.";
            body=StryiLychakivSummary(id,done)??CastleFolkSummary(id,done)??ArsenalBoimSummary(id,done)??ScientistsPotockiSummary(id,done)??MytnaForumSummary(id,available,done)??BambetliKoliySummary(id,done)??DianaCaseSummary(id,done)??CourtyardCaseSummary(id,available,done)??OperaCaseSummary(id,available,done)??DzygaCaseSummary(id,available,done)??body;
            Label(p.gameObject,message??body,27,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.49f),new Vector2(.92f,.79f));
            Label(p.gameObject,ChapterTwoCaseInformation.Next(id,q),23,ink,TextAnchor.MiddleLeft,new Vector2(.07f,.35f),new Vector2(.69f,.47f));
            Button("УСІ КРОКИ",p,new Vector2(.72f,.35f),new Vector2(.93f,.47f),dark,()=>ShowCaseSteps(id),20);
            Button("ПІДКАЗКА",p,new Vector2(.07f,.20f),new Vector2(.32f,.32f),dark,()=>ShowCityCase(id,q.Hint(id)),21);
            Button("ВЕСТИ СПРАВУ",p,new Vector2(.37f,.20f),new Vector2(.63f,.32f),gold,()=>{q.Track(id);ShowCityCase(id,"Обрану справу додано до підказки прогулянки.");},20).interactable=available;
            Button("ПОКАЗАТИ МІСЦЕ",p,new Vector2(.68f,.20f),new Vector2(.93f,.32f),dark,()=>MissionDestination(id),20);
            Button("СПРАВИ",p,new Vector2(.07f,.045f),new Vector2(.35f,.16f),dark,()=>BackOrOpen(nameof(ShowChapterTwoCasesPage),ShowChapterTwoCases),22);
            Button(done?"ОГЛЯНУТИ РЕЗУЛЬТАТ":"ВІДКРИТИ ЗАГАДКУ",p,new Vector2(.41f,.045f),new Vector2(.93f,.16f),accent,()=>{if(id=="STRYI_BOTANY")ShowBotanyCase();else if(id=="LYCHAKIV_LETTERS")ShowLychakivOrder();else if(id=="CASTLE_PANORAMA")ShowCastleAlignment();else if(id=="FOLK_LETTER")ShowFolkMatching();else if(id=="ARSENAL_WALLS")ShowArsenalBoard();else if(id=="BOIM_SYMBOLS")ShowBoimMatching();else if(id=="SCIENTISTS_WITNESS")ShowScientistsPerspective();else if(id=="POTOCKI_PROVENANCE")ShowPotockiProvenance();else if(id=="SIDE_MYTNA_001")ShowMytnaExercise();else if(id=="SIDE_CHOC_001")ShowChocolateChapterCase();else if(id=="SIDE_BOOKFORUM_001")ShowForumPuzzle();else if(id=="SIDE_ANDREOLLI_001")ShowBambetliLatches();else if(id=="SIDE_KOLIY_001")ShowKoliyMatch();else if(id=="SIDE_DIANA_001")ShowDianaReceipt();else if(id=="SIDE_TRAM_001"){if(q.Recorded("TRAM_CHECK_ROUTE"))ShowTramReturn(false);else ShowTramRoutes();}else if(id=="SIDE_COURTYARD_001")ShowCourtyardAlignment();else if(id=="SIDE_LIONS_001")ShowLionsAlbum();else if(id=="CH2_MAIN_04")ShowOperaThemes();else if(id=="CH2_MAIN_03")ShowDzygaCollage();else if(id=="SIDE_DZYGA_001")ShowDzygaSide();else if(id=="CH2_MAIN_01")ShowCityOrder("CH2_BOOK_RECONSTRUCT");else if(id=="CH2_MAIN_02")ShowCityOrder("CH2_ORDER_TIMELINE");else if(id=="SIDE_VIRMENKA_001")ShowSandCoffee(false);else if(id=="SIDE_BOOK_001")ShowEditionPuzzle();else ShowMarketPhoto(false);},22).interactable=available||done;
        }
        public void ShowMarketTarget(ChapterTwoMissionTarget target)
        {
            var state=GameState.Current;if(state.Discover("LV_FEDOROV_MARKET"))game.SavePosition();
            if(target.menu=="cover"){ShowMarketCover(target.card,true);return;}
            if(target.menu=="editions"){CityQuest.SuggestTracking("SIDE_BOOK_001");ShowCityCase("SIDE_BOOK_001","Дарина: «На кожній книзі три дати. Знайди три різні примірники й порівняй їхні записи. Складену книгу можна впізнати без головної історії». ");return;}
            if(target.menu=="photographer"){CityQuest.SuggestTracking("SIDE_PHOTO_001");ShowMarketPhoto(true);return;}
            var q=CityQuest;q.Observe("CH2_BOOKSELLER_TALK");q.SuggestTracking("CH2_MAIN_01");ShowCityCase("CH2_MAIN_01",q.Available("CH2_MAIN_01")?"Остап: «На трьох книгах є однаковий листок у куті. Усередині — клаптики покажчика. Дві частини назви вулиці стоять перед номером будинку. Склади їх у нотатнику». ":"Остап: «Додаткові книжкові історії відкриті вже зараз. До нової головної справи повернемося після відновлення Книги загублених легенд». ");
        }
        void ShowMarketCover(int index,bool physical)
        {
            if(index<0||index>=3)return;var q=CityQuest;var card=ChapterTwoQuestCatalog.Rules.cards[index];if(physical)q.InspectMarketCover(index);else if(!q.MarketCoverSeen(index)){ShowEditionPuzzle("Спершу оглянь цей примірник на книжковому ринку.");return;}var p=Modal(card.title+" · ПРИМІРНИК ДО СПРАВИ");MissionImage(p,MarketMissionArt.Sprite(index),new Vector2(.07f,.28f),new Vector2(.38f,.79f));
            string body="Обкладинка: "+card.coverYear+"\nДрукарський запис: "+card.colophonYear+"\nПаперова вставка: "+card.paperYear+"\n\nКлаптик покажчика: «"+card.fragment+"»\nСпільний знак — листок у куті.\nУсі видавничі дані створено для гри.";
            Label(p.gameObject,body,25,ink,TextAnchor.MiddleLeft,new Vector2(.43f,.28f),new Vector2(.92f,.79f));
            Label(p.gameObject,"Оглянуто різних книг: "+q.DistinctTargets("BOOK_INSPECT_3")+"/3",21,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.19f),new Vector2(.92f,.26f));
            Button("СКЛАСТИ ПОКАЖЧИК",p,new Vector2(.06f,.045f),new Vector2(.48f,.16f),accent,()=>ShowCityOrder("CH2_BOOK_RECONSTRUCT"),21);Button("ПОРІВНЯТИ ВИДАННЯ",p,new Vector2(.52f,.045f),new Vector2(.94f,.16f),gold,()=>ShowEditionPuzzle(),21);
        }
        void MissionPuzzleFooter(Transform p,string action,Action<string> redraw)
        {
            var q=CityQuest;var owner=ChapterTwoQuestCatalog.Owner(action).id;
            Button("ПІДКАЗКА",p,new Vector2(.06f,.045f),new Vector2(.32f,.16f),dark,()=>redraw(q.Hint(owner)),21);
            Button("СКИНУТИ",p,new Vector2(.37f,.045f),new Vector2(.63f,.16f),gold,()=>{q.Reset(action);redraw("Вибір скинуто. Усі оглянуті докази збережено.");},21).interactable=q.Ready(action)&&!q.Recorded(action);
            Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.045f),new Vector2(.94f,.16f),accent,()=>{var result=q.Submit(action);bool ok=result==ChapterTwoResult.Completed||result==ChapterTwoResult.AlreadyComplete||result==ChapterTwoResult.Recorded||result==ChapterTwoResult.AlreadyRecorded;redraw(ok?q.Done(owner)?ChapterTwoQuestCatalog.Rule(owner).completion:MissionStepMessage(action):result==ChapterTwoResult.Locked?"Спершу збери потрібні свідчення. Їх видно на сторінці справи.":"Відповідь не збігається. Докази й вибір залишаються у нотатнику.");},21).interactable=q.Ready(action);
        }
        void ShowCityOrder(string action,string message=null)
        {
            var q=CityQuest;var rule=ChapterTwoQuestCatalog.Action(action);var owner=ChapterTwoQuestCatalog.Owner(action).id;bool cups=action=="CH2_ORDER_TIMELINE";var values=q.Puzzle(action,false)?.values;var cards=rule.options.Select(id=>ChapterTwoQuestCatalog.Rules.cards.First(c=>c.id==id)).ToArray();var p=Modal(cups?"ТРИ ЧАШКИ · ПОРЯДОК СПОГАДІВ":"КЛАПТИКИ ПОКАЖЧИКА");
            string prompt=cups?(q.Ready(action)?"Розстав гостей від найранішого до найпізнішого. Порівняй зелену, золоту й бордову філіжанки та погоду за вікном.":"Спершу послухай Софію й Романа та оглянь ілюстровану стіну."):(q.Ready(action)?"Торкнися трьох клаптиків у потрібному порядку. Дві частини назви вулиці стоять перед номером.":"Спершу поговори з Остапом та оглянь три різні обкладинки. Головна справа потребує відновленої Книги загублених легенд.");
            Label(p.gameObject,message??(q.Recorded(action)?ChapterTwoQuestCatalog.Rule(owner).completion:prompt),24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.65f),new Vector2(.93f,.80f));
            for(int i=0;i<cards.Length;i++){int k=i;var card=cards[i];float x=.07f+i*.30f;bool collected=cups?q.Recorded("CH2_PHOTO_WALL"):q.Recorded(new[]{"CH2_INSPECT_COVER_A","CH2_INSPECT_COVER_B","CH2_INSPECT_COVER_C"}[i]);var b=Button(collected?card.fragment:"ЩЕ НЕ ОГЛЯНУТО",p,new Vector2(x,.32f),new Vector2(x+.26f,.63f),dark,()=>{q.Append(action,card.id);ShowCityOrder(action);},26);b.interactable=collected&&q.Ready(action)&&!q.Recorded(action);MissionImage(b.transform,cups?VirmenkaMissionArt.Sprite(k):MarketMissionArt.Sprite(k),new Vector2(.05f,.30f),new Vector2(.95f,.97f));var colors=b.colors;colors.disabledColor=Color.white;b.colors=colors;var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.03f,.02f);label.rectTransform.anchorMax=new Vector2(.97f,.26f);}
            string word=values==null||values.Count==0?"□ → □ → □":string.Join(" → ",values.Select(v=>ChapterTwoQuestCatalog.Rules.cards.FirstOrDefault(c=>c.id==v)?.fragment??"□"));Label(p.gameObject,word,29,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.20f),new Vector2(.93f,.30f));if(cups&&q.Recorded(action)){Button("СЛІД · ВІРМЕНСЬКА, 35",p,new Vector2(.07f,.045f),new Vector2(.93f,.16f),accent,ShowVirmenkaLead,23);return;}MissionPuzzleFooter(p,action,m=>ShowCityOrder(action,m));
        }
        void ShowEditionPuzzle(string message=null)
        {
            var q=CityQuest;if(q.Recorded("BOOK_MATCH_DATES")){ShowCompositeBook(message);return;}const string action="BOOK_MATCH_DATES";var p=PuzzleModal("ЗІСТАВ ДРУКАРСЬКІ ДАТИ",action);var values=q.Puzzle(action,false)?.values;
            Label(p.gameObject,message??"Який друкарський рік записано в кожному примірнику?",25,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.67f),new Vector2(.94f,.8f));
            for(int row=0;row<3;row++){int k=row;float top=.62f-row*.135f;var card=ChapterTwoQuestCatalog.Rules.cards[row];Button(q.MarketCoverSeen(k)?card.title+"\nПеречитати":"КНИГУ НЕ ОГЛЯНУТО",p,new Vector2(.06f,top-.10f),new Vector2(.39f,top),dark,()=>ShowMarketCover(k,false),20).interactable=q.MarketCoverSeen(k);for(int col=0;col<3;col++){string year=ChapterTwoQuestCatalog.Action(action).options[col];float x=.41f+col*.18f;bool selected=values!=null&&values.Count>row&&values[row]==year;Button(year,p,new Vector2(x,top-.10f),new Vector2(x+.16f,top),selected?accent:dark,()=>{q.SetSlot(action,k,year);ShowEditionPuzzle();},25).interactable=q.Ready(action);}}
            Label(p.gameObject,"Оглянуто різних примірників: "+q.DistinctTargets("BOOK_INSPECT_3")+"/3",20,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.18f),new Vector2(.94f,.24f));MissionPuzzleFooter(p,action,m=>ShowEditionPuzzle(m));
        }
        void ShowCompositeBook(string message=null)
        {
            const string action="BOOK_PICK_TRUE_VOLUME";var q=CityQuest;var values=q.Puzzle(action,false)?.values;var p=Modal("ЗНАЙДИ СКЛАДЕНУ КНИГУ");
            Label(p.gameObject,message??(q.Done("SIDE_BOOK_001")?ChapterTwoQuestCatalog.Rule("SIDE_BOOK_001").completion:"У якого примірника обкладинка, друкарський запис і вставка походять із трьох різних років?"),25,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.66f),new Vector2(.94f,.80f));
            for(int i=0;i<3;i++){var card=ChapterTwoQuestCatalog.Rules.cards[i];float x=.06f+i*.30f;var b=Button(card.title+"\n"+card.coverYear+" / "+card.colophonYear+" / "+card.paperYear,p,new Vector2(x,.28f),new Vector2(x+.28f,.60f),values?.Contains(card.id)==true?accent:dark,()=>{q.SetSlot(action,0,card.id);ShowCompositeBook();},20);b.interactable=!q.Done("SIDE_BOOK_001");MissionImage(b.transform,MarketMissionArt.Sprite(i),new Vector2(.08f,.43f),new Vector2(.92f,.95f));var text=b.GetComponentInChildren<Text>();text.rectTransform.anchorMin=new Vector2(.03f,.02f);text.rectTransform.anchorMax=new Vector2(.97f,.42f);}
            MissionPuzzleFooter(p,action,m=>ShowCompositeBook(m));
        }
        void ShowMarketPhoto(bool atPhotographer,string message=null)
        {
            var q=CityQuest;const string id="SIDE_PHOTO_001";bool done=q.Done(id);var progress=q.Progress(id,false);var chosen=q.Puzzle("PHOTO_PICK_BACKGROUND",false)?.values.FirstOrDefault();var p=Modal(done?"МІСЬКІ НОВИНИ · СУВЕНІР":"МИРОН · ГАЗЕТНИЙ СУВЕНІР");
            if(done){var art=UI("Original newspaper souvenir",p,new Vector2(.08f,.26f),new Vector2(.52f,.79f),Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();art.texture=MarketMissionArt.Background(chosen);art.raycastTarget=false;MissionImage(p,PixelArt.Portrait(0),new Vector2(.36f,.29f),new Vector2(.51f,.54f));Label(p.gameObject,"ПЕРША ШПАЛЬТА\n\nГазетний сувенір.\nТло: "+PhotoBackgroundName(chosen)+"\nУмовна погоджена ціна: "+progress.agreedQuote+" грн.\nБез реальної оплати.\n\nЗбережено в нотатнику.",25,ink,TextAnchor.MiddleLeft,new Vector2(.57f,.26f),new Vector2(.93f,.79f));Button("СПРАВИ",p,new Vector2(.31f,.05f),new Vector2(.69f,.17f),accent,ShowChapterTwoCases,23);return;}
            if(!atPhotographer){Label(p.gameObject,"Повернися до Мирона на книжковому ринку, щоб домовитися про ціну й позувати для сувеніра.",29,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.36f),new Vector2(.92f,.76f));Button("ПОКАЗАТИ РИНОК",p,new Vector2(.22f,.07f),new Vector2(.78f,.21f),gold,()=>MissionDestination(id),23);return;}
            Label(p.gameObject,message??(!q.Recorded("PHOTO_AGREE_PRICE")?"Мирон: «Зробимо газетну шпальту? Умовна ціна — 30 грн, без реальної оплати. Спершу погодьмо ціну, а тоді оберемо тло». ":"Ціну погоджено. Обери тло, тоді натисни «ЗРОБИТИ СУВЕНІР». "),25,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.63f),new Vector2(.93f,.80f));
            if(!q.Recorded("PHOTO_AGREE_PRICE")){Button("ПОГОДЖУЮСЬ · 30 ГРН",p,new Vector2(.1f,.34f),new Vector2(.9f,.52f),accent,()=>{q.AgreePhotoPrice(30);ShowMarketPhoto(true);},28);Button("НЕ ЗАРАЗ",p,new Vector2(.1f,.08f),new Vector2(.47f,.22f),dark,ClearModal,23);Button("ПІДКАЗКА",p,new Vector2(.53f,.08f),new Vector2(.9f,.22f),gold,()=>ShowMarketPhoto(true,q.Hint(id)),23);return;}
            for(int i=0;i<3;i++){string background=ChapterTwoQuestCatalog.Action("PHOTO_PICK_BACKGROUND").options[i];float x=.07f+i*.30f;Button(PhotoBackgroundName(background),p,new Vector2(x,.35f),new Vector2(x+.26f,.54f),chosen==background?accent:dark,()=>{q.Choose("PHOTO_PICK_BACKGROUND",background);ShowMarketPhoto(true);},26);}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.08f),new Vector2(.33f,.23f),dark,()=>ShowMarketPhoto(true,q.Hint(id)),22);Button("ЗРОБИТИ СУВЕНІР",p,new Vector2(.39f,.08f),new Vector2(.93f,.23f),accent,()=>{q.Pose();ShowMarketPhoto(true);},24).interactable=q.Ready("PHOTO_POSE");
        }
        static string PhotoBackgroundName(string id)=>id=="roofs"?"Дахи":id=="arcades"?"Аркада":"Книжковий ринок";
    }
}
