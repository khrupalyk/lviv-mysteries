using System;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public sealed class PreparedOcclusionLevel {public Material[] materials;}
    [Serializable] public sealed class PreparedOcclusionMaterials {public PreparedOcclusionLevel[] levels;}
    [Serializable] public sealed class PreparedOcclusionGroup
    {
        public OcclusionPart owner;public Renderer[] renderers;public int[] materialSets;
        public Bounds bounds,room;public bool roof,roomCeiling,localizedCutaway;public Vector3 foregroundNormal;
        public SpriteRenderer[] canopies;public Color[] canopyColors;
        public Transform queryRoot;public CameraOcclusionProxy[] queries;
    }
    // Immutable Editor-prepared membership/material/query data. Mutable fades and
    // manager bindings belong to the live scene, never to this serialized record.
    public sealed class PreparedOcclusionData:MonoBehaviour
    {
        public int schema=2;public string sourceHash;public float minimumCoverage=.25f;
        public PreparedOcclusionGroup[] groups;public PreparedOcclusionLibrary library;
        public bool Valid=>schema==2&&!string.IsNullOrEmpty(sourceHash)&&groups!=null&&groups.Length>0&&library&&library.materialSets!=null&&library.materialSets.Length>0;
    }
}
