using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static class ScientistsPotockiChecks
    {
        const string Dir="Builds/QA/naming-scenario-061/unit-checks/ScientistsPotockiChecks";
        static readonly List<string> results=new();
        static void Check(bool pass,string label){if(!pass)throw new Exception("SCIENTISTS/POTOCKI CHECK: "+label);results.Add("PASS "+label);}
        static IEnumerable<int[]> Orders(int[] values)
        {
            if(values.Length==0){yield return Array.Empty<int>();yield break;}
            foreach(int value in values)foreach(var rest in Orders(values.Where(i=>i!=value).ToArray()))yield return new[]{value}.Concat(rest).ToArray();
        }
        static void Witnesses(ChapterTwoQuestService q){for(int i=0;i<3;i++)q.InspectScientistsWitness(i);q.InspectScientistsMirror();}
        static void Catalogs(ChapterTwoQuestService q){q.TalkPotockiCurator();q.InspectPotockiPainting();for(int i=0;i<3;i++)q.InspectPotockiCatalog(i);}
        static void Complete(ChapterTwoQuestService q,int which)
        {
            string action=which==0?"SCIENTISTS_ALIGN_PERSPECTIVE":"POTOCKI_MATCH_ARTIST";
            if(which==0)Witnesses(q);else Catalogs(q);q.SetSlot(action,0,ChapterTwoQuestCatalog.Action(action).solution[0]);q.Submit(action);
        }
        public static void RunAll(){MytnaForumChecks.RunAll();Run();}
        public static void Run()
        {
            Directory.CreateDirectory(Dir);results.Clear();ChapterTwoQuestCatalog.Validate();
            Check(ChapterTwoQuestCatalog.SuppliedContract.quests.Length==17&&ChapterTwoQuestCatalog.SuppliedContract.quests.Sum(q=>q.actions.Length)==62&&ChapterTwoContractChecks.OriginalBindingsPreserved(),"supplied17quest/62action source contract bindings remain unchanged");
            Check(ChapterTwoQuestCatalog.ExpandedContract.quests.Take(2).Select(q=>q.id).SequenceEqual(new[]{"SCIENTISTS_WITNESS","POTOCKI_PROVENANCE"})&&ChapterTwoQuestCatalog.Contract.quests.Length==17+ChapterTwoQuestCatalog.ExpandedContract.quests.Length&&new[]{"SCIENTISTS_WITNESS","POTOCKI_PROVENANCE"}.All(id=>ChapterTwoQuestCatalog.Rule(id)!=null),"separate additional contract merges two supplied expanded quest identities");
            Check(ScientistsPotockiEvidence.Data.witnesses.All(w=>!string.IsNullOrEmpty(w.text))&&ScientistsPotockiEvidence.Data.catalogs.Count(c=>c.subject=="roofs")==2,"three testimonies and two intentionally similar roof catalogs authored");
            var s=new SaveData();var q=new ChapterTwoQuestService(s);
            Check(q.Available("SCIENTISTS_WITNESS")&&q.Available("POTOCKI_PROVENANCE")&&!q.Has("CH1_COMPLETE"),"optional expanded cases available before main story without granting it");
            foreach(string action in new[]{"SCIENTISTS_ALIGN_PERSPECTIVE","POTOCKI_MATCH_ARTIST"})Check(q.Observe(action)==ChapterTwoResult.Invalid&&q.Submit(action)==ChapterTwoResult.Locked&&!q.SetSlot(action,0,ChapterTwoQuestCatalog.Action(action).solution[0]),"bare completion/early answer cannot bypass acquired evidence "+action);
            for(int i=0;i<10;i++){q.InspectScientistsWitness(0);q.InspectPotockiCatalog(0);}q.InspectScientistsWitness(-1);q.InspectScientistsWitness(3);q.InspectPotockiCatalog(-1);q.InspectPotockiCatalog(3);
            Check(q.DistinctTargets("SCIENTISTS_TALK_3")==1&&q.DistinctTargets("POTOCKI_INSPECT_CATALOGS")==1&&!q.Ready("SCIENTISTS_ALIGN_PERSPECTIVE")&&!q.Ready("POTOCKI_MATCH_ARTIST"),"repeats/invalid indices do not replace distinct evidence");
            foreach(var order in Orders(new[]{0,1,2}))foreach(string angle in new[]{"0","90","180","270"})
            {
                s=new SaveData();q=new(s);q.InspectScientistsMirror();foreach(int i in order)q.InspectScientistsWitness(i);q.SetSlot("SCIENTISTS_ALIGN_PERSPECTIVE",0,angle);
                bool derived=ScientistsPotockiEvidence.Data.witnesses.All(w=>ScientistsPotockiEvidence.WitnessMatches(w,int.Parse(angle)));
                Check((q.Submit("SCIENTISTS_ALIGN_PERSPECTIVE")==ChapterTwoResult.Completed)==derived&&q.Has("SCIENTISTS_REFLECTION_CLUE")==derived&&q.DistinctTargets("SCIENTISTS_TALK_3")==3,"all24witness-order/view combinations "+string.Join("",order)+"/"+angle);
            }
            foreach(int missing in new[]{0,1,2,3})
            {
                s=new SaveData();q=new(s);for(int i=0;i<3;i++)if(i!=missing)q.InspectScientistsWitness(i);if(missing!=3)q.InspectScientistsMirror();
                Check(!q.Ready("SCIENTISTS_ALIGN_PERSPECTIVE")&&q.Submit("SCIENTISTS_ALIGN_PERSPECTIVE")==ChapterTwoResult.Locked&&!q.Has("SCIENTISTS_REFLECTION_CLUE"),"each missing testimony/mirror blocks completion "+missing);
            }
            foreach(var order in Orders(new[]{0,1,2}))foreach(var artist in ScientistsPotockiEvidence.Data.catalogs)
            {
                s=new SaveData();q=new(s);q.TalkPotockiCurator();q.InspectPotockiPainting();foreach(int i in order)q.InspectPotockiCatalog(i);q.SetSlot("POTOCKI_MATCH_ARTIST",0,artist.artist);
                bool derived=artist.number==ScientistsPotockiEvidence.Data.paintingNumber&&artist.subject==ScientistsPotockiEvidence.Data.paintingSubject&&artist.brush==ScientistsPotockiEvidence.Data.paintingBrush;
                Check((q.Submit("POTOCKI_MATCH_ARTIST")==ChapterTwoResult.Completed)==derived&&q.Has("POTOCKI_PROVENANCE_ENTRY")==derived,"all18catalog-order/artist combinations "+string.Join("",order)+"/"+artist.artist);
            }
            foreach(int missing in new[]{0,1,2,3,4})
            {
                s=new SaveData();q=new(s);if(missing!=0)q.TalkPotockiCurator();if(missing!=1)q.InspectPotockiPainting();for(int i=0;i<3;i++)if(missing!=i+2)q.InspectPotockiCatalog(i);
                Check(!q.Ready("POTOCKI_MATCH_ARTIST")&&q.Submit("POTOCKI_MATCH_ARTIST")==ChapterTwoResult.Locked&&!q.Has("POTOCKI_PROVENANCE_ENTRY"),"each missing curator/painting/catalog blocks provenance "+missing);
            }
            s=new SaveData();q=new(s);Witnesses(q);Catalogs(q);
            Check(!q.RotatePuzzle("SCIENTISTS_ALIGN_PERSPECTIVE",0,2)&&!q.SetSlot("SCIENTISTS_ALIGN_PERSPECTIVE",1,"90")&&!q.SetSlot("POTOCKI_MATCH_ARTIST",0,"unknown"),"invalid rotations,extra slots and unknown artists rejected");
            q.RotatePuzzle("SCIENTISTS_ALIGN_PERSPECTIVE",0,-1);Check(q.Puzzle("SCIENTISTS_ALIGN_PERSPECTIVE").values[0]=="270","left rotation wraps from zero to270");
            q.SetSlot("SCIENTISTS_ALIGN_PERSPECTIVE",0,"180");q.SetSlot("POTOCKI_MATCH_ARTIST",0,"artist.marta");
            Check(q.Submit("SCIENTISTS_ALIGN_PERSPECTIVE")==ChapterTwoResult.Wrong&&q.Submit("POTOCKI_MATCH_ARTIST")==ChapterTwoResult.Wrong&&q.DistinctTargets("SCIENTISTS_TALK_3")==3&&q.DistinctTargets("POTOCKI_INSPECT_CATALOGS")==3,"wrong perspective/provenance preserves all acquired evidence");
            for(int i=0;i<8;i++){q.Hint("SCIENTISTS_WITNESS");q.Hint("POTOCKI_PROVENANCE");}
            s.scene="ScientistsHall";s.spawnId="ch2.entry";var restored=GameState.Decode(JsonUtility.ToJson(s));q=new(restored);
            Check(restored.saveVersion==3&&restored.chapterTwo.version==1&&q.Puzzle("SCIENTISTS_ALIGN_PERSPECTIVE").values.SequenceEqual(new[]{"180"})&&q.Puzzle("POTOCKI_MATCH_ARTIST").values.SequenceEqual(new[]{"artist.marta"})&&q.Progress("SCIENTISTS_WITNESS").hints==3&&q.Progress("POTOCKI_PROVENANCE").hints==3,"v3nested-v1partial answers/evidence/hints roundtrip across scene data");
            Check(q.Reset("SCIENTISTS_ALIGN_PERSPECTIVE")&&q.Reset("POTOCKI_MATCH_ARTIST")&&q.Ready("SCIENTISTS_ALIGN_PERSPECTIVE")&&q.Ready("POTOCKI_MATCH_ARTIST"),"resets clear only selections while evidence remains ready");
            var snapshots=new List<string>();s=new SaveData();q=new(s,()=>snapshots.Add(JsonUtility.ToJson(s)));Witnesses(q);Catalogs(q);
            foreach(string action in new[]{"SCIENTISTS_ALIGN_PERSPECTIVE","POTOCKI_MATCH_ARTIST"})
            {
                q.SetSlot(action,0,ChapterTwoQuestCatalog.Action(action).solution[0]);int before=snapshots.Count;q.Submit(action);var atomic=new ChapterTwoQuestService(GameState.Decode(snapshots.Last()));string reward=action.StartsWith("SCIENTISTS")?"SCIENTISTS_REFLECTION_CLUE":"POTOCKI_PROVENANCE_ENTRY";
                Check(snapshots.Count==before+1&&atomic.Recorded(action)&&atomic.Has(reward),"final action/reward bundle is one actual persisted snapshot "+action);before=snapshots.Count;q.Submit(action);Check(!q.Reset(action)&&snapshots.Count==before,"completed inspection cannot mutate or duplicate reward "+action);
            }
            foreach(var order in Orders(new[]{0,1})){s=new SaveData();q=new(s);foreach(int i in order)Complete(q,i);Check(s.chapterTwo.rewards.Count==2&&q.Done("SCIENTISTS_WITNESS")&&q.Done("POTOCKI_PROVENANCE")&&!q.Has("CH1_COMPLETE"),"both optional completion orders before main story "+string.Join("",order));}
            var prior=GameState.Decode(File.ReadAllText("Builds/QA/mission-mytna-forum-08/mytna-chocolate-forum-emulator/final-save.json"));var old=prior.chapterTwo.quests.Select(p=>JsonUtility.ToJson(p)).ToArray();var coffee=prior.chapterFlags.ToArray();var chocolate=prior.chocolateFlags.ToArray();q=new(prior);Complete(q,0);Complete(q,1);
            Check(prior.chapterTwo.quests.Count(p=>p.completed)==19&&prior.chapterTwo.rewards.Count==23&&old.All(p=>prior.chapterTwo.quests.Any(q=>JsonUtility.ToJson(q)==p))&&prior.chapterFlags.SequenceEqual(coffee)&&prior.chocolateFlags.SequenceEqual(chocolate),"legitimately completed17case fixture retains all old quests,Coffee and Chocolate after two new cases");
            string previousDir=GameState.TestDirectory;var previous=GameState.Current;string dir=Path.GetFullPath(Dir+"/scientists-potocki-save-recovery");Directory.CreateDirectory(dir);foreach(var f in Directory.GetFiles(dir))File.Delete(f);
            try{GameState.TestDirectory=dir;GameState.Current=restored;GameState.Save();GameState.Save();File.WriteAllText(GameState.PathName,"damaged");GameState.Current=null;Check(GameState.Load()&&new ChapterTwoQuestService(GameState.Current).DistinctTargets("SCIENTISTS_TALK_3")==3&&new ChapterTwoQuestService(GameState.Current).DistinctTargets("POTOCKI_INSPECT_CATALOGS")==3,"actual damaged primary/backup recovers both acquired evidence groups");}finally{GameState.TestDirectory=previousDir;GameState.Current=previous;}
            Check(File.ReadAllBytes("Reference/ArtWorking/ScientistsPotockiMissions/atlas-v1.png").SequenceEqual(File.ReadAllBytes("Assets/_LvivMysteries/Resources/ChapterTwoMissions/scientists-potocki-atlas-v1.png")),"original shared atlas byte-identical to runtime asset");
            File.WriteAllLines(Dir+"/scientists-potocki-quest-tests.txt",results);Debug.Log("SCIENTISTS_POTOCKI_CHECKS_PASS "+results.Count);
        }
    }
}
