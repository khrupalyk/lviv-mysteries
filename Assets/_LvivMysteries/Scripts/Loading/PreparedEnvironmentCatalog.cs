using UnityEngine;
namespace LvivMysteries
{
    public sealed class PreparedEnvironmentCatalog:ScriptableObject
    {
        public int schema=2;public SceneKind scene;public string sourceHash,unityVersion,prefabResource;public string[] chunkResources;
        public int chunks,objects,renderers,colliders,actions,assets;
        public string bundleFile,bundleSourceHash;public string[] bundleAssets;public uint bundleCrc;
        public bool BundleValid=>Valid&&bundleSourceHash==sourceHash&&!string.IsNullOrEmpty(bundleFile)&&bundleAssets!=null&&bundleAssets.Length==chunks;
        public bool Valid=>schema==2&&scene==SceneKind.OldTown&&unityVersion==Application.unityVersion&&!string.IsNullOrEmpty(sourceHash)&&chunkResources!=null&&chunkResources.Length==chunks&&chunks>0&&objects>0;
    }
}
