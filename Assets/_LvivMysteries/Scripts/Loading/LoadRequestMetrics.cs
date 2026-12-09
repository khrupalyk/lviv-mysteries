using UnityEngine;
namespace LvivMysteries
{
    // Development diagnostics only. One clock spans the input callback, save/scene
    // work and final playable state; no observer/telemetry polling delay.
    public static class LoadRequestMetrics
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        static bool pending;static string cause,destination;static double started;static int sequence;
#endif
        public static void Begin(string reason,string target=null)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            pending=true;cause=reason;destination=target;started=Time.realtimeSinceStartupAsDouble;sequence++;
            Debug.Log($"LVIV_LOAD_REQUEST_BEGIN sequence={sequence} cause={cause} destination={destination} clock_ms={started*1000:F3}");
#endif
        }
        public static void Cancel()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            pending=false;
#endif
        }
        public static void Ready(SceneKind scene)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(!pending||(!string.IsNullOrEmpty(destination)&&destination!=scene.ToString()))return;
            pending=false;Debug.Log($"LVIV_LOAD_REQUEST_READY sequence={sequence} cause={cause} scene={scene} request_to_ready_ms={(Time.realtimeSinceStartupAsDouble-started)*1000:F3}");
#endif
        }
    }
}
