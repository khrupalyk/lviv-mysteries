using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    public sealed class ArsenalBoardVisual:MonoBehaviour
    {
        public Transform[] pieces;
        float next;int previousHash=int.MinValue;
        void Update(){if(Time.unscaledTime<next)return;next=Time.unscaledTime+.15f;Refresh();}
        public void Refresh()
        {
            if(pieces==null||pieces.Length!=5)return;var state=GameState.Current?.chapterTwo?.quests?.FirstOrDefault(q=>q.id=="ARSENAL_WALLS");var puzzle=state?.puzzles?.FirstOrDefault(p=>p.id=="ARSENAL_FIT_WALLS");int hash=state?.completed==true?197:13;
            foreach(var value in puzzle?.values?.AsEnumerable()??Enumerable.Empty<string>())hash=unchecked(hash*31+(value?.GetHashCode()??0));if(hash==previousHash)return;previousHash=hash;
            for(int i=0;i<5;i++)
            {
                var pose=ArsenalBoimEvidence.Pose(puzzle,i);if(state?.completed==true&&!pose.placed){var d=ArsenalBoimEvidence.Data.pieces[i];pose=new ArsenalPiecePose{placed=true,x=d.x,z=d.z,rotation=d.rotation};}
                pieces[i].localPosition=pose.placed?new Vector3((pose.x-6)*.20f,1.15f,(pose.z-4)*.14f):new Vector3(-1.04f+i*.52f,1.15f,.57f);
                pieces[i].localRotation=Quaternion.Euler(0,-pose.rotation,0);
            }
        }
    }
    public static partial class WorldBuilder
    {
        static void BindArsenalBoim(string id,string menu,int card=-1)
        {
            BindMarketMission(id,menu);GameObject.Find(id).GetComponent<ChapterTwoMissionTarget>().card=card;
        }
        static void ArsenalMovingBoard()
        {
            var group=C2Group("Five movable fictional wall-plan pieces",Vector3.zero,()=>{});var visual=group.gameObject.AddComponent<ArsenalBoardVisual>();visual.pieces=new Transform[5];var before=root;root=group;
            for(int i=0;i<5;i++)
            {
                int index=i;visual.pieces[i]=C2Group("Authored board piece "+i,Vector3.zero,()=>{
                    var stone=ArsenalStone;void Bar(Vector3 pos,Vector3 scale)=>Cube("miniature stone wall",pos,scale,stone,false);
                    if(index==2){Bar(new Vector3(.1f,.06f,0),new Vector3(.4f,.12f,.09f));Bar(new Vector3(0,.06f,.1f),new Vector3(.09f,.12f,.4f));}
                    else
                    {
                        Bar(Vector3.up*.06f,new Vector3(.56f,.12f,.1f));for(int c=0;c<4;c++)Bar(new Vector3(-.21f+c*.14f,.15f,0),new Vector3(.08f,.08f,.1f));
                        if(index==0)foreach(int side in new[]{-1,1})Bar(new Vector3(side*.25f,.13f,0),new Vector3(.14f,.26f,.16f));
                        if(index==1)Profile("round miniature tower",new Vector3(-.25f,0,0),new[]{new Vector2(.11f,0),new Vector2(.11f,.26f)},stone,root,12);
                        if(index==4){Bar(new Vector3(0,.2f,0),new Vector3(.58f,.08f,.19f));Cube("miniature terracotta roof",new Vector3(0,.25f,0),new Vector3(.6f,.05f,.22f),Mat("Original miniature roof",PixelArt.Hex("a76543")),false);}
                    }
                });
            }
            root=before;visual.Refresh();
        }
        static void C2ArsenalMissions()
        {
            BindArsenalBoim("map.arsenal.guide","arsenal.guide");BindArsenalBoim("map.arsenal.plan","arsenal.board");BindArsenalBoim("map.arsenal.relief","arsenal.piece",3);
            var positions=new[]{new Vector3(-6,0,-3),new Vector3(-1,0,-3),new Vector3(-6,0,2.6f),Vector3.zero,new Vector3(2,0,-3)};
            foreach(int i in new[]{0,1,2,4})
            {
                int index=i;var position=positions[i];C2Group("Original fictional wall-fragment evidence stand "+i,position,()=>{
                    Cube("walnut evidence stand",new Vector3(0,.55f,0),new Vector3(1.2f,1.1f,.6f),C2Wood,true);Cube("evidence stand stone ledge",new Vector3(0,1.1f,0),new Vector3(1.35f,.12f,.78f),C2Stone,false);
                    PaintedPanel("original wall-fragment card "+index,new Vector3(0,1.65f,-.04f),Quaternion.Euler(0,180,0),new Vector2(1.02f,1.08f),ArsenalBoimArt.Texture(index),root);
                });
                var piece=ArsenalBoimEvidence.Data.pieces[i];string id="map.arsenal.piece."+i;C2Inspect(id,"LV_ARSENAL",piece.name+" · навчальна картка",piece.clue,position+Vector3.back*1.15f,2.4f);BindArsenalBoim(id,"arsenal.piece",i);
            }
        }
        static void C2BoimMissions()
        {
            BindArsenalBoim("map.boim.portal","boim.context");for(int i=0;i<3;i++)BindArsenalBoim(ArsenalBoimEvidence.Data.features[i].target,"boim.feature",i);
        }
    }
}
