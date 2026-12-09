using System;
using System.IO;
using System.Reflection;
using UnityEditor;

namespace LvivMysteries.Editor
{
    public static partial class CameraUpgradeReview
    {
        static EditorWindow qaView;static int originalViewSize=-1;static bool originalMaximized;static string originalWarmLayout;static bool qaExitPending;
        // A free-aspect Editor window can resize while synthetic gestures are in
        // flight. Hold a native UI size for acceptance and restore it on exit.
        internal static void UseFixedQaViewport()
        {
            qaExitPending=false;EditorApplication.quitting-=RestoreOrdinaryViewportOnQuit;EditorApplication.quitting+=RestoreOrdinaryViewportOnQuit;
            PrepareWarmLayout();
            var assembly=typeof(UnityEditor.Editor).Assembly;var type=assembly.GetType("UnityEditor.GameViewSizes");
            var instance=type.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);var group=type.GetProperty("currentGroup").GetValue(instance);
            qaView=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));originalMaximized=qaView.maximized;var property=qaView.GetType().GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);originalViewSize=(int)property.GetValue(qaView);
            int count=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null),selected=-1;
            for(int i=0;i<count;i++)
            {
                var value=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});var sizeType=value.GetType();
                if((int)sizeType.GetProperty("width").GetValue(value)==1920&&(int)sizeType.GetProperty("height").GetValue(value)==1080){selected=i;break;}
            }
            if(selected<0)
            {
                var value=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),1920,1080,"Camera QA 1920x1080"});group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{value});selected=count;
            }
            qaView.GetType().GetMethod("SizeSelectionCallback").Invoke(qaView,new object[]{selected,null});qaView.Focus();qaView.Repaint();EditorApplication.QueuePlayerLoopUpdate();
            UnityEngine.Debug.Log("LVIV_QA_VIEW maximized="+qaView.maximized+" docked="+qaView.docked+" previous="+originalMaximized+" fixed_ui=1920x1080");
        }
        static Type WindowLayoutType=>typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.WindowLayout");
        static bool LoadQaLayout(string path)
        {
            var method=WindowLayoutType.GetMethod("TryLoadWindowLayout",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(string),typeof(bool),typeof(bool),typeof(bool),typeof(bool)},null);
            if(method==null)throw new MissingMethodException("Unity WindowLayout.TryLoadWindowLayout");
            return (bool)method.Invoke(null,new object[]{path,false,false,true,true});
        }
        static void PrepareWarmLayout()
        {
            if(!SessionState.GetBool(Key+"FramePerformance",false)||Environment.GetEnvironmentVariable("LVIV_CAMERA_QA_MAXIMIZED")!="1")return;
            string directory=Path.GetFullPath("Builds/QA/camera-upgrade-v070/cam07b/editor-layout-snapshots");Directory.CreateDirectory(directory);
            originalWarmLayout=Path.Combine(directory,DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ")+".wlt");
            WindowLayoutType.GetMethod("SaveWindowLayout",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(string),typeof(bool)},null).Invoke(null,new object[]{originalWarmLayout,true});
            string layout=Path.Combine(EditorApplication.applicationContentsPath,"Resources/Layouts/Default.wlt");
            if(!File.Exists(layout)||!LoadQaLayout(layout))throw new InvalidOperationException("Cannot establish a docked Editor layout for the controlled warm comparison");
            UnityEngine.Debug.Log("LVIV_QA_LAYOUT original="+originalWarmLayout+" comparison="+layout);
        }
        static void PrepareWarmViewport()
        {
            // Apply only after Play Mode/layout initialization, then let a UI
            // update finish before validating this optional comparison setup.
            if(Environment.GetEnvironmentVariable("LVIV_CAMERA_QA_MAXIMIZED")!="1")return;
            qaView.maximized=true;qaView.Focus();qaView.Repaint();
        }
        static void ValidateWarmViewport()
        {
            bool requested=Environment.GetEnvironmentVariable("LVIV_CAMERA_QA_MAXIMIZED")=="1";
            UnityEngine.Debug.Log("LVIV_QA_WARM_VIEW maximized="+qaView.maximized+" docked="+qaView.docked+" requested="+requested+" fixed_ui=1920x1080 target_fps=30");
            if(requested&&!qaView.maximized)throw new InvalidOperationException("Requested maximized Game View was not applied after layout update");
        }
        static void RestoreQaViewport()
        {
            if(qaView&&originalViewSize>=0)
            {
                qaView.GetType().GetMethod("SizeSelectionCallback").Invoke(qaView,new object[]{originalViewSize,null});originalViewSize=-1;
                qaView.maximized=originalMaximized;
            }
            if(!string.IsNullOrEmpty(originalWarmLayout))
            {
                string path=originalWarmLayout;
                if(!LoadQaLayout(path))throw new InvalidOperationException("Original Editor layout was not restored: "+path);
                originalWarmLayout=null;
                UnityEngine.Debug.Log("LVIV_QA_LAYOUT restored="+path);
            }
        }
        static void RestoreOrdinaryViewportOnQuit()
        {
            // Loading/unmaximizing a layout after native window teardown has
            // begun can open Unity's layout-reset dialog. Warm exits restore
            // on an Editor update before requesting shutdown instead.
            if(string.IsNullOrEmpty(originalWarmLayout))RestoreQaViewport();
        }
        static void ExitQaReview(int code)
        {
            if(qaExitPending)return;qaExitPending=true;UnityEngine.Application.logMessageReceived-=Log;
            EditorApplication.focusChanged-=RecordWarmFocus;
            EditorApplication.delayCall+=()=>
            {
                try{RestoreQaViewport();}
                catch(Exception error){Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/layout-restore-failure.txt",error.ToString());code=1;}
                EditorApplication.Exit(code);
            };
        }
    }
}
