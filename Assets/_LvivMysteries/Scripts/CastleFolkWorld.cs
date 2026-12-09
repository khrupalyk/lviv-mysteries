using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void BindCastleFolk(string id,string menu,int card=-1)
        {
            BindMarketMission(id,menu);GameObject.Find(id).GetComponent<ChapterTwoMissionTarget>().card=card;
        }
        static void C2CastleMissions()
        {
            BindCastleFolk("map.highcastle.history","castle.evidence",0);BindCastleFolk("map.highcastle.ruin","castle.evidence",1);BindCastleFolk("map.highcastle.panorama","castle.evidence",2);
            var board=GameObject.Find("HighCastle original history board");if(board)PaintedPanel("Original fictional old-castle study;not a historical reconstruction",new Vector3(1.6f,1.25f,-.18f),Quaternion.Euler(0,180,0),new Vector2(1,1),CastleFolkArt.Texture(5),board.transform);
        }
        static void C2FolkMissions()
        {
            BindCastleFolk("map.folk.keeper","folk.keeper");
            for(int i=0;i<5;i++)
            {
                int index=i;string id="map.folk.house."+i;BindCastleFolk(id,"folk.scrap",i);var action=GameObject.Find(id).transform;var target=action.position;var stand=i<4?new Vector3(target.x,0,(i<2?-25.4f:6)-2.2f):new Vector3(target.x+2.4f,0,target.z);if(i<4)action.position=stand+new Vector3(0,.05f,.9f);
                C2Group("Fictional letter and game-stamp stand "+i,stand,()=>{
                    Cube("letter stand walnut base",new Vector3(0,.5f,0),new Vector3(.9f,1,.6f),C2Wood,true);
                    PaintedPanel("original fictional letter scrap "+index,new Vector3(0,1.45f,-.04f),Quaternion.Euler(0,180,0),new Vector2(.9f,.9f),CastleFolkArt.Texture(index),root);
                    Cube("fictional game-stamp plaque",new Vector3(0,.88f,-.33f),new Vector3(.72f,.38f,.04f),Mat("Folk game-stamp paper",PixelArt.Paper),false);
                    foreach(var path in FolkGameMarks.Paths(index))for(int j=1;j<path.Length;j++)Limb("invented game mark",new Vector3(path[j-1].x*.20f,.88f+path[j-1].y*.20f,-.36f),new Vector3(path[j].x*.20f,.88f+path[j].y*.20f,-.36f),.025f,C2Dark,root);
                });
            }
        }
    }
}
