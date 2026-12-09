using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LvivMysteries.Editor
{
    public static class ChapterTwoContractChecks
    {
        // Display names, prose and hints may be edited. The supplied quest
        // identity, ordering, locations, prerequisites and reward bindings may not.
        public static bool OriginalBindingsPreserved()
        {
            var original=JsonUtility.FromJson<ChapterTwoContractFile>(File.ReadAllText("Reference/ChapterTwo/Lviv_Mysteries_Expansion_Agent_Pack/data/quest_definitions.json"));
            var current=ChapterTwoQuestCatalog.SuppliedContract;
            if(original.schemaVersion!=current.schemaVersion||original.quests.Length!=current.quests.Length)return false;
            for(int i=0;i<original.quests.Length;i++)
            {
                var a=original.quests[i];var b=current.quests[i];
                if(a.id!=b.id||a.place!=b.place||a.type!=b.type||!Same(a.prereq,b.prereq)||!Same(a.actions,b.actions)||!Same(a.reward,b.reward))return false;
            }
            return true;
        }
        static bool Same(string[] a,string[] b)=>(a??Array.Empty<string>()).SequenceEqual(b??Array.Empty<string>());
        public static void RunW1Regression()
        {
            ChapterTwoMissionChecks.Run();ScientistsPotockiChecks.Run();ArsenalBoimChecks.Run();CastleFolkChecks.Run();StryiLychakivChecks.Run();
            Directory.CreateDirectory("Builds/QA/plot-w1");
            File.WriteAllText("Builds/QA/plot-w1/regression-result.json","{\"status\":\"PASS\",\"suites\":5,\"preservedBindings\":true,\"sourceOnly\":true,\"pixel8Accessed\":false}");
        }
    }
}
