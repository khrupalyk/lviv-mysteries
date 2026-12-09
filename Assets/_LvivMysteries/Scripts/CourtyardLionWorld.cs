using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static class CourtyardLionArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.CourtyardLionPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public static partial class PixelArt
    {
        public static Texture2D CourtyardLionPaint(int i)=>SampleArchitecture("ChapterTwoMissions/courtyard-lions-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1/3f-.006f,.494f),160,160);
    }
    public static partial class WorldBuilder
    {
        static void LionTarget(int index,string place,Vector3 p,float range=2.2f)
        {
            var a=C2Inspect("LION_PHOTO_"+(index+1).ToString("00"),place,"Лев · фотомаршрут","П’ять окремих мотивів нашого маршруту, не повний перелік левів Львова.",p,range);var t=a.gameObject.AddComponent<ChapterTwoMissionTarget>();t.menu="courtyard.lion";t.card=index;
        }
        static void C2CourtyardMissions()
        {
            BindMarketMission("map.courtyard","courtyard.viewpoint");LionTarget(0,"LV_ITALIAN_COURTYARD",new Vector3(-7,0,.4f));
            for(int i=0;i<3;i++)
            {
                var p=new Vector3(-1.5f+i*1.5f,.09f,4.3f);var color=i==0?PixelArt.Gold:i==1?PixelArt.Hex("7c997c"):PixelArt.Hex("ad654e");var material=Mat("fictional removable floor marker "+i,color);
                // Noncolliding game markers do not alter the clear ground-floor circulation.
                foreach(int side in new[]{-1,1}){var bar=Cube("fictional arc alignment floor mark",p+new Vector3(side*.27f,0,0),new Vector3(.10f,.025f,.7f),material,false);bar.transform.rotation=Quaternion.Euler(0,(i-1)*30,0);}
                Cube("fictional marker crown",p+Vector3.forward*.31f,new Vector3(.65f,.025f,.10f),material,false);
            }
        }
        static void C2TownHallLion(Transform entrance)=>LionTarget(1,"townhall",entrance.TransformPoint(new Vector3(-2.8f,0,-3.0f)),2.1f);
        static void LionBody(Material material,Material shadow,bool standing)
        {
            Carved("original lion torso",new Vector3(0,.6f,.1f),new Vector3(.48f,.58f,.8f),material,root);Carved("original lion head",new Vector3(0,1.02f,-.22f),new Vector3(.52f,.5f,.47f),material,root);
            for(int i=0;i<10;i++){float a=i*Mathf.PI/5;Carved("broad carved mane cluster",new Vector3(Mathf.Cos(a)*.29f,1.03f+Mathf.Sin(a)*.30f,-.08f),new Vector3(.22f,.26f,.26f),material,root);}
            Carved("lion muzzle",new Vector3(0,.93f,-.48f),new Vector3(.28f,.18f,.23f),material,root);Carved("lion triangular nose",new Vector3(0,.99f,-.61f),new Vector3(.13f,.08f,.05f),shadow,root);
            foreach(int side in new[]{-1,1}){Carved("lion dark eye",new Vector3(side*.15f,1.10f,-.45f),new Vector3(.07f,.065f,.04f),shadow,root);Limb("lion sculpted front leg",new Vector3(side*.2f,.69f,-.21f),new Vector3(side*.2f,standing&&side==1?.74f:.22f,standing&&side==1?-.61f:-.38f),.12f,material,root);Carved("lion broad forepaw",new Vector3(side*.2f,standing&&side==1?.74f:.2f,standing&&side==1?-.65f:-.43f),new Vector3(.2f,.13f,.29f),material,root);Carved("lion rear haunch",new Vector3(side*.2f,.28f,.38f),new Vector3(.23f,.37f,.35f),material,root);}
            Limb("lion curved tail lower",new Vector3(.08f,.55f,.49f),new Vector3(.2f,.72f,.81f),.08f,material,root);Limb("lion curved tail upper",new Vector3(.2f,.72f,.81f),new Vector3(.05f,.91f,.77f),.08f,material,root);Carved("lion tail tuft",new Vector3(.04f,.91f,.77f),new Vector3(.17f,.17f,.16f),material,root);
        }
        static void C2MarketLion(Vector3 table)
        {
            var p=table+new Vector3(.85f,1.18f,.25f);C2Group("original market walnut lion bookend",p,()=>{Cube("bookend broad walnut base",new Vector3(.1f,.035f,0),new Vector3(1.05f,.07f,.9f),C2Wood,false);LionBody(C2Wood,C2Dark,false);Cube("original burgundy book beside lion",new Vector3(.43f,.38f,-.15f),new Vector3(.23f,.72f,.56f),Mat("lion book burgundy",PixelArt.Hex("7b3f40")),false);foreach(float y in new[]{.18f,.55f})Cube("bookend brass binding band",new Vector3(.43f,y,-.44f),new Vector3(.25f,.045f,.025f),C2Brass,false);});LionTarget(2,"LV_FEDOROV_MARKET",table+new Vector3(.85f,0,-1.6f),2.0f);
        }
        static void C2BambetliLion()
        {
            var relief=C2Group("original cafe lion medallion",new Vector3(5.6f,3.35f,6.65f),()=>{
                var shade=Mat("medallion carved shadow",PixelArt.Hex("49362a"));Profile("wooden circular medallion rim",Vector3.zero,new[]{new Vector2(.7f,0),new Vector2(.7f,.1f),new Vector2(.61f,.18f)},C2Wood,root,18).transform.localRotation=Quaternion.Euler(-90,0,0);
                Carved("medallion face",new Vector3(0,0,-.15f),new Vector3(.65f,.7f,.17f),C2Wood,root);for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Carved("medallion broad mane",new Vector3(Mathf.Cos(a)*.40f,Mathf.Sin(a)*.42f,-.12f),new Vector3(.28f,.27f,.18f),C2Wood,root);}
                foreach(int side in new[]{-1,1})Carved("medallion eye",new Vector3(side*.15f,.1f,-.27f),new Vector3(.07f,.06f,.04f),shade,root);Carved("medallion muzzle",new Vector3(0,-.14f,-.25f),new Vector3(.28f,.19f,.12f),C2Wood,root);Carved("medallion nose",new Vector3(0,-.07f,-.33f),new Vector3(.13f,.09f,.04f),shade,root);
                for(int i=0;i<4;i++){var leaf=Carved("asymmetric medallion leaf",new Vector3(-.59f-i*.035f,-.35f+i*.22f,-.04f),new Vector3(.25f,.36f,.12f),C2Wood,root);leaf.transform.localRotation=Quaternion.Euler(0,0,-40+i*9);}
                PaintedPanel("original pixel-painted lion medallion face",new Vector3(0,0,-.40f),Quaternion.Euler(0,180,0),new Vector2(1.2f,1.2f),CourtyardLionArt.Texture(4),root);
            });var wall=UnityEngine.Object.FindObjectsByType<OcclusionPart>().FirstOrDefault(w=>w.name=="plaster wall"&&Mathf.Abs(w.transform.position.z-7)<.1f&&Mathf.Abs(w.transform.position.x)<.1f);if(wall!=null)relief.SetParent(wall.transform,true);LionTarget(3,"LV_ANDREOLLI",new Vector3(5.8f,0,3.5f),1.9f);
        }
        static void C2OperaLion(Vector3 front,Quaternion facing)
        {
            var p=front+facing*new Vector3(-17,0,36);C2Group("original fictional copper lion display",p,()=>{Cube("copper lion display stone plinth",new Vector3(0,.47f,0),new Vector3(1.6f,.94f,1.4f),C2Stone,false);var model=C2Group("copper lion standing silhouette",Vector3.up*.94f,()=>LionBody(C2Brass,C2Dark,true));model.localScale=Vector3.one*.8f;},facing.eulerAngles.y);LionTarget(4,"LV_OPERA",p+facing*Vector3.back*1.8f,2.0f);
        }
    }
}
