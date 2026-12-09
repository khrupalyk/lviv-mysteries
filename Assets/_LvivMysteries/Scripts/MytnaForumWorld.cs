using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void C2MytnaMission()=>BindMarketMission("map.mytna","mytna.exercise");
        static void C2ForumMissions()
        {
            for(int i=0;i<3;i++){string copy="map.bookforum.covers."+i,editor="map.bookforum.publisher."+i;BindMarketMission(copy,"forum.copy");GameObject.Find(copy).GetComponent<ChapterTwoMissionTarget>().card=i;BindMarketMission(editor,"forum.editor");GameObject.Find(editor).GetComponent<ChapterTwoMissionTarget>().card=i;}
        }
    }
}
