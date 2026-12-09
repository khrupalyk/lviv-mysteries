using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        string DzygaCaseSummary(string id,bool available,bool done)
        {
            if(id!="CH2_MAIN_03"&&id!="SIDE_DZYGA_001")return null;if(done)return ChapterTwoQuestCatalog.Rule(id).completion;
            if(!available)return "Спершу віднови спогади трьох гостей у Вірменці. Окрему справу зниклої картини можна досліджувати незалежно.";
            return id=="CH2_MAIN_03"?"Поговори з Лесею, оглянь порожню раму й два різні ескізи. Поверни три намальовані шари, щоб прочитати наступний слід.":"Оглянь закриту панель експозиції, зістав два різні ескізи й отримай явний дозвіл Іллі на показ прихованої роботи.";
        }
        string MissionStepMessage(string action)=>action=="DZYGA_COMPARE_SKETCHES"?"Ескізи зіставлено. Попроси в Іллі дозволу на показ, потім обери правильну панель.":"Дати зіставлено. Тепер знайди складену книгу.";
        public void ShowDzygaTarget(ChapterTwoMissionTarget target)
        {
            if(GameState.Current.Discover("LV_DZYGA"))game.SavePosition();var q=CityQuest;
            if(target.menu=="dzyga.artist"){q.SuggestTracking("SIDE_DZYGA_001");ShowDzygaArtist(true);return;}
            if(target.menu=="dzyga.sideframe"){q.Observe("DZYGA_CHECK_FRAME");q.SuggestTracking("SIDE_DZYGA_001");ShowDzygaSide("За пересувною панеллю є інший шар. Два різні ескізи допоможуть зрозуміти, що там намальовано. Показ потребує згоди автора.");return;}
            if(target.menu=="dzyga.sketch"){q.InspectDzygaSketch(target.card);ShowDzygaSketch(target.card);return;}
            if(target.menu=="dzyga.empty"){var r=q.Observe("CH2_INSPECT_EMPTY_FRAME");ShowDzygaFrame(r==ChapterTwoResult.Locked?"Раму можна оглядати. Для головної справи спершу принеси слід із Вірменки й поговори з Лесею.":null);return;}
            q.Observe("CH2_TALK_CURATOR");q.SuggestTracking("CH2_MAIN_03");var p=Modal("ЛЕСЯ · ДВІ ОКРЕМІ ІСТОРІЇ");MissionImage(p,DzygaMissionArt.Sprite(1),new Vector2(.07f,.30f),new Vector2(.42f,.79f));Label(p.gameObject,q.Available("CH2_MAIN_03")?"Леся: «Порожня рама праворуч підказує три шари колажу. Знайди два ескізи й поверни намальовані панелі.\n\nОкрема історія — закрита панель серед експозиції. Її автор Ілля має погодити показ». ":"Леся: «До головного колажу повернемося зі слідом із Вірменки. Закриту панель і два ескізи можна досліджувати вже зараз; згоду на показ дає Ілля». ",26,ink,TextAnchor.MiddleLeft,new Vector2(.47f,.29f),new Vector2(.92f,.79f));Button("ГОЛОВНА СПРАВА",p,new Vector2(.07f,.05f),new Vector2(.48f,.18f),accent,()=>ShowCityCase("CH2_MAIN_03"),21);Button("ЗНИКЛА КАРТИНА",p,new Vector2(.52f,.05f),new Vector2(.93f,.18f),gold,()=>ShowCityCase("SIDE_DZYGA_001"),21);
        }
        void ShowDzygaFrame(string message=null)
        {
            var q=CityQuest;var p=Modal("ПОРОЖНЯ РАМА · ТРИ ШАРИ");Label(p.gameObject,message??(q.Done("CH2_MAIN_03")?ChapterTwoQuestCatalog.Rule("CH2_MAIN_03").completion:"На підкладці три позначки: скрипка, світлові нитки й фронтон. Порожня рама належить колажу, а зниклу картину шукають в іншій панелі."),28,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.34f),new Vector2(.92f,.78f));Button("ТРИ ШАРИ",p,new Vector2(.19f,.06f),new Vector2(.81f,.20f),accent,()=>ShowDzygaCollage(),24);
        }
        void ShowDzygaSketch(int index)
        {
            if(index<0||index>1)return;var q=CityQuest;var p=Modal(index==0?"ЕСКІЗ 1 · СИНЄ ПЕРО":"ЕСКІЗ 2 · БУРШТИНОВЕ ВІКНО");MissionImage(p,DzygaMissionArt.Sketch(index),new Vector2(.07f,.29f),new Vector2(.43f,.79f));string note=index==0?"На фрагменті — синє перо з діагональним краєм. Поруч намальовано гриф скрипки: він має дивитися вгору.":"На фрагменті — золота віконна перемичка. Поруч схема: книжка під світловими нитками, фронтон над колонами.";Label(p.gameObject,note+"\n\nРізних ескізів у справі картини: "+q.DistinctTargets("DZYGA_COMPARE_SKETCHES")+"/2",25,ink,TextAnchor.MiddleLeft,new Vector2(.48f,.29f),new Vector2(.92f,.79f));Button("КОЛАЖ",p,new Vector2(.07f,.05f),new Vector2(.48f,.18f),accent,()=>ShowDzygaCollage(),22);Button("ПОРІВНЯТИ ЕСКІЗИ",p,new Vector2(.52f,.05f),new Vector2(.93f,.18f),gold,()=>ShowDzygaSide(),21);
        }
        void ShowDzygaCollage(string message=null)
        {
            const string action="CH2_ALIGN_COLLAGE";var q=CityQuest;var p=Modal("ТРИ ШАРИ · СВІТЛОВИЙ СЛІД");var values=q.Puzzle(action,false)?.values;bool done=q.Recorded(action);var guidance=Label(p.gameObject,message??(done?ChapterTwoQuestCatalog.Rule("CH2_MAIN_03").completion:q.Ready(action)?"Поверни кожен шар. Гриф — угору, книжка — під нитками, фронтон — над колонами.":"Спершу поговори з Лесею, оглянь порожню раму й два різні ескізи. Головний слід приходить із Вірменки."),24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.71f),new Vector2(.94f,.81f));guidance.enableAutoSizing=true;guidance.fontSizeMin=20;guidance.fontSizeMax=24;
            string[] names={"СКРИПКА","СВІТЛОВІ НИТКИ","ФРОНТОН"};int[] initial={270,180,90};
            for(int i=0;i<3;i++){int index=i;float x=.06f+i*.30f;int turn=values!=null&&values.Count>i&&int.TryParse(values[i],out int parsed)?parsed:0;var art=UI("Original rotating panel "+i,p,new Vector2(x,.42f),new Vector2(x+.28f,.68f),Vector2.zero,Vector2.zero);art.gameObject.AddComponent<Image>().sprite=DzygaMissionArt.Sprite(i);art.GetComponent<Image>().preserveAspect=true;art.GetComponent<Image>().raycastTarget=false;art.localRotation=Quaternion.Euler(0,0,-(initial[i]+turn)%360);Label(p.gameObject,names[i]+" · "+turn+"°",20,ink,TextAnchor.MiddleCenter,new Vector2(x,.36f),new Vector2(x+.28f,.41f));Button("−90°",p,new Vector2(x,.22f),new Vector2(x+.13f,.34f),dark,()=>{q.RotatePuzzle(action,index,-1);ShowDzygaCollage();},24).interactable=q.Ready(action)&&!done;Button("+90°",p,new Vector2(x+.15f,.22f),new Vector2(x+.28f,.34f),dark,()=>{q.RotatePuzzle(action,index,1);ShowDzygaCollage();},24).interactable=q.Ready(action)&&!done;}
            if(done){Button("СЛІД · ПЛОЩА ПЕРЕД ОПЕРОЮ",p,new Vector2(.07f,.045f),new Vector2(.93f,.16f),accent,()=>MissionDestination("CH2_MAIN_04"),22);return;}MissionPuzzleFooter(p,action,m=>ShowDzygaCollage(m));
        }
        void ShowDzygaSide(string message=null)
        {
            var q=CityQuest;if(q.Recorded("DZYGA_TALK_ARTIST")||q.Done("SIDE_DZYGA_001")){ShowDzygaReveal(message);return;}if(q.Recorded("DZYGA_COMPARE_SKETCHES")){ShowDzygaArtist(false,message);return;}
            const string action="DZYGA_COMPARE_SKETCHES";var p=PuzzleModal("ПОРІВНЯЙ ДВА РІЗНІ ЕСКІЗИ",action);Label(p.gameObject,message??"Яка авторська картина поєднує синє перо й золоту віконну перемичку? Оглянь обидва різні фрагменти після закритої панелі.",24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.70f),new Vector2(.94f,.81f));for(int i=0;i<2;i++)MissionImage(p,DzygaMissionArt.Sketch(i),new Vector2(.07f+i*.27f,.36f),new Vector2(.30f+i*.27f,.66f));var selected=q.Puzzle(action,false)?.values.FirstOrDefault();string[] ids={"bluebird","lantern","arches"},labels={"Синій птах","Мідний ліхтар","Кам’яні арки"};for(int i=0;i<3;i++){string id=ids[i];float top=.66f-i*.14f;Button(labels[i],p,new Vector2(.64f,top-.12f),new Vector2(.94f,top),selected==id?accent:dark,()=>{q.SetSlot(action,0,id);ShowDzygaSide();},23).interactable=q.Ready(action);}Label(p.gameObject,"Різних ескізів: "+q.DistinctTargets(action)+"/2 · Повтор одного не замінює другий",20,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.20f),new Vector2(.94f,.29f));MissionPuzzleFooter(p,action,m=>ShowDzygaSide(m));
        }
        void ShowDzygaArtist(bool atArtist,string message=null)
        {
            var q=CityQuest;var p=Modal("ІЛЛЯ · ДОЗВІЛ НА ПОКАЗ");bool consent=q.Recorded("DZYGA_TALK_ARTIST");MissionImage(p,DzygaMissionArt.Sprite(3),new Vector2(.07f,.30f),new Vector2(.42f,.79f));Label(p.gameObject,message??(consent?"Ілля вже погодив показ. Можна обрати пересувну панель експозиції. Роботу не забирають із галереї.":!q.Ready("DZYGA_TALK_ARTIST")?"Ілля: «Спершу порівняй два різні ескізи. Тоді знатимемо, яку роботу відкриваємо». ":atArtist?"Ілля: «На моїй картині — синій птах біля бурштинового вікна. Вона під нижньою пересувною панеллю. Попросиш дозволу на показ?»":"Поговори з Іллею в галереї та попроси явного дозволу на показ. Огляд ескізів не замінює згоди автора."),26,ink,TextAnchor.MiddleLeft,new Vector2(.47f,.28f),new Vector2(.92f,.79f));
            if(consent)Button("ОБРАТИ ПАНЕЛЬ",p,new Vector2(.19f,.06f),new Vector2(.81f,.20f),accent,()=>ShowDzygaReveal(),23);else if(atArtist)Button("ПРОСИТИ ДОЗВІЛ НА ПОКАЗ",p,new Vector2(.07f,.06f),new Vector2(.93f,.20f),accent,()=>{q.AgreeExhibit();ShowDzygaArtist(true);},23).interactable=q.Ready("DZYGA_TALK_ARTIST");else Button("ПОКАЗАТИ ГАЛЕРЕЮ",p,new Vector2(.19f,.06f),new Vector2(.81f,.20f),gold,()=>MissionDestination("SIDE_DZYGA_001"),23);
        }
        void ShowDzygaReveal(string message=null)
        {
            const string action="DZYGA_REVEAL_LAYER";var q=CityQuest;bool done=q.Done("SIDE_DZYGA_001");var p=Modal(done?"СИНІЙ ПТАХ · ПОКАЗ ПОГОДЖЕНО":"ПАНЕЛЬ ЕКСПОЗИЦІЇ · З ДОЗВОЛУ АВТОРА");if(done){MissionImage(p,DzygaMissionArt.Sprite(3),new Vector2(.07f,.25f),new Vector2(.47f,.79f));Label(p.gameObject,ChapterTwoQuestCatalog.Rule("SIDE_DZYGA_001").completion+"",26,ink,TextAnchor.MiddleLeft,new Vector2(.52f,.25f),new Vector2(.92f,.79f));Button("СПРАВИ",p,new Vector2(.27f,.05f),new Vector2(.73f,.18f),accent,ShowChapterTwoCases,23);return;}
            Label(p.gameObject,message??"Який шар автор дозволив відкрити? Порожня рама належить іншій загадці; кам’яна стіна залишається недоторканою.",26,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.64f),new Vector2(.93f,.80f));string[] ids={"upper.frame","exhibition.lower","stone.wall"},labels={"Порожня верхня рама","Нижня панель експозиції","Кам’яна стіна"};var selected=q.Puzzle(action,false)?.values.FirstOrDefault();for(int i=0;i<3;i++){string id=ids[i];float top=.59f-i*.14f;Button(labels[i],p,new Vector2(.10f,top-.12f),new Vector2(.90f,top),selected==id?accent:dark,()=>{q.SetSlot(action,0,id);ShowDzygaReveal();},24).interactable=q.Ready(action);}MissionPuzzleFooter(p,action,m=>ShowDzygaReveal(m));
        }
    }
}
