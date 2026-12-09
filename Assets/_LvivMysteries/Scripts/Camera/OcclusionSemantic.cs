using System;
using UnityEngine;

namespace LvivMysteries
{
    public enum OcclusionSurface { Wall, Roof, Ornament, Protected }
    // Authored role wins over inferred compatibility roles. Never changes collision.
    public sealed class OcclusionSemantic:MonoBehaviour { public OcclusionSurface surface; public bool localizedCutaway; }
    public static class OcclusionOwnership
    {
        public static OcclusionPart Owner(OcclusionPart part)
        {
            var current=part;for(int i=0;current&&current.sharedOwner;i++)
            {if(i==64)throw new InvalidOperationException("Cyclic or excessive occlusion ownership: "+part.name);current=current.sharedOwner;}
            return current;
        }
        public static bool Protected(Transform value)
        {
            for(var t=value;t;t=t.parent)
            {
                if(t.TryGetComponent<OcclusionSemantic>(out var role)&&role.surface==OcclusionSurface.Protected)return true;
                if(t.TryGetComponent<WorldAction>(out _)||t.TryGetComponent<ChapterVisual>(out _)||t.TryGetComponent<ChocolateVisual>(out _)||t.TryGetComponent<ChapterTwoRewardVisual>(out _)||t.TryGetComponent<TMPro.TMP_Text>(out _))return true;
            }
            return false;
        }
        public static void PrepareSemantics(Transform world,bool includeUnowned=false)
        {
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if((!includeUnowned&&!r.GetComponentInParent<OcclusionPart>())||r.GetComponent<OcclusionSemantic>())continue;
                string n=r.name.ToLowerInvariant();
                bool ground=n.Contains("ground")||n.Contains("paving")||n.Contains("floor")&&r.bounds.max.y<.35f;
                bool entrance=(n.Contains("entrance")&&!n.Contains("wall")&&!n.Contains("facade")||n.Contains("door")||n.Contains("portal"))&&r.bounds.min.y<1;
                // Compatibility tags for existing authored names; new content uses explicit roles.
                if(entrance||n.Contains("stair")||n.Contains("ledger")||n.Contains("clue")||n.Contains("cart symbol")||n.Contains("puzzle")||ground||n.Contains("cabinet")||n.Contains("shelf")||n.Contains("portrait")||n.Contains("painting")||n.Contains("photo")||n.Contains("exhibit")||n.Contains("receipt")||n.Contains("1735")||n.Contains("1775")||n.Contains("1966")||n.Contains("1853"))
                    r.gameObject.AddComponent<OcclusionSemantic>().surface=OcclusionSurface.Protected;
            }
        }
    }
}
