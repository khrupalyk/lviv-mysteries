using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class RynokGeometryReview090
    {
        const string Key="LvivRynok090Geometry";const string Folder="Builds/QA/rynok-v090/geometry";
        [Serializable] sealed class RoofResult{public string id,meshHash;public float footprintArea,roofArea;public int vertices,triangles,holes;}
        [Serializable] sealed class Result{public bool pass,pixel8Accessed;public int assertions,protectedDetails;public string inputHash;public RoofResult[] roofs;}
        static int assertions;
        static RynokGeometryReview090(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))EditorApplication.delayCall+=Check;};}
        public static void Run(){Directory.CreateDirectory(Folder);SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;}
        static void Require(bool condition,string text){assertions++;if(!condition)throw new Exception(text);}
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool InRing(Vector2 p,float[] ring){bool hit=false;for(int i=0,j=ring.Length-2;i<ring.Length;j=i,i+=2){var a=new Vector2(ring[i],ring[i+1]);var b=new Vector2(ring[j],ring[j+1]);if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)hit=!hit;}return hit;}
        static void Check()
        {
            try
            {
                GameState.TestDirectory=Path.GetFullPath(Folder+"/isolated-saves");GameState.Current=new SaveData();
                var world=new GameObject("Rynok geometry review").transform;EnvironmentConstruction.Build(world,SceneKind.OldTown,true);
                var geography=JsonUtility.FromJson<GeoWorld>(Resources.Load<TextAsset>("rynok_world").text);var results=new List<RoofResult>();
                foreach(var art in RynokArtCatalog.Manifest.buildings.Where(b=>b.enabled))
                {
                    var b=geography.buildings.Single(x=>x.id==art.osmId);Require(art.authoredEdges.All(e=>e>=0&&e<b.points.Length/2),"Valid authored edges "+b.id);
                    var source=new List<MeshFilter>{world.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Slope-aligned painted roof "+b.id)};
                    if(art.style=="ratusha-east-sample")source.Add(world.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Original west roof sample boundary"));
                    double expected=0,actual=0;for(int i=0;i<b.roofTriangles.Length;i+=3){Vector2 P(int at)=>new(b.roofVertices[at*2],b.roofVertices[at*2+1]);expected+=Math.Abs(Cross(P(b.roofTriangles[i+1])-P(b.roofTriangles[i]),P(b.roofTriangles[i+2])-P(b.roofTriangles[i])))*.5;}
                    var signature=new StringBuilder();int vertices=0,triangles=0;
                    foreach(var filter in source)
                    {
                        var mesh=filter.sharedMesh;var points=mesh.vertices;var uv=mesh.uv;var faces=mesh.triangles;vertices+=points.Length;triangles+=faces.Length/3;
                        Require(mesh.colors.Length==points.Length,"Authored ambient colors on roof "+b.id);Require(uv.Length==points.Length,"Roof UVs "+b.id);
                        foreach(var p in points){Require(float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z),"Finite roof vertex");signature.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0:F4},{1:F4},{2:F4};",p.x,p.y,p.z);}
                        foreach(var p in uv)Require(float.IsFinite(p.x)&&float.IsFinite(p.y),"Finite slope UV");
                        for(int i=0;i<faces.Length;i+=3){Vector2 P(int at){var p=filter.transform.TransformPoint(points[at]);return new(p.x,p.z);}var a=P(faces[i]);var c=P(faces[i+1]);var d=P(faces[i+2]);double area=Math.Abs(Cross(c-a,d-a))*.5;actual+=area;if(area>.00001)foreach(var hole in b.holes)Require(!InRing((a+c+d)/3,hole.points),"Courtyard is open: "+b.id);}
                    }
                    Require(Math.Abs(expected-actual)<.02,"Exact roof footprint area "+b.id+" expected "+expected+" actual "+actual);
                    results.Add(new RoofResult{id=b.id,footprintArea=(float)expected,roofArea=(float)actual,vertices=vertices,triangles=triangles,holes=b.holes.Length,meshHash=BitConverter.ToString(SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(signature.ToString()))).Replace("-","")});
                }
                var protectedRenderers=world.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.Contains("protected entrance")).ToArray();Require(protectedRenderers.Length>=6,"Authored doors and sign have separate renderers");foreach(var r in protectedRenderers)Require(OcclusionOwnership.Protected(r.transform),"Door excluded from fade group");
                Require(WorldBuilder.CoffeeDoor==new Vector3(86,0,-10),"Coffee entrance preserved");Require(LvivBuild.ProductionPaths().Length==27,"All27 production scenes retained");
                File.WriteAllText(Folder+"/result.json",JsonUtility.ToJson(new Result{pass=true,assertions=assertions,protectedDetails=protectedRenderers.Length,roofs=results.ToArray(),inputHash=EnvironmentPreparation.InputHash()},true));SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }
            catch(Exception e){File.WriteAllText(Folder+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
