using UnityEngine;
namespace LvivMysteries
{
    public static class ChapterInteractionAdapter
    {
        public static string Id(WorldAction action)
        {
            var lm=action.GetComponent<LMInteractable>();if(lm!=null)return lm.actionId;
            if(action.kind==ActionKind.Levko)return "LEVKO";
            if(action.kind==ActionKind.Fountain){var n=action.stableId.Substring(9);return "F_"+char.ToUpperInvariant(n[0])+n.Substring(1);}
            return null;
        }
        public static void BindScene()
        {
            foreach(var lm in Object.FindObjectsByType<LMInteractable>(FindObjectsSortMode.None))
            {var a=lm.GetComponent<WorldAction>();if(a==null){a=lm.gameObject.AddComponent<WorldAction>();a.kind=ActionKind.Chapter;a.stableId=lm.actionId;a.prompt=lm.displayName;a.range=lm.interactRange;}}
        }
    }
}
