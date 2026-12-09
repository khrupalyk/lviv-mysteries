using UnityEngine;
namespace LvivMysteries
{
    public static class OperaMissionArt
    {
        static readonly Texture2D[] textures=new Texture2D[4];static readonly Sprite[] sprites=new Sprite[4];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.OperaTheme(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public static partial class PixelArt
    {
        public static Texture2D OperaTheme(int i)=>SampleArchitecture("ChapterTwoMissions/opera-atlas-v1",new Rect(i%2*.5f+.003f,i<2?.503f:.003f,.494f,.494f),160,160);
    }
    public static partial class WorldBuilder
    {
        static void C2OperaMissions(Vector3 front,Quaternion facing)
        {
            BindMarketMission("map.opera","opera.plaque");
            C2OperaLion(front,facing);
            for(int i=0;i<4;i++)
            {
                var p=front+facing*new Vector3(-6+i*4,0,31.2f);string id="CH2_OBSERVE_STRAND_"+(i+1);
                var action=C2Inspect(id,"LV_OPERA","Смуга "+(i+1)+" · покажчик теми","Оригінальна ілюстрація теми. Смуги стилізовані; це не копія міського коду Морзе.",p,2.1f);var t=action.gameObject.AddComponent<ChapterTwoMissionTarget>();t.menu="opera.strand";t.card=i;
                // Low plaques sit outside the nozzle grid and never obstruct the accessible walking route.
                Cube("fictional Opera theme plaque plinth",p+Vector3.up*.2f,new Vector3(1.15f,.4f,.8f),C2Stone,false);
                PaintedPanel("original Opera theme illustration "+i,p+Vector3.up*.415f,facing*Quaternion.Euler(-90,0,0),new Vector2(1.05f,.72f),OperaMissionArt.Texture(i),root);
            }
        }
    }
}
