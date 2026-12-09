using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad]
    public static class PolishRegressionReview
    {
        const string RunKey="LvivPolishRegressionOutput";
        static readonly List<string> Results=new();
        static readonly SceneKind[] Scenes=(SceneKind[])Enum.GetValues(typeof(SceneKind));
        static readonly SceneKind[] PhotoScenes={SceneKind.OldTown,SceneKind.CoffeeMine,SceneKind.ChocolateWorkshop,SceneKind.OperaPlaza,SceneKind.CircusPlaza};
        static string output;
        static byte[] originalSave;
        static int step,sceneIndex,mapIndex,photoStep;
        static double deadline,photoTime;
        static bool captureOnly;
        static GameRoot root,departedRoot;
        static ChapterTwoLocation[] destinations;

        static PolishRegressionReview()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode)return;
                output=SessionState.GetString(RunKey,"");
                if(string.IsNullOrEmpty(output))return;
                Application.runInBackground=true;
                captureOnly=Environment.GetEnvironmentVariable("LVIV_POLISH_CAPTURE_ONLY")=="1";
                GameState.TestDirectory=Path.Combine(output,"saves");
                GameState.Current=new SaveData();
                GameState.Current.chapterFlags.Add("PAGE_03");
                GameState.Save();
                originalSave=File.ReadAllBytes(GameState.PathName);
                GameState.Current=null;
                deadline=EditorApplication.timeSinceStartup+35;
                EditorApplication.update+=Tick;
            };
        }

        public static void Run()
        {
            string folder=Environment.GetEnvironmentVariable("LVIV_POLISH_QA");
            if(string.IsNullOrWhiteSpace(folder))throw new InvalidOperationException("Set LVIV_POLISH_QA to a fresh QA output directory.");
            folder=Path.GetFullPath(folder);
            if(Directory.Exists(folder))throw new InvalidOperationException("Choose a fresh QA directory.");
            Directory.CreateDirectory(folder);
            SessionState.SetString(RunKey,folder);
            EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");
            if(Environment.GetEnvironmentVariable("LVIV_POLISH_CAPTURE_ONLY")=="1")CameraUpgradeReview.UseFixedQaViewport();
            EditorApplication.isPlaying=true;
        }

        static Button FindButton(string name)=>UnityEngine.Object.FindObjectsByType<Button>()
            .FirstOrDefault(button=>button.name==name&&button.isActiveAndEnabled);

        static void Click(string name)
        {
            var button=FindButton(name);
            if(!button||!button.IsInteractable())throw new InvalidOperationException("Missing enabled button: "+name);
            ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current),ExecuteEvents.pointerClickHandler);
        }

        static void Require(bool result,string message)
        {
            if(!result)throw new InvalidOperationException(message);
            Results.Add("PASS "+message);
        }

        static void Load(SceneKind scene)
        {
            string name=scene.ToString();
            string entry=SpawnPoints.Entry(name);
            var p=SpawnPoints.Get(name,entry);
            GameState.Current=new SaveData{scene=name,spawnId=entry,x=p.x,y=p.y,z=p.z,positionHasHeight=true};
            // OldTown smoke also covers restore from a point suspended above its street.
            if(scene==SceneKind.OldTown&&!captureOnly)GameState.Current.y=2.8f;
            SceneManager.LoadScene(name);
            deadline=EditorApplication.timeSinceStartup+45;
        }

        static void Tick()
        {
            try
            {
                if(EditorApplication.timeSinceStartup>=deadline)throw new TimeoutException($"Stage {step}, scene index {sceneIndex}.");
                root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();
                if(!root||!root.ui)return;
                if(captureOnly){CaptureTick();return;}
                if(step==0)
                {
                    if(!FindButton("НОВА ГРА"))return;
                    Click("НОВА ГРА");
                    Require(FindButton("СКАСУВАТИ")&&FindButton("ПОЧАТИ НОВУ ГРУ"),"Existing save prompts before New Game");
                    Click("СКАСУВАТИ");
                    Require(originalSave.SequenceEqual(File.ReadAllBytes(GameState.PathName))&&FindButton("ПРОДОВЖИТИ"),"Cancellation preserves the original save byte-for-byte");
                    Click("ТИТРИ ТА ДЖЕРЕЛА");
                    Click("КОНФІДЕНЦІЙНІСТЬ");
                    Click("НАЗАД");
                    Require(FindButton("КОНФІДЕНЦІЙНІСТЬ"),"Visible Back restores title credits from Privacy");
                    Click("✕");

                    bool returned=false;
                    root.ui.ShowWorldLoading("Перевірка завантаження");
                    root.ui.BackFromExploration();
                    Require(root.ui.ModalOpen,"Back leaves loading screen active");
                    root.ui.ShowWorldLoadFailure(()=>returned=true);
                    root.ui.BackFromExploration();
                    Click("ДО МЕНЮ");
                    Require(returned,"Failure return remains usable after Back");
                    root.ui.CloseWorldLoading();
                    step=1;
                    Load(Scenes[sceneIndex]);
                    return;
                }

                if(step==2)
                {
                    destinations=ChapterTwoMap.Locations.Where(place=>place.enabled).ToArray();
                    Require(destinations.Length==20,"All 20 map destinations are enabled in the review catalog");
                    step=3;
                    TravelNextDestination();
                    return;
                }

                if(step==3)
                {
                    if(root==departedRoot||!root.WorldReady||!root.ExplorationInputAllowed)return;
                    string id=destinations[mapIndex].id;
                    var save=GameState.Current;
                    Require(MapQuickTravel.TryResolve(id,out var target)&&save.scene==target.scene&&save.spawnId==target.spawn&&
                        Vector2.Distance(new Vector2(save.x,save.z),new Vector2(target.position.x,target.position.z))<.8f&&
                        save.discoveries.Contains(id)&&save.chapterTwo.rewards.Count==0,"Map pin and travel button reach "+id+" without issuing a quest reward");
                    if(++mapIndex<destinations.Length)TravelNextDestination();
                    else
                    {
                        ReviewChapterTwoPanels();
                        ReviewCaseCompletionBack();
                        ReviewRewardBack();
                        ReviewNestedPuzzleBack();
                        TestTrackingAndPathFeedback();
                        Finish(0);
                    }
                    return;
                }

                if(root.sceneKind!=Scenes[sceneIndex]||!root.WorldReady||!root.ExplorationInputAllowed)return;
                var p=root.player.transform.position;
                Require(root.player.enabled&&root.Navigation&&root.Navigation.Ready&&SpawnPoints.InBounds(root.sceneKind.ToString(),p.x,p.z),
                    root.sceneKind+" has an enabled in-bounds motor and prepared navigation");
                if(sceneIndex==0)
                {
                    Require(p.y<.4f,"Unsupported OldTown save restores to street height");
                    Click("ПАУЗА");
                    Click("КАМЕРА Й РУХ");
                    Click("НАЗАД");
                    Require(FindButton("ПОВЕРНУТИСЯ В БЕЗПЕЧНЕ МІСЦЕ"),"Camera settings Back restores Pause");
                    Click("ПОВЕРНУТИСЯ В БЕЗПЕЧНЕ МІСЦЕ");
                    Require(root.ExplorationInputAllowed,"Safe place action returns movement control");
                    Click("НОТАТНИК");
                    Click("СПРАВИ ТА МАПА");
                    Click("НАЗАД");
                    Require(FindButton("СПРАВИ ТА МАПА"),"Notebook restores its original panel from chapter index");
                    Click("✕");
                }
                if(root.sceneKind==SceneKind.CoffeeCafe)
                {
                    ReviewRoasterDraft();
                    TestOverlappingSave();
                    TestBlockedPath();
                }
                if(root.sceneKind==SceneKind.CoffeeMine)
                {
                    ReviewMineCartDraft();
                    if(Results.Any(result=>result.StartsWith("FAIL Coffee draft",StringComparison.Ordinal)))
                    {
                        Finish(1);
                        return;
                    }
                }

                if(++sceneIndex<Scenes.Length)Load(Scenes[sceneIndex]);
                else
                {
                    step=2;
                    TestBackWithoutCamera();
                }
            }
            catch(Exception error)
            {
                Results.Add("FAIL "+error);
                Finish(1);
            }
        }

        static void TestBackWithoutCamera()
        {
            var settings=InputSystem.settings;
            var updateMode=settings.updateMode;
            var background=settings.backgroundBehavior;
            var editorBehavior=settings.editorInputBehaviorInPlayMode;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            root.CameraController.PublicControlsEnabled=false;
            try
            {
                settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.Update();
                keyboard.MakeCurrent();
                InputState.Change(keyboard,new KeyboardState(Key.Escape));
                Require(Keyboard.current==keyboard&&keyboard.escapeKey.wasPressedThisFrame,"Input System reports a fresh Escape key press");
                var update=typeof(ExplorationInputRouter).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
                update.Invoke(root.InputRouter,null);
                Require(FindButton("ПОВЕРНУТИСЯ В БЕЗПЕЧНЕ МІСЦЕ"),"Escape reaches Pause through the input router with camera controls disabled");
                Click("ПРОДОВЖИТИ");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.updateMode=updateMode;
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=editorBehavior;
                root.CameraController.PublicControlsEnabled=true;
            }
        }

        static void TestOverlappingSave()
        {
            var save=GameState.Current;
            var original=root.player.transform.position;
            var blocked=original+Vector3.right*1.3f;
            var obstacle=new GameObject("QA overlapping save blocker");
            obstacle.transform.position=blocked+Vector3.up*.9f;
            obstacle.AddComponent<BoxCollider>().size=new Vector3(.9f,1.8f,.9f);
            save.x=blocked.x;save.y=blocked.y;save.z=blocked.z;
            save.chapterFlags.Add("PAGE_03");
            var restore=typeof(GameRoot).GetMethod("RestorePosition",BindingFlags.Instance|BindingFlags.NonPublic);
            Require((bool)restore.Invoke(root,null)&&Vector3.Distance(root.player.transform.position,original)<.2f&&
                save.chapterFlags.Contains("PAGE_03"),"Overlapping CoffeeCafe save restores to a clear position with quest flags preserved");
            obstacle.SetActive(false);
            UnityEngine.Object.Destroy(obstacle);
        }

        static void TestBlockedPath()
        {
            var navigation=root.Navigation;
            Require(navigation.Request(new Vector3(0,.05f,-6)),"Coffee Cafe walk route is reachable on the prepared NavMesh");
            var blocker=new GameObject("QA temporary obstacle across the walking route");
            blocker.transform.position=new Vector3(-6.7f,1.5f,0);
            blocker.AddComponent<BoxCollider>().size=new Vector3(.3f,3,50);
            Physics.SyncTransforms();
            try
            {
                const float timeStep=.12f,speed=10;
                for(int i=0;i<100&&navigation.Active;i++)
                    root.player.Move(navigation.Steering(speed,timeStep)*speed*timeStep);
                Results.Add($"Blocked route ended at {root.player.transform.position} with {navigation.LastCancel} after {navigation.PathRequests} path requests");
                Require(navigation.LastCancel==WalkCancelReason.Stuck&&
                    UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>().Any(label=>label.text.StartsWith("Шлях перекрито",StringComparison.Ordinal)),
                    "A new physical obstacle stops the route after replanning and explains the blockage");
            }
            finally
            {
                blocker.SetActive(false);
                UnityEngine.Object.Destroy(blocker);
            }
        }

        static void TravelNextDestination()
        {
            Click("МАПА");
            var map=UnityEngine.Object.FindAnyObjectByType<DistrictMapGraphic>();
            var place=destinations[mapIndex];
            Canvas.ForceUpdateCanvases();
            var position=RectTransformUtility.WorldToScreenPoint(null,map.rectTransform.TransformPoint(map.Project(place.x,place.z)));
            var pointer=new PointerEventData(EventSystem.current){position=position};
            ExecuteEvents.Execute(map.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            Require(GameState.Current.mapDestination==place.id,"Map pin selects "+place.id);
            departedRoot=root;
            Click("ПЕРЕЙТИ СЮДИ");
            deadline=EditorApplication.timeSinceStartup+45;
        }

        static void ReviewChapterTwoPanels()
        {
            root.ui.ShowChapterTwoCases();
            var rules=ChapterTwoQuestCatalog.Rules.quests;
            Require(rules.Length==25,"Chapter Two catalog includes all 25 cases");
            for(int i=0;i<rules.Length;i++)
            {
                if(i>0&&i%3==0)Click("ДАЛІ");
                string name=ChapterTwoQuestCatalog.Definition(rules[i].id).name;
                var row=UnityEngine.Object.FindObjectsByType<Button>().Single(button=>button.name.Contains(name+" · "));
                Click(row.name);
                Click("УСІ КРОКИ");
                Click("НАЗАД");
                Require(FindButton("УСІ КРОКИ"),"Case steps return to "+rules[i].id);
                Click("НАЗАД");
                Require(row.isActiveAndEnabled,"Case returns to its original list page "+rules[i].id);
            }
            Click("✕");
        }

        static void TestTrackingAndPathFeedback()
        {
            var state=GameState.Current;
            var quests=new ChapterTwoQuestService(state);
            quests.Track("SIDE_BOOK_001");
            quests.SuggestTracking("SIDE_PHOTO_001");
            root.ui.RefreshHud();
            var labels=UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>();
            Require(state.chapterTwo.activeQuest=="SIDE_BOOK_001"&&labels.Any(label=>label.text==quests.Destination)&&
                labels.Any(label=>label.text.StartsWith("Ціль на мапі: ",StringComparison.Ordinal)),"Tracking survives incidental suggestions and remains visible beside map guidance");
            var target=new GameObject("QA target outside the scene");
            target.transform.position=new Vector3(5000,0,5000);
            root.Selection.Select(target.AddComponent<WorldAction>());
            root.Selection.Approach();
            Require(UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>().Any(label=>label.text.StartsWith("Не вдалося прокласти шлях",StringComparison.Ordinal)),
                "An unreachable selected target explains the path failure");
            UnityEngine.Object.Destroy(target);
        }

        static void ReviewCaseCompletionBack()
        {
            const string id="SIDE_DIANA_001";
            var quests=new ChapterTwoQuestService(GameState.Current);
            quests.Track("SIDE_BOOK_001");
            quests.InspectDianaBarista();
            for(int table=0;table<3;table++)quests.InspectDianaTable(table);

            string name=OpenChapterTwoCase(id);
            Click("ВІДКРИТИ ЗАГАДКУ");
            Click("СТОЛИК 1 · 15:10");
            Click("ПЕРЕВІРИТИ");
            Require(!quests.Done(id),"Diana's mismatched receipt keeps the case in progress");
            Click("СТОЛИК 2 · 15:25");
            Click("ПЕРЕВІРИТИ");
            Require(quests.Done(id),"Diana's matching receipt completes the case");
            Click("НАЗАД");
            Require(FindButton("ОГЛЯНУТИ РЕЗУЛЬТАТ"),"Back from a newly solved puzzle shows the current case result");
            Click("НАЗАД");
            Require(FindButton("✓ "+name+" · 3/3")&&FindButton("‹ СТОРІНКА"),"Back shows the completed case on its original browser page");
            Click("✕");
        }

        static string OpenChapterTwoCase(string id)
        {
            root.ui.ShowChapterTwoCases();
            int page=Array.FindIndex(ChapterTwoQuestCatalog.Rules.quests,rule=>rule.id==id)/3;
            for(int index=0;index<page;index++)Click("ДАЛІ");
            string name=ChapterTwoQuestCatalog.Definition(id).name;
            Click(UnityEngine.Object.FindObjectsByType<Button>().Single(button=>button.name.Contains(name+" · ")).name);
            return name;
        }

        static void ReviewRewardBack()
        {
            const string id="SIDE_ANDREOLLI_001", action="BAMBETLI_OPEN_COMPARTMENT";
            var quests=new ChapterTwoQuestService(GameState.Current);
            quests.Observe("BAMBETLI_ENTER");
            quests.Observe("BAMBETLI_INSPECT_BENCH");

            string name=OpenChapterTwoCase(id);
            Click("ВІДКРИТИ ЗАГАДКУ");
            Click("← ЛІВИЙ");
            Click("ПРАВИЙ →");
            Click("ВІДКРИТИ");
            Require(quests.Done(id)&&FindButton("СПРАВИ")&&!FindButton("ВІДКРИТИ"),"Bench latches complete the case and show the postcard");
            Click("НАЗАД");
            Require(!FindButton("ВІДКРИТИ")&&FindButton("ОГЛЯНУТИ РЕЗУЛЬТАТ"),"Back from the bench reward returns to the completed case without reopening editable latches");
            Click("ОГЛЯНУТИ РЕЗУЛЬТАТ");
            Click("НАЗАД");
            Click("НАЗАД");
            Require(FindButton("✓ "+name+" · 3/3")&&quests.Progress(id).actions.Count(value=>value==action)==1,
                "Reopening the bench postcard restores the original case page and keeps the reward recorded once");
            Click("✕");
        }

        static void ReviewNestedPuzzleBack()
        {
            const string id="SIDE_BOOKFORUM_001", action="BOOKFORUM_IDENTIFY_ORIGINAL";
            GameState.Current.fictionalBookForumEvent=true;
            var quests=new ChapterTwoQuestService(GameState.Current);
            for(int copy=0;copy<3;copy++)quests.InspectForumCopy(copy);
            for(int copy=0;copy<3;copy++)quests.InterviewForumPublisher(copy);

            OpenChapterTwoCase(id);
            Click("ВІДКРИТИ ЗАГАДКУ");
            Click("Меланія Сивокрил");
            Click("ДО УРИВКІВ");
            Click("НАЗАД");
            Require(FindButton("ДО УРИВКІВ")&&quests.Puzzle(action).values[0]=="author.melania",
                "Back preserves the editable author draft before the manuscript is solved");

            Click("Місячна друкарня");
            Click("Климент Ладолист");
            Click("Тихий берег");
            Click("Северин Трембіт");
            Click("ДО УРИВКІВ");
            string excerpt=UnityEngine.Object.FindObjectsByType<Button>().Single(button=>button.name.StartsWith("Місячна друкарня\n",StringComparison.Ordinal)).name;
            Click(excerpt);
            Click("ПЕРЕВІРИТИ");
            Require(quests.Done(id)&&FindButton("АВТОРСЬКІ КАРТКИ"),"The finished manuscript opens its reward and keeps author cards available");
            Click("НАЗАД");
            Require(FindButton("ОГЛЯНУТИ РЕЗУЛЬТАТ")&&!FindButton("ДО УРИВКІВ")&&!FindButton("ПЕРЕВІРИТИ"),
                "Back from the manuscript reward skips both obsolete puzzle pages");
            Click("✕");
        }

        static void ReviewRoasterDraft()
        {
            var legacy=GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"spawnId\":\"town.start\"}");
            Require(legacy.coffeeDraft.pressure==35&&legacy.coffeeDraft.selectedCart==-1&&legacy.coffeeDraft.cartAssignments.All(cart=>cart==-1),
                "A v3 save without coffee drafts starts with the original pressure and empty carts");
            GameState.Current.receiptFound=true;
            GameState.Save();
            root.ui.ShowHeat();
            Click("+");
            Click("+");
            root.ui.BackFromExploration();
            Require(GameState.Load(),"Coffee roaster fixture can reload its isolated save");
            root.ui.ShowHeat();
            bool retained=UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>().Any(label=>label.text=="45 / 100");
            Results.Add((retained?"PASS ":"FAIL ")+"Coffee draft restores the roaster pressure after closing and loading the save");
            var dial=UnityEngine.Object.FindAnyObjectByType<WheelDial>().GetComponent<RectTransform>();
            Require(Quaternion.Angle(dial.localRotation,Quaternion.identity)<.1f,"The roaster dial touch area stays fixed as its symbol rotates");
            Click("✕");
        }

        static void ReviewMineCartDraft()
        {
            GameState.Save();
            root.ui.ShowPuzzle();
            Click("Вагонетка: Пагін");
            Click("Плита 1");
            Click("Вагонетка: Жар");
            root.ui.BackFromExploration();
            Require(GameState.Load(),"Mine cart fixture can reload its isolated save");
            root.ui.ShowPuzzle();
            bool retained=FindButton("Плита 1: Пагін");
            Click("Плита 2");
            retained=retained&&FindButton("Плита 2: Жар");
            Results.Add((retained?"PASS ":"FAIL ")+"Coffee draft restores both the assigned mine cart and the selected cart after loading the save");
            Click("СКИНУТИ");
            Require(FindButton("Плита 1")&&FindButton("Плита 2"),"An explicit mine cart reset clears the draft");
            Click("Вагонетка: Пагін");
            Click("Плита 1");
            Click("Вагонетка: Жар");
            Click("Плита 2");
            Click("Вагонетка: Чашка");
            Click("Плита 3");
            Click("ПЕРЕВІРИТИ");
            Require(GameState.Current.cartsSolved&&FindButton("ДОБРЕ"),"The original mine cart solution still opens its reward notice");
            Click("ДОБРЕ");
            Require(root.ExplorationInputAllowed&&!FindButton("Вагонетка: Пагін"),"Closing the solved mine cart notice returns to exploration");
        }

        static void CaptureTick()
        {
            double now=EditorApplication.timeSinceStartup;
            if(photoStep==0)
            {
                photoStep=1;
                Load(PhotoScenes[sceneIndex]);
                return;
            }
            if(!root.WorldReady||root.sceneKind!=PhotoScenes[sceneIndex]||now<photoTime)return;
            if(photoStep==1)
            {
                if(!root.ExplorationInputAllowed)return;
                photoTime=now+.65;
                photoStep=2;
                return;
            }
            if(photoStep==2)
            {
                CaptureFrame("gameplay");
            }
            else if(photoStep==3)
            {
                var profile=root.CameraController.Profile;
                root.CameraController.SetExplorePose(profile.yaw,profile.pitch,profile.size*.66f,true);
            }
            else if(photoStep==4)CaptureFrame("close-up");
            else if(photoStep==5)root.ui.ShowJournal();
            else if(photoStep==6)CaptureFrame("notebook");
            else if(photoStep==7)
            {
                Click("✕");
                if(Environment.GetEnvironmentVariable("LVIV_POLISH_TRIAL_GRADING")=="1")
                {
                    var profile=ScriptableObject.CreateInstance<VolumeProfile>();
                    var color=profile.Add<ColorAdjustments>();
                    color.contrast.Override(5);
                    color.saturation.Override(4);
                    var volume=new GameObject("QA world color grading trial").AddComponent<Volume>();
                    volume.isGlobal=true;
                    volume.profile=profile;
                    root.worldCamera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
                }
                else photoStep++;
            }
            else if(photoStep==8)CaptureFrame("grading-trial");
            else
            {
                if(++sceneIndex>=PhotoScenes.Length){Finish(0);return;}
                photoStep=0;
                return;
            }
            photoTime=now+.4;
            photoStep++;
        }

        static void CaptureFrame(string label)
        {
            var target=root.worldCamera.targetTexture;
            string name=Path.Combine(output,root.sceneKind+"-"+label);
            var active=RenderTexture.active;
            var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                texture.Apply();
                File.WriteAllBytes(name+"-world.png",texture.EncodeToPNG());
                ScreenCapture.CaptureScreenshot(name+"-ui.png");
            }
            finally
            {
                RenderTexture.active=active;
                UnityEngine.Object.Destroy(texture);
            }
            Require(target.height==360&&target.filterMode==FilterMode.Point,root.sceneKind+" "+label+" preserves the pixel world target");
        }

        static void Finish(int exitCode)
        {
            EditorApplication.update-=Tick;
            SessionState.EraseString(RunKey);
            File.WriteAllLines(Path.Combine(output,"result.txt"),Results);
            EditorApplication.Exit(exitCode);
        }
    }
}
