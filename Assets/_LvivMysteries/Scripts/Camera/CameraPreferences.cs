using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LvivMysteries
{
    [Serializable] public sealed class SceneCameraPreference
    {
        public string scene;public float yaw,pitch,size;
    }
    [Serializable] public sealed class CameraPreferenceData
    {
        public int version=2;public bool tapToWalk=true,streetAssist=true,closeOutdoorPreset;
        public List<SceneCameraPreference> scenes=new();
    }

    // Camera settings never participate in quest-save decoding or migration.
    public static class CameraPreferences
    {
        public static string FileName
        {
            get
            {
                string directory=Application.persistentDataPath;
#if UNITY_EDITOR
                if(GameState.TestDirectory!=null)directory=GameState.TestDirectory;
#endif
                return Path.Combine(directory,"lviv_camera_preferences_v1.json");
            }
        }
        public static CameraPreferenceData Read()
        {
            foreach(string path in new[]{FileName,FileName+".bak"})
                try{if(File.Exists(path)){var data=Decode(File.ReadAllText(path));if(data!=null)return data;}}
                catch(Exception e){Debug.LogWarning("Camera preference recovery: "+e.Message);}
            return new CameraPreferenceData();
        }
        static CameraPreferenceData Decode(string json)
        {
            if(string.IsNullOrWhiteSpace(json)||!json.Contains("\"version\""))return null;
            var data=JsonUtility.FromJson<CameraPreferenceData>(json);if(data==null||data.version<1||data.version>2)return null;
            data.scenes??=new List<SceneCameraPreference>();if(data.version==1){foreach(var saved in data.scenes)if(saved!=null&&saved.scene=="ItalianCourtyard"&&saved.size>=14.8f)saved.size=11;data.version=2;}data.scenes.RemoveAll(s=>s==null||!Enum.TryParse<SceneKind>(s.scene,out var kind)||!Enum.IsDefined(typeof(SceneKind),kind));return data;
        }
        public static void Save(CameraPreferenceData data)
        {
            try
            {
                string path=FileName;Directory.CreateDirectory(Path.GetDirectoryName(path));string tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(data,true));
                if(File.Exists(path))
                {
                    bool valid=false;try{valid=Decode(File.ReadAllText(path))!=null;}catch{}
                    if(valid)File.Copy(path,path+".bak",true);File.Replace(tmp,path,null);
                }
                else File.Move(tmp,path);
            }
            catch(Exception e){Debug.LogWarning("Camera preferences could not be saved: "+e.Message);}
        }
    }
}
