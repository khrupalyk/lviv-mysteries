#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Scripting;

namespace LvivMysteries
{
    sealed class AndroidBackReceiver : MonoBehaviour
    {
        internal const string ObjectName = "Lviv Android Back";
        GameUI ui;

        internal void Bind(GameUI target) => ui = target;

        [Preserve]
        public void HandleAndroidBack(string _) => ui.BackFromExploration();
    }
}
#endif
