using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LvivMysteries
{
    public partial class GameRoot : MonoBehaviour
    {
        public const float WalkSpeed=10.8f;
        public SceneKind sceneKind;
        public bool TitleOnly {get;private set;}
        public int BuiltWorldRenderers {get;private set;}
        public bool WorldReady{get;private set;}
        public bool UsesPreparedEnvironment{get;private set;}
        bool loadingWorld;double loadStarted;int loadingCameraMask,loadingStartFrame;float loadingMaxFrameMs;
        public bool mine=>sceneKind==SceneKind.CoffeeMine;
        public bool cafe=>sceneKind==SceneKind.CoffeeCafe;
        public bool chocolate=>ChocolateQuest.IsScene(sceneKind.ToString());
        public bool town=>sceneKind==SceneKind.OldTown;
        public bool outdoor=>ChapterTwoMap.Outdoor(sceneKind);
        public bool expansion=>ChapterTwoMap.IsScene(sceneKind.ToString());
        public bool overview;
        float overviewEnd; bool arrivalOverview; static bool introPending; static bool coffeeNoticePending;
        Vector3 overviewTarget; float overviewSize;
        OverviewBatch overviewBatch;
        public GameUI ui;
        public Camera worldCamera;
        public ExplorationCameraController CameraController {get;private set;}
        public ExplorationInputRouter InputRouter {get;private set;}
        public bool ExplorationInputAllowed=>playing&&ui!=null&&!ui.ModalOpen&&!overview;
        public bool IsRiding=>Ride!=null&&Ride.Active;
        public CircusRideController Ride {get;private set;}
        public event System.Action ManualMovement;
        public CharacterController player;
        SpriteRenderer playerSprite;
        WorldAction[] actions;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal WorldAction[] TelemetryActions=>actions??System.Array.Empty<WorldAction>();
#endif
        WorldAction nearest;
        public WorldAction CurrentAction=>nearest;
        public string RideObjective=>Ride?Ride.Objective:null;
        float moveClock, saveClock, fallVelocity,worldHeading,nextSafePositionCheck;
        Vector3 lastSafePosition;
        bool hasSafePosition;
        int playerAnimationFrame;
        bool playing;
        public CameraOcclusionManager OcclusionManager{get;private set;}
        public TapToWalkController Navigation{get;private set;}
        public LvivMysteries.Trams.TramSystem Trams{get;private set;}
        public bool WorldTrafficRunning=>playing&&WorldReady;
        Transform tramListener;
        public NarrowStreetAssistance StreetAssistance{get;private set;}
        readonly List<Renderer> hiddenFacades = new();
        static Sprite[,,] sprites;

        void Awake()
        {
            double sceneBuildStarted=Time.realtimeSinceStartupAsDouble;
            Application.targetFrameRate=30;
            Screen.orientation=ScreenOrientation.LandscapeLeft;
            // The existing full-bleed title artwork hides the world entirely.
            // A cold menu must not construct/batch a city that Continue may discard.
            TitleOnly=GameState.Current==null;
            var exploration=ExplorationConfiguration.Load();
            bool prepared=!TitleOnly&&town&&(exploration.preparedOldTownEnabled||PreparedEnvironmentOptions.UpgradeQA)&&!PreparedEnvironmentOptions.Procedural;
            UsesPreparedEnvironment=prepared;
            var world=new GameObject(mine?"Coffee Mine World":"Old Town World").transform;
            if(!TitleOnly&&!prepared)
            {
            EnvironmentConstruction.Build(world,sceneKind,exploration.completeInteriorSurfaces);
            ChapterInteractionAdapter.BindScene();
            if(sceneKind==SceneKind.ChocolateWorkshop&&exploration.completeInteriorSurfaces)ConfigureWorkshopCutaway(world);
            if(exploration.completeInteriorSurfaces)OcclusionOwnership.PrepareSemantics(world);
            if(outdoor){overviewBatch=gameObject.AddComponent<OverviewBatch>();overviewBatch.Capture(world);}
            WorldOptimization.Combine(world);
            if(outdoor)overviewBatch.Build(world);
            if(exploration.completeInteriorSurfaces){OcclusionManager=gameObject.AddComponent<CameraOcclusionManager>();OcclusionManager.Initialize(world);}
            foreach(var renderer in world.GetComponentsInChildren<Renderer>())if(renderer.enabled)BuiltWorldRenderers++;
            }
            gameObject.AddComponent<FrameReview>();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            gameObject.AddComponent<ReviewTelemetry>();
            gameObject.AddComponent<RawFrameCapture>();
            gameObject.AddComponent<LvivMysteries.Trams.TramDiagnosticWorkload>();
#endif
            gameObject.AddComponent<QuietAmbience>().Initialize(sceneKind);
            BuildLighting();
            ApplyCircusLighting();
            ApplyReadabilityLighting();
            BuildPlayer();
            BuildCamera();
            if(!TitleOnly&&!prepared)BuildCharacters();
            actions=FindObjectsByType<WorldAction>(FindObjectsSortMode.None);
            var rideStation=FindAnyObjectByType<CircusRideStation>();
            if(rideStation){Ride=gameObject.AddComponent<CircusRideController>();Ride.Bind(this,rideStation,playerSprite);}
            var hatch=GameObject.Find("brass hatch");
            if(hatch!=null && GameState.Current!=null && GameState.Current.cartsSolved) hatch.SetActive(false);
            ui=gameObject.AddComponent<GameUI>();
            ui.Initialize(this,worldCamera);
            CameraController.PublicControlsEnabled=exploration.cameraControlsReleased||PreparedEnvironmentOptions.UpgradeQA;
            InputRouter=gameObject.AddComponent<ExplorationInputRouter>();InputRouter.Bind(this,exploration);
            if(!TitleOnly&&!prepared){InitializeExploration(world);if(exploration.navigationEnabled||PreparedEnvironmentOptions.UpgradeQA){Navigation=gameObject.AddComponent<TapToWalkController>();Navigation.Bind(this);}}
            if(!TitleOnly&&!prepared&&sceneKind==SceneKind.OldTown){StreetAssistance=gameObject.AddComponent<NarrowStreetAssistance>();StreetAssistance.Bind(this,world);}
            if(prepared){loadingWorld=true;loadStarted=sceneBuildStarted;loadingStartFrame=Time.frameCount;player.enabled=false;loadingCameraMask=worldCamera.cullingMask;CameraController.SetRenderingMask(0);ui.ShowWorldLoading("Готуємо вулиці Львова…");StartCoroutine(LoadPreparedWorld(world,exploration));return;}
            WorldReady=!TitleOnly;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"LVIV_SCENE_READY {sceneKind} build_ms={(Time.realtimeSinceStartupAsDouble-sceneBuildStarted)*1000:F1} launch_elapsed_ms={Time.realtimeSinceStartupAsDouble*1000:F1} engine_allocated_mb={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f:F1} managed_mb={System.GC.GetTotalMemory(false)/1048576f:F1} title_only={(TitleOnly?1:0)} world_renderers={BuiltWorldRenderers}");
#endif
        }

        IEnumerator Start()
        {
            if(loadingWorld)yield break;
            // Runtime primitives used only for art release their temporary colliders
            // at the end of the construction frame.
            if(!TitleOnly)yield return null;
            StartReadyWorld();
        }
        void StartReadyWorld(bool positionRestored=false)
        {
            if(TitleOnly&&GameState.Current!=null){SceneManager.LoadScene(GameState.Current.scene);return;}
            if(GameState.Current==null)
            {
                if(!town) { SceneManager.LoadScene("OldTown"); return; }
                ui.ShowMenu();
                return;
            }
            BeginPlay(positionRestored);
            if(!playing)return;
            if(town&&coffeeNoticePending){coffeeNoticePending=false;ui.ShowNotice("СПРАВА КАВОВОЇ КОПАЛЬНІ ЗАВЕРШЕНА","Сторінка 2 та ключ збережені. Наступний слід веде до аптеки-музею на Друкарській, 2. Мапа є в нотатнику.");}
            if(town&&introPending){introPending=false;StartOverview(true);}
        }

        void ApplyCircusLighting()
        {
            if(sceneKind!=SceneKind.CircusPlaza)return;
            GameObject.Find("Warm late afternoon sun").GetComponent<Light>().intensity=1.05f;
            RenderSettings.ambientSkyColor=new Color(.55f,.62f,.73f);RenderSettings.ambientEquatorColor=new Color(.51f,.49f,.53f);
        }

        void BuildLighting()
        {
            RenderSettings.ambientLight=mine?new Color(.32f,.28f,.46f):cafe?new Color(.61f,.45f,.32f):new Color(.69f,.72f,.79f);
            RenderSettings.ambientMode=outdoor?UnityEngine.Rendering.AmbientMode.Trilight:UnityEngine.Rendering.AmbientMode.Flat;
            if(outdoor){RenderSettings.ambientSkyColor=new Color(.58f,.62f,.72f);RenderSettings.ambientEquatorColor=new Color(.50f,.47f,.52f);RenderSettings.ambientGroundColor=new Color(.37f,.32f,.38f);}
            var lightGo=new GameObject("Warm late afternoon sun");
            var l=lightGo.AddComponent<Light>(); l.type=LightType.Directional;
            l.color=sceneKind==SceneKind.OperaPlaza?new Color(.79f,.86f,1):mine?new Color(1,.68f,.5f):town?new Color(1,.89f,.77f):new Color(1,.90f,.77f);
            l.intensity=mine?.65f:cafe?.9f:town?1.05f:1.25f;
            if(expansion&&!outdoor){RenderSettings.ambientLight=new Color(.59f,.47f,.39f);l.intensity=.9f;}
            if(sceneKind==SceneKind.OperaPlaza){RenderSettings.ambientSkyColor=new Color(.30f,.36f,.54f);RenderSettings.ambientEquatorColor=new Color(.32f,.29f,.41f);RenderSettings.ambientGroundColor=new Color(.24f,.23f,.32f);l.intensity=.6f;}
            l.shadows=LightShadows.None;
            lightGo.transform.rotation=Quaternion.Euler(45,-35,0);
            if(sceneKind==SceneKind.LychakivArchive){RenderSettings.ambientLight=new Color(.66f,.56f,.45f);l.intensity=1;}
            if(sceneKind==SceneKind.VirmenkaCafe){RenderSettings.ambientLight=new Color(.43f,.34f,.29f);l.intensity=.57f;}
            if(sceneKind==SceneKind.DzygaGallery){RenderSettings.ambientLight=new Color(.48f,.43f,.40f);l.intensity=.65f;}
            if(sceneKind==SceneKind.ItalianCourtyard){RenderSettings.ambientLight=new Color(.62f,.60f,.56f);l.color=new Color(1,.95f,.86f);l.intensity=.85f;}
            if(sceneKind==SceneKind.LychakivApproach){var fill=new GameObject("Static soft public-gateway fill").AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;fill.color=new Color(1,.95f,.85f);fill.intensity=.9f;fill.transform.rotation=Quaternion.Euler(45,LychakivArchiveMap.Details.yaw+180,0);}
            if(sceneKind==SceneKind.WesternCenter){var fill=new GameObject("Static soft western sky fill").AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;fill.color=new Color(.83f,.88f,1);fill.intensity=1.2f;fill.transform.rotation=Quaternion.Euler(60,145,0);}
        }

        static Sprite GetSprite(int role,int dir,int frame)
        {
            if(sprites==null) sprites=new Sprite[4,8,2];
            if(sprites[role,dir,frame]==null) sprites[role,dir,frame]=PixelArt.Character(role,dir,frame);
            return sprites[role,dir,frame];
        }

        static void ConfigureWorkshopCutaway(Transform world)
        {
            var room=world.GetComponentInChildren<InteriorOrbitDefinition>();
            if(!room)return;
            var bounds=new Bounds(new Vector3(0,1.5f,0),new Vector3(room.size.x,5,room.size.y));
            void CutAway(Transform part,Bounds visibleFrom,Vector3 normal)
            {
                if(!part)return;
                var visibility=part.gameObject.AddComponent<RoomCeilingVisibility>();
                visibility.worldRoom=visibleFrom;
                visibility.foregroundNormal=normal;
            }
            CutAway(room.transform.Find("South entrance wall · independent view section"),bounds,Vector3.back);
            CutAway(room.transform.Find("West finished wall · independent view section"),bounds,Vector3.left);
            CutAway(world.Find("east cutaway plaster"),bounds,Vector3.right);

            var trim=room.transform.Find("Protected entrance arch and reveal");
            if(!trim)return;
            // Keep the threshold and its interaction intact. The decorative trim
            // can cut away only while the player is at the south entrance.
            trim.GetComponent<OcclusionSemantic>().surface=OcclusionSurface.Wall;
            trim.gameObject.AddComponent<OcclusionPart>();
            foreach(var renderer in trim.GetComponentsInChildren<MeshRenderer>())
            {
                var role=renderer.GetComponent<OcclusionSemantic>();
                if(!role)role=renderer.gameObject.AddComponent<OcclusionSemantic>();
                role.surface=OcclusionSurface.Wall;
            }
            var threshold=new Bounds(new Vector3(0,1.5f,-5.2f),new Vector3(5,5,3.4f));
            CutAway(trim,threshold,Vector3.back);
        }

        void ApplyReadabilityLighting()
        {
            // Rynok's runtime key and ambient colors also drive its prepared vertex lighting.
            // Tune the other scenes here so they can be reviewed without invalidating that bake.
            switch(sceneKind)
            {
                case SceneKind.CoffeeMine:
                    RenderSettings.ambientLight=new Color(.36f,.31f,.44f);
                    break;
                case SceneKind.ChocolateWorkshop:
                    RenderSettings.ambientLight=new Color(.64f,.52f,.43f);
                    break;
                case SceneKind.OperaPlaza:
                    RenderSettings.ambientEquatorColor=new Color(.38f,.34f,.43f);
                    RenderSettings.ambientGroundColor=new Color(.31f,.26f,.33f);
                    break;
                case SceneKind.CircusPlaza:
                    RenderSettings.ambientEquatorColor=new Color(.53f,.52f,.54f);
                    RenderSettings.ambientGroundColor=new Color(.40f,.36f,.37f);
                    break;
            }
        }

        void BuildPlayer()
        {
            var g=new GameObject("Investigator"); g.tag="Player";
            Vector3 spawn=SpawnPoints.Get(sceneKind.ToString(),SpawnPoints.Entry(sceneKind.ToString()));
            g.transform.position=spawn;
            player=g.AddComponent<CharacterController>();
            player.height=1.8f; player.radius=.45f; player.center=new Vector3(0,.9f,0);
            worldHeading=CameraMath.FiniteOr(GameState.Current?.facing??180,180);
            var shadow=new GameObject("Player contact shadow");shadow.transform.SetParent(g.transform);shadow.transform.localPosition=new Vector3(0,.1f,0);shadow.transform.rotation=Quaternion.Euler(90,0,0);
            bool readabilityPass=town||mine||sceneKind==SceneKind.ChocolateWorkshop||sceneKind==SceneKind.OperaPlaza||sceneKind==SceneKind.CircusPlaza;
            shadow.transform.localScale=readabilityPass?new Vector3(.43f,.28f,.35f):Vector3.one*.35f;
            var shadowColor=mine||sceneKind==SceneKind.OperaPlaza?new Color(.16f,.13f,.22f,.46f):new Color(.17f,.11f,.15f,.43f);
            shadow.AddComponent<SpriteRenderer>().sprite=PixelArt.SoftDisc(readabilityPass?shadowColor:new Color(.12f,.12f,.16f,.35f));
            var art=new GameObject("Pixel sprite"); art.transform.SetParent(g.transform);
            art.transform.localPosition=Vector3.zero;
            playerSprite=art.AddComponent<SpriteRenderer>(); playerSprite.sortingOrder=20; playerSprite.sprite=GetSprite(0,4,0);
            art.transform.localScale=Vector3.one*(chocolate?1.2f:outdoor?1.65f:!cafe&&!mine?1.5f:1.25f);
        }

        void BuildCamera()
        {
            // UI composites the low-resolution world; this backing camera also keeps
            // Unity's Game view from drawing its "No cameras rendering" overlay.
            var backing=new GameObject("Display backing camera").AddComponent<Camera>();
            backing.clearFlags=CameraClearFlags.SolidColor;
            backing.backgroundColor=new Color(.16f,.16f,.19f);
            backing.cullingMask=0;
            backing.allowHDR=false;backing.allowMSAA=false;backing.allowDynamicResolution=false;backing.depth=-10;
            var g=new GameObject("Isometric pixel camera"); worldCamera=g.AddComponent<Camera>();
            g.tag="MainCamera";worldCamera.allowHDR=false;worldCamera.allowMSAA=false;worldCamera.allowDynamicResolution=false;
            worldCamera.orthographic=true;
            worldCamera.clearFlags=CameraClearFlags.SolidColor;
            worldCamera.backgroundColor=sceneKind==SceneKind.HighCastleViewpoint?new Color(.62f,.61f,.68f):sceneKind==SceneKind.ChocolateTerrace?PixelArt.Hex("746672"):mine?new Color(.14f,.11f,.14f):!town?new Color(.20f,.15f,.16f):new Color(.67f,.74f,.73f);
            CameraController=g.AddComponent<ExplorationCameraController>();
            CameraController.Bind(worldCamera,player.transform,CameraProfile.Load(sceneKind));
            CameraController.ViewTargetLost=EndOverview;
            if(town){tramListener=new GameObject("Player anchored city audio listener").transform;tramListener.SetParent(player.transform,false);tramListener.localPosition=Vector3.up*1.5f;tramListener.gameObject.AddComponent<AudioListener>();}else g.AddComponent<AudioListener>();
        }

        void BuildCharacters(WorldAction[] worldActions=null)
        {
            foreach(var a in worldActions??FindObjectsByType<WorldAction>(FindObjectsSortMode.None))
            {
                if(a.kind!=ActionKind.Levko && a.kind!=ActionKind.Taras && a.kind!=ActionKind.Orysia) continue;
                int role=a.kind==ActionKind.Levko?1:a.kind==ActionKind.Taras?2:3;
                a.transform.localScale=Vector3.one*(chocolate?1.2f:outdoor?1.65f:!cafe&&!mine?1.5f:1.25f);
                var sprite=a.gameObject.AddComponent<SpriteRenderer>();
                sprite.sprite=a.kind==ActionKind.Orysia?PixelArt.Resident(2):GetSprite(role,4,0);
                a.transform.rotation=worldCamera.transform.rotation;
            }
        }

        public void NewGame()
        {
            LoadRequestMetrics.Begin("new-game","OldTown");ReleaseCameraForTravel();GameState.NewGame();introPending=true;playing=false;SceneManager.LoadScene("OldTown");
        }

        public void Continue()
        {
            LoadRequestMetrics.Begin("continue");
            if(!GameState.Load()) { LoadRequestMetrics.Cancel();ui.ShowNotice("Збереження не знайдено","Почни нову гру."); return; }
            if(TitleOnly||GameState.Current.scene!=sceneKind.ToString()){ReleaseCameraForTravel();SceneManager.LoadScene(GameState.Current.scene);}
            else
            {
                BeginPlay();
            }
        }

        void BeginPlay(bool positionRestored=false)
        {
            if(!positionRestored&&!RestorePosition())
            {
                player.enabled=false;
                ui.ShowWorldLoading("Шукаємо безпечне місце…");
                ui.ShowWorldLoadFailure(ReturnToTitleAfterLoadFailure);
                return;
            }
            playing=true;var chapter=new ChapterTwoQuestService(GameState.Current,SavePosition);chapter.InterruptMytna();chapter.SyncChocolateLegacy();if(sceneKind==SceneKind.NaBambetli)chapter.Observe("BAMBETLI_ENTER");ui.HideMenu();ui.RefreshHud();UpdateNearest();if(!Trams)Trams=LvivMysteries.Trams.TramSystem.Create(this);LoadRequestMetrics.Ready(sceneKind);
        }

        void Update()
        {
            if(loadingWorld&&Time.frameCount>loadingStartFrame)loadingMaxFrameMs=Mathf.Max(loadingMaxFrameMs,Time.unscaledDeltaTime*1000);
            if(!playing || ui==null) return;
            if(overview && arrivalOverview && Time.unscaledTime>=overviewEnd) EndOverview();
            if(!ui.ModalOpen && !overview){
                MovePlayer();var p=player.transform.position;
                if(sceneKind==SceneKind.MuseumApproach){var local=Quaternion.Inverse(Quaternion.Euler(0,FolkMuseumMap.Details.yaw,0))*(p-FolkMuseumMap.Details.gate.Position);if(Mathf.Abs(local.x)<2.6f&&local.z<-.5f&&local.z>-10){Travel(FolkMuseumMap.Scene,"ch2.entry");return;}}
                if(sceneKind==SceneKind.OldTown&&p.x>-410&&p.x<-280&&p.z>147){Travel("OperaPlaza","ch2.entry");return;}
                if(sceneKind==SceneKind.OperaPlaza&&p.x>-410&&p.x<-280&&p.z<145){Travel("OldTown","ch2.opera.return");return;}
                if(sceneKind==SceneKind.OldTown&&p.x<-441&&p.z>-17&&p.z<10){Travel("WesternCenter","ch2.entry");return;}
                if(sceneKind==SceneKind.WesternCenter&&p.x>-441&&p.z>-17&&p.z<10){Travel("OldTown","ch2.west.return");return;}
            }
            if(ui.ModalOpen||overview)Ride?.StopForInterruption();
            UpdateNearest();
            if(Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame && !ui.ModalOpen && !overview) Interact();
            saveClock+=Time.deltaTime;
            if(saveClock>25 && !ui.ModalOpen) {saveClock=0; SavePosition();}
        }

        void LateUpdate()
        {
            if(loadingWorld)return;
            if(worldCamera==null||player==null) return;
            if(Trams)Trams.Tick(Time.deltaTime);
            using(new ExplorationAllocations.Scope(ExplorationAllocationArea.Camera)){StreetAssistance?.Tick(Time.deltaTime,Time.unscaledTimeAsDouble);CameraController.Tick(Time.deltaTime,ui!=null&&ui.ModalOpen);}
            using(new ExplorationAllocations.Scope(ExplorationAllocationArea.Occlusion)){if(!overview){Trams?.RequestVisibility();ClearCameraOcclusion();}else if(inspectionLandmark)FadeLandmarkForeground(inspectionLandmark);else if(OcclusionManager)OcclusionManager.Tick(Time.deltaTime);}
            if(tramListener)tramListener.rotation=Quaternion.Euler(0,worldCamera.transform.eulerAngles.y,0);
            playerSprite.transform.rotation=worldCamera.transform.rotation;
            playerSprite.sprite=GetSprite(0,CameraMath.SpriteDirection(worldHeading,worldCamera.transform.eulerAngles.y),ui.ModalOpen||overview?0:playerAnimationFrame);
            foreach(var a in actions ?? System.Array.Empty<WorldAction>())
                if(a!=null && (a.kind==ActionKind.Levko||a.kind==ActionKind.Taras||a.kind==ActionKind.Orysia)){a.transform.rotation=worldCamera.transform.rotation;if(a.kind!=ActionKind.Orysia)a.GetComponent<SpriteRenderer>().sprite=GetSprite(a.kind==ActionKind.Levko?1:2,CameraMath.SpriteDirection(180,worldCamera.transform.eulerAngles.y),0);}
        }

        Transform inspectionLandmark;Bounds inspectionBounds;OcclusionPart[] inspectionOccluders;Quaternion inspectionRotation;
        public void FadeLandmarkForeground(Transform landmark)
        {
            if(OcclusionManager)
            {
                if(inspectionLandmark!=landmark){inspectionLandmark=landmark;bool found=false;foreach(var r in landmark.GetComponentsInChildren<Renderer>())if(r.enabled){if(!found){inspectionBounds=r.bounds;found=true;}else inspectionBounds.Encapsulate(r.bounds);}if(!found)return;}
                OcclusionManager.Inspect(worldCamera,landmark,inspectionBounds,Time.deltaTime);return;
            }
            if(landmark!=inspectionLandmark||Quaternion.Angle(inspectionRotation,worldCamera.transform.rotation)>.01f){
                inspectionLandmark=landmark;inspectionRotation=worldCamera.transform.rotation;bool found=false;
                foreach(var renderer in landmark.GetComponentsInChildren<Renderer>())if(renderer.enabled){if(!found){inspectionBounds=renderer.bounds;found=true;}else inspectionBounds.Encapsulate(renderer.bounds);}if(!found)return;
                var right=worldCamera.transform.right;var up=worldCamera.transform.up;var forward=worldCamera.transform.forward;
                float Span(Bounds b,Vector3 axis)=>Mathf.Abs(axis.x)*b.extents.x+Mathf.Abs(axis.y)*b.extents.y+Mathf.Abs(axis.z)*b.extents.z;
                float sx=Span(inspectionBounds,right),sy=Span(inspectionBounds,up),depth=Vector3.Dot(inspectionBounds.center,forward);var selected=new List<OcclusionPart>();
                foreach(var part in FindObjectsByType<OcclusionPart>()){
                    if(part.sharedOwner||part.transform.IsChildOf(landmark))continue;bool has=false;var bounds=new Bounds();
                    foreach(var renderer in part.GetComponentsInChildren<Renderer>())if(renderer.enabled){if(!has){bounds=renderer.bounds;has=true;}else bounds.Encapsulate(renderer.bounds);}
                    if(!has||Vector3.Dot(bounds.center,forward)>=depth)continue;var delta=bounds.center-inspectionBounds.center;
                    if(Mathf.Abs(Vector3.Dot(delta,right))<sx+Span(bounds,right)&&Mathf.Abs(Vector3.Dot(delta,up))<sy+Span(bounds,up))selected.Add(part);
                }
                inspectionOccluders=selected.ToArray();
            }
            foreach(var part in inspectionOccluders??System.Array.Empty<OcclusionPart>())if(part)part.Obstruct();
        }

        void ClearCameraOcclusion()
        {
            if(OcclusionManager){OcclusionManager.Explore(worldCamera,player,Time.deltaTime);return;}
            Vector3 destination=player.transform.position+Vector3.up*1.6f;
            // Orthographic sightlines are parallel, including when the walking camera is offset.
            Vector3 direction=worldCamera.transform.forward;
            foreach(var hit in Physics.SphereCastAll(destination-direction*150,1.4f,direction,150))
            {var part=hit.transform.GetComponentInParent<OcclusionPart>();if(part!=null)part.Obstruct();}
        }
        bool RestorePosition()
        {
            var s=GameState.Current;
            var pos=new Vector3(s.x,s.positionHasHeight?s.y:.05f,s.z);
            if(!s.positionHasHeight&&sceneKind==SceneKind.HighCastleViewpoint)pos.y=HighCastleMap.Ground(pos.x,pos.z);
            if(!s.positionHasHeight)foreach(var surface in FindObjectsByType<StreetWalkSurface>())surface.Place(ref pos);
            Physics.SyncTransforms();
            if(!TryStandingPosition(pos,out var destination)&&!TryRecoveryPosition(out destination))return false;
            PlacePlayer(destination);
            RecordPosition(s,destination);
            return true;
        }

        bool TryStandingPosition(Vector3 position,out Vector3 supported)
        {
            supported=position;
            string scene=sceneKind.ToString();
            if(!SpawnPoints.InBounds(scene,position.x,position.z)||!float.IsFinite(position.y)||
                position.y<-.5f||position.y>ChapterTwoMap.HeightLimit(scene))return false;

            int mask=~(CameraOcclusionManager.QueryMask|LvivMysteries.Trams.TramSystem.BodyMask);
            // Authored floors and wedges participate even if they were excluded from the NavMesh.
            var feet=position+player.center-Vector3.up*(player.height*.5f);
            if(!Physics.Raycast(feet+Vector3.up*.28f,Vector3.down,out var floor,.61f,mask,QueryTriggerInteraction.Ignore)||
                floor.collider==player||Vector3.Angle(floor.normal,Vector3.up)>player.slopeLimit)return false;

            if(feet.y<floor.point.y-player.skinWidth||feet.y>floor.point.y+.10f)
                supported.y+=floor.point.y+.03f-feet.y;
            var center=supported+player.center;
            var stem=Vector3.up*Mathf.Max(0,player.height*.5f-player.radius);
            float radius=player.radius-Mathf.Min(.04f,player.skinWidth*.5f);
            // The active motor would overlap this probe at its own position.
            int count=Physics.OverlapCapsuleNonAlloc(center-stem,center+stem,radius,standingOverlaps,mask,QueryTriggerInteraction.Ignore);
            if(count==standingOverlaps.Length)return false;
            for(int i=0;i<count;i++)if(standingOverlaps[i]!=player&&standingOverlaps[i]!=floor.collider)return false;
            return true;
        }

        readonly Collider[] standingOverlaps=new Collider[16];

        bool TryRecoveryPosition(out Vector3 destination,bool moveFromCurrent=false)
        {
            if(hasSafePosition&&(!moveFromCurrent||(lastSafePosition-player.transform.position).sqrMagnitude>.36f)&&
                TryStandingPosition(lastSafePosition,out destination))return true;
            var s=GameState.Current;
            var fallback=SpawnPoints.Get(s.scene,s.spawnId);
            if(TryStandingPosition(fallback,out destination))return true;
            var entry=SpawnPoints.Get(s.scene,SpawnPoints.Entry(s.scene));
            if(TryStandingPosition(entry,out destination))return true;
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f;
                var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.8f;
                if(TryStandingPosition(entry+offset,out destination))return true;
            }
            return false;
        }

        void PlacePlayer(Vector3 position)
        {
            player.enabled=false;
            player.transform.position=position;
            player.enabled=true;
            fallVelocity=-5;
            lastSafePosition=position;
            hasSafePosition=true;
        }

        static void RecordPosition(SaveData save,Vector3 position)
        {
            save.x=position.x;
            save.y=position.y;
            save.z=position.z;
            save.positionHasHeight=true;
        }

        public bool RecoverToSafePosition()
        {
            if(!WorldReady||!playing)return false;
            Navigation?.Cancel(WalkCancelReason.Manual);
            InputRouter?.CancelAll();
            if(IsRiding)Ride.End(false);
            Physics.SyncTransforms();
            if(!TryRecoveryPosition(out var destination,moveFromCurrent:true))return false;
            PlacePlayer(destination);
            Selection?.Clear();
            SavePosition();
            return true;
        }
        public void StartChocolateView(string detail)
        {
            if(!WorldReady||(!town&&!chocolate)||overview||!CameraController.Modes.Enter(ExplorationCameraMode.Inspect,true))return;overview=true;arrivalOverview=false;
            if(detail=="facade")
            {
                CameraController.SetViewRotation(Quaternion.Euler(12,73.55f,0));var bounds=new Bounds(new Vector3(108.7f,7.5f,-71.6f),new Vector3(8,15,1));
                foreach(string name in new[]{"OSM building 40955733","Serbska 3 authored three-axis frontage OSM40955733"}){var landmark=GameObject.Find(name);if(landmark)foreach(var r in landmark.GetComponentsInChildren<Renderer>())if(r.enabled)bounds.Encapsulate(r.bounds);}
                float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){var p=Vector3.Scale(bounds.extents,new Vector3(x,y,z));float px=Vector3.Dot(p,worldCamera.transform.right),py=Vector3.Dot(p,worldCamera.transform.up);minX=Mathf.Min(minX,px);maxX=Mathf.Max(maxX,px);minY=Mathf.Min(minY,py);maxY=Mathf.Max(maxY,py);}
                overviewSize=Mathf.Max((maxY-minY)/2/.69f,(maxX-minX)/2/worldCamera.aspect/.9f);overviewTarget=bounds.center;
            }
            else if(detail=="key"){CameraController.SetViewRotation(Quaternion.Euler(10,73.55f,0));overviewTarget=new Vector3(106.9f,3.8f,-68.7f);overviewSize=3.5f;}
            else if(detail=="recipe"){overviewTarget=new Vector3(0,1.5f,1)+worldCamera.transform.right*2.6f;overviewSize=5.8f;}
            else if(detail=="stairs"){overviewTarget=new Vector3(4.2f,2.3f,3.3f);overviewSize=5.2f;}
            else {overviewTarget=new Vector3(-3.3f,1.4f,1.6f);overviewSize=5.5f;}
            CameraController.SetClipping(detail=="facade"?150-Vector3.Dot(overviewTarget-new Vector3(108.7f,7.5f,-71.6f),worldCamera.transform.forward)-2:town?148:140,worldCamera.farClipPlane);
            CameraController.SetView(overviewTarget,overviewSize);
            ui.ShowOverview(detail=="facade"||detail=="key"?"ЛЬВІВСЬКА МАЙСТЕРНЯ ШОКОЛАДУ · СЕРБСЬКА, 3":"ЛЬВІВСЬКА МАЙСТЕРНЯ ШОКОЛАДУ");
        }
        public void StartInspectionView(MapInspection inspection)
        {
            if(!WorldReady||overview||!inspection||(!outdoor&&!inspection.illustration))return;
            if(inspection.facade){StartFacadeView(inspection.facade);return;}
            if(inspection.illustration){
                if(!CameraController.Modes.Enter(ExplorationCameraMode.Locked,true))return;overview=true;arrivalOverview=false;
                overviewTarget=worldCamera.transform.position+worldCamera.transform.forward*150;overviewSize=worldCamera.orthographicSize;
                CameraController.SetView(overviewTarget,overviewSize);CameraController.SetRenderingMask(0);
                ui.ShowOverview(inspection.title);ui.ShowIllustratedOverview(inspection.illustration.texture);return;
            }
            StartLandmarkView(inspection.viewTarget,inspection.title,inspection.viewYawOffset,inspection.activateViewTarget);
        }
        public void StartLandmarkView(Transform landmark,string title,float yawOffset=0,bool activateTarget=false)
        {
            if(!WorldReady||!outdoor||overview||!landmark||!CameraController.Modes.Enter(ExplorationCameraMode.Inspect,true,landmark))return;
            overview=true;arrivalOverview=false;if(activateTarget)CameraController.Modes.Activate(landmark);
            CameraController.SetViewRotation(Quaternion.Euler(24,landmark.eulerAngles.y+200+yawOffset,0));var points=new List<Vector3>();
            foreach(var renderer in landmark.GetComponentsInChildren<Renderer>())if(renderer.enabled){var b=renderer.bounds;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));}
            if(points.Count==0){EndOverview();return;}FadeLandmarkForeground(landmark);
            float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;foreach(var p in points){float x=Vector3.Dot(p,worldCamera.transform.right),y=Vector3.Dot(p,worldCamera.transform.up);minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            overviewSize=Mathf.Max((maxY-minY)/2/.64f,(maxX-minX)/2/worldCamera.aspect/.92f);var center=Vector3.zero;foreach(var p in points)center+=p;center/=points.Count;overviewTarget=worldCamera.transform.right*((minX+maxX)/2)+worldCamera.transform.up*((minY+maxY)/2)+worldCamera.transform.forward*Vector3.Dot(center,worldCamera.transform.forward);overviewTarget-=worldCamera.transform.up*overviewSize*.06f;
            CameraController.SetView(overviewTarget,overviewSize);float nearest=float.MaxValue;foreach(var p in points)nearest=Mathf.Min(nearest,Vector3.Dot(p-worldCamera.transform.position,worldCamera.transform.forward));// Keep the visible street plane inside the near clip as well as the landmark.
            // A tall landmark's lower screen edge reaches closer than its facade bounds.
            var bottom=worldCamera.transform.position-worldCamera.transform.up*overviewSize;
            float streetDepth=(-.005f-bottom.y)/worldCamera.transform.forward.y;
            float near=nearest-15;if(streetDepth>0)near=Mathf.Min(near,streetDepth-1);
            CameraController.SetClipping(Mathf.Max(.3f,near),worldCamera.farClipPlane);ui.ShowOverview(title);
        }
        public void StartOverview(bool arrival=false)
        {
            if(!WorldReady||!outdoor||overview||!CameraController.Modes.Enter(ExplorationCameraMode.Locked,false))return;overview=true;arrivalOverview=arrival;overviewEnd=Time.unscaledTime+3;
            if(sceneKind==SceneKind.OldTown)CameraController.SetViewRotation(Quaternion.Euler(CameraController.Profile.pitch,CameraController.Profile.yaw,0));
            if(sceneKind==SceneKind.OperaPlaza){var front=GameObject.Find("Opera portico and pediment");CameraController.SetViewRotation(Quaternion.Euler(34,(front?front.transform.eulerAngles.y:162)+195,0));}
            var hall=FindAnyObjectByType<TownHallLandmark>();var points=new List<Vector3>();
            if(hall!=null)foreach(var r in hall.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled)continue;var bounds=r.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    points.Add(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
            }
            if(sceneKind==SceneKind.OperaPlaza){var opera=FindAnyObjectByType<ChapterTwoLandmark>();if(opera!=null)foreach(var r in opera.GetComponentsInChildren<Renderer>()){if(!r.enabled)continue;var b=r.bounds;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));}points.Add(ChapterTwoMap.Place("LV_OPERA").Position+new Vector3(0,0,-85));}
            foreach(var a in actions)if(a.kind==ActionKind.Fountain){points.Add(a.transform.position+Vector3.one*3);points.Add(a.transform.position-Vector3.one*3);}
            if(points.Count==0){arrivalOverview=false;EndOverview();return;}
            float minX=float.MaxValue,minY=float.MaxValue,maxX=float.MinValue,maxY=float.MinValue;
            foreach(var p in points){float x=Vector3.Dot(p,worldCamera.transform.right),y=Vector3.Dot(p,worldCamera.transform.up);minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            overviewTarget=worldCamera.transform.right*((minX+maxX)/2)+worldCamera.transform.up*((minY+maxY)/2);
            overviewSize=Mathf.Max((maxY-minY)/2/.64f,(maxX-minX)/2/worldCamera.aspect/.92f);overviewTarget-=worldCamera.transform.up*overviewSize*.06f;CameraController.SetView(overviewTarget,overviewSize,150,false);CameraController.Modes.UseOverview(overviewBatch,overviewTarget,overviewSize);ui.ShowOverview(sceneKind==SceneKind.OperaPlaza?"ЛЬВІВСЬКА ОПЕРА · ПЛОЩА":"ПЛОЩА РИНОК · РАТУША");
        }
        public void EndOverview()
        {
            if(!overview)return;
            InputRouter?.CancelAll();
            bool intro=arrivalOverview;inspectionLandmark=null;inspectionOccluders=null;
            ClearFacadeInspection();CameraController.Modes.Exit();overview=false;arrivalOverview=false;ui.CloseOverview();
            if(intro)ui.ShowDialogue("Пан Левко","Марта залишила шифр на табличках чотирьох фонтанів. Поговори зі мною та фотографкою Орисею біля східного боку Ратуші. Потім склади порядок у нотатнику.",1);
        }
        void ReleaseCameraForTravel()
        {
            Ride?.End(false);Navigation?.Cancel(WalkCancelReason.Travel);InputRouter?.CancelAll();arrivalOverview=false;if(overview)EndOverview();CameraController?.FlushPreferences();
        }
        public void ReturnFromChocolate()
        {
            if(!playing||!ChocolateQuest.ReturnRoute(sceneKind.ToString(),out var destination,out var spawn,out _))return;
            Travel(destination,spawn);
        }
        public void JumpToMapLocation(string id)
        {
            if(!playing||!MapQuickTravel.TryResolve(id,out var target))return;
            var s=GameState.Current;s.mapDestination=id;s.mapArea=ChapterTwoMap.Area(target.scene);s.Discover(id);
            Travel(target.scene,target.spawn);
        }
        public void Travel(string destination,string spawn)
        {
            if(!WorldReady||!playing)return;
            var s=GameState.Current;
            if(!System.Enum.TryParse<SceneKind>(destination,out var target))return;
            LoadRequestMetrics.Begin("portal",destination);
            if(destination==BookForumEvent.Scene&&!BookForumEvent.CanEnter(s)){LoadRequestMetrics.Cancel();ui.ShowBookForumEvent();return;}
            if(ChapterTwoMap.IsScene(destination)){var place=ChapterTwoMap.ForScene(destination);if(place!=null)s.Discover(place.id);}
            else if(sceneKind==SceneKind.OldTown&&(destination=="ChocolateShop"||destination=="CoffeeCafe"||destination=="Pharmacy"||destination=="GasLamp"||destination=="DragonArchive")){s.Discover(destination=="ChocolateShop"?"chocolate.venue":destination=="CoffeeCafe"?"coffee.venue":destination=="Pharmacy"?"pharmacy.venue":destination=="GasLamp"?"gaslamp.venue":"archive.venue");GameState.Save();}
            if(!new ChapterQuest(s).CanEnter(target)){LoadRequestMetrics.Cancel();ui.ShowNotice("СЛІД ЩЕ НЕ ВІДКРИТО",new ChapterQuest(s).Destination);return;}
            if(sceneKind==SceneKind.LychakivApproach&&destination=="OldTown"&&s.mapDestination=="lychakiv.oldtown.return")s.mapDestination="";
            if(sceneKind==SceneKind.StryiskyiPark&&destination=="OldTown"&&s.mapDestination=="park.oldtown.return")s.mapDestination="";
            if(sceneKind==SceneKind.MuseumApproach&&destination=="OldTown"&&s.mapDestination=="museum.oldtown.return")s.mapDestination="";
            if(sceneKind==SceneKind.HighCastleViewpoint&&destination=="OldTown"&&s.mapDestination=="highcastle.oldtown.return")s.mapDestination="";
            if(sceneKind==SceneKind.OperaPlaza&&destination=="OldTown"&&s.mapDestination=="oldtown.return")s.mapDestination="";
            ReleaseCameraForTravel();playing=false;var p=SpawnPoints.Get(destination,spawn);s.scene=destination;s.spawnId=spawn;s.x=p.x;s.y=p.y;s.z=p.z;s.positionHasHeight=true;
            if(destination=="OldTown"&&s.pageFound&&s.keyFound){coffeeNoticePending=!s.caseComplete;s.caseComplete=true;}
            GameState.Save();SceneManager.LoadScene(destination);
        }

        public void EnterBookForum()
        {
            GameState.Current.fictionalBookForumEvent=true;
            // Event preference and destination are committed together by Travel.
            Travel(BookForumEvent.Scene,"ch2.entry");
        }
        public void CloseBookForum()
        {
            GameState.Current.fictionalBookForumEvent=false;
            if(sceneKind==SceneKind.BookForumFestival)Travel("WesternCenter",ChapterTwoMap.Place(BookForumEvent.LocationId).spawnId);
            else {SavePosition();ui.RefreshHud();}
        }

        void MovePlayer()
        {
            Vector2 v=MovementInput();
            if(IsRiding){Ride.Tick(v,Time.deltaTime);return;}
            Vector3 dir=v.sqrMagnitude>.001f||!Navigation?CameraMath.GroundDirection(worldCamera.transform.rotation,v):Navigation.Steering(WalkSpeed,Time.deltaTime);
            bool trafficBlocked=Trams&&Trams.BlocksPlayerStep(player.transform.position,dir*WalkSpeed*Time.deltaTime);Navigation?.SetTrafficHold(trafficBlocked&&v.sqrMagnitude<.001f);if(trafficBlocked)dir=Vector3.zero;
            if(player.isGrounded&&fallVelocity<0)fallVelocity=-5;
            fallVelocity=Mathf.Max(-30,fallVelocity-20*Time.deltaTime);
            var before=player.transform.position;player.Move((dir*WalkSpeed+Vector3.up*fallVelocity)*Time.deltaTime);
            if(!SpawnPoints.InBounds(sceneKind.ToString(),player.transform.position.x,player.transform.position.z))player.transform.position=before;
            if(player.isGrounded&&Time.unscaledTime>=nextSafePositionCheck&&
                (player.transform.position-lastSafePosition).sqrMagnitude>=1)
            {
                nextSafePositionCheck=Time.unscaledTime+.2f;
                if(TryStandingPosition(player.transform.position,out var supported))
                {
                    lastSafePosition=supported;
                    hasSafePosition=true;
                }
            }
            if(dir.sqrMagnitude>.02f)
            {
                moveClock+=Time.deltaTime*(WalkSpeed/7.2f);
                float angle=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                worldHeading=angle;playerAnimationFrame=Mathf.FloorToInt(moveClock*5)%2;
                GameState.Current.facing=angle;
            }
            else playerAnimationFrame=0;
        }

        Vector2 MovementInput()
        {
            Vector2 v=ui.Joystick;
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.wKey.isPressed||k.upArrowKey.isPressed) v.y+=1;
                if(k.sKey.isPressed||k.downArrowKey.isPressed) v.y-=1;
                if(k.aKey.isPressed||k.leftArrowKey.isPressed) v.x-=1;
                if(k.dKey.isPressed||k.rightArrowKey.isPressed) v.x+=1;
            }
            v=Vector2.ClampMagnitude(v,1);if(v.sqrMagnitude>.001f)ManualMovement?.Invoke();return v;
        }

        void BeginRide(CircusRideStation station){if(Ride&&Ride.Station==station)Ride.Begin();}
        public void FinishCircusRide(){if(IsRiding&&!ui.ModalOpen&&!overview){Ride.End();fallVelocity=-5;}}
        public void ReturnFromCircus()
        {
            if(sceneKind!=SceneKind.CircusPlaza||ui.ModalOpen||overview)return;
            Ride?.End();Travel("OldTown","town.start");
        }

        void UpdateNearest()
        {
            if(IsRiding){nearest=null;ui.SetAction("ЗАВЕРШИТИ ПРОЇЗД",true);return;}
            nearest=null; float best=float.MaxValue;
            foreach(var a in actions)
            {
                if(a==null) continue;
                if(a.kind==ActionKind.Reward && (GameState.Current==null || !GameState.Current.cartsSolved || GameState.Current.pageFound)) continue;
                float d=Vector3.Distance(player.transform.position,a.transform.position);
                if(d<a.range && d<best){best=d;nearest=a;}
            }
            ui.SetAction(nearest==null?"Оглянути":nearest.prompt,nearest!=null);
        }

        public void Interact()
        {
            if(IsRiding){FinishCircusRide();return;}
            if(nearest==null || ui.ModalOpen || overview) return;
            var s=GameState.Current;
            var ride=nearest.GetComponent<CircusRideStation>();if(ride!=null){BeginRide(ride);return;}
            var miniature=nearest.GetComponent<OperaMiniatureStation>();if(miniature!=null){StartLandmarkView(miniature.model,"ОПЕРА НА ДОЛОНІ",-200);if(overview)ui.ShowOperaMiniatureOverview(miniature.model);return;}
            if(nearest.GetComponent<BookForumVenue>()!=null){s.Discover(BookForumEvent.LocationId);SavePosition();ui.ShowBookForumEvent();return;}
            var missionTarget=nearest.GetComponent<ChapterTwoMissionTarget>();if(missionTarget!=null){ui.ShowChapterTwoTarget(missionTarget);return;}
            var inspection=nearest.GetComponent<MapInspection>();
            if(inspection!=null){if(!string.IsNullOrEmpty(inspection.poiId))s.Discover(inspection.poiId);SavePosition();var covers=nearest.GetComponent<BookForumCoverInspection>();if(covers!=null){ui.ShowBookForumCovers(covers.publisher);return;}System.Action view=null;if(inspection.facade||inspection.viewTarget||inspection.illustration)view=()=>StartInspectionView(inspection);ui.ShowNotice(inspection.title,inspection.text,view,inspection.viewButtonTitle??"ОГЛЯНУТИ СПОРУДУ");return;}
            var chapterId=ChapterInteractionAdapter.Id(nearest);
            if(chapterId!=null){if(chapterId.StartsWith("CW_"))ui.ChocolateAction(chapterId);else ui.ChapterAction(chapterId);return;}
            switch(nearest.kind)
            {
                case ActionKind.Levko:
                    s.talkedLevko=true; SavePosition();
                    ui.ShowDialogue("Пан Левко","Марта шукала сторінку про Львівську копальню кави на Ринку, 10. Поглянь на східний бік площі. Нотатник допоможе триматися сліду.",1);
                    break;
                case ActionKind.Taras:
                    s.talkedTaras=true; SavePosition();
                    ui.ShowDialogue("Тарас","Вагонетки переплутались! У журналі є порядок їхніх знаків. Зістав записи з пагоном, жаром і чашкою.",2);
                    break;
                case ActionKind.DoorIn: Travel(nearest.destinationScene,nearest.destinationSpawn);break;
                case ActionKind.DoorOut: Travel(nearest.destinationScene,nearest.destinationSpawn);break;
                case ActionKind.CafeExit: Travel(nearest.destinationScene,nearest.destinationSpawn);break;
                case ActionKind.Stairs:
                    if(s.roasterSolved)Travel(nearest.destinationScene,nearest.destinationSpawn);
                    else ui.ShowNotice("Засув сходів","Знайди чек Марти й прояви його біля ростера. Соломія допоможе.");break;
                case ActionKind.Overview:StartOverview();break;
                case ActionKind.Orysia:s.talkedOrysia=true;SavePosition();ui.ShowDialogue("Соломія · бариста","Марта залишила блідий чек на полиці. Тепла пластина ростера проявить відбиток. Тримай стрілку між латунними рисками, а тоді притисни чек.",3);break;
                case ActionKind.Receipt:s.receiptFound=true;s.Evidence("cafe.receipt");SavePosition();ui.RefreshHud();ui.ShowReceipt();break;
                case ActionKind.Roaster:ui.ShowHeat();break;
                case ActionKind.Ledger:
                    s.ledgerRead=true;s.Evidence("mine.ledger");SavePosition();ui.RefreshHud();
                    ui.ShowLedger();break;
                case ActionKind.Carts: ui.ShowPuzzle();break;
                case ActionKind.Reward:
                    s.pageFound=true;s.keyFound=true;s.Evidence("marta.page");s.Evidence("marta.key");SavePosition();ui.RefreshHud();
                    ui.ShowNotice("Знайдено!","Латунний ключ і сторінка Марти вже в нотатнику. Повернися на площу через вхід.");break;
                case ActionKind.Fountain:
                    s.Discover(nearest.stableId);SavePosition();ui.ShowNotice(nearest.prompt,FountainText(nearest.stableId)+(s.FountainCount==4?"\n\nУсі чотири фонтани знайдено! Відзнака в нотатнику.":"\n\nЗаписано в нотатнику."));break;
                case ActionKind.CoffeeOre:
                    s.coffeeOreFound=true;s.Discover("mine.coffee_ore");SavePosition();
                    ui.ShowNotice("«Кавова руда»","Це частина театральної легенди закладу, а не справжнє родовище кави.");break;
                case ActionKind.Portrait:
                    s.portraitFound=true;s.Discover("town.photographer");SavePosition();
                    ui.ShowNotice("Газетний портрет","На звороті рукою Марти намальована маленька чашка.");break;
            }
        }

        public static string FountainText(string id)
        {
            return id=="fountain.neptune"?"Нептун із тризубом — морський бог. Його фонтан стоїть у південно-західній частині площі.":
                id=="fountain.diana"?"Діана з луком — богиня полювання. Її фонтан позначає південно-східний кут площі.":
                id=="fountain.adonis"?"Адоніс — міфологічний юнак-мисливець. Його фонтан розташований на північному сході площі.":
                "Амфітріта — морська богиня. Її фонтан стоїть на північному заході площі.";
        }
        public bool Reveal(float pressure)
        {if(!HeatReveal.Solve(GameState.Current,pressure))return false;SavePosition();ui.RefreshHud();return true;}

        public void PuzzleSolved()
        {
            var s=GameState.Current;
            if(!s.cartsSolved)
            {
                s.cartsSolved=true; SavePosition();
                var hatch=GameObject.Find("brass hatch"); if(hatch!=null) hatch.SetActive(false);
            }
            ui.RefreshHud();
        }

        public void SavePosition()
        {
            if(!WorldReady||GameState.Current==null || player==null) return;
            GameState.Current.scene=sceneKind.ToString();
            var position=IsRiding?ChapterTwoMap.CircusArrival:player.transform.position;
            if(TryStandingPosition(position,out var supported)||TryRecoveryPosition(out supported))
                RecordPosition(GameState.Current,supported);
            GameState.Save();
        }

        void OnApplicationFocus(bool focused){if(!focused)Ride?.StopForInterruption();}
        void OnApplicationPause(bool paused){if(paused){Ride?.StopForInterruption();CameraController?.FlushPreferences();if(playing)SavePosition();}}
        void OnApplicationQuit(){CameraController?.FlushPreferences();if(playing) SavePosition();}
    }
}
