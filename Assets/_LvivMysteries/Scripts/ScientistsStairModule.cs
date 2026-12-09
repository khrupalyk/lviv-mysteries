using UnityEngine;
namespace LvivMysteries
{
    // Reusable authored art prefab; uses the production world builder, without another game framework.
    public sealed class ScientistsStairModule:MonoBehaviour
    {
        public float run=5.8f,rise=2.1f;
        void Awake(){WorldBuilder.BuildScientistsStairModule(transform,run,rise);}
    }
    public static partial class WorldBuilder
    {
        public static void BuildScientistsStairModule(Transform parent,float run,float rise)
        {
            var previous=root;var construction=new GameObject("Scientists stair variant geometry").transform;root=construction;
            ScientistsFlight(Vector3.zero,run,rise,0);root=previous;construction.SetParent(parent,false);
        }
        static void ScientistsStairVariant(Vector3 position,float run,float rise,float yaw)
        {
            var prefab=Resources.Load<GameObject>("ChapterTwo/ScientistsStairFlight");if(!prefab)throw new System.InvalidOperationException("Scientists stair art prefab missing");
            var instance=Object.Instantiate(prefab,root,false);var module=instance.GetComponent<ScientistsStairModule>();module.run=run;module.rise=rise;instance.SetActive(true);instance.transform.localPosition=position;instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
