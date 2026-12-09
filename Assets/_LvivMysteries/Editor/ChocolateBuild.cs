using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public class ChocolateAssetImporter:AssetPostprocessor
    {
        void OnPreprocessTexture(){if(!assetPath.Contains("/Chocolate/"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.filterMode=FilterMode.Point;t.mipmapEnabled=false;t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=1024;}
        void OnPreprocessModel(){if(!assetPath.Contains("/Chocolate/Models/"))return;var m=(ModelImporter)assetImporter;m.globalScale=1;m.materialImportMode=ModelImporterMaterialImportMode.None;m.importNormals=ModelImporterNormals.Import;m.isReadable=true;m.addCollider=false;m.importAnimation=false;}
    }
    public static class ChocolateBuild
    {
        public static void DiagnoseTerrace()
        {
            Prepare();var world=new GameObject("Diagnostic terrace");WorldBuilder.ChocolateInterior(world.transform,SceneKind.ChocolateTerrace);var lines=new System.Collections.Generic.List<string>();
            foreach(var f in world.GetComponentsInChildren<MeshFilter>()){var r=f.GetComponent<Renderer>();lines.Add(f.transform.parent.name+"/"+f.name+" local="+f.transform.localPosition+" world="+f.transform.position+" scale="+f.transform.lossyScale+" mesh="+f.sharedMesh.bounds+" worldBounds="+r.bounds+" triangles="+f.sharedMesh.triangles.Length/3);}
            File.WriteAllLines("Builds/QA/v0.4/terrace-mesh-diagnosis.txt",lines);UnityEngine.Object.DestroyImmediate(world);
        }
        public static void InspectModels()
        {
            var lines=new System.Collections.Generic.List<string>();foreach(var path in Directory.GetFiles("Assets/_LvivMysteries/Resources/Chocolate/Models","*.obj")){var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!model)throw new Exception("Model did not import: "+path);int triangles=0;foreach(var f in model.GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;if(m.uv.Length!=m.vertexCount||m.normals.Length!=m.vertexCount)throw new Exception("Missing mapped attributes: "+path);triangles+=m.triangles.Length/3;}lines.Add("PASS "+PrefabUtility.GetPrefabAssetType(model)+" prefab "+path+" triangles="+triangles);}
            Directory.CreateDirectory("Builds/QA/v0.4");File.WriteAllLines("Builds/QA/v0.4/model-prefab-inspection.txt",lines);
        }
        public static void Prepare(){AssetDatabase.Refresh();LvivBuild.GenerateScenes();InspectModels();ChocolateChecks.Run();AssetDatabase.SaveAssets();Directory.CreateDirectory("Builds/QA/v0.4");File.WriteAllText("Builds/QA/v0.4/scene-manifest.txt",string.Join("\n",LvivBuild.ProductionPaths()));Debug.Log("CHOCOLATE_PREPARE_PASS");}
    }
    public static class ChocolateChecks
    {
        static int count;static readonly System.Collections.Generic.List<string> results=new();static void Check(bool pass,string label){if(!pass)throw new Exception("Chocolate check failed: "+label);count++;results.Add("PASS "+label);}
        public static void Run()
        {
            count=0;results.Clear();var s=new SaveData();var q=new ChocolateQuest(s);
            Check(!q.Select("MELT"),"bench needs both clues");q.Inspect("CW_WRAPPER");Check(!q.Select("MELT"),"wrapper alone blocked");q.Inspect("CW_RECIPE_NOTE");
            q.Select("MOLD");Check(s.chocolateSequence.Count==0,"wrong first step immediately resets");q.Select("MELT");q.Select("MOLD");Check(s.chocolateSequence.Count==0&&q.Has("WRAPPER"),"wrong second step immediately resets and preserves evidence");q.Select("MELT");q.Select("TEMPER");Check(!q.Submit(),"wrong sequence");Check(q.Has("WRAPPER")&&q.Has("RECIPE_NOTE")&&s.chocolateSequence.Count==0,"wrong keeps evidence");
            foreach(var step in ChocolateQuest.Sequence)q.Select(step);Check(q.Submit(),"correct sequence");int rewards=s.chocolateFlags.Count;q.Submit();q.Inspect("CW_WRAPPER");Check(s.chocolateFlags.Count==rewards,"idempotent rewards");
            q.Inspect("CW_TERRACE_VIEW");Check(!q.Has("TERRACE_VIEW"),"view requires postcard");q.Inspect("CW_SECRET_NOTE");Check(!q.Has("CHOCOLATE_WORKSHOP_DISCOVERED"),"final requires all prerequisites");
            q.Inspect("CW_CAFE_PHOTO");q.Inspect("CW_TERRACE_VIEW");q.Inspect("CW_SECRET_NOTE");Check(!q.Has("CHOCOLATE_WORKSHOP_DISCOVERED"),"barista prerequisite");q.Inspect("CW_BARISTA");q.Inspect("CW_SECRET_NOTE");Check(q.Has("CHOCOLATE_WORKSHOP_DISCOVERED"),"optional ending");Check(s.chapterFlags.Count==0,"no main quest rewards");
            foreach(string absent in new[]{"RECIPE_COMPLETED","BARISTA_INTERVIEW","CAFE_PHOTO","TERRACE_VIEW"}){var f=new SaveData();f.chocolateFlags.AddRange(new[]{"RECIPE_COMPLETED","BARISTA_INTERVIEW","CAFE_PHOTO","TERRACE_VIEW"});f.chocolateFlags.Remove(absent);new ChocolateQuest(f).Inspect("CW_SECRET_NOTE");Check(!f.chocolateFlags.Contains("CHOCOLATE_WORKSHOP_DISCOVERED"),"final missing "+absent);}
            for(int version=1;version<=3;version++){var old=new SaveData{saveVersion=version,caseComplete=true,pageFound=true,keyFound=true};var d=GameState.Decode(JsonUtility.ToJson(old));Check(d!=null&&d.saveVersion==3&&d.caseComplete&&d.chapterFlags.Contains("COFFEE_CASE_COMPLETE")&&d.chocolateFlags.Count==0,"save migration "+version);}
            foreach(var scene in new[]{"ChocolateShop","ChocolateWorkshop","ChocolateCafe","ChocolateTerrace"}){s.scene=scene;s.spawnId="bad";s.x=float.MaxValue;s.z=0;var d=GameState.Decode(JsonUtility.ToJson(s));Check(d!=null&&SpawnPoints.ValidId(scene,d.spawnId)&&SpawnPoints.InBounds(scene,d.x,d.z),"spawn recovery "+scene);}
            s.scene="ChocolateWorkshop";s.spawnId=ChocolateQuest.Entry(s.scene);s.x=0;s.z=-4.5f;Check(GameState.Decode(JsonUtility.ToJson(s)).chocolateFlags.Contains("CHOCOLATE_WORKSHOP_DISCOVERED"),"completion persistence");
            foreach(var a in ChocolateQuest.Sequence)foreach(var b in ChocolateQuest.Sequence)foreach(var c in ChocolateQuest.Sequence)
            {var d=new SaveData();var test=new ChocolateQuest(d);test.Inspect("CW_WRAPPER");test.Inspect("CW_RECIPE_NOTE");test.Select(a);test.Select(b);test.Select(c);Check(test.Submit()==(a=="MELT"&&b=="TEMPER"&&c=="MOLD"),"sequence "+a+"/"+b+"/"+c);}
            foreach(var clue in new[]{"CW_WRAPPER","CW_RECIPE_NOTE"}){var d=new SaveData();var test=new ChocolateQuest(d);test.Inspect(clue);Check(!test.Select("MELT")&&!test.Submit(),"independent single clue blocked "+clue);}
            for(int n=0;n<=3;n++){var d=new SaveData();var test=new ChocolateQuest(d);test.Inspect("CW_WRAPPER");test.Inspect("CW_RECIPE_NOTE");for(int i=0;i<n;i++)test.Select(ChocolateQuest.Sequence[i]);var reload=GameState.Decode(JsonUtility.ToJson(d));Check(reload.chocolateSequence.Count==n,"partial JSON restart step "+n);for(int i=0;i<n;i++)Check(reload.chocolateSequence[i]==ChocolateQuest.Sequence[i],"partial selection "+n+" index "+i);}
            var oldV3=GameState.Decode("{\"saveVersion\":3,\"scene\":\"OldTown\",\"spawnId\":\"town.start\",\"x\":55,\"z\":-28,\"chapterFlags\":[\"BOOK_COMPLETE\"],\"pageFound\":true,\"keyFound\":true,\"caseComplete\":true}");Check(oldV3.chocolateFlags.Count==0&&oldV3.chapterFlags.Contains("BOOK_COMPLETE")&&oldV3.caseComplete,"old v3 without additive fields");
            var oldFlags=string.Join("|",oldV3.chapterFlags);var side=new ChocolateQuest(oldV3);side.Inspect("CW_WRAPPER");side.Inspect("CW_RECIPE_NOTE");foreach(var v in ChocolateQuest.Sequence)side.Select(v);side.Submit();side.Inspect("CW_BARISTA");side.Inspect("CW_CAFE_PHOTO");side.Inspect("CW_TERRACE_VIEW");side.Inspect("CW_SECRET_NOTE");Check(string.Join("|",oldV3.chapterFlags)==oldFlags&&side.Has("CHOCOLATE_WORKSHOP_DISCOVERED"),"BOOK_COMPLETE and all main flags preserved through side ending");
            var savedCurrent=GameState.Current;var savedDirectory=GameState.TestDirectory;string storage=Path.GetFullPath("Builds/QA/v0.4/check-saves");Directory.CreateDirectory(storage);
            try{GameState.TestDirectory=storage;foreach(var file in Directory.GetFiles(storage,"*.json*"))File.Delete(file);GameState.Current=oldV3;GameState.Save();GameState.Save();File.WriteAllText(GameState.PathName,"damaged-primary");GameState.Current=null;Check(GameState.Load()&&new ChocolateQuest(GameState.Current).Has("CHOCOLATE_WORKSHOP_DISCOVERED")&&GameState.Current.chapterFlags.Contains("BOOK_COMPLETE"),"damaged primary restores valid backup without main or side reward loss");File.WriteAllText(GameState.PathName+".bak","damaged-backup");GameState.Current=null;Check(!GameState.Load(),"both damaged saves safely rejected");foreach(var file in Directory.GetFiles(storage,"*.json*"))File.Delete(file);Check(!GameState.Load(),"missing save remains New Game");}
            finally{GameState.Current=savedCurrent;GameState.TestDirectory=savedDirectory;}
            Directory.CreateDirectory("Builds/QA/v0.4");File.WriteAllText("Builds/QA/v0.4/chocolate-checks.txt",string.Join("\n",results)+"\nPASS TOTAL "+count+" quest/save checks\n");Debug.Log("CHOCOLATE_CHECKS_PASS "+count);
        }
    }
}
