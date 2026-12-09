using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class RynokRenderCostReview090
    {
        const string Key="Rynok090RenderCost",Folder="Builds/QA/rynok-v090/render-cost";
        [Serializable] sealed class Row{public string mesh,material,shader;public int triangles,vertices;public Vector3 center,size;}
        [Serializable] sealed class Summary{public string label;public int sources,triangles,vertices;}
        [Serializable] sealed class Result{public string inputHash;public int sourceCount,triangles,batches40,batches80,batches120;public Summary[] byMesh,byMaterial,byShader;public Row[] sources;}
        static RynokRenderCostReview090(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))EditorApplication.delayCall+=Check;};}
        public static void Run(){Directory.CreateDirectory(Folder);SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;}
        static void Check()
        {
            try
            {
                GameState.TestDirectory=Path.GetFullPath(Folder+"/isolated-saves");GameState.Current=new SaveData();
                var world=new GameObject("Render cost analysis").transform;EnvironmentConstruction.Build(world,SceneKind.OldTown,true);
                var overview=world.gameObject.AddComponent<OverviewBatch>();overview.Capture(world);
                var rotation=Quaternion.Euler(38,45,0);var right=rotation*Vector3.right;var up=rotation*Vector3.up;var points=new List<Vector3>();
                foreach(var r in world.GetComponentInChildren<TownHallLandmark>().GetComponentsInChildren<Renderer>())if(r.enabled){var b=r.bounds;for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)points.Add(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));}
                foreach(var a in world.GetComponentsInChildren<WorldAction>())if(a.kind==ActionKind.Fountain){points.Add(a.transform.position+Vector3.one*3);points.Add(a.transform.position-Vector3.one*3);}
                float minX=points.Min(p=>Vector3.Dot(p,right)),maxX=points.Max(p=>Vector3.Dot(p,right)),minY=points.Min(p=>Vector3.Dot(p,up)),maxY=points.Max(p=>Vector3.Dot(p,up));
                float size=Mathf.Max((maxY-minY)/2/.64f,(maxX-minX)/2/(480f/360)/.92f);var focus=right*((minX+maxX)/2)+up*((minY+maxY)/2)-up*size*.06f;
                var view=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(focus-rotation*Vector3.forward*150,rotation,Vector3.one).inverse;
                float margin=size*1.08f;var planes=GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Ortho(-margin*960f/360,margin*960f/360,-margin,margin,.3f,1000)*view);
                var rows=new List<Row>();var keys40=new HashSet<(Material,int,int)>();var keys80=new HashSet<(Material,int,int)>();var keys120=new HashSet<(Material,int,int)>();
                var field=typeof(OverviewBatch).GetField("sources",BindingFlags.Instance|BindingFlags.NonPublic);
                foreach(var source in (IEnumerable)field.GetValue(overview))
                {
                    var t=source.GetType();var b=(Bounds)t.GetField("bounds").GetValue(source);if(!GeometryUtility.TestPlanesAABB(planes,b))continue;
                    var mesh=(Mesh)t.GetField("mesh").GetValue(source);var material=(Material)t.GetField("material").GetValue(source);
                    rows.Add(new Row{mesh=mesh.name,material=material.name,shader=material.shader.name,triangles=(int)mesh.GetIndexCount(0)/3,vertices=mesh.vertexCount,center=b.center,size=b.size});
                    keys40.Add((material,Mathf.FloorToInt(b.center.x/40),Mathf.FloorToInt(b.center.z/40)));keys80.Add((material,Mathf.FloorToInt(b.center.x/80),Mathf.FloorToInt(b.center.z/80)));keys120.Add((material,Mathf.FloorToInt(b.center.x/120),Mathf.FloorToInt(b.center.z/120)));
                }
                Summary[] Group(Func<Row,string> select)=>rows.GroupBy(select).Select(g=>new Summary{label=g.Key,sources=g.Count(),triangles=g.Sum(r=>r.triangles),vertices=g.Sum(r=>r.vertices)}).OrderByDescending(g=>g.triangles).ToArray();
                var result=new Result{inputHash=EnvironmentPreparation.InputHash(),sourceCount=rows.Count,triangles=rows.Sum(r=>r.triangles),batches40=keys40.Count,batches80=keys80.Count,batches120=keys120.Count,byMesh=Group(r=>r.mesh),byMaterial=Group(r=>r.material),byShader=Group(r=>r.shader),sources=rows.ToArray()};
                File.WriteAllText(Folder+"/result.json",JsonUtility.ToJson(result,true));SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }
            catch(Exception e){File.WriteAllText(Folder+"/failure.txt",e.ToString());SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
