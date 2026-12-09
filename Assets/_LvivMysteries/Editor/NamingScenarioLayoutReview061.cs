using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class NamingScenarioLayoutReview061
    {
        const string Key="NamingScenarioLayout061",Dir="Builds/QA/naming-scenario-061/playmode-layout";
        static Queue<(Action action,float delay)> steps;static double next,deadline;static GameRoot game;
        static readonly List<string> checks=new();static string size;
        static NamingScenarioLayoutReview061(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){steps=null;next=EditorApplication.timeSinceStartup+6;deadline=next+500;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;}};}
        static void Require(bool value,string message){if(!value)throw new Exception("NAMING LAYOUT: "+message);checks.Add(message);}
        static void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception){File.WriteAllText(Dir+"/failure.txt",message+"\n"+stack);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
        public static void Run()
        {
            Directory.CreateDirectory(Dir);Application.runInBackground=true;
            foreach(var f in new[]{"failure.txt","result.txt"})if(File.Exists(Dir+"/"+f))File.Delete(Dir+"/"+f);
            GameState.TestDirectory=Path.GetFullPath(Dir+"/visual-fixture");
            GameState.Current=GameState.Decode(File.ReadAllText("Builds/QA/full-fresh-playthrough-16/opera/final-save.json"));
            if(!MapQuickTravel.TryResolve("LV_FEDOROV_MARKET",out var arrival))throw new Exception("Market arrival missing");
            GameState.Current.scene=arrival.scene;GameState.Current.spawnId=arrival.spawn;
            GameState.Current.x=arrival.position.x;GameState.Current.y=arrival.position.y;GameState.Current.z=arrival.position.z;GameState.Current.positionHasHeight=true;GameState.Save();
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/_LvivMysteries/Scenes/OldTown.unity");
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Show();EditorApplication.isPlaying=true;
        }
        static void Add(Action action,float delay=.6f)=>steps.Enqueue((action,delay));
        static void Invoke(string method,params object[] args)=>typeof(GameUI).GetMethod(method,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(game.ui,args);
        static void Resolution(int w,int h)
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;var sizes=assembly.GetType("UnityEditor.GameViewSizes");
            var instance=sizes.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
            var group=sizes.GetProperty("currentGroup",BindingFlags.Public|BindingFlags.Instance).GetValue(instance);
            var groupType=group.GetType();var count=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null);
            var mode=assembly.GetType("UnityEditor.GameViewSizeType");var value=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(mode,"FixedResolution"),w,h,"Naming061 "+w+"x"+h});
            groupType.GetMethod("AddCustomSize").Invoke(group,new[]{value});
            var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));view.GetType().GetMethod("SizeSelectionCallback").Invoke(view,new object[]{count,null});view.Focus();view.Repaint();EditorApplication.QueuePlayerLoopUpdate();size=w+"x"+h;
        }
        static void Shot(string name)
        {
            Canvas.ForceUpdateCanvases();var labels=UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Where(t=>t.gameObject.activeInHierarchy).ToArray();
            var modal=labels.Select(t=>t.transform).SelectMany(t=>t.GetComponentsInParent<RectTransform>()).FirstOrDefault(t=>t.name=="Modal shade");
            foreach(var t in labels.Where(t=>modal==null||t.transform.IsChildOf(modal)))
            {
                t.ForceMeshUpdate();var needed=t.GetPreferredValues(t.text,t.rectTransform.rect.width,float.PositiveInfinity);
                Require(needed.y<=t.rectTransform.rect.height+5,"text fits "+size+"/"+name+": "+t.text.Replace('\n',' ').Substring(0,Math.Min(65,t.text.Length))+" needed="+needed.y+" available="+t.rectTransform.rect.height);
                Require(!t.text.Contains("\\n"),"no escaped newline rendered "+name);
            }
            ScreenCapture.CaptureScreenshot(Dir+"/"+size+"-"+name+".png");
            File.WriteAllLines(Dir+"/assertions.txt",checks);
        }
        static void Begin()
        {
            GameState.TestDirectory=Path.GetFullPath(Dir+"/visual-fixture");Require(GameState.Load(),"visual fixture reloads");game.Continue();steps=new();checks.Clear();
            foreach(var dimensions in new[]{new Vector2Int(1920,1080),new Vector2Int(2400,1080),new Vector2Int(1440,1080)})
            {
                var d=dimensions;Add(()=>{if(game.overview)game.EndOverview();Invoke("ClearModal");Resolution(d.x,d.y);},2);
                Add(()=>{File.AppendAllText(Dir+"/render-size-observations.txt","requested="+d+" editorCallbackScreen="+Screen.width+"x"+Screen.height+" target="+EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).GetType().GetProperty("targetRenderSize",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")))+"\n");game.ui.ShowJournal();});Add(()=>Shot("notebook"));
                for(int i=0;i<3;i++){int page=i;Add(()=>game.ui.ShowGameSources(page));Add(()=>Shot("sources-"+page));}
                Add(()=>Invoke("ShowChapterEnding"));Add(()=>Shot("chapter-one-ending"));
                Add(()=>Invoke("ShowChapterTwoCasesPage",0));Add(()=>Shot("chapter-two-intro"));
                Add(()=>Invoke("ShowPotockiCurator"));Add(()=>Shot("kateryna-dialogue"));
                Add(()=>Invoke("ShowBotanyGardener"));Add(()=>Shot("bohdan-dialogue"));
                Add(()=>Invoke("ShowCityOrder","CH2_ORDER_TIMELINE",null));Add(()=>Shot("cup-order"));
                Add(()=>Invoke("ShowOperaNote",true));Add(()=>Shot("final-letter"));
                Add(()=>Invoke("ShowOperaRecapFinal"));Add(()=>Shot("final-recap"));
                Add(()=>Invoke("ShowDistrictMap"));Add(()=>Shot("district-map"));
                Add(()=>Invoke("ShowDates",new object[]{null}));Add(()=>Shot("pharmacy-dates"));
                Add(()=>Invoke("ShowRotations",new object[]{null}));Add(()=>Shot("lamp-rotations"));
            }
            Add(()=>{File.WriteAllText(Dir+"/result.txt","PASS: current-source Play Mode layout/line-break checks and screenshots at 1920x1080, 2400x1080 and 1440x1080. Uses a labelled visual fixture; fresh earned completion is verified separately on Android.\n");SessionState.SetBool(Key,false);EditorApplication.Exit(0);});
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            try{Require(EditorApplication.timeSinceStartup<deadline,"within review deadline");game=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(game==null||game.player==null){next=EditorApplication.timeSinceStartup+.5;return;}if(steps==null)Begin();if(steps.Count==0)return;var step=steps.Dequeue();step.action();next=EditorApplication.timeSinceStartup+step.delay;}
            catch(Exception e){File.WriteAllText(Dir+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
