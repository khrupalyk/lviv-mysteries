using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        string StryiLychakivSummary(string id,bool done)=>id=="STRYI_BOTANY"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Богдан пропонує три навчальні зразки. Оглянь різні рослини, зістав їхні чорні контури й поверни відсутній малюнок у зошит. Орієнтуйся на форму, а не колір.":id=="LYCHAKIV_LETTERS"?done?ChapterTwoQuestCatalog.Rule(id).completion:"У читальні Олена показує чотири листи до справи. Прочитай їх біля різних столів і віднови порядок за посиланнями в тексті. Історичний контекст — на окремому стенді.":null;
        public void ShowStryiLychakivTarget(ChapterTwoMissionTarget target)
        {
            var q=CityQuest;
            if(target.menu.StartsWith("stryi.",StringComparison.Ordinal))
            {
                if(game.sceneKind!=SceneKind.StryiskyiPark)return;if(GameState.Current.Discover(StryiskyiParkMap.Location))game.SavePosition();q.SuggestTracking("STRYI_BOTANY");
                if(target.menu=="stryi.gardener"){q.TalkBotanyGardener();ShowBotanyGardener();}else if(target.card>=0&&target.card<3){q.InspectBotanyPlant(target.card);ShowBotanyPlant(target.card);}return;
            }
            if(game.sceneKind!=SceneKind.LychakivArchive)return;if(GameState.Current.Discover(LychakivArchiveMap.Location))game.SavePosition();q.SuggestTracking("LYCHAKIV_LETTERS");
            if(target.menu=="lych.archivist"){q.TalkLychakivArchivist();ShowLychakivArchivist();}else if(target.menu=="lych.context"){q.ReadLychakivContext();ShowLychakivContext();}else if(target.menu=="lych.bundle")ShowLychakivCards();else if(target.card>=0&&target.card<4){q.ReadLychakivLetter(target.card);ShowLychakivLetter(target.card,target.GetComponent<MapInspection>());}
        }
        Image BotanyImage(Transform parent,int index,Vector2 min,Vector2 max,bool silhouette=false)
        {
            var image=UI(silhouette?"Original plant alpha silhouette "+index:"Original studied plant sprite "+index,parent,min,max,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();image.sprite=PixelArt.ParkPlant(index);image.preserveAspect=true;image.color=silhouette?Color.black:Color.white;image.raycastTarget=false;return image;
        }
        Text StryiLychakivLine(Transform parent,string text)
        {
            var line=Label(parent.gameObject,text,23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.75f),new Vector2(.94f,.85f));line.enableAutoSizing=true;line.fontSizeMin=20;line.fontSizeMax=23;return line;
        }
        void ShowBotanyGardener()
        {
            var p=Modal("БОГДАН · ЗОШИТ РОСЛИН");BotanyImage(p,0,new Vector2(.07f,.30f),new Vector2(.38f,.79f));ScientistsPotockiBody(p,"«Не зривай рослин. Оглянь три навчальні зразки А, Б та В. Їхні контури різні навіть без кольору. Коли зіставиш силуети, знайди, якого малюнка бракує в моєму зошиті».\n\nУмовні зразки не позначають конкретні ботанічні види.",new Vector2(.43f,.29f),new Vector2(.93f,.79f),25);Button("КАРТКИ ЗРАЗКІВ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowBotanyCards,22);Button("ДО ЗОШИТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBotanyCase(),23);
        }
        void ShowBotanyPlant(int index)
        {
            if(!CityQuest.BotanyPlantSeen(index)){ShowBotanyCards();return;}var d=StryiLychakivEvidence.Data.plants[index];var p=Modal(d.label.ToUpperInvariant()+" · НАВЧАЛЬНИЙ ЗРАЗОК");BotanyImage(p,index,new Vector2(.07f,.37f),new Vector2(.36f,.79f));BotanyImage(p,index,new Vector2(.40f,.37f),new Vector2(.69f,.79f),true);Label(p.gameObject,"КОЛІР",21,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.29f),new Vector2(.36f,.36f));Label(p.gameObject,"КОНТУР",21,ink,TextAnchor.MiddleCenter,new Vector2(.40f,.29f),new Vector2(.69f,.36f));ScientistsPotockiBody(p,d.shape,new Vector2(.72f,.30f),new Vector2(.94f,.78f),24);Button("КАРТКИ ЗРАЗКІВ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowBotanyCards,22);Button("ДО СИЛУЕТІВ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBotanySilhouettes(),23);
        }
        void ShowBotanyCards()
        {
            var q=CityQuest;var p=Modal("ТРИ НАВЧАЛЬНІ ЗРАЗКИ · ЗІБРАНІ КАРТКИ");StryiLychakivLine(p,"Нові спостереження отримуй біля різних рослин. Тут — тільки вже оглянуте.");
            for(int i=0;i<3;i++){int index=i;bool seen=q.BotanyPlantSeen(i);float x=.06f+i*.30f;var b=Button(seen?StryiLychakivEvidence.Data.plants[i].label:"ЩЕ НЕ ОГЛЯНУТО",p,new Vector2(x,.28f),new Vector2(x+.28f,.71f),dark,()=>ShowBotanyPlant(index),21);b.interactable=seen;if(seen)BotanyImage(b.transform,i,new Vector2(.05f,.23f),new Vector2(.95f,.97f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.22f);}
            Button("ПАРК · ДОВІДКА",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowBotanySource,22);Button("ДО ЗОШИТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBotanyCase(),23);
        }
        void ShowBotanySource()
        {
            var d=StryiLychakivEvidence.Data;var p=Modal("СТРИЙСЬКИЙ ПАРК · ДОВІДКА");ScientistsPotockiBody(p,d.parkHistory+"\n\nОфіційний міський путівник:\n"+d.parkSource.Replace("/ua/","/ua/\n")+"\n\nФотографій і справжніх ботанічних етикеток у зошиті немає.",new Vector2(.08f,.28f),new Vector2(.92f,.79f),25);Button("КАРТКИ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowBotanyCards,22);Button("ДО ЗОШИТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBotanyCase(),23);
        }
        void ShowBotanyCase(){if(CityQuest.Recorded("STRYI_MATCH_SILHOUETTES"))ShowBotanyNotebook();else ShowBotanySilhouettes();}
        void ShowBotanySilhouettes(string message=null,int selected=0)
        {
            const string action="STRYI_MATCH_SILHOUETTES";var q=CityQuest;bool ready=q.Ready(action),solved=q.Recorded(action);selected=Mathf.Clamp(selected,0,2);int row=selected;var p=PuzzleModal(solved?"СИЛУЕТИ ЗІСТАВЛЕНО · ДО ЗОШИТА":"БОТАНІЧНА ЗАГАДКА · ТРИ СИЛУЕТИ",action);var values=q.Puzzle(action,false)?.values;
            StryiLychakivLine(p,message??(ready?"Обери силует, потім зразок. Форма працює без кольору; позначки дублюються літерами й числами.":"Поговори з Богданом і оглянь три різні рослини. Спостереження: "+q.DistinctTargets("STRYI_INSPECT_3_PLANTS")+"/3."));
            for(int i=0;i<3;i++){int index=i;float x=.06f+i*.30f;BotanyImage(p,StryiLychakivEvidence.SilhouetteAt(i).art,new Vector2(x,.46f),new Vector2(x+.28f,.73f),true);string value=values?.ElementAtOrDefault(i);string chosen=StryiLychakivEvidence.Data.plants.FirstOrDefault(v=>v.id==value)?.label??"обери зразок";Button((selected==i?"→ ":"")+"СИЛУЕТ "+(i+1)+" · "+chosen,p,new Vector2(x,.35f),new Vector2(x+.28f,.44f),selected==i?accent:dark,()=>ShowBotanySilhouettes(null,index),19).interactable=ready&&!solved;}
            for(int i=0;i<3;i++){var d=StryiLychakivEvidence.Data.plants[i];float x=.06f+i*.30f;Button(d.label,p,new Vector2(x,.24f),new Vector2(x+.28f,.33f),gold,()=>{bool same=q.Puzzle(action,false)?.values.ElementAtOrDefault(row)==d.id;bool changed=q.SetSlot(action,row,d.id);ShowBotanySilhouettes(changed||same?null:"Цей зразок уже зайнятий. Обери інший або скинь зіставлення.",row);},22).interactable=ready&&!solved;}
            Button("КАРТКИ ЗРАЗКІВ",p,new Vector2(.06f,.14f),new Vector2(.49f,.23f),dark,ShowBotanyCards,21);Button("ПАРК · ДОВІДКА",p,new Vector2(.53f,.14f),new Vector2(.94f,.23f),dark,ShowBotanySource,21);
            Button("ПІДКАЗКА",p,new Vector2(.06f,.02f),new Vector2(.32f,.125f),dark,()=>ShowCityMissionHint("STRYI_BOTANY",()=>ShowBotanySilhouettes(null,row)),21);Button("СКИНУТИ",p,new Vector2(.37f,.02f),new Vector2(.63f,.125f),gold,()=>{q.Reset(action);ShowBotanySilhouettes("Вибір скинуто; всі спостереження збережені.",row);},21).interactable=ready&&!solved;Button(solved?"ДО ЗОШИТА":"ПЕРЕВІРИТИ",p,new Vector2(.68f,.02f),new Vector2(.94f,.125f),accent,()=>{if(solved){ShowBotanyNotebook();return;}var r=q.Submit(action);if(r==ChapterTwoResult.Recorded)ShowBotanyNotebook();else ShowBotanySilhouettes(r==ChapterTwoResult.Wrong?"Контури ще не узгоджені. Картки залишилися; зміни відповідь.":null,row);},21).interactable=ready;
        }
        void ShowBotanyNotebook(string message=null)
        {
            const string action="STRYI_RESTORE_DRAWING";var q=CityQuest;bool ready=q.Ready(action),done=q.Done("STRYI_BOTANY");if(!ready&&!done){ShowBotanySilhouettes();return;}var d=StryiLychakivEvidence.Data;var p=Modal(done?"БОТАНІЧНИЙ ЗОШИТ · МАЛЮНОК ПОВЕРНУТО":"ЗОШИТ · ВІДСУТНІЙ МАЛЮНОК");string choice=q.Puzzle(action,false)?.values.FirstOrDefault();
            StryiLychakivLine(p,message??(done?"Три різні зразки повернулися в зошит. Навчальні рослини й малюнки створені для гри.":"У зошиті вже є два малюнки. Обери третій зі спостережених зразків, потім перевір."));
            for(int i=0;i<3;i++){float x=.06f+i*.30f;string id=i<2?d.notebookPresent[i]:choice;var plant=d.plants.FirstOrDefault(v=>v.id==id);var plate=Panel("Fictional botanical notebook page "+i,p,new Vector2(x,.36f),new Vector2(x+.28f,.73f),new Color(.96f,.88f,.69f));if(plant!=null)BotanyImage(plate.transform,plant.art,new Vector2(.06f,.18f),new Vector2(.94f,.96f));Label(plate,plant?.label??"? · БРАКУЄ МАЛЮНКА",19,ink,TextAnchor.MiddleCenter,new Vector2(.02f,.01f),new Vector2(.98f,.19f));}
            for(int i=0;i<3;i++){var plant=d.plants[i];float x=.06f+i*.30f;Button(plant.label,p,new Vector2(x,.24f),new Vector2(x+.28f,.33f),choice==plant.id?accent:gold,()=>{q.SetSlot(action,0,plant.id);ShowBotanyNotebook();},22).interactable=!done;}
            Button("КАРТКИ",p,new Vector2(.06f,.14f),new Vector2(.49f,.23f),dark,ShowBotanyCards,22);Button("ОГЛЯНУТИ СИЛУЕТИ",p,new Vector2(.53f,.14f),new Vector2(.94f,.23f),dark,()=>ShowBotanySilhouettes(),21);
            Button("ПІДКАЗКА",p,new Vector2(.06f,.02f),new Vector2(.32f,.125f),dark,()=>ShowCityMissionHint("STRYI_BOTANY",()=>ShowBotanyNotebook()),21);Button(done?"СПРАВИ":"СКИНУТИ",p,new Vector2(.37f,.02f),new Vector2(.63f,.125f),gold,()=>{if(done)ShowChapterTwoCases();else{q.Reset(action);ShowBotanyNotebook("Вибір малюнка скинуто; зіставлені силуети збережені.");}},21);Button(done?"ДОВІДКА":"ПЕРЕВІРИТИ",p,new Vector2(.68f,.02f),new Vector2(.94f,.125f),accent,()=>{if(done){ShowBotanySource();return;}var r=q.Submit(action);ShowBotanyNotebook(r==ChapterTwoResult.Wrong?"Цей малюнок уже є. Порівняй два заповнені аркуші; бракує третього зразка.":null);},21);
        }
        void ShowLychakivArchivist()
        {
            var p=Modal("ОЛЕНА · АРХІВАРКА");MissionImage(p,StryiLychakivArt.Archive(3),new Vector2(.07f,.30f),new Vector2(.42f,.79f));ScientistsPotockiBody(p,"«Цей пакунок створили для гри. На чотирьох ілюстрованих столах лежать різні листи Таїси й Нестора. Прочитай їх і простеж, який документ відповідає на попередній».\n\n"+StryiLychakivEvidence.Data.fiction+"\n\nІсторична довідка — на окремому стенді біля входу.",new Vector2(.47f,.29f),new Vector2(.93f,.79f),24);Button("ПАКУНОК",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowLychakivCards,23);Button("УПОРЯДКУВАТИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowLychakivOrder(),23);
        }
        void ShowLychakivContext(bool source=false)
        {
            var d=StryiLychakivEvidence.Data;var p=Modal(source?"ЛИЧАКІВ · ІСТОРИЧНЕ ДЖЕРЕЛО":"ІСТОРИЧНИЙ КОНТЕКСТ · ОКРЕМО ВІД ГРИ");ScientistsPotockiBody(p,d.archiveHistory+(source?"\n\nОфіційний міський путівник:\n"+d.archiveSource.Replace("/ua/","/ua/\n"):"\n\nГРА: "+d.fiction),new Vector2(.08f,.28f),new Vector2(.92f,.79f),25);Button(source?"КОНТЕКСТ":"ДЖЕРЕЛО",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,()=>ShowLychakivContext(!source),22);Button("ДО ЛИСТІВ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowLychakivOrder(),23);
        }
        void ShowLychakivCards()
        {
            var q=CityQuest;var p=Modal("ПАКУНОК · УЖЕ ПРОЧИТАНІ ЛИСТИ");StryiLychakivLine(p,"Нові листи читай біля різних ілюстрованих столів. Пакунок лише перечитує зібране.");
            for(int i=0;i<4;i++){int index=i;var d=StryiLychakivEvidence.Data.letters[i];bool seen=q.LychakivLetterSeen(i);float x=.05f+i*.225f;var b=Button(seen?d.title:"ЩЕ НЕ ПРОЧИТАНО",p,new Vector2(x,.29f),new Vector2(x+.215f,.71f),dark,()=>ShowLychakivLetter(index),19);b.interactable=seen;if(seen)MissionImage(b.transform,StryiLychakivArt.Archive(d.art),new Vector2(.03f,.24f),new Vector2(.97f,.97f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.23f);}
            Button("ІСТОРИЧНИЙ КОНТЕКСТ",p,new Vector2(.07f,.05f),new Vector2(.55f,.18f),dark,()=>ShowLychakivContext(),21);Button("УПОРЯДКУВАТИ",p,new Vector2(.59f,.05f),new Vector2(.93f,.18f),accent,()=>ShowLychakivOrder(),22);
        }
        void ShowLychakivLetter(int index,MapInspection inspection=null)
        {
            if(!CityQuest.LychakivLetterSeen(index)){ShowLychakivCards();return;}var d=StryiLychakivEvidence.Data.letters[index];var p=Modal(d.title.ToUpperInvariant()+" · ЛИСТ ДО СПРАВИ");MissionImage(p,StryiLychakivArt.Archive(d.art),new Vector2(.06f,.32f),new Vector2(.40f,.79f));ScientistsPotockiBody(p,d.text+"\n\n"+d.author+" · персонаж цієї історії.\nНе реальний архівний документ.",new Vector2(.45f,.28f),new Vector2(.94f,.79f),25);
            Button("ІЛЮСТРАЦІЯ",p,new Vector2(.06f,.05f),new Vector2(.32f,.18f),dark,()=>{if(inspection){game.StartInspectionView(inspection);}else ShowLychakivArtwork(index);},21);Button("ПАКУНОК",p,new Vector2(.37f,.05f),new Vector2(.63f,.18f),dark,ShowLychakivCards,21);Button("УПОРЯДКУВАТИ",p,new Vector2(.68f,.05f),new Vector2(.94f,.18f),accent,()=>ShowLychakivOrder(),20);
        }
        void ShowLychakivArtwork(int index)
        {
            var p=Modal(LychakivArchiveMap.Titles[index].ToUpperInvariant()+" · ІЛЮСТРАЦІЯ ДО СПРАВИ");MissionImage(p,StryiLychakivArt.Archive(index),new Vector2(.15f,.26f),new Vector2(.85f,.79f));Button("ДО ЛИСТА",p,new Vector2(.20f,.05f),new Vector2(.80f,.18f),accent,()=>ShowLychakivLetter(index),23);
        }
        void ShowLychakivOrder(string message=null)
        {
            const string action="LYCHAKIV_ORDER_LETTERS";var q=CityQuest;bool ready=q.Ready(action),done=q.Done("LYCHAKIV_LETTERS");var p=Modal(done?"ЛИСТ ДО МИНУЛОГО · ПАКУНОК УПОРЯДКОВАНО":"ЛИСТ ДО МИНУЛОГО · ПОРЯДОК ДОКУМЕНТІВ");var values=q.Puzzle(action,false)?.values;
            string text=done?"Прохання → Відповідь → Перелік → Повернення. Історична довідка — на окремому стенді.":ready?"Торкнися листів у потрібному порядку. Шукай у текстах згадки попередньої дії.":"Потрібні розмова, стенд і чотири різні листи. Прочитано: "+q.DistinctTargets("LYCHAKIV_READ_4_LETTERS")+"/4.";var label=Label(p.gameObject,message??text,23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.76f),new Vector2(.94f,.84f));label.enableAutoSizing=true;label.fontSizeMin=20;label.fontSizeMax=23;
            for(int i=0;i<4;i++){var d=StryiLychakivEvidence.Data.letters[i];float x=.05f+i*.225f;bool seen=q.LychakivLetterSeen(i);var b=Button(seen?d.title:"ЗНАЙДИ ЛИСТ",p,new Vector2(x,.43f),new Vector2(x+.215f,.73f),dark,()=>{q.Append(action,d.id);ShowLychakivOrder();},20);b.interactable=seen&&ready&&!done&&!(values?.Contains(d.id)??false);if(seen)MissionImage(b.transform,StryiLychakivArt.Archive(d.art),new Vector2(.03f,.25f),new Vector2(.97f,.97f));var title=b.GetComponentInChildren<Text>();title.rectTransform.anchorMin=new Vector2(.02f,.01f);title.rectTransform.anchorMax=new Vector2(.98f,.24f);var colors=b.colors;colors.disabledColor=Color.white;b.colors=colors;
                string chosen=values?.ElementAtOrDefault(i);var letter=StryiLychakivEvidence.Data.letters.FirstOrDefault(v=>v.id==chosen);var slot=Panel("Persisted archive order slot "+i,p,new Vector2(x,.26f),new Vector2(x+.215f,.40f),gold);Label(slot,(i+1)+". "+(letter?.title??"—"),21,ink,TextAnchor.MiddleCenter);
            }
            Button("ПЕРЕЧИТАТИ ЛИСТИ",p,new Vector2(.06f,.145f),new Vector2(.49f,.235f),dark,ShowLychakivCards,21);Button("ІСТОРИЧНИЙ КОНТЕКСТ",p,new Vector2(.53f,.145f),new Vector2(.94f,.235f),dark,()=>ShowLychakivContext(),20);
            Button("ПІДКАЗКА",p,new Vector2(.06f,.02f),new Vector2(.32f,.125f),dark,()=>ShowCityMissionHint("LYCHAKIV_LETTERS",()=>ShowLychakivOrder()),21);Button(done?"СПРАВИ":"СКИНУТИ",p,new Vector2(.37f,.02f),new Vector2(.63f,.125f),gold,()=>{if(done)ShowChapterTwoCases();else{q.Reset(action);ShowLychakivOrder("Порядок скинуто; прочитані листи та контекст збережені.");}},21).interactable=ready;Button(done?"ДЖЕРЕЛО":"ПЕРЕВІРИТИ",p,new Vector2(.68f,.02f),new Vector2(.94f,.125f),accent,()=>{if(done){ShowLychakivContext(true);return;}var r=q.Submit(action);ShowLychakivOrder(r==ChapterTwoResult.Wrong?"Порядок не узгоджується з листами. Документи збережені; перечитай і спробуй ще.":null);},21).interactable=ready;
        }
    }
}
