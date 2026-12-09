using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static class DzygaMissionArt
    {
        static readonly Texture2D[] textures=new Texture2D[4];static readonly Sprite[] sprites=new Sprite[4];static readonly Sprite[] sketches=new Sprite[2];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.DzygaPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
        public static Sprite Sketch(int i)=>sketches[i]?sketches[i]:sketches[i]=UnityEngine.Sprite.Create(PixelArt.DzygaSketch(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public static partial class PixelArt
    {
        public static Texture2D DzygaPaint(int i)=>SampleArchitecture("ChapterTwoMissions/dzyga-atlas-v1",new Rect(i%2*.5f+.003f,i<2?.503f:.003f,.494f,.494f),160,160);
        public static Texture2D DzygaSketch(int i)=>SampleArchitecture("ChapterTwoMissions/dzyga-atlas-v1",new Rect(i==0?.503f:.75f,.003f,.247f,.494f),160,160);
    }

    public static partial class WorldBuilder
    {
        static void C2DzygaMissions()
        {
            BindMarketMission("map.dzyga.curator","dzyga.curator");BindMarketMission("map.gallery.art.1","dzyga.sideframe");GameObject.Find("map.gallery.art.1").GetComponent<WorldAction>().prompt="Оглянути: закрита панель експозиції";
            void Target(string id,string menu,string title,Vector3 pos,int card=-1){var action=C2Inspect(id,"LV_DZYGA",title,"На ескізі — деталь картини. Порівняй його з іншим фрагментом.",pos,2.6f);var t=action.gameObject.AddComponent<ChapterTwoMissionTarget>();t.menu=menu;t.card=card;}
            Target("CH2_INSPECT_EMPTY_FRAME","dzyga.empty","Порожня рама · головна справа",new Vector3(8,0,1));Target("CH2_COLLECT_SKETCH_1","dzyga.sketch","Ескіз із синім пером",new Vector3(-7,0,-3.6f),0);Target("CH2_COLLECT_SKETCH_2","dzyga.sketch","Ескіз віконної перемички",new Vector3(7,0,2.0f),1);
            C2Npc("DZYGA_TALK_ARTIST","LV_DZYGA","Ілля · художник",new Vector3(7,0,-3.3f),2,"Показ твору потребує згоди автора.");BindMarketMission("DZYGA_TALK_ARTIST","dzyga.artist");
            PaintedPanel("original blue feather sketch",new Vector3(-7,1.55f,-2),Quaternion.Euler(-90,0,0),new Vector2(.9f,.9f),DzygaMissionArt.Sketch(0).texture,root);
            Cube("second sketch display stand",new Vector3(7.2f,.6f,3.2f),new Vector3(.8f,1.2f,.65f),C2Wood);PaintedPanel("original amber window sketch",new Vector3(7.2f,1.225f,3.2f),Quaternion.Euler(-90,0,0),new Vector2(.75f,.6f),DzygaMissionArt.Sketch(1).texture,root);
            var frame=GameObject.Find("empty exhibition frame").transform;var wall=UnityEngine.Object.FindObjectsByType<OcclusionPart>().FirstOrDefault(p=>p.name=="plaster wall"&&Mathf.Abs(p.transform.position.x-10)<.1f);if(wall!=null)frame.SetParent(wall.transform,true);
            var displayRoot=new GameObject("solved fictional three-panel collage");displayRoot.transform.SetParent(frame,false);var mainVisual=displayRoot.AddComponent<ChapterTwoRewardVisual>();var paintings=new GameObject("three original upright panels");paintings.transform.SetParent(displayRoot.transform,false);
            for(int i=0;i<3;i++)PaintedPanel("solved original collage panel "+i,frame.TransformPoint(new Vector3((i-1)*.68f,0,.14f)),frame.rotation,new Vector2(.62f,1.1f),DzygaMissionArt.Texture(i),paintings.transform);
            mainVisual.Initialize("CH2_PAGE_C",paintings);
            var cover=GameObject.Find("original illustration Dzyga original work 1");if(cover==null)throw new InvalidOperationException("Dzyga exhibition panel source missing");var sideRoot=new GameObject("permitted fictional exhibition layer");sideRoot.transform.SetParent(root,false);cover.transform.SetParent(sideRoot.transform,true);cover.GetComponent<Renderer>().sharedMaterial=Mat("Dzyga temporary walnut cover",Color.white,PixelArt.CarvedWalnut());
            var sideVisual=sideRoot.AddComponent<ChapterTwoRewardVisual>();var painting=new GameObject("original blue bird permission reveal");painting.transform.SetParent(sideRoot.transform,false);PaintedPanel("original blue bird at amber window",cover.transform.position,cover.transform.rotation,new Vector2(2.15f,2.4f),DzygaMissionArt.Texture(3),painting.transform);sideVisual.Initialize("DISCOVERY_DZYGA",painting,cover);
        }
    }
}
