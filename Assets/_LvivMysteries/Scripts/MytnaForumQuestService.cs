using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class MytnaExerciseData {public int steps;public float minimum,maximum;public bool waterRequired;}
    [Serializable] public class ForumAuthorData {public string id,name,motif;public int art;}
    [Serializable] public class ForumCopyData {public string id,name,editor,author,interview,fragment;public int cover;}
    [Serializable] public class MytnaForumDataFile {public int schemaVersion;public bool fictional;public string originalFragment;public MytnaExerciseData mytna;public ForumAuthorData[] authors;public ForumCopyData[] copies;}
    public static class MytnaForumEvidence
    {
        static MytnaForumDataFile data;public static MytnaForumDataFile Data=>data??=JsonUtility.FromJson<MytnaForumDataFile>(Resources.Load<TextAsset>("ChapterTwoMissions/mytna-forum-evidence").text);
        public static void Validate()
        {
            var d=Data;var r=ChapterTwoQuestCatalog.Action("MYTNA_TIMING_COMPLETE");if(d.schemaVersion!=1||!d.fictional||d.mytna==null||d.mytna.waterRequired||d.mytna.steps!=3||r.targets?.Length!=3||d.mytna.minimum!=r.minimum||d.mytna.maximum!=r.maximum||d.authors?.Length!=3||d.copies?.Length!=3)throw new Exception("Mytna/forum evidence schema mismatch");
            if(d.authors.Select(a=>a.id).Distinct().Count()!=3||d.copies.Select(c=>c.id).Distinct().Count()!=3||d.copies.Select(c=>c.editor).Distinct().Count()!=3||d.copies.Any(c=>!d.authors.Any(a=>a.id==c.author)||string.IsNullOrEmpty(c.interview)||c.cover<0||c.cover>2)||d.authors.Any(a=>a.art<3||a.art>5))throw new Exception("Invalid fictional publisher/author identities");
            if(!ChapterTwoQuestCatalog.Action("BOOKFORUM_FIND_COPIES").targets.SequenceEqual(d.copies.Select(c=>c.id))||!ChapterTwoQuestCatalog.Action("BOOKFORUM_INTERVIEW_3").targets.SequenceEqual(d.copies.Select(c=>c.editor)))throw new Exception("Forum distinct-target contract mismatch");
            var original=d.copies.Where(c=>c.fragment==d.originalFragment).ToArray();if(original.Length!=1||!ChapterTwoQuestCatalog.Action("BOOKFORUM_IDENTIFY_ORIGINAL").solution.SequenceEqual(d.copies.Select(c=>c.author).Concat(new[]{original[0].id})))throw new Exception("Original manuscript/author solution must derive from authored evidence");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D MytnaForumPaint(int i)=>SampleArchitecture("ChapterTwoMissions/mytna-forum-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1/3f-.006f,.494f),160,160);
    }
    public static class MytnaForumArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.MytnaForumPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public sealed partial class ChapterTwoQuestService
    {
        public ChapterTwoQuestProgress Mytna=>Progress("SIDE_MYTNA_001");
        public int MytnaSteps=>ChapterTwoQuestCatalog.Action("MYTNA_TIMING_COMPLETE").targets.Count(t=>Progress("SIDE_MYTNA_001",false)?.targets.Contains("MYTNA_TIMING_COMPLETE::"+t)==true);
        public void InspectMytna(){var r=RecordDistinctTargetCore("MYTNA_START","mytna.exercise");if(Changed(r))persist?.Invoke();}
        public ChapterTwoResult StartMytna()
        {
            if(!Ready("MYTNA_START"))return ChapterTwoResult.Locked;if(Done("SIDE_MYTNA_001"))return ChapterTwoResult.AlreadyComplete;var p=Mytna;if(p.activityPhase==1)return ChapterTwoResult.AlreadyRecorded;p.activityPhase=1;p.activityElapsed=0;var r=Record("MYTNA_START");persist?.Invoke();return r==ChapterTwoResult.AlreadyRecorded?ChapterTwoResult.Recorded:r;
        }
        public bool TickMytna(float seconds)
        {
            if(!Finite(seconds)||seconds<=0||seconds>.25f||!Ready("MYTNA_TIMING_COMPLETE")||Done("SIDE_MYTNA_001")||Mytna.activityPhase!=1)return false;var p=Mytna;p.activityElapsed+=seconds;if(p.activityElapsed<=ChapterTwoQuestCatalog.Action("MYTNA_TIMING_COMPLETE").maximum)return false;p.activityPhase=0;p.activityElapsed=0;persist?.Invoke();return true;
        }
        public ChapterTwoResult FinishMytnaStep()
        {
            const string action="MYTNA_TIMING_COMPLETE";if(!Ready(action))return ChapterTwoResult.Locked;if(Done("SIDE_MYTNA_001"))return ChapterTwoResult.AlreadyComplete;var p=Mytna;if(p.activityPhase!=1)return ChapterTwoResult.Invalid;var r=ChapterTwoQuestCatalog.Action(action);float time=p.activityElapsed;p.activityPhase=0;p.activityElapsed=0;if(time<r.minimum||time>r.maximum){persist?.Invoke();return ChapterTwoResult.Wrong;}
            string target=r.targets.FirstOrDefault(t=>!p.targets.Contains(action+"::"+t));if(target==null)return ChapterTwoResult.Invalid;p.targets.Add(action+"::"+target);bool done=r.targets.All(t=>p.targets.Contains(action+"::"+t));if(done)p.activityPhase=2;var result=done?Record(action):ChapterTwoResult.Recorded;persist?.Invoke();return result;
        }
        public bool InterruptMytna()
        {
            var p=Progress("SIDE_MYTNA_001",false);if(p==null||p.completed||p.activityPhase!=1)return false;p.activityPhase=0;p.activityElapsed=0;persist?.Invoke();return true;
        }
        public bool ResetMytna()
        {
            if(!Ready("MYTNA_START")||Done("SIDE_MYTNA_001"))return false;var p=Mytna;bool changed=p.activityPhase!=0||p.activityElapsed!=0||MytnaSteps>0;p.activityPhase=0;p.activityElapsed=0;p.targets.RemoveAll(t=>t.StartsWith("MYTNA_TIMING_COMPLETE::",StringComparison.Ordinal));if(changed)persist?.Invoke();return changed;
        }
        public ChapterTwoResult SyncChocolateLegacy()
        {
            if(!Available("SIDE_CHOC_001"))return ChapterTwoResult.Locked;var flags=save.chocolateFlags;bool has(string id)=>flags?.Contains(id)==true;bool wrapper=has("WRAPPER"),recipe=wrapper&&has("RECIPE_NOTE")&&has("RECIPE_COMPLETED")&&save.chocolateSequence!=null&&save.chocolateSequence.SequenceEqual(ChocolateQuest.Sequence);bool note=recipe&&has("BARISTA_INTERVIEW")&&has("CAFE_PHOTO")&&has("TERRACE_VIEW")&&has("CHOCOLATE_WORKSHOP_DISCOVERED");var a=wrapper?Record("CHOC_FIND_LABEL"):ChapterTwoResult.Locked;var b=recipe&&Ready("CHOC_MATCH_INGREDIENTS")?Record("CHOC_MATCH_INGREDIENTS"):ChapterTwoResult.Locked;var c=note&&Ready("CHOC_UNLOCK_NOTE")?Record("CHOC_UNLOCK_NOTE"):ChapterTwoResult.Locked;if(Changed(a)||Changed(b)||Changed(c))persist?.Invoke();return c==ChapterTwoResult.Completed?c:Changed(a)||Changed(b)?ChapterTwoResult.Recorded:Done("SIDE_CHOC_001")?ChapterTwoResult.AlreadyComplete:ChapterTwoResult.Locked;
        }
        public void InspectForumCopy(int index)
        {
            if(index<0||index>=MytnaForumEvidence.Data.copies.Length)return;var r=ObserveCore("BOOKFORUM_FIND_COPIES",MytnaForumEvidence.Data.copies[index].id);if(Changed(r))persist?.Invoke();
        }
        public void InterviewForumPublisher(int index)
        {
            if(index<0||index>=MytnaForumEvidence.Data.copies.Length)return;var r=ObserveCore("BOOKFORUM_INTERVIEW_3",MytnaForumEvidence.Data.copies[index].editor);if(Changed(r))persist?.Invoke();
        }
    }
}
