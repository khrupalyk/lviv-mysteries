// Original, explicitly fictional Arsenal exhibit hall. Static museum props; no combat.
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void ArsenalArmor(Vector3 p,int variant)
        {
            var exhibit=C2Group("Original static museum armor "+variant,p,()=>{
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
            exhibit.localScale=new Vector3(1.12f,1.22f,1.12f);
        }
        static void C2ArsenalHall()
        {
            C2Floor(22,16,true);
            var stone=ArsenalStone;var wood=Mat("Arsenal dark timber roof beams",PixelArt.Hex("65503c"),PixelArt.CarvedWalnut());
            Cube("stone masonry",new Vector3(0,3.2f,8),new Vector3(22,6.4f,.5f),stone,true);
            C2Group("Arsenal fading east masonry",Vector3.zero,()=>{
                Cube("stone masonry",new Vector3(11,3.2f,0),new Vector3(.5f,6.4f,16),stone,true);
                var part=root.gameObject.AddComponent<OcclusionPart>();
            });
            Cube("Arsenal south cutaway stone base",new Vector3(0,.25f,-8),new Vector3(22,.5f,.4f),stone,true);
            Cube("Arsenal west cutaway stone base",new Vector3(-11,.25f,0),new Vector3(.4f,.5f,16),stone,true);
            foreach(float x in new[]{-10.65f,-3.55f,3.55f,10.65f})foreach(float z in new[]{1.8f,6.4f}){
                Cube("Arsenal stone pier base",new Vector3(x,.17f,z),new Vector3(.9f,.34f,.9f),stone,true);
                Cube("stone masonry",new Vector3(x,1.6f,z),new Vector3(.62f,2.95f,.62f),stone,true);
                Cube("Arsenal pier carved capital",new Vector3(x,3.1f,z),new Vector3(.95f,.25f,.95f),C2Stone,false);
            }
            for(int bay=0;bay<3;bay++){
                float x=-7.1f+bay*7.1f;
                foreach(float z in new[]{1.8f,6.4f})C2Group("Arsenal fading segmented stone vault rib",new Vector3(x,0,z),()=>{
                    C2Arch(Vector3.zero,3.55f,3.1f,.3f,root,stone);root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=Vector3.up*4.8f;trigger.size=new Vector3(7.5f,4,.6f);
                });
            }
            for(int i=0;i<4;i++){
                float x=-8.6f+i*5.5f;
                C2Group("Arsenal recessed hall window",new Vector3(x,0,7.6f),()=>{
                    Cube("Arsenal deep indoor window recess",new Vector3(0,4.4f,0),new Vector3(1.3f,2.4f,.15f),C2Dark,false);
                    foreach(int side in new[]{-1,1})Cube("Arsenal window stone upright",new Vector3(side*.77f,4.4f,-.07f),new Vector3(.2f,2.7f,.35f),C2Stone,false);
                    foreach(float y in new[]{3.1f,5.7f})Cube("Arsenal window stone lintel",new Vector3(0,y,-.07f),new Vector3(1.75f,.2f,.4f),C2Stone,false);
                    Cube("Arsenal warm reflected window glass",new Vector3(0,4.4f,-.11f),new Vector3(.98f,2.15f,.05f),Mat("Arsenal honey glass",PixelArt.Hex("c6a67b")),false);
                    foreach(int side in new[]{-1,0,1})Cube("Arsenal indoor iron window bar",new Vector3(side*.3f,4.4f,-.17f),new Vector3(.08f,2.2f,.07f),C2Dark,false);
                    C2ContactShadow(new Vector3(0,0,-.2f),new Vector2(3.5f,2.5f));
                });
            }
            foreach(float z in new[]{-3.8f,-.5f,3.0f,6.7f})C2Group("Arsenal fading overhead timber",new Vector3(0,4.9f,z),()=>{
                Cube("Arsenal broad roof tie beam",Vector3.zero,new Vector3(21.6f,.32f,.28f),wood,false);
                for(int side=-1;side<=1;side+=2)Limb("Arsenal timber angled corbel",new Vector3(side*9.6f,-.8f,0),new Vector3(side*8.2f,0,0),.18f,wood,root);
                root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(22,.6f,.65f);
            });
            foreach(float x in new[]{-4.7f,4.7f})C2Group("Arsenal original wall lantern",new Vector3(x,2.45f,7.5f),()=>{
                Cube("Arsenal lantern iron bracket",new Vector3(0,0,-.25f),new Vector3(.12f,.16f,.65f),C2Dark,false);
                Cube("Arsenal lantern amber panes",new Vector3(0,.3f,-.55f),new Vector3(.5f,.7f,.45f),Mat("Arsenal lantern amber",PixelArt.Hex("d4ad6b")),false);
                foreach(int side in new[]{-1,1})Cube("Arsenal lantern frame upright",new Vector3(side*.28f,.3f,-.8f),new Vector3(.07f,.78f,.07f),C2Dark,false);
                foreach(float y in new[]{-.1f,.7f})Cube("Arsenal lantern iron cap",new Vector3(0,y,-.55f),new Vector3(.65f,.12f,.6f),C2Dark,false);
            });
            for(int i=0;i<3;i++){var p=new Vector3(new[]{-8.7f,-6.1f,0f}[i],0,6.65f);ArsenalArmor(p,i);C2Inspect("map.arsenal.armor."+i,"LV_ARSENAL","Музейний обладунок","Виставковий експонат. Зброя й обладунки лишаються на своїх місцях; загадка розташована на окремому столі.",p+new Vector3(0,0,-1.6f),2.0f);}
            C2Group("Arsenal fictional city wall study table",new Vector3(6.8f,0,4.5f),()=>{
                Cube("wall-plan table walnut frame",Vector3.up*.88f,new Vector3(3.3f,.25f,1.9f),C2Wood,true);
                Cube("wall-plan original paper board",Vector3.up*1.04f,new Vector3(2.9f,.06f,1.55f),C2Stone,false);
                ArsenalMovingBoard();
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})Cube("museum table turned leg",new Vector3(side*1.3f,.43f,end*.65f),new Vector3(.18f,.86f,.18f),C2Wood,false);
            });
            C2Inspect("map.arsenal.plan","LV_ARSENAL","Навчальний макет · схема до справи","Авторська навчальна схема на столі. Вона не є археологічним планом справжніх укріплень.",new Vector3(6.8f,0,2.5f),2.2f);
            C2Group("Arsenal original wall exhibit",new Vector3(-10.5f,0,-2.2f),()=>{
                Cube("Arsenal original relief mount",new Vector3(0,2.3f,0),new Vector3(.2f,2.5f,3.6f),C2Wood,false);
                for(int i=0;i<5;i++)Cube("Arsenal original defensive wall relief block",new Vector3(.19f,1.8f+i%2*.55f,-1.35f+i*.65f),new Vector3(.25f,1.0f,.5f),stone,false);
                Cube("Arsenal wall exhibit caption",new Vector3(.2f,.85f,0),new Vector3(.1f,.3f,2.4f),C2Stone,false);
            });
            C2Inspect("map.arsenal.relief","LV_ARSENAL","Виставковий рельєф","Вигадана навчальна ілюстрація показує ритм стін і башт. Це не копія музейного твору й не точна реконструкція міських укріплень.",new Vector3(-8.6f,0,-2.2f),2.2f);
            C2Group("Arsenal visitors bench",new Vector3(7.5f,0,-5.3f),()=>{
                Cube("Arsenal visitor bench seat",new Vector3(0,.5f,0),new Vector3(3,.17f,.8f),wood,true);
                foreach(int side in new[]{-1,1})Cube("Arsenal bench trestle",new Vector3(side*1.1f,.25f,0),new Vector3(.2f,.5f,.65f),wood,false);
            });
            C2Npc("map.arsenal.guide","LV_ARSENAL","Андрій · доглядач",new Vector3(7.4f,0,-1.2f),2,"Зала знайомить з історією міських укріплень. На окремому столі Андрій підготував навчальний макет.");
            C2ArsenalMissions();
        }
    }
}
