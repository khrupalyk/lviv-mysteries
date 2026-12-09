using System;
using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public class BotanySpecimenCard {public string id,label,shape,target;public int art;}
    [Serializable] public class FictionalArchiveLetter {public string id,title,author,text,target;public int art;}
    [Serializable] public class StryiLychakivFile
    {
        public int schemaVersion;public bool fictional;
        public BotanySpecimenCard[] plants;public FictionalArchiveLetter[] letters;
        public string[] silhouetteOrder,notebookPresent,letterOrder;
        public string missingPlant,parkHistory,parkSource,archiveHistory,archiveSource,fiction;
    }
    public static class StryiLychakivEvidence
    {
        static StryiLychakivFile data;
        public static StryiLychakivFile Data=>data??=JsonUtility.FromJson<StryiLychakivFile>(Resources.Load<TextAsset>("ChapterTwoMissions/stryi-lychakiv-evidence").text);
        public static BotanySpecimenCard SilhouetteAt(int row)=>Data.plants.First(p=>p.id==Data.silhouetteOrder[row]);
        public static void Validate()
        {
            var d=Data;
            if(d.schemaVersion!=1||!d.fictional||d.plants?.Length!=3||d.letters?.Length!=4||string.IsNullOrWhiteSpace(d.fiction)||!d.archiveHistory.Contains("1786")||!d.parkSource.StartsWith("https://lviv.travel/")||!d.archiveSource.StartsWith("https://lviv.travel/"))throw new Exception("Stryi/Lychakiv evidence schema/history/source mismatch");
            if(d.plants.Select(p=>p.id).Distinct().Count()!=3||d.plants.Select(p=>p.target).Distinct().Count()!=3||d.plants.Where((p,i)=>p.art!=i||p.target!="map.park.plant."+i||string.IsNullOrWhiteSpace(p.shape)).Any())throw new Exception("Three silhouettes must bind three existing original physical plant sprites");
            if(d.silhouetteOrder.Length!=3||!d.silhouetteOrder.ToHashSet().SetEquals(d.plants.Select(p=>p.id))||d.notebookPresent.Length!=2||d.notebookPresent.Distinct().Count()!=2||d.notebookPresent.Contains(d.missingPlant)||!d.notebookPresent.Concat(new[]{d.missingPlant}).ToHashSet().SetEquals(d.plants.Select(p=>p.id)))throw new Exception("Notebook missing drawing must be the third studied specimen");
            var match=ChapterTwoQuestCatalog.Action("STRYI_MATCH_SILHOUETTES");var restore=ChapterTwoQuestCatalog.Action("STRYI_RESTORE_DRAWING");
            if(!match.unique||!match.solution.SequenceEqual(d.silhouetteOrder)||!restore.solution.SequenceEqual(new[]{d.missingPlant})||!restore.requires.SequenceEqual(new[]{match.id})||!ChapterTwoQuestCatalog.Action("STRYI_INSPECT_3_PLANTS").targets.SequenceEqual(d.plants.Select(p=>p.id)))throw new Exception("Botany staged solutions are not bound to observed authored data");
            if(d.letters.Select(p=>p.id).Distinct().Count()!=4||d.letters.Select(p=>p.target).Distinct().Count()!=4||d.letters.Where((p,i)=>p.art!=i||p.target!="map.lychakiv.illustration."+i||string.IsNullOrWhiteSpace(p.text)||string.IsNullOrWhiteSpace(p.author)).Any()||d.letterOrder.Length!=4||!d.letterOrder.ToHashSet().SetEquals(d.letters.Select(p=>p.id)))throw new Exception("Four fictional letters must bind four distinct existing illustrated archive stops");
            var order=ChapterTwoQuestCatalog.Action("LYCHAKIV_ORDER_LETTERS");if(!order.unique||!order.solution.SequenceEqual(d.letterOrder)||!ChapterTwoQuestCatalog.Action("LYCHAKIV_READ_4_LETTERS").targets.SequenceEqual(d.letters.Select(p=>p.id)))throw new Exception("Archive order not bound to authored correspondence");
        }
    }
    public static class StryiLychakivArt
    {
        static readonly Sprite[] archive=new Sprite[4];
        public static Sprite Archive(int i){if(archive[i])return archive[i];var t=PixelArt.ArchiveIllustration(i);return archive[i]=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100);}
    }
    public sealed partial class ChapterTwoQuestService
    {
        public void TalkBotanyGardener(){var r=ObserveCore("STRYI_TALK_GARDENER",null);if(Changed(r))persist?.Invoke();}
        public void InspectBotanyPlant(int index){if(index<0||index>2)return;var r=ObserveCore("STRYI_INSPECT_3_PLANTS",StryiLychakivEvidence.Data.plants[index].id);if(Changed(r))persist?.Invoke();}
        public bool BotanyPlantSeen(int index)=>index>=0&&index<3&&(Progress("STRYI_BOTANY",false)?.targets.Contains("STRYI_INSPECT_3_PLANTS::"+StryiLychakivEvidence.Data.plants[index].id)??false);
        public void TalkLychakivArchivist(){var r=ObserveCore("LYCHAKIV_TALK_ARCHIVIST",null);if(Changed(r))persist?.Invoke();}
        public void ReadLychakivContext(){var r=ObserveCore("LYCHAKIV_READ_CONTEXT",null);if(Changed(r))persist?.Invoke();}
        public void ReadLychakivLetter(int index){if(index<0||index>3)return;var r=ObserveCore("LYCHAKIV_READ_4_LETTERS",StryiLychakivEvidence.Data.letters[index].id);if(Changed(r))persist?.Invoke();}
        public bool LychakivLetterSeen(int index)=>index>=0&&index<4&&(Progress("LYCHAKIV_LETTERS",false)?.targets.Contains("LYCHAKIV_READ_4_LETTERS::"+StryiLychakivEvidence.Data.letters[index].id)??false);
    }
}
