using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static class CastleFolkChecks
    {
        const string Dir="Builds/QA/naming-scenario-061/unit-checks/CastleFolkChecks",Align="CASTLE_ALIGN_PANORAMA",Match="FOLK_MATCH_LETTER";
        static readonly List<string> results=new();
        static void Check(bool pass,string label){if(!pass)throw new Exception("CASTLE/FOLK CHECK: "+label);results.Add("PASS "+label);}
        static IEnumerable<int[]> Orders(int[] values){if(values.Length==0){yield return Array.Empty<int>();yield break;}foreach(int n in values)foreach(var rest in Orders(values.Where(v=>v!=n).ToArray()))yield return new[]{n}.Concat(rest).ToArray();}
        static void Hill(ChapterTwoQuestService q){for(int i=0;i<3;i++)q.InspectCastleEvidence(i);}
        static void Folk(ChapterTwoQuestService q){q.TalkFolkKeeper();for(int i=0;i<5;i++)q.InspectFolkScrap(i);}
        static void Complete(ChapterTwoQuestService q,int which)
        {
            if(which==0){Hill(q);q.SetCastleAlignment(3);q.Submit(Align);}else{Folk(q);for(int i=0;i<5;i++)q.SetSlot(Match,i,CastleFolkEvidence.LetterAt(i).regionId);q.Submit(Match);}
        }
        public static void RunAll(){ArsenalBoimChecks.RunAll();Run();}
        public static void Run()
        {
            Directory.CreateDirectory(Dir);results.Clear();ChapterTwoQuestCatalog.Validate();var s=new SaveData();var q=new ChapterTwoQuestService(s);
            Check(ChapterTwoQuestCatalog.Contract.quests.Length>=23&&ChapterTwoQuestCatalog.ExpandedContract.quests.Take(6).Select(d=>d.id).SequenceEqual(new[]{"SCIENTISTS_WITNESS","POTOCKI_PROVENANCE","ARSENAL_WALLS","BOIM_SYMBOLS","CASTLE_PANORAMA","FOLK_LETTER"})&&ChapterTwoQuestCatalog.Rules.quests.Length==ChapterTwoQuestCatalog.Contract.quests.Length,"23production bindings,six additional definitions,unchanged original17source quests");
            Check(ChapterTwoContractChecks.OriginalBindingsPreserved(),"all original17/62 contract bindings unchanged");
            Check(q.Available("CASTLE_PANORAMA")&&q.Available("FOLK_LETTER")&&!q.Has("CH1_COMPLETE"),"both optional cases available before main story without granting it");
            foreach(string action in new[]{Align,Match})Check(q.Observe(action)==ChapterTwoResult.Invalid&&q.Submit(action)==ChapterTwoResult.Locked&&!q.SetSlot(action,0,ChapterTwoQuestCatalog.Action(action).solution[0]),"bare action/early choice cannot bypass physical evidence "+action);
            Check(!q.SetCastleAlignment(3)&&!q.NudgeCastleAlignment(1),"unearned panorama manipulation rejected");
            for(int i=0;i<10;i++){q.InspectCastleEvidence(0);q.InspectFolkScrap(0);}q.InspectCastleEvidence(-1);q.InspectCastleEvidence(3);q.InspectFolkScrap(-1);q.InspectFolkScrap(5);
            Check(q.Progress("CASTLE_PANORAMA").actions.Count==1&&q.DistinctTargets("FOLK_COLLECT_5_SCRAPS")==1&&!q.Ready(Match)&&!q.Ready(Align),"repeats/invalid indices cannot substitute distinct hill and house evidence");
            foreach(var order in Orders(new[]{0,1,2}))for(int at=-6;at<=6;at++)
            {
                s=new SaveData();q=new(s);foreach(int i in order)q.InspectCastleEvidence(i);q.SetCastleAlignment(at);bool aligned=CastleFolkEvidence.Data.anchors.All(a=>Mathf.Abs((a.x+(at-CastleFolkEvidence.Data.solution)*CastleFolkEvidence.Data.step)-a.x)<.0001f);
                Check((q.Submit(Align)==ChapterTwoResult.Completed)==aligned&&q.Has("CASTLE_PANORAMA_POSTCARD")==aligned,"all78observation-order/visual offset combinations "+string.Join("",order)+"/"+at);
            }
            for(int missing=0;missing<3;missing++){s=new SaveData();q=new(s);for(int i=0;i<3;i++)if(i!=missing)q.InspectCastleEvidence(i);Check(!q.Ready(Align)&&!q.SetCastleAlignment(3)&&q.Submit(Align)==ChapterTwoResult.Locked,"each missing hill observation blocks answer "+missing);}
            foreach(var order in Orders(new[]{0,1,2,3,4})){s=new SaveData();q=new(s);q.TalkFolkKeeper();foreach(int i in order)q.InspectFolkScrap(i);Check(q.Ready(Match)&&q.DistinctTargets("FOLK_COLLECT_5_SCRAPS")==5&&!q.Has("FOLK_LETTER_ENTRY"),"all120distinct scrap collection orders "+string.Join("",order));}
            foreach(var answers in Orders(new[]{0,1,2,3,4}))
            {
                s=new SaveData();q=new(s);Folk(q);for(int i=0;i<5;i++)q.SetSlot(Match,i,CastleFolkEvidence.Data.scraps[answers[i]].regionId);bool matching=answers.Select(i=>CastleFolkEvidence.Data.scraps[i].id).SequenceEqual(CastleFolkEvidence.Data.letterOrder);
                Check((q.Submit(Match)==ChapterTwoResult.Completed)==matching&&q.Has("FOLK_LETTER_ENTRY")==matching,"all120letter-region matches validated against authored scraps "+string.Join("",answers));
            }
            for(int missing=0;missing<6;missing++){s=new SaveData();q=new(s);if(missing!=0)q.TalkFolkKeeper();for(int i=0;i<5;i++)if(missing!=i+1)q.InspectFolkScrap(i);Check(!q.Ready(Match)&&!q.SetSlot(Match,0,"region.lemko")&&q.Submit(Match)==ChapterTwoResult.Locked,"each missing keeper/scrap blocks reconstruction "+missing);}
            s=new SaveData();q=new(s);Hill(q);Folk(q);foreach(float at in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,-6.01f,6.01f})Check(!q.SetCastleAlignment(at),"nonfinite/out-of-range alignment rejected "+at);
            Check(!q.NudgeCastleAlignment(2)&&!q.NudgeCastleAlignment(0)&&!q.SetSlot(Align,1,"3")&&!q.SetSlot(Align,0,"90"),"invalid step/extra offset slot/nonrange string rejected");q.SetCastleAlignment(-6);Check(!q.NudgeCastleAlignment(-1)&&q.CastleAlignment==-6,"left boundary stable");q.SetCastleAlignment(6);Check(!q.NudgeCastleAlignment(1)&&q.CastleAlignment==6,"right boundary stable");
            q.SetCastleAlignment(2);Check(q.Submit(Align)==ChapterTwoResult.Wrong&&!q.Has("CASTLE_PANORAMA_POSTCARD"),"visually adjacent offset cannot reward");q.SetSlot(Match,0,"region.boyko");Check(!q.SetSlot(Match,1,"region.boyko")&&!q.SetSlot(Match,5,"region.hutsul")&&!q.SetSlot(Match,1,"unknown"),"duplicate region,extra letter slot and unknown option rejected");q.SetSlot(Match,3,"region.polissia");Check(q.Submit(Match)==ChapterTwoResult.Wrong&&!q.Has("FOLK_LETTER_ENTRY"),"partial/wrong matching preserves five scraps without reward");
            for(int i=0;i<8;i++){q.Hint("CASTLE_PANORAMA");q.Hint("FOLK_LETTER");}var restored=GameState.Decode(JsonUtility.ToJson(s));q=new(restored);Check(restored.saveVersion==3&&restored.chapterTwo.version==1&&q.CastleAlignment==2&&q.Puzzle(Match).values.SequenceEqual(new[]{"region.boyko","","","region.polissia",""})&&q.Progress("CASTLE_PANORAMA").hints==3&&q.Progress("FOLK_LETTER").hints==3,"v3/nested-v1sparse letter choices,alignment and capped hints roundtrip");
            var partialBackup=GameState.Decode(JsonUtility.ToJson(restored));
            Check(q.Reset(Align)&&q.Reset(Match)&&q.CastleAlignment==0&&q.Ready(Align)&&q.Ready(Match)&&q.DistinctTargets("FOLK_COLLECT_5_SCRAPS")==5,"resets clear only puzzle choices,retain physical evidence/keeper");
            var malformed=new SaveData();q=new(malformed);Hill(q);Folk(q);q.Puzzle(Align).values=new List<string>{"NaN","3"};q.Puzzle(Match).values=new List<string>{"region.boyko","bad"};q=new(GameState.Decode(JsonUtility.ToJson(malformed)));Check(q.CastleAlignment==0&&q.Puzzle(Align).values.Count==1&&q.Puzzle(Match).values[1]==""&&!q.Has("FOLK_LETTER_ENTRY"),"malformed/extra/missing choices normalize without fabricated rewards");
            var snapshots=new List<string>();s=new SaveData();q=new(s,()=>snapshots.Add(JsonUtility.ToJson(s)));Hill(q);q.SetCastleAlignment(3);int count=snapshots.Count;q.Submit(Align);var atomic=new ChapterTwoQuestService(GameState.Decode(snapshots.Last()));Check(snapshots.Count==count+1&&atomic.Recorded(Align)&&atomic.Has("CASTLE_PANORAMA_POSTCARD"),"panorama completion/reward one saved bundle");count=snapshots.Count;q.Submit(Align);Check(!q.SetCastleAlignment(0)&&!q.Reset(Align)&&snapshots.Count==count,"completed panorama readonly/idempotent");Folk(q);for(int i=0;i<5;i++)q.SetSlot(Match,i,CastleFolkEvidence.LetterAt(i).regionId);count=snapshots.Count;q.Submit(Match);atomic=new(GameState.Decode(snapshots.Last()));Check(snapshots.Count==count+1&&atomic.Recorded(Match)&&atomic.Has("FOLK_LETTER_ENTRY"),"five-scrap reconstruction/reward one saved bundle");count=snapshots.Count;q.Submit(Match);Check(!q.Reset(Match)&&snapshots.Count==count,"completed letter readonly/idempotent");
            foreach(var order in Orders(new[]{0,1})){s=new SaveData();q=new(s);foreach(int i in order)Complete(q,i);Check(q.Done("CASTLE_PANORAMA")&&q.Done("FOLK_LETTER")&&s.chapterTwo.rewards.Count==2&&!q.Has("CH1_COMPLETE"),"both optional completion orders before main story "+string.Join("",order));}
            var prior=GameState.Decode(File.ReadAllText("Builds/QA/mission-arsenal-boim-10/arsenal-boim-emulator/final-save.json"));var old=prior.chapterTwo.quests.Select(p=>JsonUtility.ToJson(p)).ToArray();var flags=prior.chapterFlags.ToArray();var choc=prior.chocolateFlags.ToArray();q=new(prior);Complete(q,0);Complete(q,1);Check(prior.chapterTwo.quests.Count(p=>p.completed)==23&&prior.chapterTwo.rewards.Count==27&&old.All(p=>prior.chapterTwo.quests.Any(v=>JsonUtility.ToJson(v)==p))&&prior.chapterFlags.SequenceEqual(flags)&&prior.chocolateFlags.SequenceEqual(choc),"legitimate21case fixture retains every old quest,Coffee and Chocolate after new cases");
            string previousDir=GameState.TestDirectory;var previous=GameState.Current;string dir=Path.GetFullPath(Dir+"/castle-folk-save-recovery");Directory.CreateDirectory(dir);foreach(var file in Directory.GetFiles(dir))File.Delete(file);try{GameState.TestDirectory=dir;GameState.Current=partialBackup;GameState.Save();GameState.Save();File.WriteAllText(GameState.PathName,"damaged");GameState.Current=null;Check(GameState.Load()&&new ChapterTwoQuestService(GameState.Current).CastleAlignment==2&&new ChapterTwoQuestService(GameState.Current).Puzzle(Match).values[3]=="region.polissia","actual damaged-primary backup restores alignment and sparse matching");}finally{GameState.TestDirectory=previousDir;GameState.Current=previous;}
            Check(File.ReadAllBytes("Reference/ArtWorking/CastleFolkMissions/atlas-v1.png").SequenceEqual(File.ReadAllBytes("Assets/_LvivMysteries/Resources/ChapterTwoMissions/castle-folk-atlas-v1.png")),"original6tile atlas byte-identical to runtime");File.WriteAllLines(Dir+"/castle-folk-quest-tests.txt",results);Debug.Log("CASTLE_FOLK_CHECKS_PASS "+results.Count);
        }
    }
}
