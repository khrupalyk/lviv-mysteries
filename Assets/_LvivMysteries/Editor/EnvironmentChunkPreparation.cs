using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace LvivMysteries.Editor
{
    public static partial class EnvironmentPreparation
    {
        public const string DiagnosticFolder="Assets/_LvivMysteries/Generated/Exploration/Prepared";
        static List<Transform> RuntimeChunks(PreparedEnvironment data)
        {
            // The overview list references only the meshes beneath its own root.
            // Move its component there so it remains local to one chunk prefab.
            var overviewRoot=world.Find("Overview static batches");if(!overviewRoot)throw new InvalidOperationException("Prepared overview hierarchy missing");
            var localOverview=overviewRoot.gameObject.AddComponent<OverviewBatch>();localOverview.CopyPreparedFrom(overview);Object.Destroy(overview);overview=localOverview;data.overview=overview;
            var children=new List<Transform>();foreach(Transform child in world)children.Add(child);
            var indices=new Dictionary<Transform,int>();for(int i=0;i<children.Count;i++)indices.Add(children[i],i);
            int[] parent=Enumerable.Range(0,children.Count).ToArray();
            int Find(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            Transform Top(Transform t){while(t&&t.parent!=world)t=t.parent;return t;}
            void Join(Transform a,Transform b){a=Top(a);b=Top(b);if(!a||!b)throw new InvalidOperationException("Visibility ownership escaped prepared world");int x=Find(indices[a]),y=Find(indices[b]);if(x!=y)parent[y]=x;}
            // Keep every shared owner and all of its renderers in one resource.
            foreach(var part in world.GetComponentsInChildren<OcclusionPart>(true))if(part.sharedOwner)Join(part.transform,part.sharedOwner.transform);
            foreach(var group in visibility.groups)foreach(var renderer in group.renderers)Join(group.owner.transform,renderer.transform);
            var families=new Dictionary<int,List<Transform>>();
            for(int i=0;i<children.Count;i++){int id=Find(i);if(!families.TryGetValue(id,out var family))families.Add(id,family=new List<Transform>());family.Add(children[i]);}
            var chunks=new List<Transform>();Transform chunk=null;int weight=0;
            foreach(var family in families.Values)
            {
                int count=family.Sum(c=>c.GetComponentsInChildren<Transform>(true).Length);
                if(!chunk||weight+count>1200){chunk=new GameObject("Prepared city chunk "+chunks.Count).transform;chunk.SetParent(world,false);chunks.Add(chunk);weight=0;}
                foreach(var child in family)child.SetParent(chunk,true);weight+=count;
            }
            var anchors=new Dictionary<Transform,string>();int anchorIndex=0;
            foreach(var root in chunks)
            {
                var metadata=root.gameObject.AddComponent<PreparedEnvironmentChunk>();metadata.sourceHash=inputHash;metadata.ordinal=chunks.IndexOf(root);
                var surviving=Enumerable.Range(0,scripts.Length).Where(i=>scripts[i]&&(scripts[i].transform==root||scripts[i].transform.IsChildOf(root))).ToArray();
                metadata.behaviours=surviving.Select(i=>scripts[i]).ToArray();metadata.behaviourEnabled=surviving.Select(i=>enabledScripts[i]).ToArray();
                var groups=visibility.groups.Where(g=>g.owner.transform==root||g.owner.transform.IsChildOf(root)).ToArray();
                if(groups.Length>0){metadata.visibility=root.gameObject.AddComponent<PreparedOcclusionData>();metadata.visibility.sourceHash=inputHash;metadata.visibility.minimumCoverage=visibility.minimumCoverage;metadata.visibility.library=visibility.library;metadata.visibility.groups=groups;}
                var links=new List<PreparedInspectionLink>();
                foreach(var inspection in root.GetComponentsInChildren<MapInspection>(true))
                {
                    var target=inspection.viewTarget;if(!target||target==root||target.IsChildOf(root))continue;
                    string key;
                    if(target==world)key="world";
                    else if(!anchors.TryGetValue(target,out key)){key="prepared.target."+anchorIndex++;anchors.Add(target,key);target.gameObject.AddComponent<PreparedObjectAnchor>().key=key;}
                    links.Add(new PreparedInspectionLink{source=inspection,targetKey=key});
                }
                metadata.inspectionLinks=links.ToArray();
            }
            if(chunks.Sum(c=>c.GetComponent<PreparedEnvironmentChunk>().visibility?.groups.Length??0)!=visibility.groups.Length)throw new InvalidOperationException("Visibility group chunk partition incomplete");
            data.chunks=chunks.ToArray();return chunks;
        }
        static string[] SaveRuntimeChunks(List<Transform> chunks)
        {
            string directory=Folder+"/Chunks";AssetDatabase.DeleteAsset(directory);Directory.CreateDirectory(directory);AssetDatabase.Refresh();var resources=new string[chunks.Count];
            for(int i=0;i<chunks.Count;i++)
            {
                var root=chunks[i];var metadata=root.GetComponent<PreparedEnvironmentChunk>();
                var targets=metadata.inspectionLinks.Select(link=>link.source.viewTarget).ToArray();
                for(int j=0;j<targets.Length;j++)metadata.inspectionLinks[j].source.viewTarget=null;
                try
                {
                    // Reject every unexpected scene-object reference; only explicit
                    // stable inspection links are allowed to cross chunk files.
                    foreach(var component in root.GetComponentsInChildren<Component>(true))
                    {
                        if(!component)continue;var serialized=new SerializedObject(component);var property=serialized.GetIterator();
                        while(property.Next(true))if(property.propertyType==SerializedPropertyType.ObjectReference)
                        {
                            if(component is Transform&&component.transform==root&&property.propertyPath=="m_Father")continue;
                            var value=property.objectReferenceValue;if(!value||EditorUtility.IsPersistent(value))continue;
                            Transform target=value is Component c?c.transform:value is GameObject go?go.transform:null;
                            if(target&&target!=root&&!target.IsChildOf(root))throw new InvalidOperationException("Unbound cross-chunk reference "+component.GetType().Name+"."+property.propertyPath+" -> "+target.name);
                        }
                    }
                    root.gameObject.SetActive(false);string filename="OldTown-"+i.ToString("D3");
                    if(!PrefabUtility.SaveAsPrefabAsset(root.gameObject,directory+"/"+filename+".prefab"))throw new InvalidOperationException("Chunk save failed "+i);
                    resources[i]="Exploration/Prepared/Chunks/"+filename;
                }
                finally{for(int j=0;j<targets.Length;j++)metadata.inspectionLinks[j].source.viewTarget=targets[j];}
            }
            return resources;
        }
    }
}
