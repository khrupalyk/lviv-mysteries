using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class FinalGuidanceChecks
    {
        const string Dir="Builds/QA/naming-scenario-061/unit-checks/FinalGuidanceChecks";
        static readonly List<string> results=new();
        static void Check(bool pass,string label){if(!pass)throw new Exception("FINAL GUIDANCE: "+label);results.Add("PASS "+label);}
        static SaveData Fixture()
        {
            // Editor-only availability fixture,not proof of earned mission completion.
            var s=new SaveData{fictionalBookForumEvent=true};s.chapterFlags.Add("BOOK_COMPLETE");new ChapterTwoQuestService(s);s.chapterTwo.rewards.AddRange(ChapterTwoQuestCatalog.Contract.quests.SelectMany(d=>d.reward).Distinct());return s;
        }
        static ChapterTwoQuestService Track(SaveData s,string id){var q=new ChapterTwoQuestService(s);q.Track(id);return q;}
        public static void RunAll(){StryiLychakivChecks.RunAll();Run();}
        public static void Run()
        {
            Directory.CreateDirectory(Dir);results.Clear();ChapterTwoQuestCatalog.Validate();
            foreach(var def in ChapterTwoQuestCatalog.Contract.quests)
            {
                var s=Fixture();var q=Track(s,def.id);string before=JsonUtility.ToJson(s),text=q.Destination;
                Check(q.Available(def.id)&&!string.IsNullOrWhiteSpace(text),"every available tracked quest has HUD guidance "+def.id);
                Check(def.id=="SIDE_PHOTO_001"?text.Contains("Мироном"):!text.Contains("Мироном")&&!text.Contains("газетний сувенір"),"photographer guidance belongs only to its own case "+def.id);
                Check(JsonUtility.ToJson(s)==before,"reading guidance never mutates actions,puzzles,hints or rewards "+def.id);
                q.Progress(def.id).completed=true;Check(q.Destination.StartsWith("Справу записано")||def.id.StartsWith("CH2_MAIN_"),"completed tracked case does not retain unfinished next step "+def.id);
            }
            var state=Fixture();var service=Track(state,"SCIENTISTS_WITNESS");service.InspectScientistsWitness(0);service.InspectScientistsWitness(0);Check(service.Destination.Contains("трьох різних"),"one repeated witness cannot advance HUD to mirror");for(int i=1;i<3;i++)service.InspectScientistsWitness(i);Check(service.Destination.Contains("дзеркало"),"three distinct witnesses point to actual mirror");service.InspectScientistsMirror();Check(service.Destination.Contains("ракурс"),"acquired mirror points to evaluated perspective");
            state=Fixture();service=Track(state,"POTOCKI_PROVENANCE");service.TalkPotockiCurator();Check(service.Destination.Contains("картину"),"curator directs to original painting");service.InspectPotockiPainting();Check(service.Destination.Contains("три різні"),"painting directs to distinct catalogs");for(int i=0;i<3;i++)service.InspectPotockiCatalog(i);Check(service.Destination.Contains("автора"),"three catalog clues direct to provenance comparison");
            state=Fixture();service=Track(state,"ARSENAL_WALLS");service.TalkArsenalGuide();Check(service.Destination.Contains("макет"),"guide directs to physical model");service.InspectArsenalModel();Check(service.Destination.Contains("п’ять різних"),"model directs to five distinct cards");for(int i=0;i<5;i++)service.InspectArsenalPiece(i);Check(service.Destination.Contains("Розмісти й поверни"),"five cards direct to actual board manipulation");
            state=Fixture();service=Track(state,"BOIM_SYMBOLS");service.ReadBoimContext();Check(service.Destination.Contains("три різні наземні"),"context directs to ground-level motifs");for(int i=0;i<3;i++)service.InspectBoimFeature(i);Check(service.Destination.Contains("Зістав"),"distinct motifs direct to fictional notebook");
            state=Fixture();service=Track(state,"SIDE_BOOKFORUM_001");for(int i=0;i<3;i++)service.InspectForumCopy(i);Check(service.Destination.Contains("трьома різними"),"three editions direct to interviews");for(int i=0;i<3;i++)service.InterviewForumPublisher(i);Check(service.Destination.Contains("уривок"),"interviews direct to authored fragment");
            state=Fixture();service=Track(state,"SIDE_CHOC_001");state.chocolateFlags.Add("WRAPPER");service.SyncChocolateLegacy();Check(service.Destination.Contains("рецепт"),"existing wrapper advances chocolate guidance without replaying old quest");state.chocolateFlags.AddRange(new[]{"RECIPE_NOTE","RECIPE_COMPLETED"});state.chocolateSequence=ChocolateQuest.Sequence.ToList();service.SyncChocolateLegacy();Check(service.Destination.Contains("картку-нотатку"),"existing recipe advances to remaining note proof");
            state=Fixture();service=Track(state,"SIDE_MYTNA_001");service.InspectMytna();service.StartMytna();Check(service.Destination.Contains("три смуги")&&service.Destination.Contains("вода не потрібна"),"dry exercise guidance respects no-water accessibility");
            state=new SaveData();service=new(state);Check(service.Destination==""&&!service.Has("CH1_COMPLETE"),"missing active quest yields empty guidance without fabricating story access");
            File.WriteAllLines(Dir+"/final-guidance-tests.txt",results);Debug.Log("FINAL_GUIDANCE_CHECKS_PASS "+results.Count);
        }
    }
}
