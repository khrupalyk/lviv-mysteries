using UnityEngine;
namespace LvivMysteries
{
    public static class VirmenkaMissionArt
    {
        static readonly Texture2D[] textures=new Texture2D[4];static readonly Sprite[] sprites=new Sprite[4];
        public static Texture2D Texture(int index)=>textures[index]?textures[index]:textures[index]=PixelArt.VirmenkaPaint(index);
        public static Sprite Sprite(int index)=>sprites[index]?sprites[index]:sprites[index]=UnityEngine.Sprite.Create(Texture(index),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public static partial class PixelArt
    {
        public static Texture2D VirmenkaPaint(int index)=>SampleArchitecture("ChapterTwoMissions/virmenka-atlas-v1",new Rect(index%2*.5f+.003f,index<2?.503f:.003f,.494f,.494f),160,160);
    }
    public static partial class WorldBuilder
    {
        static void C2VirmenkaMissions()
        {
            BindMarketMission("map.virmenka.barista","virmenka.barista");BindMarketMission("map.virmenka.regular","virmenka.regular");BindMarketMission("map.virmenka.photos","virmenka.photos");
            var station=C2Inspect("COFFEE_START","LV_VIRMENKA","Пісочна кава · окрема вправа","Зігрій каву в зеленій смузі й відміряй час настоювання.",new Vector3(-5.5f,0,1.65f),2.5f);var target=station.gameObject.AddComponent<ChapterTwoMissionTarget>();target.menu="virmenka.sand";
            C2Group("fictional sand heat dial",new Vector3(-4.8f,1.85f,3.5f),()=>{
                Cube("brass dial pedestal",new Vector3(0,.12f,0),new Vector3(.7f,.24f,.6f),C2Brass,false);
                var dial=Cube("sage game heat gauge",new Vector3(0,.4f,-.12f),new Vector3(.65f,.48f,.13f),Mat("fictional sage gauge",PixelArt.Hex("6d8870")),false);dial.transform.localRotation=Quaternion.Euler(-15,0,0);
                Limb("large gauge pointer",new Vector3(0,.4f,-.2f),new Vector3(.18f,.52f,-.2f),.04f,C2Dark,root);
            });
        }
    }
}
