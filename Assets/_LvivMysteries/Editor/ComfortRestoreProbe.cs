using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries.Editor
{
    [InitializeOnLoad] public static class ComfortRestoreProbe
    {
        const string Key="LvivComfortRestoreProbe",Folder="Builds/QA/player-comfort-071/restore-probe";
        static double ready;
        static ComfortRestoreProbe(){EditorApplication.playModeStateChanged+=state=>{if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;GameState.TestDirectory=Path.GetFullPath(Folder);GameState.Load();SceneManager.LoadScene("ItalianCourtyard");ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;};}
        public static void Run(){Directory.CreateDirectory(Folder);GameState.TestDirectory=Path.GetFullPath(Folder);GameState.Current=new SaveData{scene="ItalianCourtyard",spawnId="ch2.entry",x=.07824f,y=.08f,z=.07945f,positionHasHeight=true};GameState.Save();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<ready)return;var root=UnityEngine.Object.FindAnyObjectByType<GameRoot>();if(!root||!root.WorldReady||root.sceneKind!=SceneKind.ItalianCourtyard)return;
            var p=new Vector3(.07824f,.08f,.07945f);root.player.enabled=false;
            var hits=Physics.OverlapCapsule(p+Vector3.up*.6f,p+Vector3.up*1.6f,.4f,~CameraOcclusionManager.QueryMask,QueryTriggerInteraction.Ignore);
            File.WriteAllLines(Folder+"/collisions.txt",hits.Select(c=>c.name+" layer="+c.gameObject.layer+" bounds="+c.bounds+" type="+c.GetType().Name));
            File.WriteAllText(Folder+"/state.json",JsonUtility.ToJson(GameState.Current,true));bool pass=Vector3.Distance(root.player.transform.position,p)<.5f&&hits.Length==0;File.WriteAllText(Folder+"/result.json","{\"pass\":"+(pass?"true":"false")+",\"saveVersion\":3,\"collisionHits\":"+hits.Length+"}");SessionState.SetBool(Key,false);EditorApplication.Exit(pass?0:1);
        }
    }
}
