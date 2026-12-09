using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class DistrictPoint {public float x,y,z;public Vector3 Position=>new(x,y,z);}
    [Serializable] public class FolkMuseumDetails
    {
        public DistrictPoint gate,outside,arrival,townGate,townReturn;public GeoRing[] museumRings;public float yaw,transferLengthMetres;public float[] approach;public string[] suppressGenericBuildings;public string referenceAlias,sourceGate,sourceBoundary,fiction;
    }
    public static class FolkMuseumMap
    {
        public const string Scene="FolkMuseum",Area="MuseumApproach",Location="LV_SHEVCHENKIVSKYI";
        static FolkMuseumDetails details;
        public static FolkMuseumDetails Details=>details??=JsonUtility.FromJson<FolkMuseumDetails>(Resources.Load<TextAsset>("ChapterTwo/folk_museum_details").text);
        public static bool InsideMuseum(float x,float z)
        {
            foreach(var ring in Details.museumRings){bool inside=false;var p=ring.points;for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;if((p[i+1]>z)!=(p[j+1]>z)&&x<(p[j]-p[i])*(z-p[i+1])/(p[j+1]-p[i+1])+p[i])inside=!inside;}if(inside)return true;}return false;
        }
        public static void RecoverApproach(SaveData s)
        {
            if(s.scene!=Area||!InsideMuseum(s.x,s.z)||Vector2.Distance(new Vector2(s.x,s.z),new Vector2(Details.gate.x,Details.gate.z))<8)return;
            var p=Details.outside;s.x=p.x;s.y=p.y;s.z=p.z;s.positionHasHeight=true;s.spawnId="ch2.lv_shevchenkivskyi";
        }
        public static readonly Vector3[] Houses={new(-19,0,-17),new(19,0,-17),new(-19,0,14),new(19,0,14),new(0,0,40)};
        public static readonly string[] Regions={"Бойківщина","Гуцульщина","Лемківщина","Покуття","Полісся"};
        public static readonly string[] Notes={
            "Двосхилий ґонтовий дах і різьблена галерейка цієї авторської хати натхнені музейними описами бойківського житла. Це ігровий зразок, а не копія чи точне розташування експоната.",
            "Низькі господарські прибудови огортають головний зруб. Такий захисний силует описано для хати із Замаґори. Ця садиба, різьблення та її розміщення створені для гри.",
            "Довгий об’єм поєднує житлову та господарську частини. Світлі обрамлення й дерев’яні площини допомагають розрізнити їх. Це умовний авторський зразок, не обмір музейної садиби.",
            "Світлі глиняні стіни, кам’яний підмурівок і солом’яна покрівля поєднані в оригінальній ігровій хаті. Музейні описи Покуття пояснюють використання дерева, глини та соломи.",
            "Відкритий зруб, простий дах і невелика господарська споруда формують цей авторський зразок. Дерев’яне будівництво є важливою частиною музейного опису Полісся. План та орнаменти тут вигадані."};
    }
    public sealed class FolkHouseMarker:MonoBehaviour {public int index;public string region;}
}
