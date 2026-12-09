using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void RynokSculpture(Vector3 p,string id,Transform parent)
        {
            RynokFountainBasin(p,parent);
            bool sea=id.EndsWith("neptune"),amphi=id.EndsWith("amphitrite");string n=sea?"Neptune":amphi?"Amphitrite":"Adonis";
            var stone=RynokMat(n+" carved limestone",sea?"adb5a5":amphi?"c8c2af":"b9bda9");var edge=RynokMat("statue worn crests","dbd2ba");var shade=RynokMat("statue folds","7f8c7a");
            void L(string name,Vector3 a,Vector3 b,float w,Material m=null)=>Limb(n+" "+name,p+a,p+b,w,m?m:stone,parent);
            void C(string name,Vector3 at,Vector3 size,Material m=null)=>Carved(n+" "+name,p+at,size,m?m:stone,parent);
            float shoulder=sea?.40f:.29f,lean=sea?-.1f:.1f;
            for(int s=-1;s<=1;s+=2)
            {
                var hip=new Vector3(s*.18f,2.7f,0);var knee=new Vector3(s*.22f,2.18f,s==1?-.15f:.1f);var ankle=new Vector3(s*.27f,1.79f,-.04f);
                L("thigh",hip,knee,sea?.34f:.27f);L("calf",knee,ankle,.20f);C("foot",ankle+new Vector3(0,-.03f,-.12f),new Vector3(.23f,.16f,.4f));
            }
            C("hip",new Vector3(0,2.68f,0),new Vector3(.60f,.45f,.45f));
            var torso=Profile(n+" shaped torso",p,new[]{new Vector2(.22f,2.7f),new Vector2(.22f,2.9f),new Vector2(shoulder,3.2f),new Vector2(shoulder*.88f,3.43f),new Vector2(.12f,3.5f)},stone,parent,12);torso.transform.localScale=new Vector3(1,1,.73f);
            L("neck",new Vector3(lean,3.40f,0),new Vector3(lean,3.64f,-.02f),.20f);C("face",new Vector3(lean,3.84f,-.03f),new Vector3(.37f,.47f,.36f));C("hair",new Vector3(lean,4.02f,.04f),new Vector3(.40f,.26f,.39f),shade);C("nose",new Vector3(lean,3.86f,-.22f),new Vector3(.09f,.13f,.12f),edge);
            var hand=new Vector3(.83f,sea?3.60f:amphi?3.78f:3.47f,-.08f);
            L("raised upper arm",new Vector3(shoulder*.85f,3.36f,0),new Vector3(.59f,3.16f,.04f),.22f);L("raised forearm",new Vector3(.59f,3.16f,.04f),hand,.17f);C("raised hand",hand,Vector3.one*.18f);
            L("lower upper arm",new Vector3(-shoulder*.85f,3.35f,0),new Vector3(-.56f,3.02f,-.04f),.22f);L("lower forearm",new Vector3(-.56f,3.02f,-.04f),new Vector3(-.39f,2.72f,-.28f),.17f);C("lower hand",new Vector3(-.39f,2.72f,-.28f),Vector3.one*.18f);
            if(sea)
            {
                C("forked beard",new Vector3(lean,3.65f,-.17f),new Vector3(.33f,.40f,.28f),shade);
                L("trident shaft",new Vector3(.84f,1.8f,-.08f),new Vector3(.84f,4.7f,-.08f),.10f,shade);L("trident crossbar",new Vector3(.43f,4.43f,-.08f),new Vector3(1.25f,4.43f,-.08f),.11f,shade);
                for(int k=0;k<3;k++)L("trident tine",new Vector3(.43f+k*.41f,4.4f,-.08f),new Vector3(.43f+k*.41f,5.02f,-.08f),.12f,shade);
                for(int k=0;k<5;k++)L("waist drapery",new Vector3(-.38f+k*.13f,2.8f,-.20f),new Vector3(-.46f+k*.15f,2.32f,-.20f),.14f,edge);
            }
            else if(amphi)
            {
                // Original interpretation of the shell, dolphin and draped figure.
                for(int k=0;k<7;k++){float a=(k-3)*.27f;L("shell flute",new Vector3(0,1.72f,.1f),new Vector3(Mathf.Sin(a)*.85f,1.76f,-.3f-Mathf.Cos(a)*.5f),.15f,edge);}
                L("shoulder drapery",new Vector3(-.26f,3.42f,.05f),new Vector3(-.38f,2.26f,.12f),.33f,edge);
                for(int k=0;k<3;k++)L("drapery fold",new Vector3(-.19f-k*.08f,3.28f,-.13f),new Vector3(-.22f-k*.11f,2.28f,-.14f),.06f,shade);
                C("dolphin body",new Vector3(-.74f,2.05f,.14f),new Vector3(.48f,.55f,.94f));C("dolphin muzzle",new Vector3(-.74f,1.92f,-.37f),new Vector3(.21f,.19f,.42f));
                L("dolphin raised tail",new Vector3(-.74f,2.10f,.45f),new Vector3(-.46f,2.65f,.32f),.25f);foreach(int side in new[]{-1,1})L("tail fluke",new Vector3(-.46f,2.65f,.32f),new Vector3(-.46f+side*.22f,2.76f,.34f),.18f);
                L("small sea sceptre",new Vector3(.84f,3.2f,-.08f),new Vector3(.84f,4.53f,-.08f),.09f,shade);L("sea sceptre crossbar",new Vector3(.62f,4.27f,-.08f),new Vector3(1.06f,4.27f,-.08f),.09f,shade);for(int k=0;k<3;k++)L("sea sceptre tine",new Vector3(.62f+k*.22f,4.25f,-.08f),new Vector3(.62f+k*.22f,4.60f,-.08f),.09f,shade);
            }
            else
            {
                L("hunter spear",new Vector3(.84f,1.72f,-.08f),new Vector3(.84f,4.66f,-.08f),.10f,shade);C("spear point",new Vector3(.84f,4.72f,-.08f),new Vector3(.18f,.35f,.12f),edge);
                C("hound body",new Vector3(-.82f,2.00f,.1f),new Vector3(.40f,.42f,.78f));C("hound neck",new Vector3(-.82f,2.2f,-.15f),new Vector3(.29f,.50f,.29f));C("hound head",new Vector3(-.82f,2.38f,-.23f),new Vector3(.29f,.32f,.34f));C("hound muzzle",new Vector3(-.82f,2.33f,-.43f),new Vector3(.23f,.17f,.25f),edge);
                foreach(int side in new[]{-1,1}){C("hound ear",new Vector3(-.82f+side*.12f,2.36f,-.15f),new Vector3(.10f,.28f,.14f),shade);for(int k=0;k<2;k++)L("hound leg",new Vector3(-.82f+side*.13f,1.98f,-.17f+k*.49f),new Vector3(-.82f+side*.15f,1.70f,-.20f+k*.52f),.11f);}
                L("hound tail",new Vector3(-.82f,2.05f,.43f),new Vector3(-.60f,2.27f,.67f),.10f);
                L("hunter cloak edge",new Vector3(-.27f,3.35f,.1f),new Vector3(-.35f,2.45f,.26f),.25f,shade);
            }
        }
    }
}
