using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{

    public static class MarketMissionArt
    {
        static readonly Texture2D[] textures=new Texture2D[4];static readonly Sprite[] sprites=new Sprite[4];
        public static Texture2D Texture(int index)=>textures[index]?textures[index]:textures[index]=PixelArt.SampleMarket(index);
        public static Sprite Sprite(int index)=>sprites[index]?sprites[index]:sprites[index]=UnityEngine.Sprite.Create(Texture(index),new Rect(0,0,160,160),Vector2.one*.5f,100);
        public static Texture2D Background(string id)=>id=="roofs"?PixelArt.ChapterPaint(4):id=="arcades"?PixelArt.ChapterPaint(7):Texture(3);
    }
    public static partial class PixelArt
    {
        public static Texture2D SampleMarket(int i)=>SampleArchitecture("ChapterTwoMissions/market-atlas-v1",new Rect(i%2*.5f+.003f,i<2?.503f:.003f,.494f,.494f),160,160);
    }
    public static partial class WorldBuilder
    {
        static void BindMarketMission(string objectName,string menu)
        {
            var obj=GameObject.Find(objectName);if(!obj)throw new InvalidOperationException("Market mission source target missing: "+objectName);var target=obj.AddComponent<ChapterTwoMissionTarget>();target.menu=menu;
        }
        static void C2MarketMissions(List<Vector3> stalls)
        {
            BindMarketMission("map.bookseller.0","seller");BindMarketMission("map.bookseller.1","editions");BindMarketMission("map.bookseller.2","photographer");
            var ids=new[]{"CH2_INSPECT_COVER_A","CH2_INSPECT_COVER_B","CH2_INSPECT_COVER_C"};
            for(int i=0;i<3;i++){
                int card=i,stall=1+i*4;float yaw=stall%2==0?0:90;var rotation=Quaternion.Euler(0,yaw,0);var pos=stalls[stall]+rotation*new Vector3(0,0,-1.7f);
                C2Group("Original mission book cradle "+i,pos,()=>{
                    Cube("book cradle walnut pedestal",new Vector3(0,.6f,0),new Vector3(1.3f,1.2f,.65f),C2Wood,true);Cube("book cradle ivory edge",new Vector3(0,1.18f,0),new Vector3(1.5f,.12f,.8f),C2Stone,false);
                    Cube("mission book thick page block",new Vector3(0,1.8f,0),new Vector3(.98f,1.14f,.2f),Mat("mission ivory book pages",PixelArt.Paper),false);
                    PaintedPanel("original mission cover "+card,new Vector3(0,1.8f,-.13f),Quaternion.Euler(0,180,0),new Vector2(1.04f,1.2f),MarketMissionArt.Texture(card),root);
                    Cube("book brass ledge",new Vector3(0,1.19f,-.12f),new Vector3(1.3f,.09f,.24f),C2Brass,false);
                },yaw);
                var action=Action(ids[i],ActionKind.Chapter,"Оглянути обкладинку: "+ChapterTwoQuestCatalog.Rules.cards[i].title,pos+rotation*Vector3.back*1.6f,2.5f);var lm=action.gameObject.AddComponent<LMInteractable>();lm.actionId=ids[i];lm.displayName=action.prompt;lm.interactRange=2.5f;var target=action.gameObject.AddComponent<ChapterTwoMissionTarget>();target.menu="cover";target.card=i;
            }
            C2Group("Original fictional market photographer camera",stalls[8]+new Vector3(2.3f,0,-1.4f),()=>{
                var body=Cube("vintage walnut camera body",new Vector3(0,1.9f,0),new Vector3(.85f,.6f,.65f),C2Wood,false);Cube("vintage camera brass lens plate",new Vector3(0,1.9f,-.35f),new Vector3(.58f,.48f,.08f),C2Brass,false);var lens=Profile("vintage camera original lens",new Vector3(0,1.9f,-.4f),new[]{new Vector2(.2f,0),new Vector2(.2f,.28f)},C2Dark,root,12);lens.transform.localRotation=Quaternion.Euler(-90,0,0);foreach(int side in new[]{-1,1})Limb("camera tripod side leg",new Vector3(0,1.6f,0),new Vector3(side*.65f,.1f,.3f),.09f,C2Dark,root);Limb("camera tripod front leg",new Vector3(0,1.6f,0),new Vector3(0,.1f,-.65f),.09f,C2Dark,root);C2BookStack(new Vector3(1,0,.5f),3);
            });
            C2MarketLion(stalls[2]);
        }
    }
}
