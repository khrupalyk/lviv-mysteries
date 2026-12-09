using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        const string PlotFolder="Builds/QA/plot-w1";
        static int plotChecks;static string plotSize;static SaveData plotUiState;
        static void PlotAssert(bool value,string message)
        {
            if(!value)throw new Exception("PLOT W1: "+message);plotChecks++;
            File.AppendAllText(PlotFolder+"/checks.txt",message+"\n");
        }
        public static void RunPlotInformation()
        {
            Directory.CreateDirectory(PlotFolder);File.WriteAllText(PlotFolder+"/checks.txt","");plotChecks=0;
            try{PlotRuleChecks();SessionState.SetBool(Key+"PlotInformation",true);Run();}
            catch(Exception e){File.WriteAllText(PlotFolder+"/failure.txt",e.ToString());EditorApplication.Exit(1);}
        }
        static void PlotRuleChecks()
        {
            ChapterTwoQuestCatalog.Validate();ChapterTwoCaseInformation.Validate();
            PlotAssert(ChapterTwoQuestCatalog.Contract.quests.Length==25,"25 cases retained");
            PlotAssert(ChapterTwoQuestCatalog.Contract.quests.Sum(q=>q.actions.Length)==91,"91 actions have authored step labels");
            int writes=0;var state=new SaveData();var service=new ChapterTwoQuestService(state,()=>writes++);
            string before=JsonUtility.ToJson(state);
            foreach(var q in ChapterTwoQuestCatalog.Contract.quests)
            {
                var rows=ChapterTwoCaseInformation.Steps(q.id,service);
                PlotAssert(rows.Length==q.actions.Length&&rows.All(s=>!s.complete),"Unstarted named steps "+q.id);
                PlotAssert(ChapterTwoCaseInformation.Next(q.id,service).Contains(rows[0].label),"First missing step "+q.id);
            }
            PlotAssert(JsonUtility.ToJson(state)==before&&writes==0,"Reading all case views creates no progress or save writes");
            foreach(var def in ChapterTwoQuestCatalog.Contract.quests)
            {
                var p=service.Progress(def.id);
                foreach(var action in def.actions)
                {
                    var rule=ChapterTwoQuestCatalog.Action(action);if(rule.targets==null||rule.targets.Length==0)continue;
                    p.targets.Add(action+"::"+rule.targets[0]);p.targets.Add(action+"::"+rule.targets[0]);p.targets.Add(action+"::unknown");
                    var row=ChapterTwoCaseInformation.Steps(def.id,service).Single(s=>s.action==action);
                    PlotAssert(row.observed==1&&row.required==rule.targets.Length,"Only distinct authored targets counted "+action);
                }
                p.actions.AddRange(def.actions);var rows=ChapterTwoCaseInformation.Steps(def.id,service);
                PlotAssert(rows.All(s=>s.complete)&&ChapterTwoCaseInformation.Next(def.id,service)=="Усі кроки виконано","Completed inspection steps "+def.id);
            }
            state=new SaveData();service=new ChapterTwoQuestService(state,()=>writes++);writes=0;before=JsonUtility.ToJson(state);
            foreach(int index in new[]{-1,3,5,99}){service.InspectMarketCover(index);PlotAssert(!service.MarketCoverSeen(index),"Invalid market index safe "+index);}
            PlotAssert(before==JsonUtility.ToJson(state)&&writes==0,"Invalid cover inspection does not mutate state");
            for(int i=0;i<3;i++){PlotAssert(!service.MarketCoverSeen(i),"Uncollected card hidden "+i);service.InspectMarketCover(i);PlotAssert(service.MarketCoverSeen(i),"Early side-case card readable "+i);}
            PlotAssert(!service.Recorded("CH2_INSPECT_COVER_A")&&!service.Recorded("CH2_INSPECT_COVER_B")&&!service.Recorded("CH2_INSPECT_COVER_C"),"Rereading does not fabricate locked main-story observations");
            PlotAssert(service.SetSlot("BOOK_MATCH_DATES",0,ChapterTwoQuestCatalog.Action("BOOK_MATCH_DATES").options[0]),"Partial date draft accepts a valid option");
            service.Hint("SIDE_BOOK_001");int priorWrites=writes;before=JsonUtility.ToJson(state);
            for(int i=0;i<3;i++)service.MarketCoverSeen(i);
            ChapterTwoCaseInformation.Steps("SIDE_BOOK_001",service);
            PlotAssert(before==JsonUtility.ToJson(state)&&priorWrites==writes,"Rereading preserves hints, draft, rewards and active case");
            var reloaded=GameState.Decode(before);var again=new ChapterTwoQuestService(reloaded);
            PlotAssert(reloaded.saveVersion==3&&again.Puzzle("BOOK_MATCH_DATES",false).values[0]==ChapterTwoQuestCatalog.Action("BOOK_MATCH_DATES").options[0]&&again.Progress("SIDE_BOOK_001",false).hints==1,"v3 roundtrip retains partial date draft and hint");
            state=new SaveData();service=new ChapterTwoQuestService(state);service.Track("BOIM_SYMBOLS");
            foreach(var action in ChapterTwoQuestCatalog.Definition("BOIM_SYMBOLS").actions)
            {
                PlotAssert(!service.Destination.Contains("Богдан"),"Boim guidance stays with chapel before "+action);
                service.Progress("BOIM_SYMBOLS").actions.Add(action);
            }
            service.Track("STRYI_BOTANY");PlotAssert(service.Destination.Contains("Богдан"),"Park guidance retains Bohdan");
            PlotAssert(WorldDisplayNames.Location("LV_FEDOROV_MARKET", "")=="Книжковий ринок біля Федорова","Market name is consistent");
        }
        static void PlotInvoke(string name,params object[] args)=>typeof(GameUI).GetMethod(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(Root.ui,args);
        static void PlotClick(string text)
        {
            Canvas.ForceUpdateCanvases();var buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            var button=buttons.Single(b=>b.gameObject.activeInHierarchy&&b.interactable&&b.GetComponentsInChildren<TMP_Text>().Any(t=>t.text==text));
            button.onClick.Invoke();
        }
        static void PlotResolution(int w,int h)
        {
            var a=typeof(UnityEditor.Editor).Assembly;var t=a.GetType("UnityEditor.GameViewSizes");var instance=t.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);var group=t.GetProperty("currentGroup").GetValue(instance);
            int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null),index=-1;
            for(int i=0;i<count;i++){var s=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});if((int)s.GetType().GetProperty("width").GetValue(s)==w&&(int)s.GetType().GetProperty("height").GetValue(s)==h){index=i;break;}}
            if(index<0){var size=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"Plot W1 "+w+"x"+h});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});index=count;}
            qaView.GetType().GetMethod("SizeSelectionCallback").Invoke(qaView,new object[]{index,null});qaView.Repaint();EditorApplication.QueuePlayerLoopUpdate();plotSize=w+"x"+h;
        }
        static void PlotShot(string name,bool capture=true)
        {
            Canvas.ForceUpdateCanvases();var labels=UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None).Where(t=>t.gameObject.activeInHierarchy).ToArray();
            var shade=labels.SelectMany(t=>t.GetComponentsInParent<RectTransform>()).FirstOrDefault(t=>t.name=="Modal shade");
            PlotAssert(shade!=null,"Modal present "+plotSize+" "+name);
            foreach(var label in labels.Where(t=>t.transform.IsChildOf(shade)))
            {
                label.ForceMeshUpdate();var needed=label.GetPreferredValues(label.text,label.rectTransform.rect.width,float.PositiveInfinity);
                PlotAssert(needed.y<=label.rectTransform.rect.height+5,"Text fits "+plotSize+" "+name+": "+label.text.Replace('\n',' '));
            }
            if(capture)ScreenCapture.CaptureScreenshot(PlotFolder+"/"+plotSize+"-"+name+".png");
        }
        static void PlotSetBooks(int count,bool draft=false)
        {
            plotUiState=new SaveData();var q=new ChapterTwoQuestService(plotUiState);for(int i=0;i<count;i++)q.InspectMarketCover(i);
            if(draft){q.SetSlot("BOOK_MATCH_DATES",0,ChapterTwoQuestCatalog.Action("BOOK_MATCH_DATES").options[0]);q.Hint("SIDE_BOOK_001");}
            GameState.Current=plotUiState;
        }
        static void BuildPlotInformationSteps()
        {
            plotChecks=File.ReadAllLines(PlotFolder+"/checks.txt").Length;steps=new();Add(Clear);
            foreach(var dim in new[]{new Vector2Int(1920,1080),new Vector2Int(2400,1080),new Vector2Int(1440,1080)})
            {
                var d=dim;Add(()=>{Clear();PlotResolution(d.x,d.y);},1);
                foreach(var def in ChapterTwoQuestCatalog.Contract.quests)
                {
                    string id=def.id;Add(()=>{GameState.Current=new SaveData();PlotInvoke("ShowCityCase",id,null);},.1f);Add(()=>PlotShot("case-"+id,id=="BOIM_SYMBOLS"),.1f);
                    for(int page=0;page<(def.actions.Length+3)/4;page++){int at=page;Add(()=>PlotInvoke("ShowCaseSteps",id,at),.1f);Add(()=>PlotShot("steps-"+id+"-"+at,id=="BOIM_SYMBOLS"||id=="CH2_MAIN_04"),.1f);}
                }
                for(int count=0;count<=3;count++){int n=count;Add(()=>{PlotSetBooks(n,n==3);PlotInvoke("ShowEditionPuzzle",new object[]{null});});Add(()=>PlotShot("market-"+n));}
                for(int card=0;card<3;card++)
                {
                    int index=card;Add(()=>{string before=JsonUtility.ToJson(GameState.Current);PlotClick(ChapterTwoQuestCatalog.Rules.cards[index].title+"\nПеречитати");PlotAssert(before==JsonUtility.ToJson(GameState.Current),"UI reread does not mutate state "+index);});
                    Add(()=>PlotShot("market-card-"+index));
                    Add(()=>{PlotClick("ПОРІВНЯТИ ВИДАННЯ");var q=new ChapterTwoQuestService(GameState.Current);PlotAssert(q.Puzzle("BOOK_MATCH_DATES",false).values[0]==ChapterTwoQuestCatalog.Action("BOOK_MATCH_DATES").options[0]&&q.Progress("SIDE_BOOK_001",false).hints==1,"Return retains draft and hints "+index);});
                }
                Add(()=>{GameState.Save();GameState.Current=null;PlotAssert(GameState.Load(),"W1 isolated save reload");PlotInvoke("ShowEditionPuzzle",new object[]{null});});Add(()=>PlotShot("market-reloaded"));
                Add(()=>{PlotSetBooks(1);PlotInvoke("ShowCaseSteps","SIDE_BOOK_001",0);});Add(()=>PlotShot("market-partial-steps"));
                Add(()=>{GameState.Current=new SaveData();var q=new ChapterTwoQuestService(GameState.Current);q.Observe("POTOCKI_TALK_CURATOR");q.Observe("POTOCKI_INSPECT_PAINTING");for(int i=0;i<3;i++)q.InspectPotockiCatalog(i);PlotInvoke("ShowPotockiCatalogs");});Add(()=>PlotShot("artist-catalogues"));
                Add(()=>PlotInvoke("ShowPotockiCatalog",Array.FindIndex(ScientistsPotockiEvidence.Data.catalogs,c=>c.artist=="artist.marta")));Add(()=>PlotShot("artist-daryna-yasna"));
            }
            Add(()=>{File.WriteAllText(PlotFolder+"/result.json","{\"status\":\"PASS\",\"checks\":"+plotChecks+",\"cases\":25,\"actions\":91,\"sizes\":[\"1920x1080\",\"2400x1080\",\"1440x1080\"],\"fixture\":\"isolated presentation and service states; not a fresh chapter completion\",\"androidTested\":false,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"PlotInformation",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
    }
}
