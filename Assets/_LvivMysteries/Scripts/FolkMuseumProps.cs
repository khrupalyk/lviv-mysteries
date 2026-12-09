using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void FolkPlant(Vector3 p,int variant,float scale=1)
        {
            var g=new GameObject("Original decorative garden sprite "+variant,typeof(SpriteRenderer),typeof(ChapterBillboard));g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=Vector3.one*scale;var r=g.GetComponent<SpriteRenderer>();r.sprite=PixelArt.FolkGarden(variant);r.flipX=((int)(p.x*3+p.z))%2==0;
        }
        static void FolkWoodStore(Vector3 at)
        {
            C2Group("Folk original firewood store",at,()=>{
                for(int row=0;row<3;row++)for(int col=0;col<5-row;col++){var g=Profile("Folk broad cut firewood end",new Vector3(-1.1f+col*.5f+row*.22f,.25f+row*.43f,-.8f),new[]{new Vector2(.23f,0),new Vector2(.23f,1.7f)},FolkMat((col+row)%2),root,8);g.transform.localRotation=Quaternion.Euler(90,0,0);}
                FolkBox("Folk woodpile overhead shelter",new Vector3(0,1.65f,-.7f),new Vector3(3.4f,.18f,2.7f),FolkMat(5));foreach(int side in new[]{-1,1})FolkBox("Folk wood store post",new Vector3(side*1.45f,.8f,-.7f),new Vector3(.14f,1.6f,.14f),FolkMat(5));
            });
        }
        static void FolkBarrel(Vector3 at,float scale=1)
        {
            C2Group("Folk original staved wooden vessel",at,()=>{
                Profile("Folk broad barrel staves",Vector3.zero,new[]{new Vector2(.42f,0),new Vector2(.55f,.3f),new Vector2(.57f,.75f),new Vector2(.45f,1.1f)},FolkMat(5),root,10);
                foreach(float y in new[]{.16f,.84f})Profile("Folk restrained iron hoop",Vector3.up*y,new[]{new Vector2(y<.3f?.51f:.55f,0),new Vector2(y<.3f?.51f:.55f,.08f)},C2Dark,root,10);
            }).localScale=Vector3.one*scale;
        }
        static void FolkCart(Vector3 at)
        {
            C2Group("Folk original small timber cart",at,()=>{
                FolkBox("Folk cart floor",new Vector3(0,.8f,0),new Vector3(2.3f,.2f,3),FolkMat(5));foreach(int side in new[]{-1,1})for(int row=0;row<3;row++)FolkBox("Folk cart broad side plank",new Vector3(side*1.1f,1+row*.2f,0),new Vector3(.15f,.15f,3),FolkMat(1));
                foreach(int side in new[]{-1,1})foreach(float z in new[]{-1,1}){var wheel=Profile("Folk cart substantial wooden wheel",new Vector3(side*1.3f,.62f,z),new[]{new Vector2(.63f,0),new Vector2(.63f,.16f)},FolkMat(5),root,10);wheel.transform.localRotation=Quaternion.Euler(0,0,90);for(int spoke=0;spoke<4;spoke++){float a=spoke*Mathf.PI/4;Limb("Folk cart readable wheel spoke",new Vector3(side*1.4f,.62f+Mathf.Sin(a)*.55f,z+Mathf.Cos(a)*.55f),new Vector3(side*1.4f,.62f-Mathf.Sin(a)*.55f,z-Mathf.Cos(a)*.55f),.09f,FolkMat(1),root);}}
                foreach(int side in new[]{-1,1})Limb("Folk cart resting shaft",new Vector3(side*.85f,.8f,-1.4f),new Vector3(side*.8f,.3f,-4),.13f,FolkMat(1),root);FolkBarrel(new Vector3(0,.9f,.3f),.7f);
            },15);
        }
        static void FolkGarden(Vector3 p,int style)
        {
            C2Group("Folk original planted kitchen garden",p,()=>{
                var soil=Mat("Folk muted garden earth",PixelArt.Hex("78694e"));FolkBox("Folk broad garden soil patch",new Vector3(0,.02f,0),new Vector3(5.5f,.04f,4.5f),soil);FolkFence(new Vector3(0,0,2.4f),6,style);
                var mesh=new ArchitecturalMesh();for(int row=0;row<2;row++)for(int col=0;col<4;col++){var q=new Vector3(-2+col*1.25f,.3f,-1.1f+row*1.4f);mesh.Crown(Mat("Folk garden broad sage leaves",PixelArt.Hex("61734b")),q,new Vector3(.85f,.55f,.8f),row+col);if((col+row+style)%3==0){mesh.Box(Mat("Folk quiet garden ochre blooms",PixelArt.Hex("c8a862")),q+Vector3.up*.4f,new Vector3(.32f,.22f,.3f));}}
                mesh.Build("Batched original garden leaves and flowers",root);for(int i=0;i<5;i++)FolkPlant(new Vector3(-2.3f+i*1.1f,.04f,-2),i%4,.95f);
            });
        }
        static void FolkHouseDressing(int style,float w,float d,float h)
        {
            // Foreground props sit beside the house, never on its approach lane.
            foreach(int side in new[]{-1,1})for(int i=0;i<3;i++)FolkPlant(new Vector3(side*(w/2+1.6f),.06f,-d/2-2.5f+i*1.4f),(style+i)%4,1.1f);
            FolkGarden(new Vector3(w/2+5.5f,0,-1),style);FolkWoodStore(new Vector3(-w/2-3,0,1));
            if(style==0){FolkCart(new Vector3(-w/2-4.7f,0,-5));foreach(int side in new[]{-1,1}){FolkBox("Folk gallery low handrail",new Vector3(side*(w/4+1),1.03f,-d/2-2),new Vector3(w/2-2.4f,.13f,.13f),FolkMat(1));for(int i=0;i<4;i++){var q=new Vector3(side*(1.7f+i*1.2f),.68f,-d/2-2);FolkBox("Folk gallery readable baluster",q,new Vector3(.11f,.7f,.11f),FolkMat(1));}}}
            if(style==1){FolkBarrel(new Vector3(-w/2-3,0,-5),.9f);foreach(int side in new[]{-1,1})FolkFence(new Vector3(side*4.5f,0,-6),4,style);}
            if(style==2){FolkBarrel(new Vector3(w/2+2,0,-5),.8f);foreach(float x in new[]{-5.58f,1.4f})foreach(int side in new[]{-1,1}){var shutter=FolkBox("Folk original open muted-green shutter",new Vector3(x+side*.95f,1.8f,-d/2-.55f),new Vector3(.55f,1.42f,.12f),Mat("Folk restrained sage shutter",PixelArt.Hex("657366")));shutter.transform.localRotation=Quaternion.Euler(0,side*35,0);}}
            if(style==3){C2Group("Folk original simple well shelter",new Vector3(-w/2-5,0,-4),()=>{Profile("Folk stone well base",Vector3.zero,new[]{new Vector2(.9f,0),new Vector2(.9f,.9f)},C2Stone,root,10);foreach(int side in new[]{-1,1})FolkBox("Folk well timber upright",new Vector3(side*1.1f,1.5f,0),new Vector3(.16f,3,.16f),FolkMat(5));FolkBox("Folk well substantial crossbeam",new Vector3(0,2.8f,0),new Vector3(2.5f,.22f,.22f),FolkMat(5));FolkRoof("Folk small well roof",3.2f,2.6f,2.8f,.8f,FolkMat(4),false,FolkMat(5));});}
            if(style==4){for(int i=0;i<3;i++)FolkBarrel(new Vector3(w/2+3,0,-1+i*1.7f),.8f);FolkBox("Folk original carved watering trough",new Vector3(-w/2-2,.35f,-5),new Vector3(3.4f,.7f,.9f),FolkMat(0));}
            // Broad geometric gable details survive the walking resolution.
            if(style!=3){var mesh=new ArchitecturalMesh();mesh.Box(C2Dark,new Vector3(-w/2-.17f,h+.8f,0),new Vector3(.08f,.75f,.75f));foreach(int sign in new[]{-1,1})mesh.Rod(FolkMat(1),new Vector3(-w/2-.23f,h+.4f,sign*.5f),new Vector3(-w/2-.23f,h+1.2f,-sign*.5f),.1f);mesh.Build("Original gable vent and simple braces",root);}
        }
    }
}
