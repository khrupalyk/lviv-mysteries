using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public sealed class PreparedInspectionLink {public MapInspection source;public string targetKey;}
    public sealed class PreparedEnvironmentChunk:MonoBehaviour
    {
        public string sourceHash;public int ordinal;public MonoBehaviour[] behaviours;public bool[] behaviourEnabled;
        public PreparedOcclusionData visibility;public PreparedInspectionLink[] inspectionLinks;
    }
}
