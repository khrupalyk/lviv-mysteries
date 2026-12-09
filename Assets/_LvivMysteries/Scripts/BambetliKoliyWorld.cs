using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class BambetliMechanism {public string action;public float openAngle,latchTravel;public string[] solution;}
    [Serializable] public class KoliyLetter {public string id,title,body,archive;public int art;}
    [Serializable] public class KoliyArchive {public string id,name,description;public int art;}
    [Serializable] public class BambetliKoliyFile {public int schemaVersion;public bool fictional;public string context;public string[] sources;public BambetliMechanism bench;public KoliyLetter[] letters;public KoliyArchive[] archives;}
    public static class BambetliKoliyEvidence
    {
        static BambetliKoliyFile data;public static BambetliKoliyFile Data=>data??=JsonUtility.FromJson<BambetliKoliyFile>(Resources.Load<TextAsset>("ChapterTwoMissions/bambetli-koliy-evidence").text);
        public static void Validate()
        {
            var d=Data;if(d.schemaVersion!=1||!d.fictional||d.letters?.Length!=3||d.archives?.Length!=3||d.sources?.Length!=2||string.IsNullOrEmpty(d.context))throw new Exception("Bambetli/Koliy evidence schema mismatch");
            var b=d.bench;if(b==null||b.action!="BAMBETLI_OPEN_COMPARTMENT"||b.openAngle<45||b.openAngle>75||b.latchTravel<.15f||b.latchTravel>.35f||!b.solution.SequenceEqual(ChapterTwoQuestCatalog.Action(b.action).solution))throw new Exception("Invalid authored storage bench mechanism");
            var rule=ChapterTwoQuestCatalog.Action("KOLIY_MATCH_LETTERS");if(d.letters.Select(l=>l.id).Distinct().Count()!=3||d.archives.Select(a=>a.id).Distinct().Count()!=3||!rule.targets.SequenceEqual(d.letters.Select(l=>l.id))||!rule.options.SequenceEqual(d.archives.Select(a=>a.id))||!rule.solution.SequenceEqual(d.letters.Select(l=>l.archive))||d.letters.Any(l=>string.IsNullOrEmpty(l.body)||l.art<2||l.art>4||!rule.options.Contains(l.archive)))throw new Exception("Invalid authored fictional correspondence bindings");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D BambetliKoliyPaint(int i)=>SampleArchitecture("ChapterTwoMissions/bambetli-koliy-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1/3f-.006f,.494f),160,160);
    }
    public static class BambetliKoliyArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.BambetliKoliyPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    // Only this movable assembly is excluded from static batching;the carved body remains batched.
    public sealed class BambetliBenchVisual:MonoBehaviour
    {
        Transform lid,left,right;GameObject postcard;Vector3 leftHome,rightHome;float angle,leftSlide,rightSlide;
        public float LidAngle=>angle;public float LeftSlide=>leftSlide;public float RightSlide=>rightSlide;
        public void Initialize(Transform seat,Transform leftLatch,Transform rightLatch,GameObject envelope){lid=seat;left=leftLatch;right=rightLatch;postcard=envelope;leftHome=left.localPosition;rightHome=right.localPosition;Apply(true);}
        void LateUpdate()=>Apply(false);
        void Apply(bool immediate)
        {
            if(!lid)return;var data=GameState.Current?.chapterTwo;var p=data?.quests?.FirstOrDefault(q=>q.id=="SIDE_ANDREOLLI_001");bool opened=p?.completed==true&&data.rewards.Contains("DISCOVERY_ANDREOLLI");var values=p?.puzzles?.FirstOrDefault(q=>q.id=="BAMBETLI_OPEN_COMPARTMENT")?.values;bool Out(int i)=>values!=null&&values.Count>i&&values[i]=="out";var rule=BambetliKoliyEvidence.Data.bench;
            angle=immediate?(opened?rule.openAngle:0):Mathf.MoveTowards(angle,opened?rule.openAngle:0,Time.unscaledDeltaTime*150);leftSlide=immediate?(Out(0)?rule.latchTravel:0):Mathf.MoveTowards(leftSlide,Out(0)?rule.latchTravel:0,Time.unscaledDeltaTime*.9f);rightSlide=immediate?(Out(1)?rule.latchTravel:0):Mathf.MoveTowards(rightSlide,Out(1)?rule.latchTravel:0,Time.unscaledDeltaTime*.9f);
            lid.localRotation=Quaternion.Euler(angle,0,0);left.localPosition=leftHome+Vector3.left*leftSlide;right.localPosition=rightHome+Vector3.right*rightSlide;postcard.SetActive(opened);
        }
    }
    public static partial class WorldBuilder
    {
        static void C2StorageBench(Vector3 p)
        {
            C2ContactShadow(p,new Vector2(4.2f,2.3f));C2Group("original fictional carved storage bench",p,()=>{
                var trim=Mat("bench warm carved walnut trim",PixelArt.Hex("a07249"));var dark=Mat("bench deep storage interior",PixelArt.Hex("302924"));var cloth=Mat("bench warm ivory upholstery",PixelArt.Hex("cfbfa0"));var thread=Mat("bench upholstery broad stitching",PixelArt.Hex("a99679"));
                var hitbox=new GameObject("fixed bench body collision");hitbox.transform.SetParent(root,false);var collider=hitbox.AddComponent<BoxCollider>();collider.center=new Vector3(0,.48f,0);collider.size=new Vector3(3.5f,.96f,1.25f);Cube("storage compartment floor",new Vector3(0,.38f,0),new Vector3(3.16f,.10f,1.10f),dark,false);Cube("storage rear wall",new Vector3(0,.67f,.55f),new Vector3(3.2f,.7f,.12f),C2Wood,false);
                Cube("bench carved front apron",new Vector3(0,.66f,-.65f),new Vector3(3.48f,.65f,.14f),C2Wood,false);Cube("bench upper walnut front rim",new Vector3(0,.98f,-.65f),new Vector3(3.55f,.11f,.19f),trim,false);Cube("bench lower walnut front rim",new Vector3(0,.35f,-.65f),new Vector3(3.55f,.10f,.18f),trim,false);
                foreach(int side in new[]{-1,1})
                {
                    Cube("bench side frame",new Vector3(side*1.68f,.64f,0),new Vector3(.13f,.72f,1.30f),C2Wood,false);
                    foreach(float z in new[]{-.65f,.65f}){Cube("bench square turned post",new Vector3(side*1.76f,.81f,z),new Vector3(.18f,1.62f,.18f),C2Wood,false);Carved("bench post broad carved finial",new Vector3(side*1.76f,1.70f,z),new Vector3(.31f,.27f,.31f),trim,root);Cube("bench post brass collar",new Vector3(side*1.76f,1.47f,z),new Vector3(.23f,.07f,.23f),C2Brass,false);}
                    Cube("bench framed inset panel",new Vector3(side*.85f,.66f,-.74f),new Vector3(1.43f,.48f,.035f),dark,false);
                    Limb("broad carved leaf stem",new Vector3(side*.85f-.48f,.48f,-.79f),new Vector3(side*.85f+.40f,.84f,-.79f),.045f,trim,root);
                    for(int i=0;i<5;i++){var leaf=Carved("readable walnut leaf cluster",new Vector3(side*.85f-.30f+i*.16f,.55f+i*.055f,-.79f),new Vector3(.19f,.28f,.07f),trim,root);leaf.transform.localRotation=Quaternion.Euler(0,0,-40+i*8);}
                }
                Cube("bench deep back frame",new Vector3(0,1.52f,.64f),new Vector3(3.45f,.94f,.16f),C2Wood,false);Cube("bench cream tufted back",new Vector3(0,1.55f,.52f),new Vector3(3.11f,.62f,.12f),cloth,false);foreach(float x in new[]{-1f,0,1f}){Cube("bench broad upholstery back seam",new Vector3(x,1.55f,.448f),new Vector3(.025f,.58f,.015f),thread,false);Carved("bench upholstery button",new Vector3(x,1.55f,.43f),new Vector3(.09f,.09f,.025f),trim,root);}
                Cube("bench carved back crown",new Vector3(0,2.02f,.64f),new Vector3(3.61f,.16f,.23f),trim,false);foreach(float x in new[]{-.9f,.9f})Cube("bench brass seat hinge",new Vector3(x,1.04f,.48f),new Vector3(.32f,.065f,.16f),C2Brass,false);
                var dynamic=C2Group("moving bench seat and two latches",Vector3.zero,()=>{});var visual=dynamic.gameObject.AddComponent<BambetliBenchVisual>();Transform seat=null,latchA=null,latchB=null;GameObject envelope=null;var previous=root;root=dynamic;
                seat=C2Group("hinged upholstered seat",new Vector3(0,1.05f,.48f),()=>{Cube("seat walnut underside",new Vector3(0,0,-.55f),new Vector3(3.28f,.09f,1.17f),C2Wood,false);for(int i=0;i<3;i++){Cube("broad cream seat cushion",new Vector3((i-1)*1.05f,.10f,-.55f),new Vector3(1.02f,.14f,1.10f),cloth,false);Cube("cushion front piping",new Vector3((i-1)*1.05f,.15f,-1.10f),new Vector3(.95f,.035f,.025f),thread,false);}});
                latchA=C2Group("left sliding brass latch",new Vector3(-.30f,1.005f,-.73f),()=>{Cube("left broad latch face",Vector3.zero,new Vector3(.32f,.10f,.08f),C2Brass,false);Cube("left latch thumb grip",new Vector3(0,.06f,-.03f),new Vector3(.08f,.12f,.11f),C2Brass,false);});latchB=C2Group("right sliding brass latch",new Vector3(.30f,1.005f,-.73f),()=>{Cube("right broad latch face",Vector3.zero,new Vector3(.32f,.10f,.08f),C2Brass,false);Cube("right latch thumb grip",new Vector3(0,.06f,-.03f),new Vector3(.08f,.12f,.11f),C2Brass,false);});
                envelope=Cube("fictional postcard envelope in storage",new Vector3(0,.45f,-.10f),new Vector3(.84f,.045f,.46f),Mat("bench postcard ivory",PixelArt.Paper),false);Cube("storage front lip",new Vector3(0,.91f,-.55f),new Vector3(3.12f,.16f,.08f),C2Wood,false);root=previous;visual.Initialize(seat,latchA,latchB,envelope);
            });
        }
        static void C2BambetliMissions(){BindMarketMission("map.bambetli.host","bambetli.host");BindMarketMission("map.bambetli.bench","bambetli.bench");}
        static void C2KoliyMissions(){BindMarketMission("map.koliy","koliy.context");}
    }
}
