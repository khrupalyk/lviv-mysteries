using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public sealed class CaseStepCopy {public string action,label;}
    [Serializable] public sealed class CaseStepCopyFile {public int schemaVersion;public CaseStepCopy[] steps;}
    public sealed class CaseStepView
    {
        public string action,label,status;public bool complete;public int observed,required;
    }
    // Read-only presentation of the existing quest service. It neither records
    // observations nor changes tracking, hints, drafts, rewards or save schema.
    public static class ChapterTwoCaseInformation
    {
        static CaseStepCopyFile copy;static Dictionary<string,string> labels;
        static void Load()
        {
            if(labels!=null)return;
            copy=JsonUtility.FromJson<CaseStepCopyFile>(Resources.Load<TextAsset>("ChapterTwoMissions/case-step-labels").text);
            if(copy.schemaVersion!=1||copy.steps==null||copy.steps.Any(s=>s==null||string.IsNullOrWhiteSpace(s.action)||string.IsNullOrWhiteSpace(s.label)))throw new InvalidOperationException("Invalid case step copy");
            labels=copy.steps.ToDictionary(s=>s.action,s=>s.label,StringComparer.Ordinal);
        }
        public static void Validate()
        {
            Load();var actions=ChapterTwoQuestCatalog.Contract.quests.SelectMany(q=>q.actions).ToHashSet();
            if(!actions.SetEquals(labels.Keys))throw new InvalidOperationException("Case step labels must cover every action exactly once");
        }
        public static CaseStepView[] Steps(string quest,ChapterTwoQuestService service)
        {
            Load();var definition=ChapterTwoQuestCatalog.Definition(quest);if(definition==null)return Array.Empty<CaseStepView>();
            var progress=service.Progress(quest,false);
            return definition.actions.Select(action=>
            {
                var rule=ChapterTwoQuestCatalog.Action(action);int required=rule.targets?.Length??0;
                int observed=rule.targets?.Count(id=>progress?.targets.Contains(action+"::"+id)==true)??0;
                bool complete=service.Recorded(action);
                return new CaseStepView{action=action,label=labels[action],complete=complete,observed=observed,required=required,status=complete?"Виконано":required>0?"Оглянуто "+observed+" / "+required+"\nЩе не завершено":"Ще не виконано"};
            }).ToArray();
        }
        public static string Next(string quest,ChapterTwoQuestService service)
        {
            var next=Steps(quest,service).FirstOrDefault(s=>!s.complete);return next==null?"Усі кроки виконано":"Далі: "+next.label;
        }
    }
    public sealed partial class ChapterTwoQuestService
    {
        public bool MarketCoverSeen(int index)
        {
            if(index<0||index>=3)return false;
            string[] actions={"CH2_INSPECT_COVER_A","CH2_INSPECT_COVER_B","CH2_INSPECT_COVER_C"};
            return Recorded(actions[index])||(Progress("SIDE_BOOK_001",false)?.targets.Contains("BOOK_INSPECT_3::"+ChapterTwoQuestCatalog.Rules.cards[index].id)??false);
        }
    }
}
