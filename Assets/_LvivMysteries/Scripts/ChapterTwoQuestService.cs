using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class ChapterTwoPuzzleState {public string id;public List<string> values=new();}
    [Serializable] public class ChapterTwoQuestProgress
    {
        public string id;public bool completed;public int hints,agreedQuote=-1;
        public int coffeePhase,activityPhase;public float coffeeHeat,coffeeElapsed,activityElapsed;
        public List<string> actions=new(),targets=new();public List<ChapterTwoPuzzleState> puzzles=new();
    }
    [Serializable] public class ChapterTwoSave
    {
        public int version=1;public string activeQuest="";public List<string> rewards=new();public List<ChapterTwoQuestProgress> quests=new();
    }
    [Serializable] public class ChapterTwoQuestDefinition {public string id,name,place,type,resolution;public string[] prereq,actions,reward,hint;}
    [Serializable] public class ChapterTwoContractFile {public int schemaVersion;public ChapterTwoQuestDefinition[] quests;}
    [Serializable] public class ChapterTwoActionRule
    {
        public string id,kind;public string[] requires,options,solution,targets;public bool unique;public int quote;public float minimum,maximum,step;
    }
    [Serializable] public class ChapterTwoQuestRule {public string id,completion;public string[] hints,evidence;public ChapterTwoActionRule[] actions;}
    [Serializable] public class ChapterTwoBookCard {public string id,title,coverYear,colophonYear,paperYear,fragment;public int art;}
    [Serializable] public class ChapterTwoRuleFile {public int schemaVersion;public ChapterTwoQuestRule[] quests;public ChapterTwoBookCard[] cards;}
    public static class ChapterTwoQuestCatalog
    {
        static ChapterTwoContractFile contract,suppliedContract,expandedContract;static ChapterTwoRuleFile rules;
        public static ChapterTwoContractFile SuppliedContract=>suppliedContract??=JsonUtility.FromJson<ChapterTwoContractFile>(Resources.Load<TextAsset>("ChapterTwoMissions/contracts").text);
        public static ChapterTwoContractFile ExpandedContract=>expandedContract??=JsonUtility.FromJson<ChapterTwoContractFile>(Resources.Load<TextAsset>("ChapterTwoMissions/expanded-contracts").text);
        public static ChapterTwoContractFile Contract=>contract??=new ChapterTwoContractFile{schemaVersion=1,quests=SuppliedContract.quests.Concat(ExpandedContract.quests).ToArray()};
        public static ChapterTwoRuleFile Rules=>rules??=JsonUtility.FromJson<ChapterTwoRuleFile>(Resources.Load<TextAsset>("ChapterTwoMissions/rules").text);
        public static ChapterTwoQuestDefinition Definition(string id)=>Contract.quests.FirstOrDefault(q=>q.id==id);
        public static ChapterTwoQuestRule Rule(string id)=>Rules.quests.FirstOrDefault(q=>q.id==id);
        public static ChapterTwoQuestRule Owner(string action)=>Rules.quests.FirstOrDefault(q=>q.actions.Any(a=>a.id==action));
        public static ChapterTwoActionRule Action(string id)=>Owner(id)?.actions.First(a=>a.id==id);
        static bool FiniteRule(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public static void Validate()
        {
            if(SuppliedContract.schemaVersion!=1||ExpandedContract.schemaVersion!=1||Rules.schemaVersion!=1)throw new Exception("Unsupported ChapterTwo catalog version");
            DianaTramEvidence.Validate();BambetliKoliyEvidence.Validate();MytnaForumEvidence.Validate();ScientistsPotockiEvidence.Validate();ArsenalBoimEvidence.Validate();CastleFolkEvidence.Validate();StryiLychakivEvidence.Validate();
            var original=SuppliedContract.quests;if(original.Length!=17||original.Select(q=>q.id).Distinct().Count()!=17)throw new Exception("ChapterTwo quest contract identity changed");
            var supplied=original.SelectMany(q=>q.actions).ToArray();if(supplied.Length!=62||supplied.Distinct().Count()!=62)throw new Exception("ChapterTwo action IDs changed");
            var defs=Contract.quests;var allActions=defs.SelectMany(q=>q.actions).ToArray();
            if(defs.Select(q=>q.id).Distinct().Count()!=defs.Length||allActions.Distinct().Count()!=allActions.Length||defs.Any(q=>q.actions.Length==0||q.reward.Length==0))throw new Exception("Duplicate or empty expanded quest/action definition");
            var rewards=defs.SelectMany(q=>q.reward).ToHashSet();
            foreach(var q in defs){if(ChapterTwoMap.Place(q.place)==null)throw new Exception("Unknown mission location "+q.id);foreach(var p in q.prereq??Array.Empty<string>())if(p!="CH1_COMPLETE"&&!rewards.Contains(p))throw new Exception("Unknown quest prerequisite "+p);}
            foreach(var q in Rules.quests){var d=Definition(q.id);if(d==null||q.hints.Length!=3||!q.actions.Select(a=>a.id).ToHashSet().SetEquals(d.actions))throw new Exception("Mission binding mismatch "+q.id);
                if((q.evidence??Array.Empty<string>()).Any(p=>p!="CH1_COMPLETE"&&!rewards.Contains(p)))throw new Exception("Unknown authored evidence prerequisite "+q.id);
                foreach(var a in q.actions){if(!(new[]{"observe","group","puzzle","consent","choice","pose","start","heat","timing","acknowledge","legacy","wallplan"}).Contains(a.kind))throw new Exception("Unknown action kind "+a.id);if((a.requires??Array.Empty<string>()).Any(p=>!d.actions.Contains(p)||p==a.id))throw new Exception("Invalid action prerequisite "+a.id);if((a.kind=="heat"||a.kind=="timing")&&(!FiniteRule(a.minimum)||!FiniteRule(a.maximum)||a.minimum<0||a.minimum>=a.maximum||a.kind=="heat"&&(a.maximum>100||!FiniteRule(a.step)||a.step<=0)))throw new Exception("Invalid authored heat/timing band "+a.id);if(a.kind=="group"&&(a.targets==null||a.targets.Length==0||a.targets.Distinct().Count()!=a.targets.Length))throw new Exception("Invalid distinct-target group "+a.id);if(a.kind=="puzzle"&&(a.solution==null||a.solution.Length==0||a.solution.Any(v=>!a.options.Contains(v))||a.unique&&a.solution.Distinct().Count()!=a.solution.Length))throw new Exception("Invalid authored puzzle "+a.id);}
            }
            ChapterTwoCaseInformation.Validate();
        }
    }
    public enum ChapterTwoResult {Locked,Invalid,Recorded,AlreadyRecorded,Wrong,Completed,AlreadyComplete}
    public sealed partial class ChapterTwoQuestService
    {
        readonly SaveData save;readonly Action persist;
        public ChapterTwoQuestService(SaveData state,Action persistChanges=null){save=state??throw new ArgumentNullException(nameof(state));persist=persistChanges;Normalize(save);}
        public static void Normalize(SaveData state)
        {
            state.chapterTwo??=new ChapterTwoSave();var data=state.chapterTwo;data.rewards=Clean(data.rewards);data.quests??=new();data.quests.RemoveAll(q=>q==null||string.IsNullOrEmpty(q.id));
            data.quests=data.quests.GroupBy(q=>q.id).Select(q=>q.First()).ToList();data.activeQuest??="";
            foreach(var q in data.quests){q.actions=Clean(q.actions);q.targets=Clean(q.targets);q.puzzles??=new();q.puzzles.RemoveAll(p=>p==null||string.IsNullOrEmpty(p.id));q.puzzles=q.puzzles.GroupBy(p=>p.id).Select(p=>p.First()).ToList();q.hints=Mathf.Clamp(q.hints,0,3);
                q.activityPhase=Mathf.Clamp(q.activityPhase,0,2);q.activityElapsed=Finite(q.activityElapsed)?Mathf.Clamp(q.activityElapsed,0,60):0;if(q.id=="SIDE_MYTNA_001"){if(q.completed)q.activityPhase=2;else if(q.activityPhase==2){q.activityPhase=0;q.activityElapsed=0;}}
                q.coffeeHeat=Finite(q.coffeeHeat)?Mathf.Clamp(q.coffeeHeat,0,100):0;q.coffeeElapsed=Finite(q.coffeeElapsed)?Mathf.Clamp(q.coffeeElapsed,0,60):0;q.coffeePhase=Mathf.Clamp(q.coffeePhase,0,3);if(q.id=="SIDE_VIRMENKA_001"){if(q.completed)q.coffeePhase=3;else if(q.coffeePhase==3||q.coffeePhase==2&&q.coffeeElapsed>ChapterTwoQuestCatalog.Action("COFFEE_TIMER_FINISH").maximum){q.coffeePhase=1;q.coffeeHeat=q.coffeeElapsed=0;}}
                foreach(var p in q.puzzles){p.values??=new();var r=ChapterTwoQuestCatalog.Action(p.id);if(r==null)continue;int max=r.kind=="choice"?1:r.solution?.Length??0;if(p.values.Count>max)p.values.RemoveRange(max,p.values.Count-max);for(int i=0;i<p.values.Count;i++)if(!r.options.Contains(p.values[i]??""))p.values[i]="";if(p.id=="ARSENAL_FIT_WALLS")NormalizeWallPlan(p);}
            }
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static List<string> Clean(List<string> source)=>(source??new()).Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().ToList();
        public bool Has(string id)=>id=="CH1_COMPLETE"?save.chapterFlags.Contains("BOOK_COMPLETE"):save.chapterTwo.rewards.Contains(id);
        public bool Available(string quest)=>ChapterTwoQuestCatalog.Rule(quest)!=null&&(ChapterTwoQuestCatalog.Definition(quest).prereq??Array.Empty<string>()).All(Has)&&(ChapterTwoQuestCatalog.Rule(quest).evidence??Array.Empty<string>()).All(Has)&&(quest!="SIDE_BOOKFORUM_001"||save.fictionalBookForumEvent);
        public ChapterTwoQuestProgress Progress(string id,bool create=true)
        {
            var p=save.chapterTwo.quests.FirstOrDefault(q=>q.id==id);if(p!=null||!create)return p;if(ChapterTwoQuestCatalog.Definition(id)==null)return null;p=new ChapterTwoQuestProgress{id=id};save.chapterTwo.quests.Add(p);return p;
        }
        public bool Done(string quest)=>Progress(quest,false)?.completed??false;
        public bool Recorded(string action){var q=ChapterTwoQuestCatalog.Owner(action);return q!=null&&(Progress(q.id,false)?.actions.Contains(action)??false);}
        public int DistinctTargets(string action)=>Progress(ChapterTwoQuestCatalog.Owner(action)?.id,false)?.targets.Count(t=>t.StartsWith(action+"::",StringComparison.Ordinal))??0;
        bool RequirementsMet(string action)
        {
            var q=ChapterTwoQuestCatalog.Owner(action);var a=ChapterTwoQuestCatalog.Action(action);return q!=null&&Available(q.id)&&(a.requires??Array.Empty<string>()).All(Recorded);
        }
        public bool Ready(string action)
        {
            var a=ChapterTwoQuestCatalog.Action(action);return RequirementsMet(action)&&(a.kind!="puzzle"&&a.kind!="acknowledge"||a.targets==null||a.targets.All(t=>Progress(ChapterTwoQuestCatalog.Owner(action).id,false)?.targets.Contains(action+"::"+t)==true));
        }
        public void Track(string quest){if(!Available(quest))return;if(save.chapterTwo.activeQuest==quest)return;save.chapterTwo.activeQuest=quest;persist?.Invoke();}
        public void SuggestTracking(string quest)
        {
            if(string.IsNullOrEmpty(save.chapterTwo.activeQuest))Track(quest);
        }
        public ChapterTwoPuzzleState Puzzle(string action,bool create=true)
        {
            var q=ChapterTwoQuestCatalog.Owner(action);if(q==null)return null;var p=Progress(q.id,create);if(p==null)return null;var puzzle=p.puzzles.FirstOrDefault(v=>v.id==action);if(puzzle!=null||!create)return puzzle;puzzle=new ChapterTwoPuzzleState{id=action};p.puzzles.Add(puzzle);return puzzle;
        }
        ChapterTwoResult Record(string action)
        {
            var q=ChapterTwoQuestCatalog.Owner(action);var p=Progress(q.id);if(p.completed)return ChapterTwoResult.AlreadyComplete;if(p.actions.Contains(action))return ChapterTwoResult.AlreadyRecorded;
            p.actions.Add(action);if(!ChapterTwoQuestCatalog.Definition(q.id).actions.All(p.actions.Contains))return ChapterTwoResult.Recorded;
            // The complete action and all its rewards become one save mutation.
            p.completed=true;foreach(var reward in ChapterTwoQuestCatalog.Definition(q.id).reward)if(!save.chapterTwo.rewards.Contains(reward))save.chapterTwo.rewards.Add(reward);
            if(q.id=="CH2_MAIN_04"&&save.mapDestination=="LV_OPERA")save.mapDestination="";
            string next=q.id=="CH2_MAIN_01"?"LV_VIRMENKA":q.id=="CH2_MAIN_02"?"LV_DZYGA":q.id=="CH2_MAIN_03"?"LV_OPERA":null;string origin=ChapterTwoQuestCatalog.Definition(q.id).place;if(next!=null&&(string.IsNullOrEmpty(save.mapDestination)||save.mapDestination==origin)){save.mapDestination=next;save.mapArea=next=="LV_OPERA"?"OperaPlaza":"OldTown";}
            return ChapterTwoResult.Completed;
        }
        static bool Changed(ChapterTwoResult result)=>result==ChapterTwoResult.Recorded||result==ChapterTwoResult.Completed;
        ChapterTwoResult ObserveCore(string action,string target)
        {
            var a=ChapterTwoQuestCatalog.Action(action);if(a==null||a.kind!="observe"&&a.kind!="group")return ChapterTwoResult.Invalid;if(!Ready(action))return ChapterTwoResult.Locked;
            var q=ChapterTwoQuestCatalog.Owner(action);var p=Progress(q.id);if(p.completed)return ChapterTwoResult.AlreadyComplete;if(p.actions.Contains(action))return ChapterTwoResult.AlreadyRecorded;
            if(a.kind=="group"){
                if(!a.targets.Contains(target))return ChapterTwoResult.Invalid;string token=action+"::"+target;if(p.targets.Contains(token))return ChapterTwoResult.AlreadyRecorded;p.targets.Add(token);if(a.targets.Any(t=>!p.targets.Contains(action+"::"+t)))return ChapterTwoResult.Recorded;
            }
            return Record(action);
        }
        public ChapterTwoResult Observe(string action,string target=null){var result=ObserveCore(action,target);if(Changed(result))persist?.Invoke();return result;}
        public void InspectMarketCover(int index)
        {
            if(index<0||index>=3)return;var card=ChapterTwoQuestCatalog.Rules.cards[index];var main=new[]{"CH2_INSPECT_COVER_A","CH2_INSPECT_COVER_B","CH2_INSPECT_COVER_C"}[index];var r=ObserveCore(main,null);var s=ObserveCore("BOOK_INSPECT_3",card.id);if(Changed(r)||Changed(s))persist?.Invoke();
        }
        ChapterTwoResult RecordDistinctTargetCore(string action,string target)
        {
            var rule=ChapterTwoQuestCatalog.Action(action);if(rule==null||rule.kind!="puzzle"&&rule.kind!="acknowledge"||rule.targets==null||!rule.targets.Contains(target))return ChapterTwoResult.Invalid;if(!RequirementsMet(action))return ChapterTwoResult.Locked;var p=Progress(ChapterTwoQuestCatalog.Owner(action).id);if(p.completed)return ChapterTwoResult.AlreadyComplete;string token=action+"::"+target;if(p.targets.Contains(token))return ChapterTwoResult.AlreadyRecorded;p.targets.Add(token);return ChapterTwoResult.Recorded;
        }
        public void InspectDzygaSketch(int index)
        {
            if(index<0||index>1)return;string id=index==0?"CH2_COLLECT_SKETCH_1":"CH2_COLLECT_SKETCH_2";var main=ObserveCore(id,null);var side=RecordDistinctTargetCore("DZYGA_COMPARE_SKETCHES",id);if(Changed(main)||Changed(side))persist?.Invoke();
        }
        public bool RotatePuzzle(string action,int index,int quarters)
        {
            var rule=ChapterTwoQuestCatalog.Action(action);if(rule?.kind!="puzzle"||!rule.options.SequenceEqual(new[]{"0","90","180","270"})||quarters!=-1&&quarters!=1||index<0||index>=rule.solution.Length)return false;var values=Puzzle(action,false)?.values;string old=values!=null&&values.Count>index&&!string.IsNullOrEmpty(values[index])?values[index]:"0";int at=Array.IndexOf(rule.options,old);return SetSlot(action,index,rule.options[(at+quarters+4)%4]);
        }
        public ChapterTwoResult AgreeExhibit()
        {
            const string action="DZYGA_TALK_ARTIST";if(!Ready(action))return ChapterTwoResult.Locked;var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public ChapterTwoResult AcceptOperaNote()
        {
            const string action="CH2_FINAL_NOTE";if(!Ready(action))return ChapterTwoResult.Locked;
            var answer=Puzzle("CH2_SELECT_LITERATURE",false)?.values;if(answer==null||!answer.SequenceEqual(ChapterTwoQuestCatalog.Action("CH2_SELECT_LITERATURE").solution))return ChapterTwoResult.Invalid;
            var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public ChapterTwoResult CaptureCourtyard()
        {
            const string action="ARC_CAPTURE";if(!Ready(action))return ChapterTwoResult.Locked;var answer=Puzzle("ARC_ALIGN_SHAPES",false)?.values;
            if(answer==null||!answer.SequenceEqual(ChapterTwoQuestCatalog.Action("ARC_ALIGN_SHAPES").solution))return ChapterTwoResult.Invalid;
            var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public void InspectLion(int index)
        {
            if(index<0||index>4)return;string action="LION_PHOTO_"+(index+1).ToString("00");var result=RecordDistinctTargetCore(action,ChapterTwoQuestCatalog.Action(action).targets[0]);if(Changed(result))persist?.Invoke();
        }
        public void InspectDianaBarista()
        {
            var talk=ObserveCore("DIANA_TALK_BARISTA",null);var owner=RecordDistinctTargetCore("TRAM_RETURN_TICKET","tram.owner");if(Changed(talk)||Changed(owner))persist?.Invoke();
        }
        public void InspectDianaTable(int index)
        {
            if(index<0||index>=DianaTramEvidence.Data.tables.Length)return;var r=ObserveCore("DIANA_INSPECT_3_TABLES",DianaTramEvidence.Data.tables[index].id);if(Changed(r))persist?.Invoke();
        }
        public void InspectTramDiagram(){var r=RecordDistinctTargetCore("TRAM_CHECK_ROUTE","tram.diagram");if(Changed(r))persist?.Invoke();}
        public ChapterTwoResult ReturnTramTicket()
        {
            const string action="TRAM_RETURN_TICKET";if(!Ready(action))return ChapterTwoResult.Locked;var answer=Puzzle("TRAM_CHECK_ROUTE",false)?.values;if(answer==null||!answer.SequenceEqual(ChapterTwoQuestCatalog.Action("TRAM_CHECK_ROUTE").solution))return ChapterTwoResult.Invalid;var r=Record(action);if(Changed(r))persist?.Invoke();return r;
        }
        public void InspectKoliyLetter(int index)
        {
            if(index<0||index>=BambetliKoliyEvidence.Data.letters.Length)return;var r=RecordDistinctTargetCore("KOLIY_MATCH_LETTERS",BambetliKoliyEvidence.Data.letters[index].id);if(Changed(r))persist?.Invoke();
        }
        public ChapterTwoResult ShareKoliyArchive()
        {
            const string action="KOLIY_SHARE_ARCHIVE";if(!Ready(action))return ChapterTwoResult.Locked;var answer=Puzzle("KOLIY_MATCH_LETTERS",false)?.values;if(answer==null||!answer.SequenceEqual(ChapterTwoQuestCatalog.Action("KOLIY_MATCH_LETTERS").solution))return ChapterTwoResult.Invalid;var r=Record(action);if(Changed(r))persist?.Invoke();return r;
        }
        public ChapterTwoResult CaptureLion(int index)
        {
            if(index<0||index>4)return ChapterTwoResult.Invalid;string action="LION_PHOTO_"+(index+1).ToString("00");if(!Ready(action))return ChapterTwoResult.Locked;
            var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public bool SetSlot(string action,int index,string value)
        {
            var a=ChapterTwoQuestCatalog.Action(action);if(a==null||a.kind!="puzzle"||!Ready(action)||Recorded(action)||index<0||index>=a.solution.Length||!a.options.Contains(value))return false;
            var p=Puzzle(action);while(p.values.Count<a.solution.Length)p.values.Add("");if(a.unique&&p.values.Where((_,i)=>i!=index).Contains(value))return false;if(p.values[index]==value)return false;p.values[index]=value;persist?.Invoke();return true;
        }
        public bool Append(string action,string value){var p=Puzzle(action,false);var a=ChapterTwoQuestCatalog.Action(action);if(a?.kind!="puzzle")return false;int index=p?.values.FindIndex(string.IsNullOrEmpty)??0;if(index<0)index=p.values.Count;return SetSlot(action,index,value);}
        public bool Reset(string action)
        {
            var a=ChapterTwoQuestCatalog.Action(action);if(a==null||a.kind!="puzzle"||!Ready(action)||Recorded(action))return false;var p=Puzzle(action,false);if(p==null||p.values.Count==0)return false;p.values.Clear();persist?.Invoke();return true;
        }
        public ChapterTwoResult Submit(string action)
        {
            var a=ChapterTwoQuestCatalog.Action(action);if(a==null||a.kind!="puzzle")return ChapterTwoResult.Invalid;if(!Ready(action))return ChapterTwoResult.Locked;if(Recorded(action))return Done(ChapterTwoQuestCatalog.Owner(action).id)?ChapterTwoResult.AlreadyComplete:ChapterTwoResult.AlreadyRecorded;
            var values=Puzzle(action,false)?.values;if(values==null||!values.SequenceEqual(a.solution))return ChapterTwoResult.Wrong;var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public ChapterTwoQuestProgress Coffee=>Progress("SIDE_VIRMENKA_001");
        public ChapterTwoResult StartCoffee()
        {
            if(!Ready("COFFEE_START"))return ChapterTwoResult.Locked;if(Done("SIDE_VIRMENKA_001"))return ChapterTwoResult.AlreadyComplete;var p=Coffee;
            if(p.coffeePhase!=0)return ChapterTwoResult.AlreadyRecorded;p.coffeePhase=1;p.coffeeHeat=p.coffeeElapsed=0;var result=Record("COFFEE_START");persist?.Invoke();return result==ChapterTwoResult.AlreadyRecorded?ChapterTwoResult.Recorded:result;
        }
        public bool AdjustCoffeeHeat(float delta)
        {
            var r=ChapterTwoQuestCatalog.Action("COFFEE_HEAT_TARGET");if(!Ready(r.id)||Done("SIDE_VIRMENKA_001")||!Finite(delta)||Mathf.Abs(Mathf.Abs(delta)-r.step)>.001f)return false;var p=Coffee;if(p.coffeePhase!=1)return false;float value=Mathf.Clamp(p.coffeeHeat+delta,0,100);if(value==p.coffeeHeat)return false;p.coffeeHeat=value;persist?.Invoke();return true;
        }
        public ChapterTwoResult SubmitCoffeeHeat()
        {
            const string action="COFFEE_HEAT_TARGET";if(!Ready(action))return ChapterTwoResult.Locked;if(Done("SIDE_VIRMENKA_001"))return ChapterTwoResult.AlreadyComplete;var p=Coffee;if(p.coffeePhase==2)return ChapterTwoResult.AlreadyRecorded;if(p.coffeePhase!=1)return ChapterTwoResult.Invalid;var r=ChapterTwoQuestCatalog.Action(action);
            if(p.coffeeHeat<r.minimum||p.coffeeHeat>r.maximum){p.coffeeHeat=p.coffeeElapsed=0;persist?.Invoke();return ChapterTwoResult.Wrong;}
            p.coffeePhase=2;p.coffeeElapsed=0;var result=Record(action);persist?.Invoke();return result==ChapterTwoResult.AlreadyRecorded?ChapterTwoResult.Recorded:result;
        }
        public bool TickCoffee(float seconds)
        {
            if(!Finite(seconds)||seconds<=0||seconds>.25f||!Ready("COFFEE_TIMER_FINISH")||Done("SIDE_VIRMENKA_001")||Coffee.coffeePhase!=2)return false;var p=Coffee;p.coffeeElapsed+=seconds;
            if(p.coffeeElapsed<=ChapterTwoQuestCatalog.Action("COFFEE_TIMER_FINISH").maximum)return false;
            p.coffeePhase=1;p.coffeeHeat=p.coffeeElapsed=0;persist?.Invoke();return true;
        }
        public ChapterTwoResult FinishCoffee()
        {
            const string action="COFFEE_TIMER_FINISH";if(!Ready(action))return ChapterTwoResult.Locked;if(Done("SIDE_VIRMENKA_001"))return ChapterTwoResult.AlreadyComplete;var p=Coffee;var heat=ChapterTwoQuestCatalog.Action("COFFEE_HEAT_TARGET");var timer=ChapterTwoQuestCatalog.Action(action);
            if(p.coffeePhase!=2||p.coffeeHeat<heat.minimum||p.coffeeHeat>heat.maximum||p.coffeeElapsed<timer.minimum||p.coffeeElapsed>timer.maximum){p.coffeePhase=1;p.coffeeHeat=p.coffeeElapsed=0;persist?.Invoke();return ChapterTwoResult.Wrong;}
            p.coffeePhase=3;var result=Record(action);if(Changed(result))persist?.Invoke();return result;
        }
        public bool ResetCoffee()
        {
            if(!Available("SIDE_VIRMENKA_001")||Done("SIDE_VIRMENKA_001"))return false;var p=Coffee;if(p.coffeePhase==0)return false;p.coffeePhase=1;p.coffeeHeat=p.coffeeElapsed=0;persist?.Invoke();return true;
        }
        public ChapterTwoResult AgreePhotoPrice(int quote)
        {
            const string action="PHOTO_AGREE_PRICE";var rule=ChapterTwoQuestCatalog.Action(action);if(!Ready(action))return ChapterTwoResult.Locked;if(quote!=rule.quote)return ChapterTwoResult.Invalid;if(Recorded(action))return Done("SIDE_PHOTO_001")?ChapterTwoResult.AlreadyComplete:ChapterTwoResult.AlreadyRecorded;Progress("SIDE_PHOTO_001").agreedQuote=quote;var result=Record(action);persist?.Invoke();return result;
        }
        public ChapterTwoResult Choose(string action,string option)
        {
            var a=ChapterTwoQuestCatalog.Action(action);if(a==null||a.kind!="choice"||!a.options.Contains(option))return ChapterTwoResult.Invalid;if(!Ready(action))return ChapterTwoResult.Locked;var owner=ChapterTwoQuestCatalog.Owner(action).id;if(Done(owner))return ChapterTwoResult.AlreadyComplete;var puzzle=Puzzle(action);if(puzzle.values.Count==1&&puzzle.values[0]==option&&Recorded(action))return ChapterTwoResult.AlreadyRecorded;puzzle.values.Clear();puzzle.values.Add(option);var result=Record(action);persist?.Invoke();return result==ChapterTwoResult.AlreadyRecorded?ChapterTwoResult.Recorded:result;
        }
        public ChapterTwoResult Pose()
        {
            if(!Ready("PHOTO_POSE"))return ChapterTwoResult.Locked;var p=Progress("SIDE_PHOTO_001");if(p.agreedQuote!=ChapterTwoQuestCatalog.Action("PHOTO_AGREE_PRICE").quote||Puzzle("PHOTO_PICK_BACKGROUND",false)?.values.Count!=1)return ChapterTwoResult.Invalid;var result=Record("PHOTO_POSE");if(Changed(result))persist?.Invoke();return result;
        }
        public string Hint(string quest)
        {
            if(!Available(quest))return "Спершу заверши попередню головну справу. Місто можна оглядати вже зараз.";var p=Progress(quest);if(p.hints<3){p.hints++;persist?.Invoke();}return ChapterTwoQuestCatalog.Rule(quest).hints[Mathf.Clamp(p.hints-1,0,2)];
        }
        public string Destination
        {
            get{var q=save.chapterTwo.activeQuest;if(!Available(q))return "";if(Done(q))return q=="CH2_MAIN_01"?"Наступний слід: Вірменська, 19":q=="CH2_MAIN_02"?"Наступний слід: Дзиґа · Вірменська, 35":q=="CH2_MAIN_03"?"Наступний слід: площа перед Оперою":"Справу записано · можна оглянути результат у нотатнику";var additional=AdditionalCaseGuidance(q);if(additional!=null)return additional;if(q=="CH2_MAIN_01")return !Recorded("CH2_BOOKSELLER_TALK")?"Поговори з Остапом на книжковому ринку":Ready("CH2_BOOK_RECONSTRUCT")?"Склади три клаптики покажчика в нотатнику":"Знайди три обкладинки з листком у куті";if(q=="CH2_MAIN_02")return !Recorded("CH2_BARISTA_INTERVIEW")?"Поговори із Софією у Вірменці":!Recorded("CH2_REGULAR_INTERVIEW")?"Запитай Романа про дощ":!Recorded("CH2_PHOTO_WALL")?"Оглянь три ілюстровані спогади":"Розстав чашки від найранішого гостя до найпізнішого";if(q=="SIDE_ANDREOLLI_001")return !Recorded("BAMBETLI_ENTER")?"Зайди до кав’ярні «На бамбетлі» через пасаж":!Recorded("BAMBETLI_INSPECT_BENCH")?"Оглянь різьблену лавку":"Розведи два засуви й відкрий схованку";if(q=="SIDE_KOLIY_001")return !Recorded("KOLIY_READ_CONTEXT")?"Прочитай довідку на окремому стенді Коліївщини":!Recorded("KOLIY_MATCH_LETTERS")?"Зістав три листи із записами архіву":"Окремо передай добірку до уявного архіву";if(q=="SIDE_DIANA_001")return !Recorded("DIANA_TALK_BARISTA")?"Поговори з Іриною біля Діани":!Recorded("DIANA_INSPECT_3_TABLES")?"Оглянь три різні столики":"Зістав чек, точний час і предмет";if(q=="STRYI_BOTANY")return !Ready("STRYI_MATCH_SILHOUETTES")?"Богдан і три навчальні зразки; рослин не зриваємо":!Recorded("STRYI_MATCH_SILHOUETTES")?"Зістав три чорні контури за формою":"Поверни третій малюнок у зошит Богдана";if(q=="LYCHAKIV_LETTERS")return !Ready("LYCHAKIV_ORDER_LETTERS")?"Олена, історичний стенд і чотири різні листи":"Віднови порядок листів до справи";if(q=="CASTLE_PANORAMA")return !Ready("CASTLE_ALIGN_PANORAMA")?"Оглянь мур, історичну картку й панораму":"Сумісти три прорізи панорамної рамки";if(q=="FOLK_LETTER")return !Ready("FOLK_MATCH_LETTER")?"Ганна й п’ять різних хат · клаптики листа":"Зістав п’ять умовних знаків і віднови лист";if(q=="SIDE_TRAM_001")return !Recorded("TRAM_FIND_TICKET")?"Знайди квиток біля Діани":!Recorded("TRAM_CHECK_ROUTE")?"Порівняй квиток зі схемою до справи":"Поверни квиток Ірині біля Діани";if(q=="SIDE_COURTYARD_001")return !Recorded("ARC_FIND_VIEWPOINT")?"Знайди точку огляду в Італійському дворику":!Recorded("ARC_ALIGN_SHAPES")?"Сумісти три шари фоторамки":"Окремо збережи листівку";if(q=="SIDE_LIONS_001")return "Альбом левів: п’ять різних мотивів на нашому маршруті";if(q=="CH2_MAIN_04")return !Recorded("CH2_READ_OPERA_PLAQUE")?"Оглянь історичну табличку перед Оперою":!Ready("CH2_SELECT_LITERATURE")?"Оглянь чотири різні покажчики біля смуг":!Recorded("CH2_SELECT_LITERATURE")?"Зістав чотири теми з рядком колажу":"Прочитай і збережи лист архіваріуса";if(q=="CH2_MAIN_03")return !Recorded("CH2_TALK_CURATOR")?"Поговори з Лесею у галереї":!Recorded("CH2_INSPECT_EMPTY_FRAME")?"Оглянь порожню раму праворуч":!Ready("CH2_ALIGN_COLLAGE")?"Знайди два різні ескізи":"Поверни три шари колажу в нотатнику";if(q=="SIDE_DZYGA_001")return !Recorded("DZYGA_CHECK_FRAME")?"Оглянь закриту панель експозиції":!Recorded("DZYGA_COMPARE_SKETCHES")?"Зістав два різні ескізи":!Recorded("DZYGA_TALK_ARTIST")?"Попроси в Іллі дозволу на показ":"Відкрий дозволений шар експозиції";if(q=="SIDE_VIRMENKA_001")return "Пісочна станція у Вірменці · тепло й час";if(q=="SIDE_BOOK_001")return !Recorded("BOOK_INSPECT_3")?"Порівняй три різні видання на ринку":"Зістав дати й знайди складену книгу";if(q=="SIDE_PHOTO_001")return !Recorded("PHOTO_AGREE_PRICE")?"Узгодь із Мироном ціну газетного сувеніра":"Обери тло й зроби газетний сувенір";return "Оглянь активну справу в нотатнику";}
        }
    }
}
