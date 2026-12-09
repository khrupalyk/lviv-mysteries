using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LvivMysteries.Editor
{
    // Editor-only regression for the Android font-material occlusion failure.
    [InitializeOnLoad] public static class ChocolateOcclusionReview
    {
        const string Key="ChocolateOcclusionReview";
        static GameObject fixture;static OcclusionPart part;static Renderer geometry,unsupported;static TMP_Text label;
        static Material original,font;static double next;static int phase;
        static readonly System.Collections.Generic.List<string> results=new();
        static ChocolateOcclusionReview(){EditorApplication.playModeStateChanged+=Mode;}
        public static void Run(){SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(LvivBuild.ProductionPaths()[0]);EditorApplication.isPlaying=true;}
        static void Mode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;
            next=EditorApplication.timeSinceStartup+3;EditorApplication.update+=Tick;Application.logMessageReceived+=Log;
        }
        static void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||text.Contains("doesn't have a")&&text.Contains("property"))End(false,text+"\n"+stack);}
        static void Check(bool condition,string message){if(!condition)throw new Exception(message);results.Add("PASS "+message);}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            try
            {
                if(phase==0)
                {
                    var source=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).First(t=>t.fontSharedMaterial!=null&&!t.fontSharedMaterial.HasProperty("_BaseColor")&&!t.fontSharedMaterial.HasProperty("_Color"));
                    fixture=new GameObject("Editor-only occlusion shader regression");fixture.transform.position=Vector3.one*1000;
                    var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.transform.SetParent(fixture.transform,false);geometry=cube.GetComponent<Renderer>();original=Resources.Load<Material>("WorldLit");geometry.sharedMaterial=original;
                    var text=new GameObject("TMP child");text.transform.SetParent(fixture.transform,false);label=text.AddComponent<TextMeshPro>();label.font=source.font;label.text="Тест";label.ForceMeshUpdate();font=label.fontSharedMaterial;
                    var bare=new GameObject("Font shader without TMP ancestor");bare.transform.SetParent(fixture.transform,false);unsupported=bare.AddComponent<MeshRenderer>();unsupported.sharedMaterial=font;
                    part=fixture.AddComponent<OcclusionPart>();part.Obstruct();phase=1;next=EditorApplication.timeSinceStartup+.08;return;
                }
                if(phase==1)
                {
                    var selected=(Renderer[])typeof(OcclusionPart).GetField("renderers",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(part);
                    Check(selected!=null&&selected.Contains(geometry),"supported geometry enters occlusion group");
                    Check(!selected.Contains(unsupported)&&selected.All(r=>r.GetComponentInParent<TMP_Text>()==null),"TMP and unsupported shader excluded before material cloning");
                    Check(label.fontSharedMaterial==font&&unsupported.sharedMaterial==font,"font materials remain unchanged");
                    Check(geometry.sharedMaterial!=original&&geometry.sharedMaterial.color.a<1,"supported geometry fades without shader-property errors");
                    phase=2;next=EditorApplication.timeSinceStartup+1;return;
                }
                Check(geometry.sharedMaterial==original,"geometry original material restored after hysteresis");
                Check(label.fontSharedMaterial==font&&label.GetComponent<Renderer>().enabled,"world label stays visible throughout occlusion");
                UnityEngine.Object.Destroy(fixture);End(true,"CHOCOLATE_OCCLUSION_PASS");
            }
            catch(Exception e){End(false,e.ToString());}
        }
        static void End(bool passed,string result)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
            results.Add(result);Directory.CreateDirectory("Builds/QA/v0.4/playmode");File.WriteAllLines("Builds/QA/v0.4/playmode/occlusion-regression.txt",results);Debug.Log(result);EditorApplication.Exit(passed?0:1);
        }
    }
}
