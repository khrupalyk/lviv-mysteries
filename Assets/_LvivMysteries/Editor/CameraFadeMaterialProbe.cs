using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        public static void RunFadeMaterialProbe(){SessionState.SetBool(Key+"FadeMaterials",true);Run();}
        static void BuildFadeMaterialProbe()
        {
            steps=new();Add(Clear);Add(()=>Root.StartFacadeView(Root.Facades.Find("pharmacy.venue")));Add(()=>Root.SelectFacadeAnchor(3),1);
            Add(()=>
            {
                const string folder="Builds/QA/camera-upgrade-v070/cam04/fade-materials";Directory.CreateDirectory(folder);var lines=new List<string>();var textures=new HashSet<Texture>();
                var groups=(Array)typeof(CameraOcclusionManager).GetField("groups",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Root.OcclusionManager);int index=0;
                foreach(var group in groups)
                {
                    var type=group.GetType();int level=(int)type.GetField("level").GetValue(group);if(level==0)continue;var owner=type.GetField("owner").GetValue(group);var renderers=(Renderer[])type.GetField("renderers").GetValue(group);var originals=(Material[][])type.GetField("originals").GetValue(group);
                    lines.Add("GROUP "+index+" owner="+owner+" bounds="+type.GetField("bounds").GetValue(group));
                    for(int i=0;i<renderers.Length;i++)if(renderers[i])for(int slot=0;slot<originals[i].Length;slot++)
                    {
                        var mat=originals[i][slot];var texture=mat.mainTexture;lines.Add(" renderer="+renderers[i].name+" source="+mat.name+" shader="+mat.shader.name+" color="+(mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor"):Color.white)+" texture="+texture);
                        if(texture is Texture2D bitmap&&bitmap.isReadable&&textures.Add(texture))File.WriteAllBytes(folder+"/"+index+"-"+textures.Count+"-"+mat.name.Replace('/','_')+".png",bitmap.EncodeToPNG());
                    }
                    index++;
                }
                File.WriteAllLines(folder+"/materials.txt",lines);
                var rt=Root.worldCamera.targetTexture;var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=old;File.WriteAllBytes(folder+"/pharmacy-entry-world.png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);
                Root.EndOverview();SessionState.SetBool(Key+"FadeMaterials",false);SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            });
        }
    }
}
