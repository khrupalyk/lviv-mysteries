using System;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        public void ShowChapterTwoTarget(ChapterTwoMissionTarget target)
        {
            if(target.menu.StartsWith("stryi.",StringComparison.Ordinal)||target.menu.StartsWith("lych.",StringComparison.Ordinal)){ShowStryiLychakivTarget(target);return;}
            if(target.menu.StartsWith("castle.",StringComparison.Ordinal)||target.menu.StartsWith("folk.",StringComparison.Ordinal)){ShowCastleFolkTarget(target);return;}
            if(target.menu.StartsWith("arsenal.",StringComparison.Ordinal)||target.menu.StartsWith("boim.",StringComparison.Ordinal)){ShowArsenalBoimTarget(target);return;}
            if(target.menu.StartsWith("scientists.",StringComparison.Ordinal)||target.menu.StartsWith("potocki.",StringComparison.Ordinal)){ShowScientistsPotockiTarget(target);return;}
            if(target.menu.StartsWith("mytna.",StringComparison.Ordinal)||target.menu.StartsWith("forum.",StringComparison.Ordinal)){ShowMytnaForumTarget(target);return;}
            if(target.menu.StartsWith("bambetli.",StringComparison.Ordinal)||target.menu=="koliy.context"){ShowBambetliKoliyTarget(target);return;}
            if(target.menu.StartsWith("diana.",StringComparison.Ordinal)){ShowDianaTarget(target);return;}
            if(target.menu.StartsWith("courtyard.",StringComparison.Ordinal)){ShowCourtyardTarget(target);return;}
            if(target.menu.StartsWith("opera.",StringComparison.Ordinal)){ShowOperaTarget(target);return;}
            if(target.menu.StartsWith("dzyga.",StringComparison.Ordinal)){ShowDzygaTarget(target);return;}
            if(!target.menu.StartsWith("virmenka.",StringComparison.Ordinal)){ShowMarketTarget(target);return;}
            if(GameState.Current.Discover("LV_VIRMENKA"))game.SavePosition();var q=CityQuest;
            if(target.menu=="virmenka.sand"){q.SuggestTracking("SIDE_VIRMENKA_001");ShowSandCoffee(true);return;}
            string action=target.menu=="virmenka.barista"?"CH2_BARISTA_INTERVIEW":target.menu=="virmenka.regular"?"CH2_REGULAR_INTERVIEW":"CH2_PHOTO_WALL";var result=q.Observe(action);q.SuggestTracking("CH2_MAIN_02");
            if(target.menu=="virmenka.photos"){ShowVirmenkaPhotos(result==ChapterTwoResult.Locked?"Ілюстрації можна оглядати. Для головної справи спершу вислухай Софію та Романа.":null);return;}
            bool barista=target.menu=="virmenka.barista";var p=Modal(barista?"СОФІЯ · РОЗМОВА":"РОМАН · СПОГАД");MissionImage(p,VirmenkaMissionArt.Sprite(barista?1:0),new Vector2(.07f,.28f),new Vector2(.42f,.79f));
            string body=result==ChapterTwoResult.Locked?(q.Available("CH2_MAIN_02")?"Роман: «Спершу запитай Софію. Вона згадає, коли парувала золота чашка». ":"Софія: «Повернися з покажчиком книжкового ринку — тоді порівняємо спогади. Пісочна кава доступна вже зараз». "):barista?"Софія: «Пам’ятаю густу пару над золотою чашкою Лади, коли дощ стукав у шибки. Запитай Романа й порівняй три ілюстровані спогади на стіні». ":"Роман: «Я вже допив із зеленої чашки й закрив суху книжку, коли ще не почався дощ. Еміль зайшов значно пізніше — у вікні вже світило вечірнє сонце». ";
            Label(p.gameObject,body+"",25,ink,TextAnchor.MiddleLeft,new Vector2(.47f,.28f),new Vector2(.92f,.79f));Button("СПРАВА",p,new Vector2(.21f,.05f),new Vector2(.79f,.17f),accent,()=>ShowCityCase("CH2_MAIN_02"),23);
        }
        void ShowVirmenkaPhotos(string message=null)
        {
            var p=Modal("ІЛЮСТРОВАНІ СПОГАДИ · ВИГАДКА");var q=CityQuest;Label(p.gameObject,message??"Зелена чашка — сухий ранок; золота й пара — дощ; бордова — вечір після дощу.",24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.67f),new Vector2(.94f,.81f));
            var names=new[]{"Роман · зелена","Лада · золота","Еміль · бордова"};for(int i=0;i<3;i++){float x=.06f+i*.30f;MissionImage(p,VirmenkaMissionArt.Sprite(i),new Vector2(x,.30f),new Vector2(x+.28f,.64f));Label(p.gameObject,names[i],22,ink,TextAnchor.MiddleCenter,new Vector2(x,.23f),new Vector2(x+.28f,.30f));}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.045f),new Vector2(.35f,.16f),dark,()=>ShowVirmenkaPhotos(q.Hint("CH2_MAIN_02")),21);Button("РОЗСТАВИТИ ЧАШКИ",p,new Vector2(.41f,.045f),new Vector2(.93f,.16f),accent,()=>ShowCityOrder("CH2_ORDER_TIMELINE"),22);
        }
        void ShowVirmenkaLead()
        {
            var p=Modal("НАСТУПНИЙ СЛІД · ВІРМЕНСЬКА, 35");MissionImage(p,VirmenkaMissionArt.Sprite(3),new Vector2(.07f,.26f),new Vector2(.46f,.79f));Label(p.gameObject,"Три спогади склалися в одну послідовність. На звороті ілюстрації — адреса галереї: Вірменська, 35.\n\nІлюстрація входу й детективна позначка створені для гри. Справжню географію показано на офлайн-мапі.",26,ink,TextAnchor.MiddleLeft,new Vector2(.51f,.26f),new Vector2(.92f,.79f));Button("ПОКАЗАТИ ГАЛЕРЕЮ",p,new Vector2(.14f,.05f),new Vector2(.86f,.18f),accent,()=>MissionDestination("CH2_MAIN_03"),23);
        }
        void ShowSandCoffee(bool atStation,string message=null)
        {
            const string id="SIDE_VIRMENKA_001";var q=CityQuest;var p=Modal("КАВА НА ПІСКУ");var coffee=q.Coffee;
            if(q.Done(id)){MissionImage(p,VirmenkaMissionArt.Sprite(1),new Vector2(.07f,.25f),new Vector2(.46f,.79f));Label(p.gameObject,ChapterTwoQuestCatalog.Rule(id).completion+"\n\nШкала спрощена для загадки; це не кулінарна інструкція.",27,ink,TextAnchor.MiddleLeft,new Vector2(.51f,.25f),new Vector2(.92f,.79f));Button("СПРАВИ",p,new Vector2(.27f,.05f),new Vector2(.73f,.18f),accent,ShowChapterTwoCases,23);return;}
            if(!atStation){Label(p.gameObject,"Повернися до пісочної станції біля мідних джезв у Вірменці. Це необов’язкова вправа, незалежна від головної загадки.",28,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.34f),new Vector2(.92f,.77f));Button("ПОКАЗАТИ ВІРМЕНКУ",p,new Vector2(.16f,.06f),new Vector2(.84f,.20f),gold,()=>MissionDestination(id),23);return;}
            var heat=ChapterTwoQuestCatalog.Action("COFFEE_HEAT_TARGET");var timer=ChapterTwoQuestCatalog.Action("COFFEE_TIMER_FINISH");Label(p.gameObject,message??"Умовне тепло: зелена смуга 45–55. Потім заверши настоювання в зеленій смузі 3,5–5,5 с. Помилку можна повторити.",24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.68f),new Vector2(.94f,.81f));
            Label(p.gameObject,"ТЕПЛО · "+coffee.coffeeHeat.ToString("0")+" / 100",22,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.60f),new Vector2(.93f,.67f));var heatTrack=UI("Heat track",p,new Vector2(.08f,.55f),new Vector2(.92f,.59f),Vector2.zero,Vector2.zero);heatTrack.gameObject.AddComponent<Image>().color=dark;var heatBand=UI("Authored heat band",heatTrack,new Vector2(heat.minimum/100,0),new Vector2(heat.maximum/100,1),Vector2.zero,Vector2.zero);heatBand.gameObject.AddComponent<Image>().color=new Color(.32f,.56f,.35f);var heatFill=UI("Heat fill",heatTrack,Vector2.zero,new Vector2(coffee.coffeeHeat/100,1),Vector2.zero,Vector2.zero);heatFill.gameObject.AddComponent<Image>().color=new Color(.84f,.57f,.3f,.65f);
            var timerText=Label(p.gameObject,"НАСТОЮВАННЯ · "+coffee.coffeeElapsed.ToString("0.0").Replace('.',',')+" с",22,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.46f),new Vector2(.93f,.53f));var timeTrack=UI("Timing track",p,new Vector2(.08f,.41f),new Vector2(.92f,.45f),Vector2.zero,Vector2.zero);timeTrack.gameObject.AddComponent<Image>().color=dark;var timeBand=UI("Authored timing band",timeTrack,new Vector2(timer.minimum/6,0),new Vector2(timer.maximum/6,1),Vector2.zero,Vector2.zero);timeBand.gameObject.AddComponent<Image>().color=new Color(.32f,.56f,.35f);var timeFill=UI("Timing fill",timeTrack,Vector2.zero,new Vector2(Mathf.Clamp01(coffee.coffeeElapsed/6),1),Vector2.zero,Vector2.zero);timeFill.gameObject.AddComponent<Image>().color=new Color(.84f,.57f,.3f,.65f);
            Button("− 5",p,new Vector2(.07f,.23f),new Vector2(.25f,.36f),dark,()=>{q.AdjustCoffeeHeat(-heat.step);ShowSandCoffee(true);},28).interactable=coffee.coffeePhase==1;
            Button("+ 5",p,new Vector2(.75f,.23f),new Vector2(.93f,.36f),dark,()=>{q.AdjustCoffeeHeat(heat.step);ShowSandCoffee(true);},28).interactable=coffee.coffeePhase==1;
            var act=Button(coffee.coffeePhase==0?"ПОЧАТИ":coffee.coffeePhase==1?"НАСТОЮВАТИ":"ЗАВЕРШИТИ НАСТОЮВАННЯ",p,new Vector2(.29f,.23f),new Vector2(.71f,.36f),accent,()=>{var result=coffee.coffeePhase==0?q.StartCoffee():coffee.coffeePhase==1?q.SubmitCoffeeHeat():q.FinishCoffee();ShowSandCoffee(true,result==ChapterTwoResult.Wrong?"Смугу пропущено. Тепло скинуто; докази й попередні відкриття збережено. Спробуй ще раз.":null);},23);if(coffee.coffeePhase==2)act.interactable=coffee.coffeeElapsed>=timer.minimum&&coffee.coffeeElapsed<=timer.maximum;
            Button("ПІДКАЗКА",p,new Vector2(.07f,.045f),new Vector2(.47f,.16f),dark,()=>ShowSandCoffee(true,q.Hint(id)),22);Button("НОВА СПРОБА",p,new Vector2(.53f,.045f),new Vector2(.93f,.16f),gold,()=>{q.ResetCoffee();ShowSandCoffee(true);},22).interactable=coffee.coffeePhase!=0;
            var ticker=p.gameObject.AddComponent<VirmenkaCoffeePanel>();ticker.Configure(q,timerText,timeFill,act,()=>ShowSandCoffee(true,"Час минув. Почни з тепла — повтор без штрафу, усі свідчення збережено."));
        }
    }
    public sealed class VirmenkaCoffeePanel:MonoBehaviour
    {
        ChapterTwoQuestService quest;Text meter;RectTransform fill;Button finish;Action expired;bool paused;
        public void Configure(ChapterTwoQuestService q,Text label,RectTransform bar,Button button,Action retry){quest=q;meter=label;fill=bar;finish=button;expired=retry;}
        void Update()
        {
            if(quest==null||paused||!Application.isEditor&&!Application.isFocused||quest.Coffee.coffeePhase!=2)return;
            if(quest.TickCoffee(Mathf.Min(Time.unscaledDeltaTime,.25f))){expired();return;}float value=quest.Coffee.coffeeElapsed;meter.text="НАСТОЮВАННЯ · "+value.ToString("0.0").Replace('.',',')+" с";fill.anchorMax=new Vector2(Mathf.Clamp01(value/6),1);var rule=ChapterTwoQuestCatalog.Action("COFFEE_TIMER_FINISH");finish.interactable=value>=rule.minimum&&value<=rule.maximum;
        }
        void OnApplicationPause(bool value){paused=value;if(value&&quest!=null&&quest.Coffee.coffeePhase==2)GameState.Save();}
        void OnDisable(){if(quest!=null&&quest.Coffee.coffeePhase==2)GameState.Save();}
    }
}
