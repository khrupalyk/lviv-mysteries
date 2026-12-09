using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public class FolkLetterScrap {public string id,regionId,region,stamp,fragment,note,source,target;public int art,stampIndex;}
    [Serializable] public class CastlePanoramaAnchor {public float x,y,w,h;public string name;}
    [Serializable] public class CastleFolkFile
    {
        public int schemaVersion,minimum,maximum,solution;public float step;public bool fictional;
        public string castleHistory,museumHistory,museumSource,letter;public string[] castleSources,letterOrder;
        public FolkLetterScrap[] scraps;public CastlePanoramaAnchor[] anchors;
    }
    public static class CastleFolkEvidence
    {
        static CastleFolkFile data;
        public static CastleFolkFile Data=>data??=JsonUtility.FromJson<CastleFolkFile>(Resources.Load<TextAsset>("ChapterTwoMissions/castle-folk-evidence").text);
        public static FolkLetterScrap LetterAt(int row)=>Data.scraps.First(s=>s.id==Data.letterOrder[row]);
        public static void Validate()
        {
            var d=Data;var a=ChapterTwoQuestCatalog.Action("CASTLE_ALIGN_PANORAMA");var f=ChapterTwoQuestCatalog.Action("FOLK_MATCH_LETTER");
            if(d.schemaVersion!=1||!d.fictional||d.minimum!=-6||d.maximum!=6||d.solution!=3||d.step<=0||d.step>.05f||d.anchors?.Length!=3||d.scraps?.Length!=5)throw new Exception("Castle/Folk evidence schema mismatch");
            if(a.kind!="puzzle"||!a.options.SequenceEqual(Enumerable.Range(d.minimum,d.maximum-d.minimum+1).Select(i=>i.ToString(CultureInfo.InvariantCulture)))||!a.solution.SequenceEqual(new[]{d.solution.ToString(CultureInfo.InvariantCulture)}))throw new Exception("Panorama range/solution not bound to authored data");
            if(d.anchors.Any(p=>p.x<=0||p.x>=1||p.y<=0||p.y>=1||p.w<=0||p.h<=0)||d.anchors.Select(p=>p.name).Distinct().Count()!=3)throw new Exception("Invalid three skyline windows");
            if(d.scraps.Select(s=>s.id).Distinct().Count()!=5||d.scraps.Select(s=>s.regionId).Distinct().Count()!=5||d.scraps.Select(s=>s.target).Distinct().Count()!=5||!d.scraps.Select(s=>s.region).SequenceEqual(FolkMuseumMap.Regions)||d.scraps.Where((s,i)=>s.art!=i||s.stampIndex!=i||s.target!="map.folk.house."+i||string.IsNullOrWhiteSpace(s.note)||!s.source.StartsWith("https://lvivskansen.org/")).Any())throw new Exception("Five letter scraps must bind five physical regional samples");
            if(!d.letterOrder.ToHashSet().SetEquals(d.scraps.Select(s=>s.id))||d.letterOrder.Length!=5||!f.unique||!f.solution.SequenceEqual(d.letterOrder.Select(id=>d.scraps.First(s=>s.id==id).regionId))||!ChapterTwoQuestCatalog.Action("FOLK_COLLECT_5_SCRAPS").targets.SequenceEqual(d.scraps.Select(s=>s.id)))throw new Exception("Letter reconstruction solution/physical target mismatch");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D CastleFolkPaint(int i)=>SampleArchitecture("ChapterTwoMissions/castle-folk-atlas-v1",new Rect(i%3/3f+.004f,(1-i/3)/2f+.004f,1/3f-.008f,.5f-.008f),160,160);
    }
    public static class CastleFolkArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.CastleFolkPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public sealed partial class ChapterTwoQuestService
    {
        public int CastleAlignment=>int.TryParse(Puzzle("CASTLE_ALIGN_PANORAMA",false)?.values.FirstOrDefault(),out int at)?at:0;
        public bool SetCastleAlignment(float at)
        {
            var d=CastleFolkEvidence.Data;if(!Finite(at)||at<d.minimum||at>d.maximum)return false;
            return SetSlot("CASTLE_ALIGN_PANORAMA",0,Mathf.RoundToInt(at).ToString(CultureInfo.InvariantCulture));
        }
        public bool NudgeCastleAlignment(int direction)=>direction==-1||direction==1?SetCastleAlignment(CastleAlignment+direction):false;
        public void InspectCastleEvidence(int index)
        {
            if(index<0||index>2)return;var r=ObserveCore(new[]{"CASTLE_READ_HISTORY","CASTLE_INSPECT_RUIN","CASTLE_OBSERVE_SKYLINE"}[index],null);if(Changed(r))persist?.Invoke();
        }
        public void TalkFolkKeeper(){var r=ObserveCore("FOLK_TALK_KEEPER",null);if(Changed(r))persist?.Invoke();}
        public void InspectFolkScrap(int index)
        {
            if(index<0||index>4)return;var r=ObserveCore("FOLK_COLLECT_5_SCRAPS",CastleFolkEvidence.Data.scraps[index].id);if(Changed(r))persist?.Invoke();
        }
        public bool FolkScrapSeen(int index)=>index>=0&&index<5&&(Progress("FOLK_LETTER",false)?.targets.Contains("FOLK_COLLECT_5_SCRAPS::"+CastleFolkEvidence.Data.scraps[index].id)??false);
    }
}
