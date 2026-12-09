using System;
using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public class ScientistMarkerData { public string id,name; public float x,z; }
    [Serializable] public class ScientistWitnessData { public string id,name,role,text,left,center,right; public int art; }
    [Serializable] public class PotockiCatalogData { public string id,artist,name,number,subject,brush,text; public int art; }
    [Serializable] public class ScientistsPotockiDataFile
    {
        public int schemaVersion;
        public bool fictional;
        public string paintingNumber,paintingSubject,paintingBrush;
        public ScientistMarkerData[] markers;
        public ScientistWitnessData[] witnesses;
        public PotockiCatalogData[] catalogs;
    }
    public static class ScientistsPotockiEvidence
    {
        static ScientistsPotockiDataFile data;
        public static ScientistsPotockiDataFile Data=>data??=JsonUtility.FromJson<ScientistsPotockiDataFile>(Resources.Load<TextAsset>("ChapterTwoMissions/scientists-potocki-evidence").text);
        public static float ProjectedX(string marker,float angle)
        {
            var p=Data.markers.First(m=>m.id==marker);float radians=angle*Mathf.Deg2Rad;
            return p.x*Mathf.Cos(radians)+p.z*Mathf.Sin(radians);
        }
        public static bool WitnessMatches(ScientistWitnessData witness,float angle)
        {
            float left=ProjectedX(witness.left,angle),right=ProjectedX(witness.right,angle);
            return left+.1f<right&&(string.IsNullOrEmpty(witness.center)||left+.1f<ProjectedX(witness.center,angle)&&ProjectedX(witness.center,angle)+.1f<right);
        }
        public static void Validate()
        {
            var d=Data;
            if(d.schemaVersion!=1||!d.fictional||d.markers?.Length!=3||d.witnesses?.Length!=3||d.catalogs?.Length!=3)throw new Exception("Scientists/Potocki evidence schema mismatch");
            var ids=d.markers.Select(m=>m.id).ToHashSet();
            if(!ids.SetEquals(new[]{"book","key","star"})||d.markers.Any(m=>float.IsNaN(m.x)||float.IsInfinity(m.x)||float.IsNaN(m.z)||float.IsInfinity(m.z)))throw new Exception("Invalid perspective marker data");
            if(d.witnesses.Select(w=>w.id).Distinct().Count()!=3||d.witnesses.Any(w=>w.art<0||w.art>2||!ids.Contains(w.left)||!ids.Contains(w.right)||!string.IsNullOrEmpty(w.center)&&!ids.Contains(w.center)))throw new Exception("Invalid fictional witness data");
            if(!ChapterTwoQuestCatalog.Action("SCIENTISTS_TALK_3").targets.SequenceEqual(d.witnesses.Select(w=>w.id)))throw new Exception("Witness distinct-target binding mismatch");
            var valid=ChapterTwoQuestCatalog.Action("SCIENTISTS_ALIGN_PERSPECTIVE").options.Where(a=>d.witnesses.All(w=>WitnessMatches(w,int.Parse(a)))).ToArray();
            if(valid.Length!=1||!valid.SequenceEqual(ChapterTwoQuestCatalog.Action("SCIENTISTS_ALIGN_PERSPECTIVE").solution))throw new Exception("Perspective answer must derive uniquely from all three testimonies");
            if(d.catalogs.Select(c=>c.id).Distinct().Count()!=3||d.catalogs.Select(c=>c.artist).Distinct().Count()!=3||d.catalogs.Any(c=>c.art<3||c.art>5||string.IsNullOrEmpty(c.text)))throw new Exception("Invalid original fictional artist catalogs");
            if(!ChapterTwoQuestCatalog.Action("POTOCKI_INSPECT_CATALOGS").targets.SequenceEqual(d.catalogs.Select(c=>c.id)))throw new Exception("Catalog distinct-target binding mismatch");
            var matches=d.catalogs.Where(c=>c.number==d.paintingNumber&&c.subject==d.paintingSubject&&c.brush==d.paintingBrush).ToArray();
            if(matches.Length!=1||!ChapterTwoQuestCatalog.Action("POTOCKI_MATCH_ARTIST").solution.SequenceEqual(new[]{matches[0].artist})||!ChapterTwoQuestCatalog.Action("POTOCKI_MATCH_ARTIST").options.SequenceEqual(d.catalogs.Select(c=>c.artist)))throw new Exception("Provenance answer must derive from painting record and brushwork");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D ScientistsPotockiPaint(int i)=>SampleArchitecture("ChapterTwoMissions/scientists-potocki-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1/3f-.006f,.494f),160,160);
    }
    public static class ScientistsPotockiArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];
        static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.ScientistsPotockiPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public sealed partial class ChapterTwoQuestService
    {
        public void InspectScientistsWitness(int index)
        {
            if(index<0||index>=ScientistsPotockiEvidence.Data.witnesses.Length)return;
            var r=ObserveCore("SCIENTISTS_TALK_3",ScientistsPotockiEvidence.Data.witnesses[index].id);if(Changed(r))persist?.Invoke();
        }
        public bool ScientistWitnessSeen(int index)=>index>=0&&index<ScientistsPotockiEvidence.Data.witnesses.Length&&(Progress("SCIENTISTS_WITNESS",false)?.targets.Contains("SCIENTISTS_TALK_3::"+ScientistsPotockiEvidence.Data.witnesses[index].id)??false);
        public void InspectScientistsMirror(){var r=ObserveCore("SCIENTISTS_INSPECT_MIRROR",null);if(Changed(r))persist?.Invoke();}
        public void TalkPotockiCurator(){var r=ObserveCore("POTOCKI_TALK_CURATOR",null);if(Changed(r))persist?.Invoke();}
        public void InspectPotockiPainting(){var r=ObserveCore("POTOCKI_INSPECT_PAINTING",null);if(Changed(r))persist?.Invoke();}
        public void InspectPotockiCatalog(int index)
        {
            if(index<0||index>=ScientistsPotockiEvidence.Data.catalogs.Length)return;
            var r=ObserveCore("POTOCKI_INSPECT_CATALOGS",ScientistsPotockiEvidence.Data.catalogs[index].id);if(Changed(r))persist?.Invoke();
        }
        public bool PotockiCatalogSeen(int index)=>index>=0&&index<ScientistsPotockiEvidence.Data.catalogs.Length&&(Progress("POTOCKI_PROVENANCE",false)?.targets.Contains("POTOCKI_INSPECT_CATALOGS::"+ScientistsPotockiEvidence.Data.catalogs[index].id)??false);
    }
}
