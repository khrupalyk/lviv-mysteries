using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static class ArsenalBoimChecks
    {
        const string Dir="Builds/QA/naming-scenario-061/unit-checks/ArsenalBoimChecks";
        const string Board="ARSENAL_FIT_WALLS",Match="BOIM_MATCH_SYMBOLS";
        static readonly List<string> results=new();
        static void Check(bool pass,string label){if(!pass)throw new Exception("ARSENAL/BOIM CHECK: "+label);results.Add("PASS "+label);}
        static IEnumerable<int[]> Orders(int[] values)
        {
            if(values.Length==0){yield return Array.Empty<int>();yield break;}
            foreach(int value in values)foreach(var rest in Orders(values.Where(i=>i!=value).ToArray()))yield return new[]{value}.Concat(rest).ToArray();
        }
        static void ArsenalEvidence(ChapterTwoQuestService q){q.TalkArsenalGuide();q.InspectArsenalModel();for(int i=0;i<5;i++)q.InspectArsenalPiece(i);}
        static void BoimEvidence(ChapterTwoQuestService q){q.ReadBoimContext();for(int i=0;i<3;i++)q.InspectBoimFeature(i);}
        static void Orient(ChapterTwoQuestService q,int piece,int angle){for(int i=0;i<angle/90;i++)q.RotateWallPiece(piece,1);}
        static void Fit(ChapterTwoQuestService q){ArsenalEvidence(q);for(int i=0;i<5;i++){var p=ArsenalBoimEvidence.Data.pieces[i];q.PlaceWallPiece(i,p.x,p.z);Orient(q,i,p.rotation);}}
        static void Boim(ChapterTwoQuestService q){BoimEvidence(q);for(int i=0;i<3;i++)q.SetSlot(Match,i,ArsenalBoimEvidence.Data.notebookOrder[i]);}
        public static void RunAll(){ScientistsPotockiChecks.RunAll();Run();}
        public static void Run()
        {
            Directory.CreateDirectory(Dir);results.Clear();ChapterTwoQuestCatalog.Validate();var s=new SaveData();var q=new ChapterTwoQuestService(s);
            Check(q.Available("ARSENAL_WALLS")&&q.Available("BOIM_SYMBOLS")&&!q.Has("CH1_COMPLETE"),"both optional cases available before main story without fabricating completion");
            Check(ChapterTwoQuestCatalog.ExpandedContract.quests.Take(4).Select(d=>d.id).SequenceEqual(new[]{"SCIENTISTS_WITNESS","POTOCKI_PROVENANCE","ARSENAL_WALLS","BOIM_SYMBOLS"})&&ChapterTwoQuestCatalog.Contract.quests.Length==ChapterTwoQuestCatalog.Rules.quests.Length&&ChapterTwoContractChecks.OriginalBindingsPreserved(),"append-compatible firstfour expanded bindings with original17/62 bindings preserved");
            Check(q.Observe(Board)==ChapterTwoResult.Invalid&&q.Submit(Board)==ChapterTwoResult.Invalid&&q.SubmitWallPlan()==ChapterTwoResult.Locked&&!q.PlaceWallPiece(0,6,1)&&!q.RotateWallPiece(0,1),"bare completion and unearned manipulation cannot bypass five-piece evaluation");
            Check(q.Observe(Match)==ChapterTwoResult.Invalid&&q.Submit(Match)==ChapterTwoResult.Locked&&!q.SetSlot(Match,0,"feature.lantern"),"Boim notebook cannot bypass physical evidence/context");
            for(int i=0;i<10;i++){q.InspectArsenalPiece(0);q.InspectBoimFeature(0);}q.InspectArsenalPiece(-1);q.InspectArsenalPiece(5);q.InspectBoimFeature(-1);q.InspectBoimFeature(3);
            Check(q.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==1&&q.DistinctTargets("BOIM_INSPECT_3_FEATURES")==1&&!q.Ready(Board)&&!q.Ready(Match),"repeating or invalid targets cannot replace distinct physical clues");
            foreach(var order in Orders(new[]{0,1,2,3,4})){s=new SaveData();q=new(s);q.TalkArsenalGuide();q.InspectArsenalModel();foreach(int i in order)q.InspectArsenalPiece(i);Check(q.Ready(Board)&&q.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==5&&!q.Has("ARSENAL_WALL_PLAN"),"all120five-card orders "+string.Join("",order));}
            foreach(int missing in Enumerable.Range(0,7)){s=new SaveData();q=new(s);if(missing!=0)q.TalkArsenalGuide();if(missing!=1)q.InspectArsenalModel();for(int i=0;i<5;i++)if(missing!=i+2)q.InspectArsenalPiece(i);Check(!q.Ready(Board)&&q.SubmitWallPlan()==ChapterTwoResult.Locked&&!q.PlaceWallPiece(0,6,1),"each missing guide/model/piece blocks board "+missing);}
            for(int piece=0;piece<5;piece++)for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)
            {
                s=new SaveData();q=new(s);ArsenalEvidence(q);var target=ArsenalBoimEvidence.Data.pieces[piece];Check(q.PlaceWallPiece(piece,target.x+dx,target.z+dz)&&q.WallPose(piece).x==target.x&&q.WallPose(piece).z==target.z,"inclusive one-cell snap all45piece/offset cases "+piece+"/"+dx+"/"+dz);
            }
            for(int piece=0;piece<5;piece++)foreach(float side in new[]{-1.001f,1.001f})
            {
                s=new SaveData();q=new(s);ArsenalEvidence(q);var target=ArsenalBoimEvidence.Data.pieces[piece];q.PlaceWallPiece(piece,target.x+side,target.z);Check(q.WallPose(piece).x!=target.x&&!q.Has("ARSENAL_WALL_PLAN"),"beyond one-cell tolerance not magnetically accepted "+piece+"/"+side);
            }
            for(int combination=0;combination<1024;combination++)
            {
                s=new SaveData();q=new(s);ArsenalEvidence(q);int bits=combination;bool correct=true;for(int i=0;i<5;i++){var target=ArsenalBoimEvidence.Data.pieces[i];int angle=bits%4*90;bits/=4;q.PlaceWallPiece(i,target.x,target.z);Orient(q,i,angle);correct&=angle==target.rotation;}
                Check((q.SubmitWallPlan()==ChapterTwoResult.Completed)==correct&&q.Has("ARSENAL_WALL_PLAN")==correct,"all1024five-piece rotation combinations "+combination);
            }
            s=new SaveData();q=new(s);ArsenalEvidence(q);foreach(float value in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,-.01f,12.01f})Check(!q.PlaceWallPiece(0,value,1),"invalid/nonfinite/outside grid coordinate rejected "+value);
            Check(!q.PlaceWallPiece(0,6,-.01f)&&!q.PlaceWallPiece(0,6,8.01f)&&!q.PlaceWallPiece(-1,6,1)&&!q.PlaceWallPiece(5,6,1)&&!q.RotateWallPiece(0,2)&&!q.NudgeWallPiece(0,1,1)&&!q.SetSlot(Board,0,"6"),"outside Y,invalid index/rotation/diagonal and generic slot bypass rejected");
            q.NudgeWallPiece(0,0,-1);q.NudgeWallPiece(0,0,-1);q.NudgeWallPiece(0,0,-1);Check(q.WallPose(0).x==6&&q.WallPose(0).z==1,"large D-pad can place unplaced fragment precisely");q.RotateWallPiece(2,-1);Check(q.WallPose(2).rotation==270&&!q.WallPose(2).placed,"rotate unplaced piece left wraps270without fabricating placement");
            q.PlaceWallPiece(1,10,4);q.RotateWallPiece(1,1);var partial=GameState.Decode(JsonUtility.ToJson(s));q=new(partial);Check(q.WallPose(0).placed&&q.WallPose(1).placed&&q.WallPose(1).rotation==90&&!q.WallPose(2).placed&&q.WallPose(2).rotation==270,"sparse placements and unplaced rotations survive v3nested-v1roundtrip");
            Check(q.SubmitWallPlan()==ChapterTwoResult.Wrong&&q.ResetWallPlan()&&q.DistinctTargets("ARSENAL_COLLECT_5_PIECES")==5&&q.Ready(Board),"incomplete/wrong/reset retains all5clues,guide and model");
            var malformed=new SaveData();var bad=new ChapterTwoQuestService(malformed);ArsenalEvidence(bad);bad.Puzzle(Board).values=new List<string>{"90","90","17"};var clean=new ChapterTwoQuestService(GameState.Decode(JsonUtility.ToJson(malformed)));Check(!clean.WallPose(0).placed&&clean.WallPose(0).rotation==0&&!clean.Has("ARSENAL_WALL_PLAN"),"malformed coordinate and non-quarter save values recover without reward");clean.Puzzle(Board).values=new List<string>{"6","1"};Check(clean.PlaceWallPiece(0,6,1)&&clean.Puzzle(Board).values[2]=="0","missing saved angle repaired by valid placement");
            foreach(var order in Orders(new[]{0,1,2}))foreach(var answers in Orders(new[]{0,1,2}))
            {
                s=new SaveData();q=new(s);q.ReadBoimContext();foreach(int i in order)q.InspectBoimFeature(i);for(int i=0;i<3;i++)q.SetSlot(Match,i,ArsenalBoimEvidence.Data.features[answers[i]].id);bool correct=answers.SequenceEqual(new[]{2,0,1});Check((q.Submit(Match)==ChapterTwoResult.Completed)==correct&&q.DistinctTargets("BOIM_INSPECT_3_FEATURES")==3,"all36feature-order/matching combinations "+string.Join("",order)+"/"+string.Join("",answers));
            }
            foreach(int missing in Enumerable.Range(0,4)){s=new SaveData();q=new(s);if(missing!=0)q.ReadBoimContext();for(int i=0;i<3;i++)if(missing!=i+1)q.InspectBoimFeature(i);Check(!q.Ready(Match)&&q.Submit(Match)==ChapterTwoResult.Locked,"each missing context/feature blocks architectural match "+missing);}
            s=new SaveData();q=new(s);BoimEvidence(q);q.SetSlot(Match,0,"feature.columns");Check(!q.SetSlot(Match,1,"feature.columns")&&!q.SetSlot(Match,3,"feature.foliage")&&!q.SetSlot(Match,1,"unknown"),"duplicate features,extra slots and unknown matching options rejected");q.SetSlot(Match,2,"feature.lantern");Check(q.Submit(Match)==ChapterTwoResult.Wrong&&q.Reset(Match)&&q.DistinctTargets("BOIM_INSPECT_3_FEATURES")==3,"wrong/reset keeps three features/context");q.SetSlot(Match,1,"feature.foliage");for(int i=0;i<7;i++){q.Hint("ARSENAL_WALLS");q.Hint("BOIM_SYMBOLS");}var restored=GameState.Decode(JsonUtility.ToJson(s));q=new(restored);Check(q.Puzzle(Match).values.SequenceEqual(new[]{"","feature.foliage",""})&&q.Progress("ARSENAL_WALLS").hints==3&&q.Progress("BOIM_SYMBOLS").hints==3,"sparse matching choices and three hint tiers retained");
            var snapshots=new List<string>();s=new SaveData();q=new(s,()=>snapshots.Add(JsonUtility.ToJson(s)));Fit(q);int count=snapshots.Count;q.SubmitWallPlan();var atomic=new ChapterTwoQuestService(GameState.Decode(snapshots.Last()));Check(snapshots.Count==count+1&&atomic.Recorded(Board)&&atomic.Has("ARSENAL_WALL_PLAN"),"wall-plan completion/reward exactly one saved bundle");count=snapshots.Count;q.SubmitWallPlan();Check(!q.ResetWallPlan()&&!q.RotateWallPiece(0,1)&&!q.PlaceWallPiece(0,0,0)&&snapshots.Count==count,"completed board inspection readonly/no duplicate reward");Boim(q);count=snapshots.Count;q.Submit(Match);atomic=new(GameState.Decode(snapshots.Last()));Check(snapshots.Count==count+1&&atomic.Recorded(Match)&&atomic.Has("BOIM_ARCHITECTURE_ENTRY"),"architectural match/reward exactly one saved bundle");count=snapshots.Count;q.Submit(Match);Check(!q.Reset(Match)&&snapshots.Count==count,"completed architectural match readonly/idempotent");
            foreach(var order in Orders(new[]{0,1})){s=new SaveData();q=new(s);foreach(int i in order){if(i==0){Fit(q);q.SubmitWallPlan();}else{Boim(q);q.Submit(Match);}}Check(q.Done("ARSENAL_WALLS")&&q.Done("BOIM_SYMBOLS")&&s.chapterTwo.rewards.Count==2&&!q.Has("CH1_COMPLETE"),"both optional case completion orders before main story "+string.Join("",order));}
            var prior=GameState.Decode(File.ReadAllText("Builds/QA/mission-scientists-potocki-09/scientists-potocki-emulator/final-save.json"));var old=prior.chapterTwo.quests.Select(p=>JsonUtility.ToJson(p)).ToArray();var flags=prior.chapterFlags.ToArray();var choc=prior.chocolateFlags.ToArray();q=new(prior);Fit(q);q.SubmitWallPlan();Boim(q);q.Submit(Match);Check(prior.chapterTwo.quests.Count(p=>p.completed)==21&&prior.chapterTwo.rewards.Count==25&&old.All(p=>prior.chapterTwo.quests.Any(v=>JsonUtility.ToJson(v)==p))&&prior.chapterFlags.SequenceEqual(flags)&&prior.chocolateFlags.SequenceEqual(choc),"legitimate19case fixture keeps every old quest,Coffee and Chocolate after new cases");
            string previousDir=GameState.TestDirectory;var previous=GameState.Current;string dir=Path.GetFullPath(Dir+"/arsenal-boim-save-recovery");Directory.CreateDirectory(dir);foreach(var f in Directory.GetFiles(dir))File.Delete(f);try{GameState.TestDirectory=dir;GameState.Current=restored;GameState.Save();GameState.Save();File.WriteAllText(GameState.PathName,"damaged");GameState.Current=null;Check(GameState.Load()&&new ChapterTwoQuestService(GameState.Current).Puzzle(Match).values[1]=="feature.foliage","actual damaged-primary backup restores sparse architectural match");}finally{GameState.TestDirectory=previousDir;GameState.Current=previous;}
            Check(File.ReadAllBytes("Reference/ArtWorking/ArsenalBoimMissions/atlas-v1.png").SequenceEqual(File.ReadAllBytes("Assets/_LvivMysteries/Resources/ChapterTwoMissions/arsenal-boim-atlas-v1.png")),"original nine-tile atlas byte identical to runtime");File.WriteAllLines(Dir+"/arsenal-boim-quest-tests.txt",results);Debug.Log("ARSENAL_BOIM_CHECKS_PASS "+results.Count);
        }
    }
}
