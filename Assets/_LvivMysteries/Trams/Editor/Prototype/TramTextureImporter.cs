#if UNITY_EDITOR
using UnityEditor;

namespace LvivMysteries.Trams.Prototype.Editor
{
    public sealed class TramTextureImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_LvivMysteries/Trams/Diagnostics/Textures/") &&
                !assetPath.StartsWith("Assets/_LvivMysteries/Trams/Diagnostics/Sprites/")) return;
            var settings = (TextureImporter)assetImporter;
            settings.filterMode = UnityEngine.FilterMode.Point;
            settings.mipmapEnabled = false;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            if (assetPath.Contains("/Sprites/"))
            {
                settings.textureType = TextureImporterType.Sprite;
                settings.alphaIsTransparency = true;
                settings.spritePixelsPerUnit = 64;
            }
            else settings.textureType = TextureImporterType.Default;
        }
    }
}
#endif
