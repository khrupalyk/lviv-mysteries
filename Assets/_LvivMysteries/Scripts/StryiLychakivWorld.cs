using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void BindStryiLychakiv(string id,string menu,int card=-1)
        {
            BindMarketMission(id,menu);GameObject.Find(id).GetComponent<ChapterTwoMissionTarget>().card=card;
        }
        static void C2StryiMissions()
        {
            BindStryiLychakiv("map.park.gardener","stryi.gardener");
            for(int i=0;i<3;i++)
            {
                BindStryiLychakiv("map.park.plant."+i,"stryi.plant",i);int index=i;
                C2Group("Fictional botany sample marker "+i,StryiskyiParkMap.Specimens[i]+new Vector3(1.3f,0,0),()=>{
                    Cube("botany marker small timber post",new Vector3(0,.45f,0),new Vector3(.10f,.9f,.10f),C2Wood,false);
                    Cube("botany marker original cream plaque",new Vector3(0,.9f,0),new Vector3(.65f,.34f,.06f),Mat("Botany marker paper",PixelArt.Paper),false);
                    for(int n=0;n<=index;n++)Cube("shape-only sample count",new Vector3((n-index/2f)*.15f,.9f,-.045f),new Vector3(.055f,.19f,.035f),C2Dark,false);
                });
            }
        }
        static void C2LychakivMissions()
        {
            BindStryiLychakiv("map.lychakiv.archivist","lych.archivist");BindStryiLychakiv("map.lychakiv.archive.context","lych.context");BindStryiLychakiv("map.lychakiv.letters","lych.bundle");
            for(int i=0;i<4;i++)BindStryiLychakiv("map.lychakiv.illustration."+i,"lych.letter",i);
        }
    }
}
