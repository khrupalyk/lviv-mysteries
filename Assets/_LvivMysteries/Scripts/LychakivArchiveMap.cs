using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class LychakivArchiveDetails
    {
        public DistrictPoint gate,outside,arrival,townGate,townReturn;
        public GeoRing[] cemeteryRings,cemeteryHoles;
        public string[] suppressGenericBuildings;
        public float yaw,transferLengthMetres;
        public float[] approach;
        public string sourceGate,sourceBoundary,fiction;
    }
    public static class LychakivArchiveMap
    {
        public const string Scene="LychakivArchive",Area="LychakivApproach",Location="LV_LYCHAKIV";
        static LychakivArchiveDetails details;
        public static LychakivArchiveDetails Details=>details??=JsonUtility.FromJson<LychakivArchiveDetails>(Resources.Load<TextAsset>("ChapterTwo/lychakiv_details").text);
        public static bool InsideCemetery(float x,float z)=>StryiskyiParkMap.Contains(Details.cemeteryRings,x,z)&&!StryiskyiParkMap.Contains(Details.cemeteryHoles,x,z);
        public static void RecoverApproach(SaveData save)
        {
            if(save.scene!=Area||!InsideCemetery(save.x,save.z))return;
            var p=Details.outside;save.x=p.x;save.y=p.y;save.z=p.z;save.positionHasHeight=true;save.spawnId="ch2.lv_lychakiv";
        }
        public static readonly Vector3[] Displays={new(-6,0,-3.5f),new(6,0,-3.5f),new(-7,0,4),new(7,0,4)};
        public static readonly string[] Titles={"Майстерня друкаря","Родинна зустріч · ілюстрація до справи","Уявна міська вулиця","Лампа й листи"};
    }
    public static partial class PixelArt
    {
        static readonly Texture2D[] archiveTiles=new Texture2D[6],archiveIllustrations=new Texture2D[4];
        public static Texture2D ArchiveTile(int i)
        {
            if(archiveTiles[i])return archiveTiles[i];
            var t=SampleArchitecture("ChapterTwo/lychakiv-material-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1f/3-.006f,.494f),96,96);t.wrapMode=TextureWrapMode.Repeat;return archiveTiles[i]=t;
        }
        public static Texture2D ArchiveIllustration(int i)=>archiveIllustrations[i]?archiveIllustrations[i]:archiveIllustrations[i]=SampleArchitecture("ChapterTwo/lychakiv-illustration-atlas-v1",new Rect(i%2*.5f+.003f,i<2?.503f:.003f,.494f,.494f),160,160);
    }
}
