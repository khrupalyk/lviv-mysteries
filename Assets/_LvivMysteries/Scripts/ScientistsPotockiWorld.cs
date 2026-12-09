using UnityEngine;

namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void BindScientistsPotocki(string id,string menu,int card=-1)
        {
            BindMarketMission(id,menu);
            GameObject.Find(id).GetComponent<ChapterTwoMissionTarget>().card=card;
        }
        static void C2ScientistsMissions()
        {
            BindScientistsPotocki("map.scientists.host","scientists.witness",0);
            // Both visitors stand at the landing/gallery edges, outside the stair circulation.
            C2Npc("map.scientists.witness.1","LV_SCIENTISTS","Мирослав · сценограф",new Vector3(1.15f,2.1f,3.7f),2,"Учасник демонстрації паперових знаків.");
            C2Npc("map.scientists.witness.2","LV_SCIENTISTS","Данило · відвідувач",new Vector3(10.25f,4.6f,4.8f),3,"Учасник демонстрації паперових знаків.");
            BindScientistsPotocki("map.scientists.witness.1","scientists.witness",1);
            BindScientistsPotocki("map.scientists.witness.2","scientists.witness",2);
            BindScientistsPotocki("map.scientists.mirror","scientists.mirror");
        }
        static void C2PotockiMissions()
        {
            BindScientistsPotocki("map.potocki.curator","potocki.curator");
            BindScientistsPotocki("map.potocki.art.0","potocki.painting");
            for(int i=0;i<3;i++)
            {
                int index=i;var position=new Vector3(-6+i*6,0,4);
                C2Group("Original fictional provenance catalog stand "+i,position,()=>{
                    Cube("Catalog stand carved walnut pedestal",new Vector3(0,.58f,0),new Vector3(1.2f,1.16f,.6f),C2Wood,true);
                    Cube("Catalog stand ivory ledge",new Vector3(0,1.16f,0),new Vector3(1.4f,.12f,.8f),C2Stone,false);
                    Cube("Catalog thick paper backing",new Vector3(0,1.72f,0),new Vector3(.98f,1.12f,.15f),Mat("Catalog original ivory",PixelArt.Paper),false);
                    PaintedPanel("Original illustrated artist catalog "+index,new Vector3(0,1.72f,-.09f),Quaternion.Euler(0,180,0),new Vector2(1.04f,1.18f),ScientistsPotockiArt.Texture(index+3),root);
                    Cube("Catalog brass lower clip",new Vector3(0,1.18f,-.1f),new Vector3(.9f,.08f,.16f),C2Brass,false);
                });
                var card=ScientistsPotockiEvidence.Data.catalogs[i];string id="map.potocki.catalog."+i;
                C2Inspect(id,"LV_POTOCKI","Каталог до справи · "+card.number,card.text,position+Vector3.back*1.35f,2.5f);
                BindScientistsPotocki(id,"potocki.catalog",i);
            }
        }
    }
}
