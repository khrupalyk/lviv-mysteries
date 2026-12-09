using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    sealed class PrimaryTouchTarget : MonoBehaviour
    {
        Graphic graphic;
        Canvas canvas;

        public void Bind(Graphic target,Canvas owner)
        {
            graphic=target;
            canvas=owner;
            UpdatePadding();
        }

        void OnRectTransformDimensionsChange()=>UpdatePadding();

        void UpdatePadding()
        {
            if(!graphic||!canvas)return;
            float density=Screen.dpi>0?Screen.dpi/160f:1;
            float size=48*density/Mathf.Max(.01f,canvas.scaleFactor);
            var rect=graphic.rectTransform.rect;
            float horizontal=Mathf.Max(0,size-rect.width)*.5f;
            float vertical=Mathf.Max(0,size-rect.height)*.5f;
            graphic.raycastPadding=new Vector4(-horizontal,-vertical,-horizontal,-vertical);
        }
    }

    public class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        RectTransform rect, knob;
        int pointer=int.MinValue;NativeJoystickGraphic plate;
        float Radius=>rect==null?75:Mathf.Max(20,Mathf.Min(rect.rect.width,rect.rect.height)*.38f);
        public float TravelRadius=>Radius;
        public void SetKnob(RectTransform k){rect=(RectTransform)transform;knob=k;plate=GetComponentInChildren<NativeJoystickGraphic>();Resize();}
        void Resize(){if(knob!=null)knob.sizeDelta=Vector2.one*Radius*.9f;}
        void OnRectTransformDimensionsChange(){Resize();}
        void OnDisable(){ResetInput();}
        void OnApplicationPause(bool paused){if(paused)ResetInput();}
        void OnApplicationFocus(bool focused){if(!focused)ResetInput();}
        public void ResetInput(){pointer=int.MinValue;Value=Vector2.zero;if(knob!=null)knob.anchoredPosition=Vector2.zero;if(plate)plate.Pressed(false);}
        public void OnPointerDown(PointerEventData e){if(pointer!=int.MinValue)return;pointer=e.pointerId;if(plate)plate.Pressed(true);OnDrag(e);}
        public void OnDrag(PointerEventData e)
        {
            if(rect==null||e.pointerId!=pointer)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out Vector2 p);
            var raw=Vector2.ClampMagnitude(p/Radius,1);float magnitude=raw.magnitude;
            Value=magnitude<=.10f?Vector2.zero:raw.normalized*((magnitude-.10f)/.90f);
            if(knob!=null)knob.anchoredPosition=Value*Radius*.68f;
        }
        public void OnPointerUp(PointerEventData e){if(e.pointerId==pointer)ResetInput();}
    }

    public partial class GameUI : MonoBehaviour
    {
        GameRoot game;
        Camera camera;
        Canvas canvas;
        RectTransform safe, modalSafe, titleSafe, modal, menu, actionMarker;
        Rect appliedSafeArea;
        Vector2Int appliedScreenSize;
        readonly List<(string route, RectTransform panel, TrafficPauseReason traffic, Action refresh, Func<bool> canRestore)> panelHistory=new();
        string panelRoute;
        RectTransform clickedPanel;
        Action refreshPanelOnReturn;
        Func<bool> canRestorePanel;
        RawImage worldImage;
        RenderTexture worldTexture;
        Text objective, mapObjective, actionLabel, navigationFeedback;
        float navigationFeedbackUntil;
        Button actionButton,circusReturn;
        VirtualStick stick;
        TMP_FontAsset font;
        bool endShown;
        readonly string[] cartNames={"Пагін","Жар","Чашка"};
        readonly Color paper=new(.93f,.86f,.72f), ink=new(.18f,.16f,.21f),
            dark=new(.17f,.18f,.22f), accent=new(.68f,.34f,.29f), gold=new(.81f,.58f,.32f);
        public bool ModalOpen => modal!=null || menu!=null;
        public Vector2 Joystick => stick==null?Vector2.zero:stick.Value;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal Transform TelemetryCanvasRoot=>canvas?canvas.transform:null;
        internal VirtualStick TelemetryStick=>stick;
#endif

        public void Initialize(GameRoot root,Camera worldCamera)
        {
            game=root;camera=worldCamera;
            font=Resources.Load<TMP_FontAsset>("Fonts/LvivUI");
            CreateCanvas(); CreateHud();
#if UNITY_ANDROID && !UNITY_EDITOR
            var androidBack=new GameObject(AndroidBackReceiver.ObjectName);
            androidBack.transform.SetParent(transform,false);
            androidBack.AddComponent<AndroidBackReceiver>().Bind(this);
#endif
        }

        void CreateCanvas()
        {
            var es=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var g=new GameObject("Native resolution UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas=g.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
            var scaler=g.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            var bg=UI("Pixel world",g.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            worldImage=bg.gameObject.AddComponent<RawImage>();worldImage.raycastTarget=false;
            MakeRenderTexture();
            safe=UI("Safe area",g.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            modalSafe=UI("Modal safe area",g.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            ApplySafeArea();
            actionMarker=UI("Native interaction marker",g.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(-10,-10),new Vector2(10,10));
            var markerImage=actionMarker.gameObject.AddComponent<Image>();markerImage.color=gold;markerImage.raycastTarget=false;
            Panel("Marker stem",actionMarker,new Vector2(.43f,.41f),new Vector2(.57f,.81f),ink,false);
            Panel("Marker dot",actionMarker,new Vector2(.43f,.18f),new Vector2(.57f,.32f),ink,false);
            actionMarker.gameObject.SetActive(false);
        }

        static int WorldTextureWidth(int width,int height)=>Mathf.Clamp(Mathf.RoundToInt(360*(float)width/Mathf.Max(1,height)),480,960);

        void MakeRenderTexture()
        {
            if(worldTexture!=null){camera.targetTexture=null;worldTexture.Release();Destroy(worldTexture);}
            const int h=360;
            int w=WorldTextureWidth(Screen.width,Screen.height);
            // Stencil prevents authored static shadows darkening where their triangles overlap.
            worldTexture=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
            worldTexture.name="Point-filtered pixel world";worldTexture.filterMode=FilterMode.Point;
            worldTexture.antiAliasing=1;worldTexture.Create();
            camera.targetTexture=worldTexture;worldImage.texture=worldTexture;
            if(Debug.isDebugBuild){var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;Debug.Log($"LVIV_PIXEL_RENDER target={w}x{h} filter={worldTexture.filterMode} samples={worldTexture.antiAliasing} scale={(pipeline?pipeline.renderScale:1):F2} dynamic={camera.allowDynamicResolution} hdr={camera.allowHDR} native_ui={Screen.width}x{Screen.height}");}
        }

        void ApplySafeArea()
        {
            appliedSafeArea=Screen.safeArea;
            appliedScreenSize=new Vector2Int(Screen.width,Screen.height);
            ApplySafeArea(safe);
            ApplySafeArea(modalSafe);
            if(titleSafe)ApplySafeArea(titleSafe);
            if(worldLoadingStage)ApplySafeArea((RectTransform)worldLoadingStage.transform.parent);
        }

        void ApplySafeArea(RectTransform target)
        {
            float width=Mathf.Max(1,appliedScreenSize.x),height=Mathf.Max(1,appliedScreenSize.y);
            target.anchorMin=new Vector2(appliedSafeArea.xMin/width,appliedSafeArea.yMin/height);
            target.anchorMax=new Vector2(appliedSafeArea.xMax/width,appliedSafeArea.yMax/height);
        }

        void CreateHud()
        {
            var header=Panel("Objective",safe,new Vector2(.22f,.89f),new Vector2(.78f,.985f),dark,false);
            objective=Label(header,"",27,Color.white,TextAnchor.MiddleCenter);
            objective.enableAutoSizing=true;objective.fontSizeMin=18;objective.fontSizeMax=27;
            var destination=Panel("Map destination",safe,new Vector2(.27f,.83f),new Vector2(.73f,.888f),dark,false);
            mapObjective=Label(destination,"",20,Color.white,TextAnchor.MiddleCenter);
            mapObjective.enableAutoSizing=true;mapObjective.fontSizeMin=14;mapObjective.fontSizeMax=20;
            destination.SetActive(false);
            var navigationStatus=Panel("Walking status",safe,new Vector2(.22f,.045f),new Vector2(.76f,.12f),dark,false);
            navigationFeedback=Label(navigationStatus,"",21,paper,TextAnchor.MiddleCenter);
            navigationStatus.SetActive(false);
            Button("НОТАТНИК",safe,new Vector2(.01f,.86f),new Vector2(.19f,.97f),gold,ShowJournal,24,primary:true);
            Button("МАПА",safe,new Vector2(.80f,.86f),new Vector2(.89f,.97f),gold,()=>{game.SavePosition();GameState.Current.mapArea="AllLviv";GameState.Save();ShowDistrictMap();},23,primary:true);
            Button("ПАУЗА",safe,new Vector2(.90f,.86f),new Vector2(.99f,.97f),gold,ShowPause,22,primary:true);
            chocolateReturn=ChocolateReturnButton(safe,new Vector2(.015f,.69f),new Vector2(.215f,.81f));
            if(game.sceneKind==SceneKind.CircusPlaza)circusReturn=Button("ДО ЦЕНТРУ",safe,new Vector2(.015f,.70f),new Vector2(.19f,.80f),gold,game.ReturnFromCircus,23);
            var stickBase=Panel("Movement stick",safe,new Vector2(.015f,.035f),new Vector2(.17f,.31f),Color.clear);
            stickBase.GetComponent<Image>().raycastTarget=false;
            var rt=(RectTransform)stickBase.transform;stick=stickBase.AddComponent<VirtualStick>();
            var plate=new GameObject("Movement ring",typeof(RectTransform),typeof(CanvasRenderer),typeof(NativeJoystickGraphic));var pr=plate.GetComponent<RectTransform>();pr.SetParent(rt,false);pr.anchorMin=Vector2.zero;pr.anchorMax=Vector2.one;pr.offsetMin=pr.offsetMax=Vector2.zero;
            var knob=new GameObject("Stick knob",typeof(RectTransform),typeof(CanvasRenderer),typeof(NativeJoystickGraphic));var kr=knob.GetComponent<RectTransform>();kr.SetParent(rt,false);kr.anchorMin=kr.anchorMax=new Vector2(.5f,.5f);knob.GetComponent<NativeJoystickGraphic>().knob=true;knob.GetComponent<NativeJoystickGraphic>().raycastTarget=false;
            stick.SetKnob(kr);
            actionButton=Button("Оглянути",safe,new Vector2(.78f,.045f),new Vector2(.99f,.27f),accent,game.Interact,26,primary:true);
            actionLabel=actionButton.GetComponentInChildren<Text>();
            SetAction("Оглянути",false);CreateSelectionHud();
        }

        public void SetAction(string prompt,bool enabled)
        {
            if(actionButton==null)return;
            actionButton.interactable=enabled && !ModalOpen;
            actionLabel.text=prompt;
        }

        public void RefreshHud()
        {
            if(objective==null || GameState.Current==null)return;
            var s=GameState.Current;
            objective.text=(game.chocolate||s.trackChocolate&&!s.chocolateFlags.Contains("CHOCOLATE_WORKSHOP_DISCOVERED"))?new ChocolateQuest(s).Destination:new ChapterQuest(s).Destination;
            if(game.expansion)objective.text="Прогулянка · "+(ChapterTwoMap.ForScene(s.scene)?.title??(s.scene==FolkMuseumMap.Area?"Шевченківський гай · підхід":s.scene==LychakivArchiveMap.Area?"Личаків · публічний підхід":"Нові місця"));
            var chapterTwoObjective=new ChapterTwoQuestService(s).Destination;
            if(!string.IsNullOrEmpty(chapterTwoObjective)&&!game.chocolate&&!game.cafe&&!game.mine)objective.text=chapterTwoObjective;
            if(game.cafe&&!s.roasterSolved)objective.text=s.receiptFound?"Прояви чек біля мідного ростера":"Знайди чек Марти на полиці";
            if(game.mine&&!s.pageFound)objective.text=s.cartsSolved?"Знайди записку Марти в ніші":s.ledgerRead?"Розстав вагонетки за журналом":"Знайди журнал копальні";
            if(game.RideObjective!=null)objective.text=game.RideObjective;
            bool hasDestination=!string.IsNullOrEmpty(s.mapDestination);
            mapObjective.transform.parent.gameObject.SetActive(hasDestination);
            if(hasDestination)mapObjective.text="Ціль на мапі: "+ChapterTwoMap.DestinationTitle(s.mapDestination);
        }

        public void ShowNavigationFeedback(string message)
        {
            if(!game.ExplorationInputAllowed)return;
            navigationFeedback.text=message;
            navigationFeedbackUntil=Time.unscaledTime+3.5f;
            navigationFeedback.transform.parent.gameObject.SetActive(true);
        }

        static RectTransform UI(string name,Transform parent,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);
            var rt=g.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=offsetMin;rt.offsetMax=offsetMax;
            return rt;
        }

        GameObject Panel(string name,Transform parent,Vector2 min,Vector2 max,Color color,bool raycast=true)
        {
            var rt=UI(name,parent,min,max,Vector2.zero,Vector2.zero);
            var image=rt.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=raycast;
            return rt.gameObject;
        }

        Text Label(GameObject parent,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,
                   Vector2? min=null,Vector2? max=null)
        {
            var lower=min??new Vector2(.04f,.05f);
            var upper=max??new Vector2(.96f,.95f);
            if(parent.name=="Scrapbook paper"&&upper.y-lower.y>=.20f)
                return ScrollableLabel(parent.transform,lower,upper,value,size,color);
            var rt=UI("Text",parent.transform,lower,upper,Vector2.zero,Vector2.zero);
            var label=CreateLabel(rt,value,size,color);
            label.alignment=align switch{
                TextAnchor.MiddleCenter=>TextAlignmentOptions.Midline,
                TextAnchor.MiddleRight=>TextAlignmentOptions.MidlineRight,
                TextAnchor.UpperLeft=>TextAlignmentOptions.TopLeft,
                _=>TextAlignmentOptions.MidlineLeft};
            return label;
        }

        Text CreateLabel(RectTransform rt,string value,int size,Color color)
        {
            var t=rt.gameObject.AddComponent<Text>();t.font=font;t.text=value?.Replace("\\n","\n");t.fontSize=size;t.color=color;
            t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Truncate;t.raycastTarget=false;
            return t;
        }

        Text ScrollableLabel(Transform parent,Vector2 lower,Vector2 upper,string value,int size,Color color)
        {
            var viewport=UI("Scrollable text",parent,lower,upper,Vector2.zero,Vector2.zero);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var content=UI("Text",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);
            content.pivot=new Vector2(.5f,1);
            var label=CreateLabel(content,value,size,color);
            label.alignment=TextAlignmentOptions.TopLeft;
            label.overflowMode=TextOverflowModes.Overflow;
            var sizeFitter=content.gameObject.AddComponent<ContentSizeFitter>();
            sizeFitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
            return label;
        }

        Button Button(string title,Transform parent,Vector2 min,Vector2 max,Color color,Action click,int size=26,bool primary=false)
        {
            var g=Panel(title,parent,min,max,color);
            var b=g.AddComponent<Button>();
            b.onClick.AddListener(()=>{
                if(!g.activeInHierarchy||!b.IsInteractable())return;
                var previous=clickedPanel;
                clickedPanel=modal&&g.transform.IsChildOf(modal)?modal:null;
                try{click?.Invoke();}finally{clickedPanel=previous;}
            });
            var label=Label(g,title,size,ButtonTextColor(color),TextAnchor.MiddleCenter,new Vector2(.04f,.05f),new Vector2(.96f,.95f));
            label.enableAutoSizing=true;label.fontSizeMin=Mathf.Max(12,size*.75f);label.fontSizeMax=size;
            if(primary&&Application.isMobilePlatform)g.AddComponent<PrimaryTouchTarget>().Bind(b.targetGraphic,canvas);
            return b;
        }

        Color ButtonTextColor(Color background)
        {
            float luminance=.2126f*Mathf.GammaToLinearSpace(background.r)+
                .7152f*Mathf.GammaToLinearSpace(background.g)+.0722f*Mathf.GammaToLinearSpace(background.b);
            if(luminance<=.183f)return Color.white;
            return luminance>=.28f?ink:Color.black;
        }

        void RemoveCurrentPanel()
        {
            if(!modal)return;
            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal=null;
            panelRoute=null;
            refreshPanelOnReturn=null;
            canRestorePanel=null;
        }

        void ClearModal()
        {
            ResetMovementInput();
            game.InputRouter?.CancelAll();
            RemoveCurrentPanel();
            foreach(var frame in panelHistory)Destroy(frame.panel.gameObject);
            panelHistory.Clear();
            trafficPause=TrafficPauseReason.None;
        }

        void RestoreParentPanel()
        {
            RemoveCurrentPanel();
            trafficPause=TrafficPauseReason.None;
            DiscardObsoletePanels();
            if(panelHistory.Count==0)return;
            int last=panelHistory.Count-1;
            (panelRoute,modal,trafficPause,refreshPanelOnReturn,canRestorePanel)=panelHistory[last];
            panelHistory.RemoveAt(last);
            modal.gameObject.SetActive(true);
            refreshPanelOnReturn?.Invoke();
        }

        void DiscardObsoletePanels()
        {
            for(int index=panelHistory.Count-1;index>=0;index--)
            {
                var frame=panelHistory[index];
                if(frame.canRestore?.Invoke()!=false)continue;
                Destroy(frame.panel.gameObject);
                panelHistory.RemoveAt(index);
            }
        }

        void BeginPanel(string route)
        {
            game.Ride?.StopForInterruption();
            ResetMovementInput();
            game.InputRouter?.CancelAll();
            DiscardObsoletePanels();
            if(modal&&modal==clickedPanel&&panelRoute!=route)
            {
                int target=panelHistory.FindLastIndex(frame=>frame.route==route);
                if(target>=0)
                {
                    for(int i=panelHistory.Count-1;i>=target;i--)Destroy(panelHistory[i].panel.gameObject);
                    trafficPause=panelHistory[target].traffic;
                    panelHistory.RemoveRange(target,panelHistory.Count-target);
                }
                else if(canRestorePanel?.Invoke()!=false)
                {
                    panelHistory.Add((panelRoute,modal,trafficPause,refreshPanelOnReturn,canRestorePanel));
                    modal.gameObject.SetActive(false);
                    modal=null;
                    refreshPanelOnReturn=null;
                    canRestorePanel=null;
                }
            }
            RemoveCurrentPanel();
            panelRoute=route;
        }

        void BackOrOpen(string route,Action open)
        {
            if(panelHistory.Count>0&&panelHistory[panelHistory.Count-1].route==route)BackFromExploration();
            else open();
        }

        RectTransform Modal(string title,[CallerMemberName]string route=null)
        {
            BeginPanel(route);
            var overlay=Panel("Modal shade",modalSafe,Vector2.zero,Vector2.one,new Color(.07f,.07f,.10f,.88f));
            modal=overlay.GetComponent<RectTransform>();
            var paperPanel=Panel("Scrapbook paper",modal,new Vector2(.16f,.1f),new Vector2(.84f,.9f),paper);
            Panel("Page binding",paperPanel.transform,new Vector2(.025f,.02f),new Vector2(.04f,.85f),accent,false);
            Panel("Top paper tape",paperPanel.transform,new Vector2(.07f,.83f),new Vector2(.17f,.87f),new Color(.77f,.71f,.58f,.8f),false);
            Panel("Bottom paper tape",paperPanel.transform,new Vector2(.82f,.02f),new Vector2(.92f,.06f),new Color(.77f,.71f,.58f,.8f),false);
            var strip=Panel("Archive strip",paperPanel.transform,new Vector2(0,.86f),new Vector2(1,1),dark,false);
            bool hasParent=panelHistory.Count>0;
            var heading=Label(strip,title,35,Color.white,TextAnchor.MiddleCenter,new Vector2(hasParent?.22f:.05f,.05f),new Vector2(.79f,.95f));
            heading.enableAutoSizing=true;heading.fontSizeMin=20;heading.fontSizeMax=35;
            if(hasParent)Button("НАЗАД",paperPanel.transform,new Vector2(.025f,.865f),new Vector2(.205f,.99f),dark,BackFromExploration,22,primary:true);
            var close=Button("ЗАКРИТИ",paperPanel.transform,new Vector2(.805f,.865f),new Vector2(.985f,.99f),accent,ClearModal,21,primary:true);
            close.gameObject.name="✕";
            return paperPanel.GetComponent<RectTransform>();
        }

        public void ShowMenu()
        {
            HideMenu();
            // Full-bleed art covers device cutouts; interactive menu content stays inset.
            var bg=Panel("Main menu",canvas.transform,Vector2.zero,Vector2.one,dark);
            menu=bg.GetComponent<RectTransform>();
            menu.SetSiblingIndex(modalSafe.GetSiblingIndex());
            var image=UI("Lviv title art",menu,new Vector2(0,0),new Vector2(1,1),Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("title_lviv");image.raycastTarget=false;
            titleSafe=UI("Title safe area",menu,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            ApplySafeArea(titleSafe);
            var shade=Panel("Title shade",titleSafe,new Vector2(0,0),new Vector2(.46f,1),new Color(.09f,.10f,.15f,.88f),false);
            Label(shade,"ЛЬВІВСЬКІ\nТАЄМНИЦІ",57,Color.white,TextAnchor.MiddleCenter,new Vector2(.04f,.63f),new Vector2(.96f,.92f));
            Label(shade,"Книга загублених легенд",29,PixelArt.Light,TextAnchor.MiddleCenter,new Vector2(.06f,.53f),new Vector2(.94f,.63f));
            Button("НОВА ГРА",shade.transform,new Vector2(.13f,.36f),new Vector2(.87f,.48f),accent,RequestNewGame,30,primary:true);
            var resume=Button("ПРОДОВЖИТИ",shade.transform,new Vector2(.13f,.21f),new Vector2(.87f,.33f),dark,game.Continue,28,primary:true);
            resume.interactable=GameState.HasSave;
            Button("ТИТРИ ТА ДЖЕРЕЛА",shade.transform,new Vector2(.13f,.06f),new Vector2(.87f,.18f),dark,ShowCredits,25);
        }
        public void HideMenu(){if(menu!=null){menu.gameObject.SetActive(false);Destroy(menu.gameObject);menu=null;titleSafe=null;}}

        void RequestNewGame()
        {
            if(!GameState.HasSave){game.NewGame();return;}
            var panel=Modal("ПОЧАТИ НОВУ ГРУ?");
            Label(panel.gameObject,"Нова гра замінить збережений поступ. Можеш скасувати й продовжити попередню гру.",
                32,ink,TextAnchor.MiddleCenter,new Vector2(.09f,.32f),new Vector2(.91f,.73f));
            var cancel=Button("СКАСУВАТИ",panel,new Vector2(.09f,.08f),new Vector2(.46f,.22f),dark,BackFromExploration,24,primary:true);
            Button("ПОЧАТИ НОВУ ГРУ",panel,new Vector2(.50f,.08f),new Vector2(.91f,.22f),accent,()=>{ClearModal();HideMenu();game.NewGame();},24,primary:true);
            EventSystem.current.SetSelectedGameObject(cancel.gameObject);
        }

        public void ShowNotice(string title,string body,System.Action inspectView=null,string viewTitle="ОГЛЯНУТИ СПОРУДУ")
        {
            var p=Modal(title);
            Label(p.gameObject,body,32,ink,TextAnchor.MiddleLeft,new Vector2(.08f,.24f),new Vector2(.92f,.77f));
            Button("ДОБРЕ",p,new Vector2(.68f,.07f),new Vector2(.91f,.19f),accent,BackFromExploration);
            if(inspectView!=null)Button(viewTitle,p,new Vector2(.08f,.07f),new Vector2(.64f,.19f),accent,inspectView);
        }

        public void ShowDialogue(string speaker,string line,int role)
        {
            var p=Modal(speaker);
            var portrait=Panel("Portrait frame",p,new Vector2(.07f,.31f),new Vector2(.29f,.77f),dark);
            var image=UI("Pixel portrait",portrait.transform,new Vector2(.06f,.06f),new Vector2(.94f,.94f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            image.sprite=PixelArt.Portrait(role);image.preserveAspect=true;image.raycastTarget=false;
            Label(p.gameObject,line,30,ink,TextAnchor.MiddleLeft,new Vector2(.33f,.29f),new Vector2(.91f,.76f));
            Button("ДАЛІ",p,new Vector2(.68f,.07f),new Vector2(.91f,.19f),accent,BackFromExploration);
        }

        public void ShowLedger()
        {
            var p=Modal("ЖУРНАЛ КОПАЛЬНІ");
            var frame=Panel("Ledger illustration frame",p,new Vector2(.08f,.25f),new Vector2(.32f,.78f),dark);
            var art=UI("Painted ledger page",frame.transform,new Vector2(.06f,.06f),new Vector2(.94f,.94f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            art.sprite=PixelArt.Ledger();art.preserveAspect=true;art.raycastTarget=false;
            Label(p.gameObject,"Порядок знаків: пагін → жар → чашка. Вибери вагонетку, потім мідну плиту.",
                30,ink,TextAnchor.MiddleLeft,new Vector2(.36f,.26f),new Vector2(.91f,.76f));
            Button("ДОБРЕ",p,new Vector2(.68f,.07f),new Vector2(.91f,.19f),accent,BackFromExploration);
        }

        public void ShowPuzzle()
        {
            if(!game.mine)return;
            if(GameState.Current.cartsSolved){ShowNotice("Вагонетки","Механізм уже відкрив нішу. Знайди записку Марти.");return;}
            DrawPuzzle("Обери вагонетку, потім мідну плиту. Підказка є в журналі.");
        }

        void DrawPuzzle(string feedback)
        {
            var save=GameState.Current;
            var draft=save.coffeeDraft;
            var p=Modal("ВАГОНЕТКИ КОПАЛЬНІ");
            canRestorePanel=()=>!save.cartsSolved;
            Label(p.gameObject,feedback,25,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.73f),new Vector2(.94f,.84f));
            for(int i=0;i<3;i++)
            {
                int index=i;float left=.08f+i*.295f;
                var icon=UI("Cart pictogram",p,new Vector2(left+.075f,.56f),new Vector2(left+.18f,.7f),Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
                icon.sprite=PixelArt.Icon(i);icon.preserveAspect=true;icon.raycastTarget=false;
                Button("Вагонетка: "+cartNames[i],p,new Vector2(left,.43f),new Vector2(left+.26f,.54f),draft.selectedCart==i?accent:dark,
                    ()=>{draft.selectedCart=index;game.SavePosition();DrawPuzzle("Тепер обери плиту для знака «"+cartNames[index]+"».");},21);
                string plate=draft.cartAssignments[i]<0?"Плита "+(i+1):"Плита "+(i+1)+": "+cartNames[draft.cartAssignments[i]];
                Button(plate,p,new Vector2(left,.29f),new Vector2(left+.26f,.40f),gold,()=>ChoosePlate(index),22);
            }
            Button("ПІДКАЗКА",p,new Vector2(.08f,.08f),new Vector2(.30f,.2f),dark,Hint,21);
            Button("СКИНУТИ",p,new Vector2(.39f,.08f),new Vector2(.61f,.2f),dark,()=>{draft.ResetCarts();game.SavePosition();ShowPuzzle();},21);
            Button("ПЕРЕВІРИТИ",p,new Vector2(.70f,.08f),new Vector2(.92f,.2f),accent,CheckPuzzle,21);
        }

        void ChoosePlate(int plate)
        {
            var draft=GameState.Current.coffeeDraft;
            if(draft.selectedCart<0){DrawPuzzle("Спочатку обери вагонетку.");return;}
            int previous=Array.IndexOf(draft.cartAssignments,draft.selectedCart);
            if(previous>=0)draft.cartAssignments[previous]=-1;
            draft.cartAssignments[plate]=draft.selectedCart;
            draft.selectedCart=-1;
            game.SavePosition();
            DrawPuzzle("Вагонетку поставлено. Можна змінити вибір.");
        }

        void CheckPuzzle()
        {
            var draft=GameState.Current.coffeeDraft;
            var assignments=draft.cartAssignments;
            if(assignments[0]==0&&assignments[1]==1&&assignments[2]==2)
            {
                draft.ResetCarts();
                game.PuzzleSolved();ShowNotice("НІШУ ВІДКРИТО","Пагін → жар → чашка. Тихий клац — і за мідною стіною видно записку Марти.");
            }
            else
            {
                draft.ResetCarts();
                game.SavePosition();
                DrawPuzzle("Порядок не збігається з журналом. Вагонетки повернулися на місце.");
            }
        }

        void Hint()
        {
            var s=GameState.Current;s.hintTier=Mathf.Min(3,s.hintTier+1);GameState.Save();
            string hint=s.hintTier==1?"Уважно подивись на три малюнки в журналі.":
                s.hintTier==2?"Це етапи шляху кави: рослина, обсмажування, готовий напій.":
                "Поклади пагін на плиту 1, жар на плиту 2, чашку на плиту 3.";
            DrawPuzzle(hint);
        }

        void ShowPause()
        {
            var p=Modal("ПАУЗА");trafficPause=TrafficPauseReason.Pause;
            bool cameraControls=game.CameraController.PublicControlsEnabled;
            Button("ПРОДОВЖИТИ",p,new Vector2(.25f,cameraControls?.66f:.59f),new Vector2(.75f,cameraControls?.79f:.73f),accent,ClearModal);
            Button("НОТАТНИК",p,new Vector2(.25f,cameraControls?.49f:.39f),new Vector2(.75f,cameraControls?.62f:.53f),dark,ShowJournal);
            if(cameraControls)Button("КАМЕРА Й РУХ",p,new Vector2(.25f,.32f),new Vector2(.75f,.45f),dark,ShowCameraSettings,24);
            Button("ТИТРИ ТА ДЖЕРЕЛА",p,new Vector2(.25f,cameraControls?.15f:.19f),new Vector2(.75f,cameraControls?.28f:.33f),dark,ShowCredits);
            bool hasSceneSetting=game.sceneKind==SceneKind.OperaPlaza||game.sceneKind==SceneKind.OldTown;
            if(game.sceneKind==SceneKind.OperaPlaza)Button(GameState.Current.fountainWater?"ВОДА ФОНТАНУ: УВІМКНЕНА":"ВОДА ФОНТАНУ: ВИМКНЕНА",p,new Vector2(.07f,.025f),new Vector2(.48f,.135f),gold,()=>{GameState.Current.fountainWater=!GameState.Current.fountainWater;OperaWaterJet.SetWater(GameState.Current.fountainWater);GameState.Save();ShowPause();},20);
            if(game.sceneKind==SceneKind.OldTown)Button("ЗВУК ТРАМВАЇВ",p,new Vector2(.07f,.025f),new Vector2(.48f,.135f),gold,ShowTramAudioSettings,22);
            Button("ПОВЕРНУТИСЯ В БЕЗПЕЧНЕ МІСЦЕ",p,new Vector2(hasSceneSetting?.51f:.25f,.025f),new Vector2(hasSceneSetting?.93f:.75f,.135f),dark,()=>{
                if(game.RecoverToSafePosition())ClearModal();
                else ShowNotice("БЕЗПЕЧНЕ МІСЦЕ","Не вдалося знайти місце для повернення. Можеш перейти до іншої локації з мапи.");
            },20);
            game.SavePosition();
        }

        void ShowCredits()
        {
            var p=Modal("ТИТРИ ТА ДЖЕРЕЛА");trafficPause=TrafficPauseReason.Credits;
            Label(p.gameObject,$"Львівські таємниці · v{Application.version}\n\nГеографічні дані © OpenStreetMap contributors · ODbL\nopenstreetmap.org/copyright\nЗнімки даних: 31 жовтня — 1 листопада 2026\n\nПерсонажі, сюжет, піксельні спрайти й головна ілюстрація створені для цієї гри. Фото з довідкових джерел у гру не включені.",
                28,ink,TextAnchor.MiddleLeft,new Vector2(.09f,.23f),new Vector2(.91f,.79f));
            Button("КОНФІДЕНЦІЙНІСТЬ",p,new Vector2(.2f,.055f),new Vector2(.8f,.18f),gold,ShowPrivacy,23);
        }

        void Update()
        {
            if(appliedSafeArea!=Screen.safeArea||appliedScreenSize.x!=Screen.width||appliedScreenSize.y!=Screen.height)ApplySafeArea();
            if(navigationFeedback&&navigationFeedback.transform.parent.gameObject.activeSelf&&(ModalOpen||Time.unscaledTime>=navigationFeedbackUntil))
                navigationFeedback.transform.parent.gameObject.SetActive(false);
            UpdateSelectionHud();
            if(circusReturn)circusReturn.gameObject.SetActive(!ModalOpen&&!game.overview);
            if(chocolateReturn!=null)chocolateReturn.gameObject.SetActive(!ModalOpen);
            if(actionMarker!=null)
            {
                var action=game.CurrentAction;
                bool visible=action&&!ModalOpen&&!game.overview;
                if(visible)
                {
                    var view=camera.WorldToViewportPoint(action.transform.position+Vector3.up*5.5f);
                    visible=view.z>0&&view.x>=0&&view.x<=1&&view.y>=0&&view.y<=1;
                    if(visible)actionMarker.anchorMin=actionMarker.anchorMax=new Vector2(view.x,view.y);
                }
                actionMarker.gameObject.SetActive(visible);
            }
            if(worldTexture!=null&&worldTexture.width!=WorldTextureWidth(Screen.width,Screen.height))MakeRenderTexture();
        }

        void OnDestroy(){if(worldTexture!=null){if(camera!=null)camera.targetTexture=null;worldTexture.Release();Destroy(worldTexture);}}
    }
}
