using System;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        UnityEngine.UI.Button chocolateReturn;
        UnityEngine.UI.Button ChocolateReturnButton(Transform parent,Vector2 min,Vector2 max)
        {
            if(!ChocolateQuest.ReturnRoute(game.sceneKind.ToString(),out _,out _,out var label))return null;
            return Button(label,parent,min,max,accent,game.ReturnFromChocolate,23);
        }

        public void ChocolateAction(string id)
        {
            GameState.Current.trackChocolate=true;
            if(id=="CW_CHOCOLATE_TABLE"){ShowChocolateRecipe();return;}
            var message=new ChocolateQuest(GameState.Current).Inspect(id);new ChapterTwoQuestService(GameState.Current).SyncChocolateLegacy();game.SavePosition();RefreshHud();var p=Modal("МІСЬКІ ІСТОРІЇ · ШОКОЛАДНА КАРТКА");
            string art=id=="CW_WRAPPER"?"wrapper":id=="CW_RECIPE_NOTE"?"recipe":id=="CW_CAFE_PHOTO"||id=="CW_TERRACE_VIEW"?"postcard":null;
            if(art!=null){var im=UI("Original story evidence",p,new Vector2(.08f,.4f),new Vector2(.42f,.79f),Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();im.texture=Resources.Load<Texture2D>("Chocolate/"+art);im.raycastTarget=false;}
            Label(p.gameObject,message,art!=null?27:30,ink,TextAnchor.MiddleLeft,new Vector2(art!=null?.46f:.08f,.25f),new Vector2(.92f,.78f));
            if(id=="CW_HERITAGE_KEY") {Button("ОГЛЯНУТИ ФАСАД",p,new Vector2(.06f,.07f),new Vector2(.35f,.19f),dark,()=>game.StartChocolateView("facade"),20);Button("ОГЛЯНУТИ КЛЮЧ",p,new Vector2(.37f,.07f),new Vector2(.66f,.19f),dark,()=>game.StartChocolateView("key"),20);}
            else if(id=="CW_STAIRCASE"||id=="CW_SHOP_DISPLAY")Button(id=="CW_STAIRCASE"?"ОГЛЯНУТИ СХОДИ":"ОГЛЯНУТИ ВІТРИНУ",p,new Vector2(.08f,.07f),new Vector2(.5f,.19f),dark,()=>game.StartChocolateView(id=="CW_STAIRCASE"?"stairs":"display"),22);
            else Button("МІСЬКА ІСТОРІЯ",p,new Vector2(.08f,.07f),new Vector2(.5f,.19f),dark,ShowChocolateJournal,22);Button("ДОБРЕ",p,new Vector2(.68f,.07f),new Vector2(.92f,.19f),accent,ClearModal,24);
        }
        void ShowChocolateRecipe(string message="")
        {
            var s=GameState.Current;var quest=new ChocolateQuest(s);
            if(!game.overview)game.StartChocolateView("recipe");
            BeginPanel(nameof(ShowOverview));modal=UI("Chocolate workbench controls",modalSafe,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            ChocolateReturnButton(modal,new Vector2(.015f,.69f),new Vector2(.215f,.81f));
            var panel=Panel("Recipe side notebook",modal,new Vector2(.64f,.03f),new Vector2(.98f,.98f),paper);var p=panel.transform;
            Panel("Recipe title band",p,new Vector2(0,.90f),Vector2.one,dark);
            Label(panel,"ШОКОЛАДНИЙ РЕЦЕПТ",24,Color.white,TextAnchor.MiddleCenter,new Vector2(.03f,.91f),new Vector2(.84f,.98f));
            Button("✕",p,new Vector2(.86f,.91f),new Vector2(.99f,.99f),accent,BackFromExploration,27);
            string[] names={"Розтопити","Темперувати","Відлити у форму"};
            string phase=quest.Has("RECIPE_COMPLETED")?"✓ ЗРАЗОК ГОТОВИЙ":s.chocolateSequence.Count==0?"ПОЧАТОК ПРИГОТУВАННЯ":s.chocolateSequence.Count==1?"1 / 3 · ШОКОЛАД РОЗТОПЛЕНО":s.chocolateSequence.Count==2?"2 / 3 · ТЕМПЕРОВАНО":"3 / 3 · ФОРМУ ЗАПОВНЕНО";
            Panel("Preparation status contrast",modal,new Vector2(.03f,.83f),new Vector2(.60f,.94f),dark);
            Label(modal.gameObject,phase,27,PixelArt.Paper,TextAnchor.MiddleCenter,new Vector2(.03f,.83f),new Vector2(.60f,.94f));
            Label(panel,quest.Has("RECIPE_COMPLETED")?"Можна оглянути готовий зразок. Далі — бариста, листівка й тераса.":message==""?"Обгортка + записка. Кожен правильний крок змінює зразок на столі.":message,23,ink,TextAnchor.MiddleLeft,new Vector2(.07f,.73f),new Vector2(.93f,.88f));
            for(int i=0;i<3;i++){int k=i;float top=.70f-i*.145f;var button=Button(names[k],p,new Vector2(.07f,top-.13f),new Vector2(.93f,top),dark,()=>{bool ok=quest.Select(ChocolateQuest.Sequence[k]);game.SavePosition();ShowChocolateRecipe(ok?"Зразок змінився. Обери наступний крок.":!quest.Has("WRAPPER")||!quest.Has("RECIPE_NOTE")?"Спершу знайди обидва докази: обгортку й записку.":"Хибний крок: приготування скинуто. Усі докази залишилися.");},24);button.interactable=!quest.Has("RECIPE_COMPLETED")&&s.chocolateSequence.Count<3;}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.15f),new Vector2(.48f,.265f),dark,()=>{var h=quest.Hint();game.SavePosition();ShowChocolateRecipe(h);},21);
            Button("СКИНУТИ",p,new Vector2(.52f,.15f),new Vector2(.93f,.265f),dark,()=>{quest.Reset();game.SavePosition();ShowChocolateRecipe();},21);
            Button("ПЕРЕВІРИТИ",p,new Vector2(.07f,.015f),new Vector2(.93f,.14f),accent,()=>{bool ok=quest.Submit();new ChapterTwoQuestService(s).SyncChocolateLegacy();game.SavePosition();RefreshHud();ShowChocolateRecipe(ok?"Готово! Тепер завітай до баристи.":"Зразок ще не готовий. Почни з першого кроку; докази збережено.");},24);
            Button("ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ",modal,new Vector2(.10f,.04f),new Vector2(.56f,.15f),accent,BackFromExploration,23);
        }
        void ShowChocolateJournal()
        {
            var s=GameState.Current;var q=new ChocolateQuest(s);var p=Modal("МІСЬКІ ІСТОРІЇ · ЗАГУБЛЕНА КАРТКА");
            Label(p.gameObject,"Додаткова вигадана історія · Сербська, 3\n\n"+q.Destination+"\n\n"+"Докази: "+s.chocolateFlags.Count+" / 11\n"+(q.Has("RECIPE_COMPLETED")?"✓ Рецепт відтворено\n":"○ Рецепт: обгортка + записка\n")+(q.Has("TERRACE_VIEW")?"✓ Листівку зіставлено\n":"○ Бариста, листівка й краєвид\n")+(q.Has("CHOCOLATE_WORKSHOP_DISCOVERED")?"✓ Картку знайдено":"○ Ніша біля квітів"),28,ink,TextAnchor.MiddleLeft,new Vector2(.08f,.25f),new Vector2(.92f,.8f));
            Button("ПІДКАЗКА",p,new Vector2(.08f,.07f),new Vector2(.45f,.19f),dark,()=>{var h=q.Hint();game.SavePosition();ShowNotice("ШОКОЛАДНА КАРТКА",h);},22);
            Button("МАПА · СЕРБСЬКА, 3",p,new Vector2(.5f,.07f),new Vector2(.94f,.19f),accent,()=>{s.trackChocolate=true;game.SavePosition();ShowDistrictMap();},21);
        }
    }
}
