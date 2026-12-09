using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class ChapterChecks
    {
        static readonly List<string> results=new();
        static void Check(bool condition,string label){if(!condition)throw new Exception("CHAPTER CHECK FAILED: "+label);results.Add("PASS "+label);}
        static SaveData Ready(){var s=new SaveData();s.chapterFlags.AddRange(new[]{"COFFEE_CASE_COMPLETE","PAGE_03","DRAGON_LOCATION"});return s;}
        public static void Run()
        {
            results.Clear();V02Checks.Run();var s=new SaveData();var q=new ChapterQuest(s);
            Check(!q.CanEnter(SceneKind.CoffeeCafe)&&!q.SubmitFountains()&&!q.SubmitYear(1775)&&!q.SubmitProjection()&&!q.SubmitPhotos()&&!q.OpenArchive(),"fresh save cannot bypass any case");
            foreach(var id in new[]{"LEVKO","ORYSIA","F_Diana","F_Neptune","F_Adonis","F_Amphitrite"})q.Inspect(id);
            s.fountainOrder.AddRange(ChapterQuest.FountainOrder.Reverse());Check(!q.SubmitFountains()&&s.fountainOrder.Count==0&&s.FountainCount==4,"wrong fountain answer resets selection, preserves evidence");
            s.fountainOrder.AddRange(ChapterQuest.FountainOrder);Check(q.SubmitFountains()&&q.Has("CLUE_COFFEE_WORD"),"M01 reward bundle");int flags=s.chapterFlags.Count;q.SubmitFountains();Check(s.chapterFlags.Count==flags,"M01 idempotence");
            s.pageFound=s.keyFound=s.caseComplete=true;ChapterQuest.ReconcileCoffee(s);Check(q.All("PAGE_02","BRASS_KEY","COFFEE_CASE_COMPLETE")&&q.CanEnter(SceneKind.Pharmacy),"M02 production reward mapping");
            q.Inspect("SIGN");q.Inspect("REGISTER");Check(!q.SubmitYear(1775),"M03 requires every exhibit");q.Inspect("MUSEUM_LABEL");Check(!q.SubmitYear(1735)&&!q.SubmitYear(1966)&&q.SubmitYear(1775),"1735 sign / 1775 trade / 1966 museum");Check(!q.Has("PAGE_03"),"correct year still requires cabinet inspection");q.Inspect("SECRET_CABINET");Check(q.Has("PAGE_03"),"cabinet grants page 3");
            for(int a=0;a<4;a++)for(int b=0;b<4;b++)for(int c=0;c<4;c++){var state=Ready();state.lampRotation=a;state.mirrorRotation=b;state.stencilRotation=c;var rules=new ChapterQuest(state);rules.Inspect("HISTORY_PANEL");bool solved=rules.SubmitProjection();Check(solved==(a==1&&b==2&&c==3),$"M04 rotation {a*90}/{b*90}/{c*90}");if(solved)Check(rules.All("PAGE_04","P4_PROJECTION_SOLVED","DRAGON_LOCATION"),"M04 atomic rewards");}
            var noHistory=Ready();noHistory.lampRotation=1;noHistory.mirrorRotation=2;noHistory.stencilRotation=3;Check(!new ChapterQuest(noHistory).SubmitProjection(),"M04 history evidence required");
            q.Inspect("HISTORY_PANEL");s.lampRotation=1;s.mirrorRotation=2;s.stencilRotation=3;q.SubmitProjection();q.Inspect("DRAGON_KEEPER");foreach(var n in ChapterQuest.PhotoOrder)q.Inspect("PHOTO_"+n);s.photoOrder.AddRange(ChapterQuest.PhotoOrder.Reverse());Check(!q.SubmitPhotos()&&q.Has("M05_PHOTO_Dragon"),"wrong photo answer preserves evidence");s.photoOrder.AddRange(ChapterQuest.PhotoOrder);Check(q.SubmitPhotos(),"M05 photo order");
            foreach(var missing in ChapterQuest.ArchiveRequirements){var state=new SaveData();state.chapterFlags.AddRange(ChapterQuest.ArchiveRequirements.Where(f=>f!=missing));Check(!new ChapterQuest(state).OpenArchive(),"archive denies without "+missing);}
            Check(q.OpenArchive(),"chapter completes through five case chain");flags=s.chapterFlags.Count;q.OpenArchive();q.Inspect("SECRET_CABINET");q.SubmitProjection();q.SubmitPhotos();Check(flags==s.chapterFlags.Count,"all rewards idempotent");
            foreach(int version in new[]{1,2})foreach(var phase in new[]{"before","during","after"})
            {string json="{\"saveVersion\":"+version+",\"scene\":\""+(phase=="during"?"CoffeeMine":"OldTown")+"\",\"pageFound\":"+(phase=="after"?"true":"false")+",\"keyFound\":"+(phase=="after"?"true":"false")+",\"caseComplete\":"+(phase=="after"?"true":"false")+"}";var state=GameState.Decode(json);Check(state.saveVersion==3&&state.legacyCoffeeAccess==(phase!="before")&&!state.chapterFlags.Contains("Q01_FOUNTAIN_SEQUENCE_SOLVED"),$"v{version} {phase} migration preserves access without fake M01");if(phase=="after")Check(new ChapterQuest(state).CanEnter(SceneKind.Pharmacy),"legacy finished coffee unlocks M03");}
            var partial=Ready();partial.fountainOrder.Add("Diana");partial.photoOrder.Add("Facade");partial.lampRotation=2;partial.scene="GasLamp";partial.spawnId="gaslamp.entry";partial.x=0;partial.z=-5;var restored=GameState.Decode(JsonUtility.ToJson(partial));Check(restored.fountainOrder.SequenceEqual(partial.fountainOrder)&&restored.photoOrder.SequenceEqual(partial.photoOrder)&&restored.lampRotation==2&&restored.scene=="GasLamp","v3 partial selections, rotation, transition persist");
            foreach(string scene in new[]{"Pharmacy","GasLamp","DragonArchive"}){var invalid=GameState.Decode("{\"saveVersion\":3,\"scene\":\""+scene+"\",\"spawnId\":\"bad\",\"x\":9999,\"z\":9999}");Check(invalid.x==0&&invalid.z==-5&&invalid.spawnId==SpawnPoints.Entry(scene),scene+" invalid spawn/position recovery");}
            var undertaking=GameState.Decode("{\"saveVersion\":2,\"scene\":\"OldTown\",\"talkedLevko\":true}");Check(undertaking.legacyCoffeeAccess&&!undertaking.chapterFlags.Contains("M01_LEVKO"),"old coffee lead preserves access without inventing new dialogue");
            ValidateJson();string qa=UnityEditor.PlayerSettings.bundleVersion.StartsWith("0.4.")?"Builds/QA/v0.4":"Builds/QA/v0.3";Directory.CreateDirectory(qa);File.WriteAllLines(qa+"/quest-save-tests.txt",results);Debug.Log("CHAPTER_CHECKS_PASS "+results.Count);
        }
        [Serializable] class Definition {public string id,successFlag;public string[] required,fountain_photo_order;public int solutionYear;public Dates factYears;}
        [Serializable] class Dates {public int sign,trade,museum;}
        [Serializable] class CoffeeDefinition{public int[] heatBand;public string[] cartOrder,rewards;public string successFlag;}
        [Serializable] class ProjectionDefinition{public Rotation solution;public string successFlag;}
        [Serializable] class Rotation{public int lamp,mirror,stencil;}
        [Serializable] class PhotoDefinition{public string[] solution;public string successFlag;}
        static void ValidateJson()
        {
            foreach(var path in Directory.GetFiles("Assets/_LvivMysteries/Data/Chapter","mission_*.json"))
            {
                var d=JsonUtility.FromJson<Definition>(File.ReadAllText(path));Check(!string.IsNullOrEmpty(d.id)&&!string.IsNullOrEmpty(d.successFlag),"JSON definition "+d.id);
                if(d.id=="Q01")Check(d.required.All(ChapterQuest.ActionIds.Contains)&&d.fountain_photo_order.SequenceEqual(ChapterQuest.FountainOrder)&&d.successFlag=="Q01_FOUNTAIN_SEQUENCE_SOLVED","Q01 JSON bindings");
                if(d.id=="Q03")Check(d.factYears.sign==1735&&d.factYears.trade==1775&&d.factYears.museum==1966&&d.solutionYear==1775&&d.successFlag=="PAGE_03","Q03 JSON facts and reward");
                if(d.id=="Q04"){var v=JsonUtility.FromJson<ProjectionDefinition>(File.ReadAllText(path));Check(v.solution.lamp==1&&v.solution.mirror==2&&v.solution.stencil==3&&v.successFlag=="PAGE_04","Q04 JSON rotations and reward");}
                if(d.id=="Q05"){var v=JsonUtility.FromJson<PhotoDefinition>(File.ReadAllText(path));Check(v.solution.SequenceEqual(ChapterQuest.PhotoOrder)&&v.successFlag=="P5_PHOTOS_SOLVED","Q05 JSON order and reward");}
                if(d.id=="Q02"){var v=JsonUtility.FromJson<CoffeeDefinition>(File.ReadAllText(path));Check(v.heatBand.SequenceEqual(new[]{60,70})&&v.cartOrder.SequenceEqual(new[]{"Harvest","Roast","Brew"})&&v.rewards.SequenceEqual(new[]{"BRASS_KEY","PAGE_02"})&&v.successFlag=="COFFEE_CASE_COMPLETE","Q02 real cafe/mine definition");}
                if(d.id=="Q05_ARCHIVE")Check(d.required.SequenceEqual(ChapterQuest.ArchiveRequirements)&&d.successFlag=="BOOK_COMPLETE","archive JSON prerequisites");
            }
        }
    }
}
