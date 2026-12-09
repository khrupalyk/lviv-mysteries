// Authoring draft outside Assets; not compiled, registered or playable.
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void ArsenalArmor(Vector3 p,int variant)
        {
            C2Group("Original static museum armor "+variant,p,()=>{
                var iron=Mat("Arsenal aged steel",PixelArt.Hex("747d81"));var dark=Mat("Arsenal recessed steel",PixelArt.Hex("404b52"));var edge=Mat("Arsenal polished plate edges",PixelArt.Hex("a6adab"));var leather=Mat("Arsenal aged display leather",PixelArt.Hex("6d5143"));
                C2ContactShadow(Vector3.zero,new Vector2(1.8f,1.6f));Cube("armor walnut plinth",Vector3.up*.12f,new Vector3(1.15f,.24f,1.05f),C2Wood,true);
                Profile("neutral museum support",Vector3.up*.24f,new[]{new Vector2(.055f,0),new Vector2(.055f,1.55f)},dark,root,8);
                Carved("curved steel breastplate",new Vector3(0,1.48f,0),new Vector3(.7f,.86f,.42f),iron,root);
                for(int side=-1;side<=1;side+=2){
                    Carved("armor broad shoulder plate",new Vector3(side*.42f,1.72f,0),new Vector3(.4f,.3f,.47f),iron,root);
                    for(int band=0;band<3;band++)Carved("overlapping arm lames",new Vector3(side*(.45f+band*.025f),1.51f-band*.16f,.01f),new Vector3(.26f,.22f,.28f),band%2==0?iron:dark,root);
                    Carved("museum elbow guard",new Vector3(side*.5f,.98f,.02f),new Vector3(.32f,.26f,.32f),iron,root);
                }
                for(int layer=0;layer<3;layer++)Profile("overlapping fauld plate",new Vector3(0,1.0f-layer*.13f,0),new[]{new Vector2(.31f+layer*.025f,0),new Vector2(.34f+layer*.025f,.13f)},layer%2==0?iron:dark,root,12);
                Cube("armor narrow belt",new Vector3(0,1.08f,-.21f),new Vector3(.58f,.09f,.045f),leather,false);
                Limb("breastplate central raised line",new Vector3(0,1.13f,-.235f),new Vector3(0,1.84f,-.22f),.035f,edge,root);
                Profile("original helmet silhouette",new Vector3(0,1.97f,0),new[]{new Vector2(.24f,0),new Vector2(.25f,.2f),new Vector2(.21f,.4f),new Vector2(.12f,.5f),new Vector2(.02f,.53f)},iron,root,12);
                Cube("helmet readable visor slit",new Vector3(0,2.17f,-.24f),new Vector3(.35f,.075f,.04f),dark,false);
                if(variant==1)Limb("helmet original raised crest",new Vector3(0,2.45f,.16f),new Vector3(0,2.52f,-.12f),.09f,edge,root);
                if(variant==2){foreach(int side in new[]{-1,1})Limb("open helmet cheek guard",new Vector3(side*.18f,2.1f,-.13f),new Vector3(side*.21f,1.96f,-.16f),.1f,dark,root);}
                Cube("small original exhibit label",new Vector3(.75f,.6f,-.15f),new Vector3(.48f,.28f,.05f),C2Stone,false);
                var stop=new GameObject("static armor display collision");stop.transform.SetParent(root,false);var box=stop.AddComponent<BoxCollider>();box.center=new Vector3(0,1.1f,0);box.size=new Vector3(1.3f,2.2f,1.15f);
            });
        }
        static void C2ArsenalHallDraft()
        {
            C2RoomShell(22,16,true);
            // This is a fictional exhibit composition, not a survey of a museum floor.
            var stone=Mat("Arsenal original stone vaults",PixelArt.Hex("b2a184"),PixelArt.Painted(1));var wood=Mat("Arsenal dark timber roof beams",PixelArt.Hex("65503c"),PixelArt.CarvedWalnut());
            for(int bay=0;bay<3;bay++){
                float x=-7.3f+bay*7.3f;
                foreach(float z in new[]{1.5f,6.1f})C2Group("Arsenal segmented exhibition vault rib",new Vector3(x,0,z),()=>C2Arch(Vector3.zero,3.35f,1.65f,.3f,root,stone));
            }
            foreach(float x in new[]{-10.8f,-3.65f,3.65f,10.8f})foreach(float z in new[]{1.5f,6.1f}){
                Cube("Arsenal stone pier base",new Vector3(x,.17f,z),new Vector3(.9f,.34f,.9f),stone,true);
                Cube("Arsenal squared masonry pier",new Vector3(x,1.5f,z),new Vector3(.62f,2.7f,.62f),stone,true);
                Cube("Arsenal pier carved capital",new Vector3(x,2.9f,z),new Vector3(.95f,.25f,.95f),stone,false);
            }
            foreach(float z in new[]{-3.8f,-.5f,3.0f,6.7f})C2Group("Arsenal fading overhead timber",new Vector3(0,4.9f,z),()=>{
                Cube("Arsenal broad roof tie beam",Vector3.zero,new Vector3(21.6f,.32f,.28f),wood,false);
                for(int side=-1;side<=1;side+=2)Limb("Arsenal timber angled corbel",new Vector3(side*9.6f,-.8f,0),new Vector3(side*8.2f,0,0),.18f,wood,root);
                root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(22,.6f,.65f);
            });
            for(int i=0;i<3;i++){var p=new Vector3(-8.6f+i*3.0f,0,6.6f);ArsenalArmor(p,i);C2Inspect("map.arsenal.armor."+i,"LV_ARSENAL","Музейний обладунок","Авторський музейний експонат. У цій грі зброя й обладунки залишаються нерухомими виставковими предметами.",p+new Vector3(0,0,-1.6f),2.0f);}
            C2Group("Arsenal fictional city wall study table",new Vector3(1.7f,0,5.3f),()=>{
                Cube("wall-plan table walnut frame",Vector3.up*.88f,new Vector3(3.3f,.25f,1.9f),C2Wood,true);
                Cube("wall-plan original paper board",Vector3.up*1.04f,new Vector3(2.9f,.06f,1.55f),C2Stone,false);
                for(int i=0;i<5;i++){float angle=i*Mathf.PI*2/5;var p=new Vector3(Mathf.Cos(angle),1.15f,Mathf.Sin(angle)*.55f);var segment=Cube("fictional wall-plan static segment",p,new Vector3(.9f,.14f,.14f),stone,false);segment.transform.localRotation=Quaternion.Euler(0,-i*72,0);}
                foreach(int side in new[]{-1,1})Cube("museum table turned leg",new Vector3(side*1.3f,.43f,.55f),new Vector3(.18f,.86f,.18f),C2Wood,false);
            });
            C2Inspect("map.arsenal.plan","LV_ARSENAL","Вигаданий план мурів","Авторська навчальна схема на столі. Вона не є археологічним планом справжніх укріплень.",new Vector3(1.7f,0,3.5f),2.2f);
            C2Npc("map.arsenal.guide","LV_ARSENAL","Андрій · доглядач",new Vector3(7.4f,0,-1.2f),2,"Вигадана музейна кімната знайомить з історією міських укріплень. Усі ілюстрації й виставкові предмети створено для цієї гри.");
        }
    }
}
