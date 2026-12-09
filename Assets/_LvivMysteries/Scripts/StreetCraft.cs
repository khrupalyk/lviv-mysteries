using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void C2StreetBench(Vector3 position,float yaw=0,float scale=1)
        {
            C2Group("Outdoor slatted timber and iron bench",position,()=>{
                var m=new ArchitecturalMesh();var timber=Mat("Street aged walnut slats",PixelArt.Hex("8b6743"),PixelArt.CarvedWalnut());var iron=Mat("Street forged iron",PixelArt.Hex("42494a"));
                for(int i=0;i<5;i++)m.Box(timber,new Vector3(0,.62f,-.38f+i*.17f),new Vector3(2.7f,.10f,.14f));
                for(int i=0;i<4;i++)m.Box(timber,new Vector3(0,.88f+i*.19f,.39f+i*.035f),new Vector3(2.7f,.15f,.1f));
                foreach(int side in new[]{-1,1}){
                    m.Rod(iron,new Vector3(side*1.03f,.1f,-.3f),new Vector3(side*1.03f,.7f,-.2f),.12f);m.Rod(iron,new Vector3(side*1.03f,.1f,.38f),new Vector3(side*1.03f,1.55f,.57f),.12f);
                    m.Box(iron,new Vector3(side*1.03f,.55f,0),new Vector3(.13f,.12f,.9f));m.Rod(iron,new Vector3(side*1.1f,1.03f,-.25f),new Vector3(side*1.1f,1.03f,.42f),.11f);
                    for(int k=0;k<6;k++){float a=k*Mathf.PI/6,b=(k+1)*Mathf.PI/6;m.Rod(iron,new Vector3(side*1.1f,.88f+Mathf.Sin(a)*.18f,.1f+Mathf.Cos(a)*.3f),new Vector3(side*1.1f,.88f+Mathf.Sin(b)*.18f,.1f+Mathf.Cos(b)*.3f),.06f);}
                    foreach(float z in new[]{-.3f,.4f})m.Box(iron,new Vector3(side*1.03f,.055f,z),new Vector3(.32f,.11f,.24f));
                }
                m.Build("Batched bench slats brackets and scroll arms",root);C2ContactShadow(new Vector3(.3f,0,-.2f),new Vector2(3.8f,2.4f));
                var c=new GameObject("outdoor bench collision");c.transform.SetParent(root,false);var box=c.AddComponent<BoxCollider>();box.center=new Vector3(0,.75f,.08f);box.size=new Vector3(2.75f,1.5f,1.08f);
            },yaw).localScale=Vector3.one*scale;
        }
        static void C2CounterCarving()
        {
            var mesh=new ArchitecturalMesh();
            foreach(float x in new[]{-2.25f,0,2.25f}){
                PaintedPanel("carved cafe counter panel",new Vector3(x,.82f,-.77f),Quaternion.Euler(0,180,0),new Vector2(2.02f,1.13f),PixelArt.CarvedWalnut(),root);
                foreach(int side in new[]{-1,1})mesh.Box(C2Wood,new Vector3(x+side*1.08f,.8f,-.88f),new Vector3(.15f,1.32f,.16f));
                Profile("counter brass rosette",new Vector3(x,.83f,-.89f),new[]{new Vector2(.09f,0),new Vector2(.09f,.07f)},C2Brass,root,8).transform.rotation=Quaternion.Euler(-90,0,0);
            }
            foreach(float y in new[]{.15f,1.47f})mesh.Box(C2Wood,new Vector3(0,y,-.87f),new Vector3(7.08f,.13f,.16f));
            foreach(float x in new[]{-2.7f,-2.3f,-1.9f}){
                mesh.Box(C2Stone,new Vector3(x,1.82f,-.15f),new Vector3(.32f,.06f,.38f));mesh.Box(C2Stone,new Vector3(x,2.00f,-.15f),new Vector3(.2f,.29f,.2f));
                mesh.Box(C2Brass,new Vector3(x+.14f,2.02f,-.15f),new Vector3(.11f,.16f,.07f));
            }
            mesh.Build("Batched cafe joinery and service crockery",root);
        }
        static void C2InteriorWindowWall(Transform wall,float width,float depth)
        {
            var saved=root;var g=new GameObject("Recessed cafe windows and shaded reveals").transform;g.SetParent(root,false);root=g;
            foreach(float z in new[]{-3.7f,2.8f}){
                var q=Quaternion.Euler(0,-90,0);Vector3 center=new Vector3(width/2-.29f,3.2f,z);
                void B(string name,Vector3 offset,Vector3 size,Material mat){var box=Cube(name,center+q*offset,size,mat,false);box.transform.rotation=q;}
                B("cafe window deep umber recess",Vector3.zero,new Vector3(2.9f,3.35f,.18f),C2Dark);
                PaintedPanel("original cafe amber window",center+q*new Vector3(0,0,.13f),q,new Vector2(2.5f,2.95f),PixelArt.Painted(6),root);
                foreach(int side in new[]{-1,1}){B("window carved limestone jamb",new Vector3(side*1.55f,0,.28f),new Vector3(.27f,3.5f,.55f),C2Stone);B("deep window lintel and sill",new Vector3(0,side*1.76f,.32f),new Vector3(3.45f,.22f,.74f),C2Wood);B("curtain brass tie",new Vector3(side*1.32f,-.2f,.4f),new Vector3(.12f,2.7f,.12f),C2Brass);}
                B("window cross mullion",new Vector3(0,0,.27f),new Vector3(.11f,3.0f,.16f),C2Wood);B("window horizontal mullion",new Vector3(0,.2f,.27f),new Vector3(2.6f,.1f,.16f),C2Wood);
            }
            root=saved;g.SetParent(wall,true);
        }
    }
}
