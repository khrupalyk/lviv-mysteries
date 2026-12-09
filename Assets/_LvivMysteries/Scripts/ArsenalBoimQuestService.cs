using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public class ArsenalPieceData { public string id,name,shape,clue; public int art,x,z,rotation; }
    [Serializable] public class BoimFeatureData { public string id,name,target,note; public int art; }
    [Serializable] public class ArsenalBoimDataFile
    {
        public int schemaVersion,width,height,snapTolerance;
        public bool fictional;
        public string arsenalHistory,boimHistory;
        public string[] sources,notebookOrder;
        public ArsenalPieceData[] pieces;
        public BoimFeatureData[] features;
    }
    public struct ArsenalPiecePose { public int x,z,rotation; public bool placed; }
    public static class ArsenalBoimEvidence
    {
        static ArsenalBoimDataFile data;
        public static ArsenalBoimDataFile Data=>data??=JsonUtility.FromJson<ArsenalBoimDataFile>(Resources.Load<TextAsset>("ChapterTwoMissions/arsenal-boim-evidence").text);
        public static bool Quarter(int angle)=>angle==0||angle==90||angle==180||angle==270;
        public static ArsenalPiecePose Pose(ChapterTwoPuzzleState state,int index)
        {
            if(index<0||index>=5)return default;int offset=index*3;var values=state?.values;
            bool parsed=values!=null&&values.Count>offset+1&&int.TryParse(values[offset],out _)&&int.TryParse(values[offset+1],out _);
            int x=parsed?int.Parse(values[offset]):0,z=parsed?int.Parse(values[offset+1]):0;
            int rotation=values!=null&&values.Count>offset+2&&int.TryParse(values[offset+2],out int angle)&&Quarter(angle)?angle:0;
            return new ArsenalPiecePose{x=x,z=z,rotation=rotation,placed=parsed&&x>=0&&x<=Data.width&&z>=0&&z<=Data.height};
        }
        public static void Validate()
        {
            var d=Data;var board=ChapterTwoQuestCatalog.Action("ARSENAL_FIT_WALLS");
            if(d.schemaVersion!=1||!d.fictional||d.width!=12||d.height!=8||d.snapTolerance!=1||d.pieces?.Length!=5||d.features?.Length!=3)throw new Exception("Arsenal/Boim evidence schema mismatch");
            if(d.pieces.Select(p=>p.id).Distinct().Count()!=5||!d.pieces.Select(p=>p.shape).ToHashSet().SetEquals(new[]{"gate","tower","corner","wall","passage"})||d.pieces.Any(p=>p.art<0||p.art>4||p.x<0||p.x>d.width||p.z<0||p.z>d.height||!Quarter(p.rotation)||string.IsNullOrWhiteSpace(p.clue)))throw new Exception("Invalid five-piece fictional board data");
            var solution=d.pieces.SelectMany(p=>new[]{p.x.ToString(CultureInfo.InvariantCulture),p.z.ToString(CultureInfo.InvariantCulture),p.rotation.ToString(CultureInfo.InvariantCulture)});
            if(board.kind!="wallplan"||!board.solution.SequenceEqual(solution)||!ChapterTwoQuestCatalog.Action("ARSENAL_COLLECT_5_PIECES").targets.SequenceEqual(d.pieces.Select(p=>p.id)))throw new Exception("Wall plan must derive from authored piece geometry");
            if(d.features.Select(f=>f.id).Distinct().Count()!=3||d.features.Select(f=>f.target).Distinct().Count()!=3||d.features.Any(f=>f.art<5||f.art>7)||!d.notebookOrder.ToHashSet().SetEquals(d.features.Select(f=>f.id)))throw new Exception("Invalid three ground-level facade studies");
            if(!ChapterTwoQuestCatalog.Action("BOIM_INSPECT_3_FEATURES").targets.SequenceEqual(d.features.Select(f=>f.id))||!ChapterTwoQuestCatalog.Action("BOIM_MATCH_SYMBOLS").solution.SequenceEqual(d.notebookOrder))throw new Exception("Notebook/feature solution binding mismatch");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D ArsenalBoimPaint(int i)=>SampleArchitecture("ChapterTwoMissions/arsenal-boim-atlas-v1",new Rect(i%3/3f+.004f,(2-i/3)/3f+.004f,1/3f-.008f,1/3f-.008f),160,160);
    }
    public static class ArsenalBoimArt
    {
        static readonly Texture2D[] textures=new Texture2D[9];static readonly Sprite[] sprites=new Sprite[9];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.ArsenalBoimPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public sealed partial class ChapterTwoQuestService
    {
        const string WallAction="ARSENAL_FIT_WALLS";
        static void NormalizeWallPlan(ChapterTwoPuzzleState state)
        {
            for(int i=0;i<5;i++)for(int component=0;component<3;component++)
            {
                int at=i*3+component;if(state.values.Count<=at)continue;string value=state.values[at];if(string.IsNullOrEmpty(value))continue;
                if(!int.TryParse(value,out int n)||component==0&&(n<0||n>ArsenalBoimEvidence.Data.width)||component==1&&(n<0||n>ArsenalBoimEvidence.Data.height)||component==2&&!ArsenalBoimEvidence.Quarter(n))state.values[at]="";
            }
        }
        public void TalkArsenalGuide(){var r=ObserveCore("ARSENAL_TALK_GUIDE",null);if(Changed(r))persist?.Invoke();}
        public void InspectArsenalModel(){var r=ObserveCore("ARSENAL_INSPECT_MODEL",null);if(Changed(r))persist?.Invoke();}
        public void InspectArsenalPiece(int index)
        {
            if(index<0||index>=5)return;var r=ObserveCore("ARSENAL_COLLECT_5_PIECES",ArsenalBoimEvidence.Data.pieces[index].id);if(Changed(r))persist?.Invoke();
        }
        public bool ArsenalPieceSeen(int index)=>index>=0&&index<5&&(Progress("ARSENAL_WALLS",false)?.targets.Contains("ARSENAL_COLLECT_5_PIECES::"+ArsenalBoimEvidence.Data.pieces[index].id)??false);
        public ArsenalPiecePose WallPose(int index)=>ArsenalBoimEvidence.Pose(Puzzle(WallAction,false),index);
        bool WallMutable(int index)=>index>=0&&index<5&&Ready(WallAction)&&!Recorded(WallAction);
        ChapterTwoPuzzleState WallValues(){var p=Puzzle(WallAction);while(p.values.Count<15)p.values.Add("");return p;}
        bool SetWallPosition(int index,float x,float z,bool snap)
        {
            var d=ArsenalBoimEvidence.Data;if(!WallMutable(index)||!Finite(x)||!Finite(z)||x<0||x>d.width||z<0||z>d.height)return false;
            var target=d.pieces[index];int gridX=Mathf.RoundToInt(x),gridZ=Mathf.RoundToInt(z);
            if(snap&&Mathf.Abs(x-target.x)<=d.snapTolerance&&Mathf.Abs(z-target.z)<=d.snapTolerance){gridX=target.x;gridZ=target.z;}
            var old=WallPose(index);var stored=Puzzle(WallAction,false)?.values;bool storedAngle=stored!=null&&stored.Count>index*3+2&&!string.IsNullOrEmpty(stored[index*3+2]);if(old.placed&&old.x==gridX&&old.z==gridZ&&storedAngle)return false;var p=WallValues();p.values[index*3]=gridX.ToString(CultureInfo.InvariantCulture);p.values[index*3+1]=gridZ.ToString(CultureInfo.InvariantCulture);if(string.IsNullOrEmpty(p.values[index*3+2]))p.values[index*3+2]="0";persist?.Invoke();return true;
        }
        public bool PlaceWallPiece(int index,float x,float z)=>SetWallPosition(index,x,z,true);
        public bool NudgeWallPiece(int index,int dx,int dz)
        {
            if(!WallMutable(index)||Mathf.Abs(dx)+Mathf.Abs(dz)!=1)return false;var old=WallPose(index);return SetWallPosition(index,(old.placed?old.x:6)+dx,(old.placed?old.z:4)+dz,false);
        }
        public bool RotateWallPiece(int index,int quarters)
        {
            if(!WallMutable(index)||quarters!=-1&&quarters!=1)return false;var old=WallPose(index);var p=WallValues();p.values[index*3+2]=((old.rotation+quarters*90+360)%360).ToString(CultureInfo.InvariantCulture);persist?.Invoke();return true;
        }
        public bool ResetWallPlan()
        {
            if(!WallMutable(0))return false;var p=Puzzle(WallAction,false);if(p==null||p.values.Count==0)return false;p.values.Clear();persist?.Invoke();return true;
        }
        public ChapterTwoResult SubmitWallPlan()
        {
            if(!Ready(WallAction))return ChapterTwoResult.Locked;if(Recorded(WallAction))return Done("ARSENAL_WALLS")?ChapterTwoResult.AlreadyComplete:ChapterTwoResult.AlreadyRecorded;
            var p=Puzzle(WallAction,false);if(p?.values==null||!p.values.SequenceEqual(ChapterTwoQuestCatalog.Action(WallAction).solution))return ChapterTwoResult.Wrong;
            var result=Record(WallAction);if(Changed(result))persist?.Invoke();return result;
        }
        public void ReadBoimContext(){var r=ObserveCore("BOIM_READ_CONTEXT",null);if(Changed(r))persist?.Invoke();}
        public void InspectBoimFeature(int index)
        {
            if(index<0||index>=3)return;var r=ObserveCore("BOIM_INSPECT_3_FEATURES",ArsenalBoimEvidence.Data.features[index].id);if(Changed(r))persist?.Invoke();
        }
        public bool BoimFeatureSeen(int index)=>index>=0&&index<3&&(Progress("BOIM_SYMBOLS",false)?.targets.Contains("BOIM_INSPECT_3_FEATURES::"+ArsenalBoimEvidence.Data.features[index].id)??false);
    }
}
