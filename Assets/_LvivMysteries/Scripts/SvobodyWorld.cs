using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class SvobodyTree {public string id;public float x,z;}
    [Serializable] public class SvobodyBench {public string id;public float x,z,yaw;}
    [Serializable] public class SvobodyLandscape {public GeoRoad[] roads;public SvobodyTree[] trees;public SvobodyBench[] benches;public GeoArea[] greens;public GeoPoi monument;}
    public static partial class WorldBuilder
    {
        static SvobodyLandscape boulevard;
        static void C2Boulevard(bool opera)
        {
            boulevard??=JsonUtility.FromJson<SvobodyLandscape>(Resources.Load<TextAsset>("ChapterTwo/svobody").text);
            var bounds=activeGeography.bounds;
            foreach(var bed in boulevard.greens){
                float x=bed.points[0],z=bed.points[1];if(x<bounds[0]||x>bounds[1]||z<bounds[2]||z>bounds[3])continue;
                var v=new Vector3[bed.roofVertices.Length/2];var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++){v[i]=new Vector3(bed.roofVertices[i*2],.095f,bed.roofVertices[i*2+1]);uv[i]=new Vector2(v[i].x,v[i].z)*.2f;}
                var mesh=new Mesh{name="OSM planted promenade "+bed.id};mesh.vertices=v;mesh.uv=uv;mesh.triangles=bed.roofTriangles;mesh.RecalculateNormals();var g=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<Renderer>().sharedMaterial=Mat("Svobody muted planted beds",PixelArt.Hex("7b8050"));
            }
            var planted=new System.Collections.Generic.List<Vector3>();
            foreach(var tree in boulevard.trees){var p=new Vector3(tree.x,0,tree.z);if(p.x<bounds[0]+2||p.x>bounds[1]-2||p.z<bounds[2]+2||p.z>bounds[3]-2||!C2Clear(p,.5f)||planted.Exists(q=>Vector3.Distance(p,q)<4.5f))continue;planted.Add(p);C2Tree(p,(int)(long.Parse(tree.id.Substring(5))%50),.94f,opera,Array.Exists(boulevard.greens,g=>C2Inside(p.x,p.z,g.points)));}
            var seated=new System.Collections.Generic.List<Vector3>();
            foreach(var bench in boulevard.benches??Array.Empty<SvobodyBench>()){var p=new Vector3(bench.x,0,bench.z);if(p.x<bounds[0]+2||p.x>bounds[1]-2||p.z<bounds[2]+2||p.z>bounds[3]-2||!C2Clear(p,1)||seated.Exists(q=>Vector3.Distance(p,q)<4)||Vector3.Distance(p,ChapterTwoMap.TownOperaGate)<5||Vector3.Distance(p,ChapterTwoMap.OperaTownGate)<5)continue;seated.Add(p);C2StreetBench(p,bench.yaw);}
            if(opera)return;
            var landmark= new Vector3(boulevard.monument.x,0,boulevard.monument.z);
            C2Group("Shevchenko memorial original sculptural interpretation",landmark,()=>{
                var m=new ArchitecturalMesh();var bronze=Mat("Shevchenko dark bronze",PixelArt.Hex("58675e"));var edge=Mat("Shevchenko bronze highlights",PixelArt.Hex("85937f"));
                m.Box(C2Stone,new Vector3(0,.24f,0),new Vector3(9,.48f,8));m.Box(Mat("memorial granite",PixelArt.Hex("6f7676")),new Vector3(0,.65f,0),new Vector3(7,.4f,6));
                // Original curved wave silhouette; invented relief figures, no photo texture or scan.
                for(int i=0;i<12;i++){float y=.9f+i*.9f,x=2.4f+Mathf.Sin(i*.23f)*1.9f,width=1.5f+i*.12f;
                    m.Box(bronze,new Vector3(x,y,.6f),new Vector3(width,1.03f,.7f),Quaternion.Euler(0,0,-8-i*1.2f));
                    m.Rod(edge,new Vector3(x-width*.4f,y-.3f,.16f),new Vector3(x+width*.2f,y+.3f,.13f),.12f);
                    if(i%2==0){m.Crown(edge,new Vector3(x,y+.35f,.11f),new Vector3(.4f,.45f,.3f),i);m.Box(edge,new Vector3(x,y-.1f,.08f),new Vector3(.35f,.65f,.28f));}
                }
                foreach(int side in new[]{-1,1}){m.Box(bronze,new Vector3(-2+side*.3f,1.15f,-.5f),new Vector3(.4f,.6f,.75f));m.Rod(bronze,new Vector3(-2+side*.24f,1.3f,-.25f),new Vector3(-2+side*.23f,2.6f,-.25f),.38f);}
                m.Box(bronze,new Vector3(-2,3.0f,-.25f),new Vector3(1.25f,2.6f,.8f));m.Rod(edge,new Vector3(-2.5f,2.0f,-.72f),new Vector3(-2.43f,4.1f,-.62f),.12f);m.Rod(edge,new Vector3(-1.5f,2.0f,-.72f),new Vector3(-1.57f,4.1f,-.62f),.12f);
                m.Crown(bronze,new Vector3(-2,4.55f,-.3f),new Vector3(.7f,.95f,.7f),0);m.Box(edge,new Vector3(-2,4.5f,-.69f),new Vector3(.18f,.2f,.15f));m.Box(bronze,new Vector3(-2,4.33f,-.72f),new Vector3(.5f,.11f,.1f));
                m.Rod(bronze,new Vector3(-2.57f,3.8f,-.25f),new Vector3(-2.8f,2.7f,-.52f),.35f);m.Rod(bronze,new Vector3(-1.43f,3.8f,-.25f),new Vector3(-1.3f,3.2f,-.75f),.35f);m.Box(edge,new Vector3(-1.35f,3.1f,-.86f),new Vector3(.5f,.7f,.12f));m.Build("Bronze poet coat portrait book and symbolic wave",root);
                var c=new GameObject("memorial pedestal collision");c.transform.SetParent(root,false);c.AddComponent<BoxCollider>().center=new Vector3(0,.4f,0);c.GetComponent<BoxCollider>().size=new Vector3(9,.8f,8);C2ContactShadow(new Vector3(1,0,0),new Vector2(12,10));
            },0);
            C2Inspect("map.shevchenko","shevchenko.monument","Пам’ятник Тарасові Шевченку","Постать поета та хвиля національного відродження. Скульптурні деталі тут — оригінальна стилізована інтерпретація для гри.",landmark+Vector3.back*6,4);
        }
    }
}
