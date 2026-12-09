using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void RynokHallFace(Vector3 mid,float len,float height,Quaternion q,Transform parent,FacadeGeometry draw,bool startCorner=true,bool endCorner=true)
        {
            RynokVisibility(parent,OcclusionSurface.Wall);
            var stone=RynokMat("Ratusha pale stone","e5dac0",-1,true);var recess=RynokMat("Ratusha stone shadow","9a9383",-1,true);var glass=RynokMat("Ratusha blue glass","41585e",-1,true);var frame=RynokMat("Ratusha frames","c1bda4",-1,true);
            void B(string name,Vector3 p,Vector3 s,Material m,float ambient=1)=>draw.Box(name,mid+q*p,s,m,q,ambient);
            B("painted rusticated ground storey",new Vector3(0,1.85f,.07f),new Vector3(len,3.7f,.49f),RynokMat("Ratusha ashlar","ffffff",3,true));
            for(int floor=0;floor<4;floor++)
            {
                float y=2.45f+floor*3.55f;int count=Mathf.FloorToInt(len/3.6f);
                for(int j=0;j<count;j++)
                {
                    float x=(j+.5f)/count*len-len*.5f;
                    B("Ratusha window pocket",new Vector3(x,y,.30f),new Vector3(1.55f,2.24f,.08f),recess,.70f);
                    B("Ratusha window glass",new Vector3(x,y,.36f),new Vector3(1.13f,1.88f,.08f),glass);
                    foreach(int side in new[]{-1,1})B("Ratusha window jamb",new Vector3(x+side*.68f,y,.48f),new Vector3(.22f,2.28f,.34f),stone);
                    B("Ratusha window lintel",new Vector3(x,y+1.14f,.47f),new Vector3(1.65f,.25f,.37f),stone);
                    B("Ratusha projecting sill",new Vector3(x,y-1.1f,.56f),new Vector3(1.72f,.22f,.64f),stone);
                    B("Ratusha sill underside",new Vector3(x,y-1.28f,.3f),new Vector3(1.4f,.11f,.16f),recess,.75f);
                    B("Ratusha window mullion",new Vector3(x,y,.44f),new Vector3(.10f,1.88f,.1f),frame);
                    B("Ratusha window transom",new Vector3(x,y+.2f,.44f),new Vector3(1.13f,.1f,.1f),frame);
                    B("Ratusha window sky reflection",new Vector3(x-.28f,y+.53f,.40f),new Vector3(.27f,.52f,.025f),RynokMat("Ratusha soft sky glass","718788",-1,true));
                }
            }
            foreach(float y in new[]{3.75f,7.25f,10.8f}){B("Ratusha floor stringcourse",new Vector3(0,y,.30f),new Vector3(len,.19f,.58f),stone);B("Ratusha floor shade",new Vector3(0,y-.17f,.26f),new Vector3(len,.12f,.12f),recess,.78f);}
            B("Ratusha architrave",new Vector3(0,height-.55f,.28f),new Vector3(len,.20f,.5f),stone);
            B("Ratusha frieze",new Vector3(0,height-.28f,.34f),new Vector3(len,.27f,.6f),stone);
            B("Ratusha cornice shadow",new Vector3(0,height-.75f,.27f),new Vector3(len,.16f,.1f),recess,.64f);
            B("Ratusha projecting crown",new Vector3(0,height,.35f),new Vector3(len+.18f,.21f,.86f),stone);
            for(float x=-len/2+.45f;x<len/2;x+=.72f)B("Ratusha cornice bracket",new Vector3(x,height-.43f,.5f),new Vector3(.22f,.30f,.3f),stone);
            foreach(int side in new[]{-1,1})if(side<0?startCorner:endCorner)for(float y=.55f;y<height-.8f;y+=.75f)B("Ratusha corner quoin",new Vector3(side*(len*.5f-.3f),y,.3f),new Vector3(.6f,.40f,.21f),stone);
        }
        static void RynokFountainBasin(Vector3 p,Transform parent)
        {
            var stone=RynokMat("basin limestone","bdb6a2",3);var edge=RynokMat("worn coping","ded2b9");var shadow=RynokMat("carved crevices","8a8b79");
            Profile("Rynok stepped stone basin",p,new[]{new Vector2(0,.04f),new Vector2(3.15f,.04f),new Vector2(3.15f,.18f),new Vector2(3,.27f),new Vector2(2.98f,.72f),new Vector2(3.05f,.79f),new Vector2(3.05f,.94f),new Vector2(2.61f,.94f),new Vector2(2.56f,.42f),new Vector2(0,.42f)},stone,parent,8);
            Profile("Rynok carved lower molding",p,new[]{new Vector2(2.99f,.26f),new Vector2(3.08f,.31f),new Vector2(3.08f,.42f),new Vector2(2.99f,.48f)},shadow,parent,8);
            Profile("Rynok rounded coping",p,new[]{new Vector2(2.60f,.91f),new Vector2(2.61f,1.02f),new Vector2(2.70f,1.09f),new Vector2(2.97f,1.09f),new Vector2(3.07f,1.02f),new Vector2(3.07f,.91f)},edge,parent,8);
            var water=Profile("Rynok quiet teal water",p,new[]{new Vector2(2.56f,.72f),new Vector2(0,.72f)},RynokMat("Rynok water","507f80"),parent,32);water.AddComponent<WaterMotion>();
            for(int i=0;i<4;i++)Profile("Rynok narrow water reflection",p,new[]{new Vector2(1.05f+i*.31f,.73f),new Vector2(1.03f+i*.31f,.73f)},RynokMat("Rynok ripple light","92b5a9"),water.transform,32);
            Profile("Rynok carved pedestal",p,new[]{new Vector2(0,.72f),new Vector2(.9f,.72f),new Vector2(.9f,.90f),new Vector2(.72f,1.0f),new Vector2(.57f,1.42f),new Vector2(.70f,1.55f),new Vector2(.73f,1.70f),new Vector2(0,1.70f)},edge,parent,8);
            using(var detail=new FacadeGeometry(parent))
            {
                var joint=RynokMat("Rynok block joints","827f70",-1,true);
                for(int i=0;i<16;i++){float a=i*Mathf.PI/8;var at=p+new Vector3(Mathf.Cos(a)*2.82f,1.095f,Mathf.Sin(a)*2.82f);detail.Box("basin coping seam",at,new Vector3(.025f,.012f,.43f),joint,Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0));}
            }
        }
        static void RynokDiana(Vector3 p,Transform parent)
        {
            var stone=RynokMat("Diana basin limestone","bdb6a2",3);var edge=RynokMat("Diana worn coping","ded2b9");var shadow=RynokMat("Diana carved crevices","8a8b79");var sculpture=RynokMat("Diana carved stone","c3c2ae");
            RynokFountainBasin(p,parent);
            for(int s=-1;s<=1;s+=2)
            {
                var hip=p+new Vector3(s*.17f,2.7f,.03f);var knee=p+new Vector3(s*.22f,2.17f,s==1?-.18f:.08f);var ankle=p+new Vector3(s*.24f,1.8f,-.05f);
                Limb("Diana shaped thigh",hip,knee,.28f,sculpture,parent);Limb("Diana tapered calf",knee,ankle,.18f,sculpture,parent);Carved("Diana sandal",ankle+new Vector3(0,-.05f,-.1f),new Vector3(.22f,.15f,.38f),shadow,parent);
            }
            var robe=Profile("Diana gathered chiton",p+new Vector3(0,0,.04f),new[]{new Vector2(.36f,2.2f),new Vector2(.45f,2.33f),new Vector2(.32f,2.7f),new Vector2(.27f,2.9f),new Vector2(.38f,3.2f),new Vector2(.34f,3.42f),new Vector2(.12f,3.52f)},sculpture,parent,12);robe.transform.localScale=new Vector3(1,1,.75f);
            for(int i=-2;i<=2;i++)Limb("Diana drapery fold",p+new Vector3(i*.14f,2.3f,-.23f),p+new Vector3(i*.08f,2.87f,-.20f),.055f,edge,parent);
            Limb("Diana neck",p+new Vector3(0,3.42f,0),p+new Vector3(.03f,3.63f,-.01f),.18f,sculpture,parent);
            Carved("Diana face",p+new Vector3(.03f,3.82f,-.02f),new Vector3(.35f,.46f,.35f),sculpture,parent);
            Carved("Diana hair",p+new Vector3(.04f,3.98f,.05f),new Vector3(.38f,.26f,.36f),shadow,parent);
            Carved("Diana gathered hair bun",p+new Vector3(.02f,3.92f,.23f),new Vector3(.21f,.23f,.20f),shadow,parent);
            Carved("Diana nose",p+new Vector3(.02f,3.85f,-.20f),new Vector3(.08f,.13f,.13f),edge,parent);
            var leftShoulder=p+new Vector3(-.27f,3.35f,0);var leftElbow=p+new Vector3(-.58f,3.05f,-.08f);var leftHand=p+new Vector3(-.43f,2.85f,-.32f);
            Limb("Diana left upper arm",leftShoulder,leftElbow,.20f,sculpture,parent);Limb("Diana left forearm",leftElbow,leftHand,.15f,sculpture,parent);Carved("Diana left hand",leftHand,Vector3.one*.17f,sculpture,parent);
            var rightShoulder=p+new Vector3(.27f,3.35f,0);var rightElbow=p+new Vector3(.57f,3.18f,-.06f);var hand=p+new Vector3(.85f,3.45f,-.04f);
            Limb("Diana bow arm",rightShoulder,rightElbow,.20f,sculpture,parent);Limb("Diana bow forearm",rightElbow,hand,.15f,sculpture,parent);Carved("Diana bow hand",hand,Vector3.one*.17f,sculpture,parent);
            for(int i=0;i<14;i++){float a=-1.4f+i*.2f,b=a+.2f;Limb("Diana carved bow",p+new Vector3(.82f+Mathf.Cos(a)*.43f,3.4f+Mathf.Sin(a)*1.0f,-.03f),p+new Vector3(.82f+Mathf.Cos(b)*.43f,3.4f+Mathf.Sin(b)*1.0f,-.03f),.10f,shadow,parent);}
            Limb("Diana bowstring",p+new Vector3(.89f,2.42f,-.03f),p+new Vector3(.89f,4.38f,-.03f),.055f,edge,parent);

        }
    }
}
