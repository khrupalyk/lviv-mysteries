#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;

namespace LvivMysteries.Editor
{
    public sealed class AndroidBackActivityManifest : IPostGenerateGradleAndroidProject
    {
        const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
        const string UnityActivity = "com.unity3d.player.UnityPlayerGameActivity";
        const string BackActivity = "com.lvivmysteries.quest.LvivGameActivity";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var manifest = new XmlDocument();
            manifest.Load(file);
            var application = (XmlElement)manifest.SelectSingleNode("/manifest/application");
            var activities = application.SelectNodes("activity").Cast<XmlElement>();
            if (activities.Any(activity => activity.GetAttribute("name", AndroidNamespace) == BackActivity))
                return;

            var unityActivity = activities.SingleOrDefault(activity => activity.GetAttribute("name", AndroidNamespace) == UnityActivity);
            if (unityActivity == null)
                throw new BuildFailedException("Android Back requires the Unity GameActivity application entry point.");

            unityActivity.SetAttribute("name", AndroidNamespace, BackActivity);
            unityActivity.SetAttribute("enableOnBackInvokedCallback", AndroidNamespace, "true");

            // Several existing internal test tools launch the original component explicitly.
            var alias = manifest.CreateElement("activity-alias");
            alias.SetAttribute("name", AndroidNamespace, UnityActivity);
            alias.SetAttribute("targetActivity", AndroidNamespace, BackActivity);
            alias.SetAttribute("exported", AndroidNamespace, "true");
            application.InsertAfter(alias, unityActivity);
            manifest.Save(file);
        }
    }
}
#endif
