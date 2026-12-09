using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        static readonly string[] OperaThemes={"Можливості","Визначні люди","Кохання","Література"};
        string OperaCaseSummary(string id,bool available,bool done)=>id!="CH2_MAIN_04"?null:done?ChapterTwoQuestCatalog.Rule(id).completion:!available?"Принеси три сторінки з ринку, Вірменки та Дзиґи й слід до Опери. Площу та історичну довідку можна оглядати вже зараз.":"Прочитай табличку й оглянь чотири різні смуги. Зістав їхні теми з рядком колажу, потім окремо збережи лист архіваріуса.";
        public void ShowOperaTarget(ChapterTwoMissionTarget target)
        {
            if(GameState.Current.Discover("LV_OPERA"))game.SavePosition();var q=CityQuest;q.SuggestTracking("CH2_MAIN_04");
            if(target.menu=="opera.plaque"){q.Observe("CH2_READ_OPERA_PLAQUE");ShowOperaHistory();return;}
            if(target.card<0||target.card>3)return;q.Observe("CH2_OBSERVE_STRAND_"+(target.card+1));ShowOperaStrand(target.card);
        }
        void ShowOperaHistory()
        {
            var p=Modal("ОПЕРА · ІСТОРІЯ ТА СХЕМА");
            Label(p.gameObject,"Історична довідка: декоративне освітлення фонтану пов’язане з азбукою Морзе й чотирма темами міста. Точне розташування міського коду тут не відтворено.",24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.64f),new Vector2(.93f,.81f));
            for(int i=0;i<4;i++){float x=.055f+i*.225f;MissionImage(p,OperaMissionArt.Sprite(i),new Vector2(x,.34f),new Vector2(x+.215f,.62f));Label(p.gameObject,OperaThemes[i],20,ink,TextAnchor.MiddleCenter,new Vector2(x,.275f),new Vector2(x+.215f,.34f));}
            Label(p.gameObject,"Джерело тем: lviv.travel · «Фонтани Львова».\nІлюстрації, покажчики та детективний рядок — авторська ігрова вигадка.",20,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.16f),new Vector2(.93f,.265f));
            Button("ЧОТИРИ ТЕМИ",p,new Vector2(.17f,.035f),new Vector2(.83f,.14f),accent,()=>ShowOperaThemes(),23);
        }
        void ShowOperaStrand(int index)
        {
            var q=CityQuest;var p=Modal("СМУГА "+(index+1)+" · "+OperaThemes[index].ToUpperInvariant());MissionImage(p,OperaMissionArt.Sprite(index),new Vector2(.07f,.29f),new Vector2(.45f,.79f));
            string[] notes={"Відчинений портал — наша ілюстрація можливостей. Міська тема говорить про можливості Львова.","Три вигадані постаті — наша ілюстрація визначних людей. Це не портрети конкретних історичних осіб.","Двоє горобців і стрічка — наша ілюстрація кохання. Це окрема тема, відмінна від літератури.","Книжка, перо й лампа — наша ілюстрація літератури. Порівняй її з рядком на звороті детективного колажу."};
            string status=q.Recorded("CH2_OBSERVE_STRAND_"+(index+1))?"Цю смугу записано. Різних смуг: "+Enumerable.Range(1,4).Count(i=>q.Recorded("CH2_OBSERVE_STRAND_"+i))+"/4.":"Ілюстрацію можна оглядати. Для справи принеси попередні сторінки й фізично прочитай табличку перед Оперою.";
            Label(p.gameObject,notes[index]+"\n\n"+status+"\n\nІгровий покажчик не відтворює справжній код Морзе. Вода й анімація не потрібні.",25,ink,TextAnchor.MiddleLeft,new Vector2(.50f,.29f),new Vector2(.92f,.79f));
            Button("ІСТОРИЧНА ДОВІДКА",p,new Vector2(.07f,.05f),new Vector2(.48f,.18f),dark,ShowOperaHistory,21);Button("ЗІСТАВИТИ ТЕМИ",p,new Vector2(.52f,.05f),new Vector2(.93f,.18f),accent,()=>ShowOperaThemes(),22);
        }
        void ShowOperaThemes(string message=null)
        {
            var q=CityQuest;if(q.Done("CH2_MAIN_04")){ShowOperaEnding();return;}if(q.Recorded("CH2_SELECT_LITERATURE")){ShowOperaNote();return;}
            const string action="CH2_SELECT_LITERATURE";var p=PuzzleModal("ЧОТИРИ ТЕМИ · СЛІД МАРТИ",action);var answer=q.Puzzle(action,false)?.values.FirstOrDefault();
            string prompt=q.Ready(action)?"Рядок із колажу: «Не кохання й не слава: зі сторінок постає місто». Яку з чотирьох тем він підказує?":"Спершу принеси три сторінки та слід із Дзиґи, прочитай табличку й оглянь чотири різні смуги. Повтор однієї не замінює іншу.";
            var guidance=Label(p.gameObject,message??prompt,24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.66f),new Vector2(.93f,.81f));guidance.enableAutoSizing=true;guidance.fontSizeMin=21;guidance.fontSizeMax=24;
            for(int i=0;i<4;i++)
            {
                int k=i;float x=i%2==0?.06f:.53f,y=i<2?.43f:.20f;string option=ChapterTwoQuestCatalog.Action(action).options[i];bool seen=q.Recorded("CH2_OBSERVE_STRAND_"+(i+1));
                var b=Button((seen?"✓ ":"○ ")+OperaThemes[i],p,new Vector2(x,y),new Vector2(x+.41f,y+.20f),answer==option?accent:dark,()=>{q.SetSlot(action,0,option);ShowOperaThemes();},24);b.interactable=q.Ready(action);var colors=b.colors;colors.disabledColor=Color.white;b.colors=colors;MissionImage(b.transform,OperaMissionArt.Sprite(k),new Vector2(.025f,.05f),new Vector2(.40f,.95f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.43f,.05f);label.rectTransform.anchorMax=new Vector2(.97f,.95f);
            }
            Button("ПІДКАЗКА",p,new Vector2(.06f,.035f),new Vector2(.32f,.145f),dark,()=>ShowOperaThemes(q.Hint("CH2_MAIN_04")),21);Button("СКИНУТИ",p,new Vector2(.37f,.035f),new Vector2(.63f,.145f),gold,()=>{q.Reset(action);ShowOperaThemes("Вибір скинуто. Усі оглянуті смуги й сторінки збережено.");},21).interactable=q.Ready(action);
            Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.035f),new Vector2(.94f,.145f),accent,()=>{var r=q.Submit(action);if(r==ChapterTwoResult.Recorded||r==ChapterTwoResult.AlreadyRecorded)ShowOperaNote();else ShowOperaThemes(r==ChapterTwoResult.Locked?"Спершу оглянь усі різні смуги й попередні свідчення.":"Ця тема не відповідає рядку про сторінки. Вибір і всі докази збережено.");},21).interactable=q.Ready(action);
        }
        void ShowOperaNote(bool readCompleted=false)
        {
            var q=CityQuest;bool done=q.Done("CH2_MAIN_04");if(done&&!readCompleted){ShowOperaEnding();return;}var p=Modal(done?"АРХІВАРІУС · ЗБЕРЕЖЕНИЙ ЛИСТ":"АРХІВАРІУС · ЛИСТ ДО СПРАВИ");MissionImage(p,OperaMissionArt.Sprite(3),new Vector2(.07f,.29f),new Vector2(.44f,.79f));
            var letter=Label(p.gameObject,"«Книгу загублених легенд відновлено. Три нові сторінки додають до неї розділ «Голоси міста»: ринок, кав’ярню й галерею. Книга живе, доки її читають. Твоя прогулянка триває».\n\n"+(done?"Лист збережено; додаткові справи відкриті.":"Збережи лист, щоб завершити головну історію. Додаткові справи залишаються відкритими."),26,ink,TextAnchor.MiddleLeft,new Vector2(.49f,.29f),new Vector2(.92f,.79f));letter.enableAutoSizing=true;letter.fontSizeMin=22;letter.fontSizeMax=26;
            if(done){Button("ДО ПРОГУЛЯНКИ",p,new Vector2(.16f,.05f),new Vector2(.84f,.19f),accent,ClearModal,25);return;}
            Button("ЗБЕРЕГТИ ЛИСТ",p,new Vector2(.16f,.05f),new Vector2(.84f,.19f),accent,()=>{var result=q.AcceptOperaNote();if(result==ChapterTwoResult.Completed||result==ChapterTwoResult.AlreadyComplete)ShowOperaEnding();},25).interactable=q.Ready("CH2_FINAL_NOTE");
        }
        void ShowOperaEnding()
        {
            var p=Modal("РОЗДІЛ II · ГОЛОСИ МІСТА");MissionImage(p,OperaMissionArt.Sprite(3),new Vector2(.07f,.30f),new Vector2(.43f,.79f));Label(p.gameObject,ChapterTwoQuestCatalog.Rule("CH2_MAIN_04").completion,27,ink,TextAnchor.MiddleLeft,new Vector2(.49f,.48f),new Vector2(.92f,.78f));Label(p.gameObject,"✓ РОЗДІЛ «ГОЛОСИ МІСТА» ЗІБРАНО\n✓ ВІЛЬНУ ПРОГУЛЯНКУ ВІДКРИТО",22,ink,TextAnchor.MiddleLeft,new Vector2(.49f,.36f),new Vector2(.92f,.47f));Button("ПРОЧИТАТИ ЛИСТ",p,new Vector2(.07f,.235f),new Vector2(.32f,.345f),dark,()=>ShowOperaNote(true),17);Button("ПЕРЕГОРНУТИ СТОРІНКИ",p,new Vector2(.36f,.235f),new Vector2(.93f,.345f),gold,()=>ShowOperaRecap(0),22);Button("ДО ВІЛЬНОЇ ПРОГУЛЯНКИ",p,new Vector2(.07f,.05f),new Vector2(.93f,.19f),accent,ClearModal,25);
        }
        void ShowOperaRecap(int index)
        {
            if(!CityQuest.Done("CH2_MAIN_04")){ShowOperaThemes();return;}
            index=Mathf.Clamp(index,0,2);
            string[] titles={"РИНОК · СТОРІНКА 1","ВІРМЕНКА · СТОРІНКА 2","ДЗИҐА · СТОРІНКА 3"};
            string[] lines={
                "На книжковому ринку три обкладинки зі спільним листком привели тебе до Вірменської, 19.",
                "У «Вірменці» розмови й ілюстровані спогади допомогли впорядкувати три чашки. Наступний слід вів до Дзиґи.",
                "У «Дзиґі» три шари колажу склалися в підказку до площі перед Оперою."
            };
            var p=Modal(titles[index]);
            MissionImage(p,index==0?MarketMissionArt.Sprite(0):index==1?VirmenkaMissionArt.Sprite(0):DzygaMissionArt.Sprite(0),new Vector2(.08f,.28f),new Vector2(.43f,.79f));
            var body=Label(p.gameObject,lines[index],28,ink,TextAnchor.MiddleLeft,new Vector2(.49f,.28f),new Vector2(.92f,.79f));body.enableAutoSizing=true;body.fontSizeMin=23;body.fontSizeMax=28;
            Button("‹ СТОРІНКА",p,new Vector2(.07f,.05f),new Vector2(.32f,.19f),dark,()=>{if(index==0)ShowOperaEnding();else ShowOperaRecap(index-1);},22);
            Button(index==2?"ОСТАННЯ СТОРІНКА":"ДАЛІ",p,new Vector2(.38f,.05f),new Vector2(.93f,.19f),accent,()=>{if(index==2)ShowOperaRecapFinal();else ShowOperaRecap(index+1);},23);
        }
        void ShowOperaRecapFinal()
        {
            var p=Modal("ТРИ ГОЛОСИ МІСТА");
            MissionImage(p,OperaMissionArt.Sprite(3),new Vector2(.08f,.28f),new Vector2(.42f,.79f));
            Label(p.gameObject,"Книжки, голоси кав’ярні й образи галереї тепер звучать разом. Новий розділ «Голоси міста» доповнив Книгу загублених легенд. Твоя прогулянка Львовом триває.",29,ink,TextAnchor.MiddleLeft,new Vector2(.48f,.28f),new Vector2(.92f,.79f));
            Button("ПРОЧИТАТИ ЛИСТ",p,new Vector2(.07f,.05f),new Vector2(.45f,.19f),dark,()=>ShowOperaNote(true),21);
            Button("ДО ВІЛЬНОЇ ПРОГУЛЯНКИ",p,new Vector2(.49f,.05f),new Vector2(.93f,.19f),accent,ClearModal,21);
        }
    }
}
