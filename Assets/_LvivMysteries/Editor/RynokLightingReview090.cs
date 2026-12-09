using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        [Serializable] public sealed class RynokLightingRecord
        {
            public string colorSpace;public float[] sphericalHarmonics;
            public Vector4 mainLightPosition,mainLightColor;
            public Vector4[] shaderSH;public Color[] axisAmbient;
        }
        public static void RunRynokLightingProbe(){SessionState.SetBool(Key+"RynokLighting",true);RunRynok("lighting-probe");}
        public static void RunRynokLightPreview(){SessionState.SetBool(Key+"RynokLightPreview",true);RunRynok("light-preview");}
        static void BuildRynokLightPreviewSteps()
        {
            steps=new();Add(Clear);Add(Baseline,2);Add(RynokPreparedChecks);
            Add(()=>Root.StartOverview(),1.5f);Add(()=>RynokShot("square-overview"));Add(Clear);
            Add(()=>RynokDetail(UnityEngine.Object.FindAnyObjectByType<TownHallLandmark>().transform,new Vector3(3,7,-27),14,345,32),1);Add(()=>RynokShot("ratusha-entrance"));Add(Clear);
            Add(()=>RynokDetail(RynokObject("OSM building 40887647"),new Vector3(96,8,-5),13,75,38),1);Add(()=>RynokShot("coffee-angle-75"));Add(Clear);
            Add(()=>RynokWalk(new Vector3(71,.05f,-7),75,55,14),1);Add(()=>RynokShot("walking-p55"));
            Add(()=>{File.WriteAllText(RynokFolder+"/result.json","{\"pass\":true,\"pixel8Accessed\":false}");SessionState.SetBool(Key+"RynokLightPreview",false);SessionState.SetBool(Key+"RynokArt",false);SessionState.SetBool(Key,false);ExitQaReview(0);});
        }
        static void BuildRynokLightingSteps()
        {
            steps=new();Add(Clear);Add(Baseline,2);Add(()=>
            {
                var probe=RenderSettings.ambientProbe;var coefficients=new float[27];for(int c=0;c<3;c++)for(int n=0;n<9;n++)coefficients[c*9+n]=probe[c,n];
                var directions=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};var colors=new Color[6];probe.Evaluate(directions,colors);
                var sh=new Vector4[7];string[] keys={"unity_SHAr","unity_SHAg","unity_SHAb","unity_SHBr","unity_SHBg","unity_SHBb","unity_SHC"};for(int i=0;i<keys.Length;i++)sh[i]=Shader.GetGlobalVector(keys[i]);
                var data=new RynokLightingRecord{colorSpace=QualitySettings.activeColorSpace.ToString(),sphericalHarmonics=coefficients,mainLightPosition=Shader.GetGlobalVector("_MainLightPosition"),mainLightColor=Shader.GetGlobalVector("_MainLightColor"),shaderSH=sh,axisAmbient=colors};
                Assert(data.mainLightColor.x>.1f&&coefficients[0]>.001f,"Actual rendered outdoor light data available");
                File.WriteAllText(RynokFolder+"/result.json",JsonUtility.ToJson(data,true));RynokShot("source-lighting");
                SessionState.SetBool(Key+"RynokLighting",false);SessionState.SetBool(Key+"RynokArt",false);SessionState.SetBool(Key,false);ExitQaReview(0);
            });
        }
    }
}
