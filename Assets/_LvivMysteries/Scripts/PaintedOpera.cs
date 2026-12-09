using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static Texture2D operaElevation;static readonly Texture2D[] reliefTiles=new Texture2D[4];
        public static Texture2D OperaElevation()=>operaElevation?operaElevation:operaElevation=SampleArchitecture("ChapterTwo/opera-elevation",new Rect(0,0,1,1),320,256);
        public static Texture2D StoneRelief(int index)=>reliefTiles[index]?reliefTiles[index]:reliefTiles[index]=SampleArchitecture("ChapterTwo/relief-atlas",new Rect(index%2*.5f,index<2?.53f:0,.5f,index<2?.47f:.5f),96,96);
        static Texture2D SampleArchitecture(string path,Rect region,int width,int height,bool preserveAlpha=false)
        {
            var source=Resources.Load<Texture2D>(path);var raw=source.GetPixels32();var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){int sx=Mathf.Clamp((int)((region.x+(x+.5f)/width*region.width)*source.width),0,source.width-1),sy=Mathf.Clamp((int)((region.y+(y+.5f)/height*region.height)*source.height),0,source.height-1);var c=raw[sy*source.width+sx];c.r=(byte)(c.r/8*8);c.g=(byte)(c.g/8*8);c.b=(byte)(c.b/8*8);if(!preserveAlpha)c.a=255;pixels[y*width+x]=c;}
            var t=Texture(width,height,pixels);t.wrapMode=TextureWrapMode.Clamp;t.name=$"Original painted architecture {path} {region} {width}x{height} alpha={preserveAlpha}";return t;
        }
    }
    public static partial class WorldBuilder
    {
        static Material OperaPaint=>Mat("Original Opera painted facade",Color.white,PixelArt.OperaElevation());
        static void ProjectOperaUV(GameObject g)
        {
            var f=g.GetComponent<MeshFilter>();var mesh=f.mesh;var vertices=mesh.vertices;var uv=new Vector2[vertices.Length];
            for(int i=0;i<uv.Length;i++){var p=root.InverseTransformPoint(f.transform.TransformPoint(vertices[i]));uv[i]=new Vector2(p.x/39+.5f,p.y/31.2f);}mesh.uv=uv;g.GetComponent<Renderer>().sharedMaterial=OperaPaint;
        }
        static GameObject OperaPaintMesh(string name,Vector3[] vertices,int[] triangles)
        {
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;ProjectOperaUV(g);return g;
        }
        static void C2PaintedOperaFront()
        {
            OperaPaint.SetFloat("_Smoothness",.06f);
            OperaPaintMesh("Opera painted facade body",new[]{new Vector3(-19.5f,0,.62f),new Vector3(19.5f,0,.62f),new Vector3(19.5f,23.9f,.62f),new Vector3(-19.5f,23.9f,.62f)},new[]{0,1,2,0,2,3});
            OperaPaintMesh("Opera triangular pediment",new[]{new Vector3(-19.5f,23.9f,.62f),new Vector3(19.5f,23.9f,.62f),new Vector3(0,31.2f,.62f)},new[]{0,1,2});
            foreach(float x in new[]{-18.2f,-12.5f,-3.7f,3.7f,12.5f,18.2f}){
                var col=Profile("Opera painted Corinthian column",new Vector3(x,9,1.5f),new[]{new Vector2(1,0),new Vector2(1,.3f),new Vector2(.74f,.55f),new Vector2(.62f,1),new Vector2(.54f,10.9f),new Vector2(.85f,11.4f),new Vector2(1.05f,11.8f),new Vector2(1.05f,12.2f)},OperaPaint,root,12);ProjectOperaUV(col);
            }
            foreach(float x in new[]{-8.1f,0,8.1f}){
                var before=root.childCount;C2Arch(new Vector3(x,0,1.12f),3,17,.6f,root,OperaPaint);ProjectOperaUV(root.GetChild(before).gameObject);
                before=root.childCount;C2Arch(new Vector3(x,0,1.15f),2.4f,4.2f,.6f,root,OperaPaint);ProjectOperaUV(root.GetChild(before).gameObject);
                foreach(int side in new[]{-1,1}){var jamb=Cube("Opera carved portal jamb",new Vector3(x+side*2.45f,2.2f,1.1f),new Vector3(.45f,4.4f,.8f),OperaPaint,false);ProjectOperaUV(jamb);}
                Cube("Opera entrance stone steps",new Vector3(x,.2f,2.2f),new Vector3(6,.4f,2.8f),C2Stone,false);
            }
            foreach(float y in new[]{.45f,8.8f,21.5f,23.9f}){var course=Cube("Opera projecting painted cornice",new Vector3(0,y,.84f),new Vector3(39,.25f,.75f),OperaPaint,false);ProjectOperaUV(course);}
            foreach(int side in new[]{-1,1}){var cornice=Cube("Opera pediment raking painted cornice",new Vector3(side*9.75f,27.55f,.85f),new Vector3(20.8f,.3f,.6f),OperaPaint,false);cornice.transform.localRotation=Quaternion.Euler(0,0,-side*20.5f);ProjectOperaUV(cornice);C2Allegory(new Vector3(side*18.5f,24.3f,0),1.2f);}
            C2Allegory(new Vector3(0,31.2f,0),1.6f);C2OperaFloodlights();
        }
    }
}
