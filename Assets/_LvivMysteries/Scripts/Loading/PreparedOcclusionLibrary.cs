using UnityEngine;
namespace LvivMysteries
{
    // Shared immutable rows; chunk records refer to indices without duplicating
    // thousands of equivalent per-renderer arrays.
    public sealed class PreparedOcclusionLibrary:ScriptableObject
    {public int variantCount;public PreparedOcclusionMaterials[] materialSets;}
}
