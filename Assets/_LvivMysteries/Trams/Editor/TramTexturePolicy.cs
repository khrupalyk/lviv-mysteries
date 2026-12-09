using UnityEditor;
namespace LvivMysteries.Editor
{
    public sealed class TramTexturePolicy:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/Resources/Trams/tram-atlas"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.filterMode=UnityEngine.FilterMode.Point;t.mipmapEnabled=false;t.wrapMode=UnityEngine.TextureWrapMode.Clamp;t.maxTextureSize=512;t.textureCompression=TextureImporterCompression.Uncompressed;t.isReadable=false;
        }
    }
}
