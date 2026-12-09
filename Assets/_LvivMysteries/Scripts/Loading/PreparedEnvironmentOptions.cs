using UnityEngine;
namespace LvivMysteries
{
    public static class PreparedEnvironmentOptions
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool ForceProcedural;
        public static bool UpgradeQA=>PlayerPrefs.GetInt("lviv_dev_camera_upgrade",0)!=0;
        public static bool AsyncInstantiationQA=>PlayerPrefs.GetInt("lviv_dev_async_chunks",0)!=0;
        public static bool BundleQA=>PlayerPrefs.GetInt("lviv_dev_bundle_chunks",0)!=0;
        // Diagnostic comparison uses the same APK/art. Never changes quest data.
        public static bool Procedural=>ForceProcedural||PlayerPrefs.GetInt("lviv_dev_procedural_oldtown",0)!=0;
#else
        public static bool UpgradeQA=>false;
        public static bool AsyncInstantiationQA=>false;
        public static bool BundleQA=>false;
        public static bool Procedural=>false;
#endif
    }
}
