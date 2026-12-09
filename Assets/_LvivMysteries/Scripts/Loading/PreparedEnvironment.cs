using System.Collections;
using UnityEngine;
namespace LvivMysteries
{
    public sealed class PreparedEnvironment:MonoBehaviour
    {
        public string sourceHash;public Transform[] chunks;public MonoBehaviour[] behaviours;public bool[] behaviourEnabled;
        public OverviewBatch overview;public PreparedOcclusionData visibility;public int sourceObjects,sourceRenderers,sourceColliders,sourceActions;
        public PreparedOcclusionData[] visibilityChunks;
        public IEnumerator ActivateChunks(float budgetMilliseconds=32)
        {
            double start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<chunks.Length;i++)
            {
                double chunkStart=Time.realtimeSinceStartupAsDouble;chunks[i].gameObject.SetActive(true);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                double duration=(Time.realtimeSinceStartupAsDouble-chunkStart)*1000;
                if(duration>150)Debug.Log($"LVIV_LOADING_CHUNK ordinal={i} activation_ms={duration:F1}");
#endif
                if((Time.realtimeSinceStartupAsDouble-start)*1000>=budgetMilliseconds){yield return null;start=Time.realtimeSinceStartupAsDouble;}
            }
        }
        public IEnumerator EnableBehaviours(float budgetMilliseconds=6)
        {
            double start=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<behaviours.Length;i++)
            {
                if(behaviours[i])behaviours[i].enabled=behaviourEnabled[i];
                if((Time.realtimeSinceStartupAsDouble-start)*1000>=budgetMilliseconds){yield return null;start=Time.realtimeSinceStartupAsDouble;}
            }
        }
    }
}
