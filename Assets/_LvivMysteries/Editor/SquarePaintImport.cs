using UnityEditor;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public class SquarePaintImport:AssetPostprocessor
    {
        void OnPreprocessTexture(){if(!assetPath.Contains("/ChapterTwoArt/")&&!assetPath.Contains("/ChapterTwoMissions/")&&!assetPath.Contains("/SquarePaint/")&&!assetPath.Contains("/ChapterTwo/painted-atlas")&&!assetPath.Contains("/ChapterTwo/gallery-atlas")&&!assetPath.Contains("/ChapterTwo/foliage-atlas")&&!assetPath.Contains("/ChapterTwo/opera-elevation")&&!assetPath.Contains("/ChapterTwo/relief-atlas")&&!assetPath.Contains("/ChapterTwo/residents-atlas")&&!assetPath.Contains("/ChapterTwo/korniakt-tiers")&&!assetPath.Contains("/ChapterTwo/boim-elevation")&&!assetPath.Contains("/ChapterTwo/scientists-ornament")&&!assetPath.Contains("/ChapterTwo/potocki-")&&!assetPath.Contains("/ChapterTwo/bookforum-")&&!assetPath.Contains("/ChapterTwo/highcastle-")&&!assetPath.Contains("/ChapterTwo/folkmuseum-")&&!assetPath.Contains("/ChapterTwo/stryiskyi-")&&!assetPath.Contains("/ChapterTwo/lychakiv-"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.isReadable=true;t.filterMode=FilterMode.Point;t.mipmapEnabled=false;t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=2048;t.npotScale=TextureImporterNPOTScale.None;}
    }
}
