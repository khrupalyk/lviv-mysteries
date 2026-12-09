using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        string DianaCaseSummary(string id,bool done)=>id=="SIDE_DIANA_001"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Ірина має чек із часом і предметом. Оглянь три різні столики й знайди збіг. Фонтан і вода не беруть участі.":id=="SIDE_TRAM_001"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Знайди квиток, оглянь переносну схему й зістав знаки. Після перевірки окремо поверни квиток Ірині. Це окрема необов’язкова справа.":null;
        void DianaGlyph(Transform parent,string symbol,Vector2 min,Vector2 max,bool clock=false,int hour=15,int minute=0)
        {
            var g=UI(clock?"Authored clock":"Fictional route symbol "+symbol,parent,min,max,Vector2.zero,Vector2.zero).gameObject.AddComponent<DianaTramGraphic>();g.symbol=symbol;g.clock=clock;g.hour=hour;g.minute=minute;g.color=ink;g.raycastTarget=false;
        }
        void DianaMap(){var s=GameState.Current;s.mapDestination="LV_DIANA_CAFE";s.mapArea="OldTown";game.SavePosition();ShowDistrictMap();}
        public void ShowDianaTarget(ChapterTwoMissionTarget target)
        {
            if(GameState.Current.Discover("LV_DIANA_CAFE"))game.SavePosition();var q=CityQuest;
            switch(target.menu){
                case "diana.barista":q.InspectDianaBarista();q.SuggestTracking(q.Recorded("TRAM_CHECK_ROUTE")&&!q.Done("SIDE_TRAM_001")?"SIDE_TRAM_001":"SIDE_DIANA_001");ShowDianaBarista();break;
                case "diana.table":q.SuggestTracking("SIDE_DIANA_001");q.InspectDianaTable(target.card);ShowDianaTable(target.card);break;
                case "diana.ticket":q.SuggestTracking("SIDE_TRAM_001");q.Observe("TRAM_FIND_TICKET");ShowTramTicket();break;
                case "diana.diagram":q.SuggestTracking("SIDE_TRAM_001");q.InspectTramDiagram();ShowTramRoutes();break;
            }
        }
        void ShowDianaBarista()
        {
            var q=CityQuest;var p=Modal("ІРИНА · ЗУСТРІЧ БІЛЯ ДІАНИ");MissionImage(p,DianaTramArt.Sprite(3),new Vector2(.07f,.36f),new Vector2(.39f,.79f));var text=Label(p.gameObject,"«На чеку — "+DianaTramEvidence.ReceiptTime+" і синя закладка. Біля трьох філіжанок лежать різні речі й годинники. Знайди відповідний столик».\n\nКвиток і схема біля Ірини вигадані для гри; справжню історію маршрутів вони не відтворюють.",25,ink,TextAnchor.MiddleLeft,new Vector2(.44f,.36f),new Vector2(.93f,.79f));text.enableAutoSizing=true;text.fontSizeMin=22;text.fontSizeMax=25;
            Button("ЧЕК ІРИНИ",p,new Vector2(.07f,.19f),new Vector2(.47f,.31f),accent,()=>ShowDianaReceipt(),23);Button("КВИТОК",p,new Vector2(.53f,.19f),new Vector2(.93f,.31f),dark,ShowTramTicket,23);
            Button("СПРАВИ",p,new Vector2(.07f,.035f),new Vector2(.47f,.155f),dark,ShowChapterTwoCases,22);Button(q.Done("SIDE_TRAM_001")?"ЛИСТІВКА":"ПОВЕРНУТИ КВИТОК",p,new Vector2(.53f,.035f),new Vector2(.93f,.155f),gold,()=>ShowTramReturn(true),22).interactable=q.Done("SIDE_TRAM_001")||q.Ready("TRAM_RETURN_TICKET");
        }
        void ShowDianaTable(int index)
        {
            if(index<0||index>2)return;var t=DianaTramEvidence.Data.tables[index];var q=CityQuest;var p=Modal("СТОЛИК "+(index+1)+" · "+t.name.ToUpperInvariant());MissionImage(p,DianaTramArt.Sprite(t.art),new Vector2(.06f,.25f),new Vector2(.48f,.79f));DianaGlyph(p,null,new Vector2(.52f,.51f),new Vector2(.71f,.79f),true,t.hour,t.minute);Label(p.gameObject,t.Time,38,ink,TextAnchor.MiddleCenter,new Vector2(.72f,.54f),new Vector2(.94f,.74f));
            var body=Label(p.gameObject,(q.Recorded("DIANA_TALK_BARISTA")?"Оглянуто різних столиків: "+q.DistinctTargets("DIANA_INSPECT_3_TABLES")+"/3.":"Спершу запитай Ірину про чек; потім оглянь ці столики.")+"\n\nПовторний огляд одного столика не замінює інші.",24,ink,TextAnchor.MiddleLeft,new Vector2(.53f,.26f),new Vector2(.93f,.50f));body.enableAutoSizing=true;body.fontSizeMin=21;body.fontSizeMax=24;
            Button("ДО ЧЕКА",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),accent,()=>ShowDianaReceipt(),23);Button("СПРАВИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),dark,ShowChapterTwoCases,23);
        }
        void ShowDianaReceipt(string message=null)
        {
            var q=CityQuest;const string action="DIANA_COMPARE_RECEIPT";bool done=q.Done("SIDE_DIANA_001");var p=Modal(done?"ЧЕК ІРИНИ · СПРАВУ ЗАПИСАНО":"ОСТАННЯ ФІЛІЖАНКА · ЧЕК ІРИНИ");
            if(done){MissionImage(p,DianaTramArt.Sprite(1),new Vector2(.07f,.25f),new Vector2(.47f,.79f));var text=Label(p.gameObject,ChapterTwoQuestCatalog.Rule("SIDE_DIANA_001").completion+"\n\nЦе вигаданий епізод гри; чек не є документом справжнього кафе.",26,ink,TextAnchor.MiddleLeft,new Vector2(.52f,.28f),new Vector2(.92f,.79f));text.enableAutoSizing=true;text.fontSizeMin=23;text.fontSizeMax=26;Button("СПРАВИ",p,new Vector2(.12f,.05f),new Vector2(.88f,.18f),accent,ShowChapterTwoCases,24);return;}
            bool receipt=q.Recorded("DIANA_TALK_BARISTA");Label(p.gameObject,message??(q.Ready(action)?"Час і предмет мають збігтися одночасно. Обери столик і перевір.":"Запитай Ірину про чек та оглянь усі три різні столики фізично."),23,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.69f),new Vector2(.93f,.81f));MissionImage(p,DianaTramArt.Sprite(3),new Vector2(.07f,.49f),new Vector2(.25f,.68f));Label(p.gameObject,receipt?DianaTramEvidence.ReceiptTime+" · СИНЯ ЗАКЛАДКА\nЧек Ірини":"ЧЕК ЩЕ НЕ ОТРИМАНО",28,ink,TextAnchor.MiddleCenter,new Vector2(.28f,.50f),new Vector2(.93f,.68f));string selected=q.Puzzle(action,false)?.values.FirstOrDefault();
            for(int i=0;i<3;i++){var t=DianaTramEvidence.Data.tables[i];float x=.07f+i*.30f;var b=Button((selected==t.id?"→ ":"")+"СТОЛИК "+(i+1)+" · "+t.Time,p,new Vector2(x,.22f),new Vector2(x+.26f,.47f),selected==t.id?accent:dark,()=>{q.SetSlot(action,0,t.id);ShowDianaReceipt();},21);b.interactable=q.Ready(action);MissionImage(b.transform,DianaTramArt.Sprite(t.art),new Vector2(.08f,.24f),new Vector2(.92f,.96f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.25f);}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.045f),new Vector2(.32f,.17f),dark,()=>ShowDianaReceipt(q.Hint("SIDE_DIANA_001")),22);Button("СКИНУТИ",p,new Vector2(.37f,.045f),new Vector2(.63f,.17f),gold,()=>{q.Reset(action);ShowDianaReceipt("Вибір скинуто. Чек і три огляди залишилися.");},22).interactable=q.Ready(action);Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.045f),new Vector2(.93f,.17f),accent,()=>{var r=q.Submit(action);ShowDianaReceipt(r==ChapterTwoResult.Wrong?"Час або предмет не збігається. Чек і огляди збережено.":null);},22).interactable=q.Ready(action);
        }
        void ShowTramTicket()
        {
            var q=CityQuest;var p=Modal("ЗАГУБЛЕНИЙ КВИТОК");bool found=q.Recorded("TRAM_FIND_TICKET");MissionImage(p,DianaTramArt.Sprite(4),new Vector2(.07f,.28f),new Vector2(.44f,.79f));Label(p.gameObject,found?"Початок → кінець\nЗнаки квитка":"Спершу знайди квиток на низькому стенді біля Ірини.",27,ink,TextAnchor.MiddleCenter,new Vector2(.49f,.65f),new Vector2(.93f,.79f));
            if(found){for(int i=0;i<2;i++){string symbol=DianaTramEvidence.Data.ticketSymbols[i];float x=.51f+i*.23f;DianaGlyph(p,symbol,new Vector2(x,.42f),new Vector2(x+.18f,.63f));Label(p.gameObject,DianaTramEvidence.Symbol(symbol),23,ink,TextAnchor.MiddleCenter,new Vector2(x,.34f),new Vector2(x+.18f,.42f));}Label(p.gameObject,"Квиток, знаки й схема створені для гри. Це не історичний транспортний документ.",22,ink,TextAnchor.MiddleCenter,new Vector2(.49f,.22f),new Vector2(.93f,.34f));}
            Button("ДО СХЕМИ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),accent,()=>ShowTramRoutes(),23);Button("МАПА МІСЦЯ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),dark,DianaMap,22);
        }
        void ShowTramRoutes(string message=null)
        {
            var q=CityQuest;const string action="TRAM_CHECK_ROUTE";bool matched=q.Recorded(action);var p=PuzzleModal(matched?"ТРАМВАЙНА СХЕМА · МАРШРУТ ЗІСТАВЛЕНО":"ТРАМВАЙНА СХЕМА ДО СПРАВИ",action);bool ready=q.Ready(action)&&!matched;string selected=q.Puzzle(action,false)?.values.FirstOrDefault();var info=Label(p.gameObject,message??(matched?"✓ Маршрут Б: листок → ключ → міст. Схему можна перечитати.":ready?"Квиток: ЛИСТОК → МІСТ. Зістав початок і кінець. Усі три маршрути вигадані для загадки.":"Спершу знайди квиток і фізично оглянь переносний стенд зі схемою біля Ірини."),23,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.81f));info.enableAutoSizing=true;info.fontSizeMin=21;info.fontSizeMax=23;
            for(int i=0;i<3;i++){var r=DianaTramEvidence.Data.routes[i];float y=.52f-i*.16f;var b=Button((selected==r.id?"→ ":"")+r.name,p,new Vector2(.07f,y),new Vector2(.93f,y+.145f),selected==r.id?gold:new Color(.84f,.77f,.64f),()=>{q.SetSlot(action,0,r.id);ShowTramRoutes();},24);b.interactable=ready;var label=b.GetComponentInChildren<Text>();label.color=ink;label.rectTransform.anchorMin=new Vector2(.02f,.05f);label.rectTransform.anchorMax=new Vector2(.27f,.95f);for(int k=0;k<3;k++){float x=.30f+k*.23f;DianaGlyph(b.transform,r.symbols[k],new Vector2(x,.30f),new Vector2(x+.17f,.94f));Label(b.gameObject,DianaTramEvidence.Symbol(r.symbols[k]),19,ink,TextAnchor.MiddleCenter,new Vector2(x,.025f),new Vector2(x+.17f,.31f));if(k<2)Label(b.gameObject,"→",25,ink,TextAnchor.MiddleCenter,new Vector2(x+.17f,.37f),new Vector2(x+.23f,.92f));}}
            Button("КВИТОК",p,new Vector2(.07f,.035f),new Vector2(.26f,.155f),dark,ShowTramTicket,20);Button("ПІДКАЗКА",p,new Vector2(.28f,.035f),new Vector2(.47f,.155f),dark,()=>ShowTramRoutes(q.Hint("SIDE_TRAM_001")),20);Button("СКИНУТИ",p,new Vector2(.49f,.035f),new Vector2(.68f,.155f),gold,()=>{q.Reset(action);ShowTramRoutes("Вибір скинуто. Квиток і огляд схеми збережено.");},20).interactable=ready;Button(matched?"РЕЗУЛЬТАТ":"ПЕРЕВІРИТИ",p,new Vector2(.70f,.035f),new Vector2(.93f,.155f),accent,()=>{if(matched){ShowTramReturn(false);return;}var r=q.Submit(action);if(q.Recorded(action))ShowTramReturn(false);else ShowTramRoutes(r==ChapterTwoResult.Wrong?"Цей маршрут не збігається з двома знаками квитка. Спробуй інший.":null);},20).interactable=ready||matched;
        }
        void ShowTramReturn(bool physical)
        {
            var q=CityQuest;bool done=q.Done("SIDE_TRAM_001");var p=Modal(done?"ТРАМВАЙНА ЛИСТІВКА · КВИТОК ПОВЕРНУТО":"МАРШРУТ ЗНАЙДЕНО · ПОВЕРНИ КВИТОК");MissionImage(p,DianaTramArt.Sprite(done?5:4),new Vector2(.07f,.25f),new Vector2(.47f,.79f));var body=Label(p.gameObject,done?ChapterTwoQuestCatalog.Rule("SIDE_TRAM_001").completion:physical?"Ірина: «Листок → ключ → міст. Так, це мій квиток!».\n\nОкремо поверни його, щоб отримати листівку.":"Зіставлено маршрут Б: листок → ключ → міст.\n\nКвиток ще не повернуто. Підійди до Ірини й обери повернення в розмові. Нотатник не повертає його дистанційно.",26,ink,TextAnchor.MiddleLeft,new Vector2(.52f,.26f),new Vector2(.92f,.79f));body.enableAutoSizing=true;body.fontSizeMin=23;body.fontSizeMax=26;
            Button("МАПА МІСЦЯ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,DianaMap,22);Button(done?"СПРАВИ":"ПОВЕРНУТИ КВИТОК",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>{if(done)ShowChapterTwoCases();else{q.ReturnTramTicket();ShowTramReturn(true);}},22).interactable=done||physical&&q.Ready("TRAM_RETURN_TICKET");
        }
    }
}
