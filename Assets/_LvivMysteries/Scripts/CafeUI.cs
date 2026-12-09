using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;
namespace LvivMysteries
{
    public class WheelDial:MonoBehaviour,IDragHandler,IEndDragHandler
    {
        public Action<float> turn;
        public Action commit;
        public void OnDrag(PointerEventData e){turn?.Invoke(e.delta.x*.3f-e.delta.y*.3f);}
        public void OnEndDrag(PointerEventData e){commit?.Invoke();}
    }
    public partial class GameUI
    {
        RectTransform needle,wheel;Text pressureText,heatFeedback;
        public void ShowOverview(string title="ПЛОЩА РИНОК · РАТУША")
        {
            BeginPanel(nameof(ShowOverview));
            modal=UI("Overview controls",modalSafe,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            safe.gameObject.SetActive(false);
            var exit=Button(panelHistory.Count>0?"НАЗАД":"ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ",modal,new Vector2(.31f,.04f),new Vector2(.69f,.16f),accent,BackFromExploration,25);
            exit.gameObject.name="ПОВЕРНУТИСЯ ДО ПРОГУЛЯНКИ";
            ChocolateReturnButton(modal,new Vector2(.015f,.69f),new Vector2(.215f,.81f));
            Label(modal.gameObject,title,24,Color.white,TextAnchor.MiddleCenter,new Vector2(.12f,.86f),new Vector2(.88f,.96f));
        }
        public void ShowIllustratedOverview(Texture2D artwork)
        {
            var backing=Panel("Original illustration background",modal,Vector2.zero,Vector2.one,dark);backing.transform.SetAsFirstSibling();
            var image=UI("Original labelled panorama artwork",backing.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();image.texture=artwork;image.raycastTarget=false;
            var aspect=image.gameObject.AddComponent<AspectRatioFitter>();aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;aspect.aspectRatio=(float)artwork.width/artwork.height;
            var title=Panel("Illustration label shade",modal,new Vector2(.10f,.845f),new Vector2(.90f,.975f),new Color(.10f,.10f,.14f,.88f));title.transform.SetSiblingIndex(1);
        }
        public void CloseOverview(){RestoreParentPanel();safe.gameObject.SetActive(true);UpdateSelectionHud();}
        public void ShowReceipt()
        {
            bool revealed=GameState.Current.roasterSolved;var p=Modal(revealed?"ТЕПЛОВИЙ ВІДБИТОК":"ЧЕК МАРТИ");
            var art=UI("Receipt illustration",p,new Vector2(.08f,.25f),new Vector2(.35f,.78f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();art.sprite=PixelArt.Receipt(revealed);art.preserveAspect=true;
            Label(p.gameObject,revealed?"На папері проступили шолом і стрілка вниз. Засув біля сходів відкрито. Під землею шукай Тараса та журнал копальні.":"Папір майже порожній. Ледь видно контур шолома. Бариста Соломія радить обережно прогріти чек на пластині ростера.",28,ink,TextAnchor.MiddleLeft,new Vector2(.4f,.27f),new Vector2(.91f,.76f));
            Button("ДОБРЕ",p,new Vector2(.68f,.07f),new Vector2(.91f,.19f),accent,BackFromExploration);
        }
        public void ShowHeat()
        {
            if(GameState.Current.roasterSolved){ShowReceipt();return;}
            if(!GameState.Current.receiptFound){ShowNotice("МІДНИЙ РОСТЕР","На латунній пластині можна проявити чек. Спершу знайди його на полиці біля прилавка.");return;}
            var draft=GameState.Current.coffeeDraft;
            var p=Modal("ПРОЯВИ ЧЕК МАРТИ");
            heatFeedback=Label(p.gameObject,"Поверни колесо або натискай − / +. Стрілка має бути між рисками.",24,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.73f),new Vector2(.94f,.83f));
            var gauge=Panel("Pressure gauge",p,new Vector2(.1f,.57f),new Vector2(.9f,.67f),dark);
            Panel("Safe band 60 to 70",gauge.transform,new Vector2(.6f,0),new Vector2(.7f,1),gold);
            foreach(float x in new[]{.6f,.7f})Panel("Brass notch",gauge.transform,new Vector2(x-.006f,-.12f),new Vector2(x+.006f,1.12f),paper);
            for(int i=0;i<5;i++)Panel("Band hatch",gauge.transform,new Vector2(.608f+i*.018f,.1f),new Vector2(.613f+i*.018f,.9f),ink);
            needle=UI("Gauge needle",gauge.transform,new Vector2(.35f,-.18f),new Vector2(.35f,1.18f),new Vector2(-3,0),new Vector2(3,0));needle.gameObject.AddComponent<Image>().color=Color.white;
            pressureText=Label(p.gameObject,"",27,ink,TextAnchor.MiddleCenter,new Vector2(.4f,.46f),new Vector2(.6f,.55f));
            Button("−",p,new Vector2(.1f,.29f),new Vector2(.28f,.46f),dark,()=>AdjustPressure(-5),40);
            Button("+",p,new Vector2(.72f,.29f),new Vector2(.9f,.46f),dark,()=>AdjustPressure(5),40);
            var dial=Panel("Brass wheel",p,new Vector2(.42f,.27f),new Vector2(.58f,.46f),gold);
            wheel=Label(dial,"✦",50,ink,TextAnchor.MiddleCenter).rectTransform;
            var dialInput=dial.AddComponent<WheelDial>();
            dialInput.turn=delta=>SetPressure(draft.pressure+delta);
            dialInput.commit=game.SavePosition;
            SetPressure(draft.pressure);
            Button("ПІДКАЗКА",p,new Vector2(.08f,.07f),new Vector2(.3f,.2f),dark,HeatHint,22);
            Button("ПРОЯВИТИ ЧЕК",p,new Vector2(.4f,.07f),new Vector2(.92f,.2f),accent,PressReceipt,25);
        }
        void AdjustPressure(float delta)
        {
            SetPressure(GameState.Current.coffeeDraft.pressure+delta);
            game.SavePosition();
        }
        void SetPressure(float value)
        {
            float pressure=Mathf.Clamp(value,0,100);
            GameState.Current.coffeeDraft.pressure=pressure;
            if(needle==null)return;
            needle.anchorMin=new Vector2(pressure/100,-.18f);needle.anchorMax=new Vector2(pressure/100,1.18f);
            pressureText.text=Mathf.RoundToInt(pressure)+" / 100";wheel.localRotation=Quaternion.Euler(0,0,-pressure*2);
        }
        void PressReceipt()
        {
            if(game.Reveal(GameState.Current.coffeeDraft.pressure))
            {heatFeedback.text="Тихий шип… на папері з’являється шолом!";StartCoroutine(RevealDelay(modal));}
            else if(GameState.Current.roasterSolved)ShowReceipt();
            else {SetPressure(CoffeePuzzleDraft.InitialPressure);game.SavePosition();heatFeedback.text="Пара вийшла. Чек цілий — спробуй знову між латунними рисками.";}
        }
        IEnumerator RevealDelay(RectTransform owner){yield return new WaitForSeconds(1);if(modal==owner)ShowReceipt();}
        void HeatHint()
        {
            var s=GameState.Current;s.heatHintTier=Mathf.Min(3,s.heatHintTier+1);GameState.Save();
            heatFeedback.text=s.heatHintTier==1?"Знайди дві латунні риски на шкалі.":s.heatHintTier==2?"Постав стрілку в заштриховану смугу, потім прояви чек.":"Встанови 60–70. Від 35 натисни + шість разів, потім «Проявити чек».";
        }
        public void ShowJournal()
        {
            var s=GameState.Current;if(s==null)return;var p=Modal("НОТАТНИК МАРТИ");trafficPause=TrafficPauseReason.Notebook;
            Button("ШОКОЛАД",p,new Vector2(.055f,.02f),new Vector2(.265f,.11f),dark,ShowChocolateJournal,18);
            Button("СУВЕНІРИ",p,new Vector2(.28f,.02f),new Vector2(.49f,.11f),gold,ShowCitySouvenirs,18);
            Button("СПРАВИ ТА МАПА",p,new Vector2(.505f,.02f),new Vector2(.715f,.11f),accent,ShowCases,18);
            Button("ПРО ГРУ",p,new Vector2(.73f,.02f),new Vector2(.94f,.11f),dark,()=>ShowGameSources(0),18);
            Label(p.gameObject,"ДОКАЗИ",24,ink,TextAnchor.MiddleLeft,new Vector2(.06f,.73f),new Vector2(.46f,.81f));
            Label(p.gameObject,"МІСЦЯ · ФОНТАНИ "+s.FountainCount+"/4",24,ink,TextAnchor.MiddleLeft,new Vector2(.53f,.73f),new Vector2(.94f,.81f));
            string[] names={"Чек Марти","Тепловий відбиток","Журнал копальні","Сторінка Марти","Латунний ключ"};
            bool[] found={s.receiptFound,s.roasterSolved,s.ledgerRead,s.pageFound,s.keyFound};
            for(int i=0;i<5;i++)
            {
                int k=i;float top=.71f-i*.12f;var b=Button((found[i]?"✓ ":"□ ")+names[i],p,new Vector2(.06f,top-.1f),new Vector2(.47f,top),found[i]?dark:gold,()=>{if(k<2)ShowReceipt();else if(k==2)ShowLedger();else ShowNotice(names[k],k==3?"Марта шукала Книгу загублених легенд. Її сторінка збережена в нотатнику.":"Латунний ключ із ніші. Наступна справа розкриє його призначення.");},23);b.interactable=found[i];
            }
            string[] ids={"fountain.amphitrite","fountain.adonis","fountain.neptune","fountain.diana"};string[] fountains={"Амфітріта","Адоніс","Нептун","Діана"};
            for(int i=0;i<4;i++){int k=i;bool seen=s.discoveries.Contains(ids[i]);float top=.71f-i*.12f;var b=Button((seen?"✓ ":"□ ")+fountains[i],p,new Vector2(.53f,top-.1f),new Vector2(.94f,top),seen?dark:gold,()=>ShowNotice(fountains[k],GameRoot.FountainText(ids[k])),23);b.interactable=seen;}
            Label(p.gameObject,s.FountainCount==4?"★ ЗНАВЕЦЬ ЧОТИРЬОХ ФОНТАНІВ":"Досліджуй площу й повертайся до записів.",21,ink,TextAnchor.MiddleCenter,new Vector2(.53f,.12f),new Vector2(.94f,.22f));
        }
    }
}
