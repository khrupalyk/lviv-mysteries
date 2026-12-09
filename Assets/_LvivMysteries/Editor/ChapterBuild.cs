using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.TextCore.LowLevel;
namespace LvivMysteries.Editor
{
    public static class ChapterBuild
    {
        public static void Prepare()
        {
            if(Resources.Load<TMP_Settings>("TMP Settings")==null)
            {
                var package=Directory.GetFiles("Library/PackageCache","TMP Essential Resources.unitypackage",SearchOption.AllDirectories).First();
                AssetDatabase.ImportPackage(package,false);AssetDatabase.Refresh();
            }
            const string path="Assets/_LvivMysteries/Resources/Fonts/LvivUI.asset";
            if(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path)==null)
            {
                var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_LvivMysteries/Resources/Fonts/NotoSans-Regular.ttf");
                var asset=TMP_FontAsset.CreateFontAsset(font,48,5,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);asset.name="Lviv Ukrainian UI";
                AssetDatabase.CreateAsset(asset,path);AssetDatabase.AddObjectToAsset(asset.material,asset);foreach(var atlas in asset.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,asset);
                string characters=string.Concat(Enumerable.Range(32,95).Concat(Enumerable.Range(0x400,0x130)).Select(c=>(char)c))+"’·°−→↻✓○□★✕✦–…";
                asset.TryAddCharacters(characters,out string missing);if(missing.Length>0)Debug.LogWarning("Font missing optional glyphs: "+missing);
                EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
            }
            var primary=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            foreach(string family in new[]{"NotoSansSymbols2","NotoSansMath"})
            {
                string target="Assets/_LvivMysteries/Resources/Fonts/"+family+".asset";
                var fallback=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target);
                if(fallback==null){var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/_LvivMysteries/Resources/Fonts/"+family+"-Regular.ttf");fallback=TMP_FontAsset.CreateFontAsset(source,48,5,GlyphRenderMode.SDFAA,512,512,AtlasPopulationMode.Dynamic,true);fallback.name=family;AssetDatabase.CreateAsset(fallback,target);AssetDatabase.AddObjectToAsset(fallback.material,fallback);foreach(var atlas in fallback.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,fallback);fallback.TryAddCharacters("−→↻✓○□★✕✦");EditorUtility.SetDirty(fallback);}
                if(!primary.fallbackFontAssetTable.Contains(fallback))primary.fallbackFontAssetTable.Add(fallback);
            }
            EditorUtility.SetDirty(primary);
            LvivBuild.GenerateScenes();ChapterChecks.Run();AssetDatabase.SaveAssets();
        }
    }
}
