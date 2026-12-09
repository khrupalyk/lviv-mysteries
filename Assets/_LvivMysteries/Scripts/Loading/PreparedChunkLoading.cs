using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public partial class GameRoot
    {
        readonly List<AsyncInstantiateOperation<GameObject>> preparedOperations=new();
        AssetBundle preparedAssetBundle;AssetBundleCreateRequest preparedBundleRequest;AssetBundleRequest preparedBulkRequest;
        IEnumerator ReadPreparedChunks(PreparedEnvironmentCatalog catalog,PreparedEnvironment prepared)
        {
            int count=catalog.chunkResources.Length;prepared.chunks=new Transform[count];var definitions=new PreparedEnvironmentChunk[count];
            var requests=new AsyncOperation[count];var operations=new AsyncInstantiateOperation<GameObject>[count];int next=0,active=0,complete=0,loaded=0;
            var resourceObserved=new bool[count];var requestedAt=new double[count];double pipelineStarted=Time.realtimeSinceStartupAsDouble,nextReport=pipelineStarted+1,resourceMaxMs=0,instantiateTotalMs=0,instantiateMaxMs=0;
            bool asynchronous=PreparedEnvironmentOptions.AsyncInstantiationQA;
            integrationBudget=AsyncInstantiateOperation.GetIntegrationTimeMS();integrationBudgetChanged=true;AsyncInstantiateOperation.SetIntegrationTimeMS(6);
            loadingPriority=Application.backgroundLoadingPriority;loadingPriorityChanged=true;Application.backgroundLoadingPriority=ThreadPriority.High;
            previousUploadSlice=QualitySettings.asyncUploadTimeSlice;previousUploadBuffer=QualitySettings.asyncUploadBufferSize;uploadBudgetChanged=true;
            QualitySettings.asyncUploadTimeSlice=33;QualitySettings.asyncUploadBufferSize=Mathf.Max(previousUploadBuffer,64);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"LVIV_LOADING_UPLOAD_BUDGET previous_slice_ms={previousUploadSlice} previous_buffer_mb={previousUploadBuffer} slice_ms={QualitySettings.asyncUploadTimeSlice} buffer_mb={QualitySettings.asyncUploadBufferSize}");
#endif
            bool bundled=PreparedEnvironmentOptions.BundleQA;GameObject[] bundledPrefabs=null;
            if(bundled)
            {
                if(!catalog.BundleValid)throw new InvalidOperationException("Prepared bundle metadata missing/stale");
                // Local APK StreamingAssets only; no network or downloaded cache.
                preparedBundleRequest=AssetBundle.LoadFromFileAsync(Application.streamingAssetsPath+"/"+catalog.bundleFile);
                yield return preparedBundleRequest;preparedAssetBundle=preparedBundleRequest.assetBundle;preparedBundleRequest=null;
                if(!preparedAssetBundle)throw new InvalidOperationException("Prepared local bundle could not be opened");
                LoadingStage("bundle_ready");
                // One sequential preload avoids repeated dependency traversals and
                // small random reads from the same compressed serialized file.
                preparedBulkRequest=preparedAssetBundle.LoadAllAssetsAsync<GameObject>();yield return preparedBulkRequest;
                var values=preparedBulkRequest.allAssets;bundledPrefabs=new GameObject[count];int found=0;
                foreach(var value in values)
                {
                    var prefab=value as GameObject;var chunk=prefab?prefab.GetComponent<PreparedEnvironmentChunk>():null;
                    if(!chunk||chunk.sourceHash!=catalog.sourceHash||chunk.ordinal<0||chunk.ordinal>=count||bundledPrefabs[chunk.ordinal])throw new InvalidOperationException("Unexpected prepared bundle prefab");
                    bundledPrefabs[chunk.ordinal]=prefab;found++;
                }
                if(found!=count)throw new InvalidOperationException("Prepared bundle prefab count mismatch");
                preparedBulkRequest=null;values=null;LoadingStage("bundle_assets_ready");
            }
            void QueueChunks()
            {
                while(next<count&&active<8){requestedAt[next]=bundled?pipelineStarted:Time.realtimeSinceStartupAsDouble;if(!bundled)requests[next]=Resources.LoadAsync<GameObject>(catalog.chunkResources[next]);next++;active++;}
            }
            while(complete<count)
            {
                QueueChunks();
                double frameStarted=Time.realtimeSinceStartupAsDouble;
                for(int i=0;i<next;i++)
                {
                    if(definitions[i])continue;
                    GameObject instance=null;
                    if(operations[i]==null&&(bundled?bundledPrefabs[i]!=null:requests[i]!=null&&requests[i].isDone))
                    {
                        if(!resourceObserved[i]){resourceObserved[i]=true;loaded++;resourceMaxMs=Math.Max(resourceMaxMs,(Time.realtimeSinceStartupAsDouble-requestedAt[i])*1000);}
                        var prefab=bundled?bundledPrefabs[i]:((ResourceRequest)requests[i]).asset as GameObject;if(!prefab||prefab.activeSelf)throw new InvalidOperationException("Prepared chunk missing or active: "+catalog.chunkResources[i]);
                        if(asynchronous){operations[i]=UnityEngine.Object.InstantiateAsync(prefab,prepared.transform);preparedOperations.Add(operations[i]);}
                        else
                        {
                            double started=Time.realtimeSinceStartupAsDouble;instance=UnityEngine.Object.Instantiate(prefab,prepared.transform);double duration=(Time.realtimeSinceStartupAsDouble-started)*1000;
                            instantiateTotalMs+=duration;instantiateMaxMs=Math.Max(instantiateMaxMs,duration);
                        }
                        prefab=null;
                    }
                    if(asynchronous)
                    {
                        if(operations[i]==null||!operations[i].isDone)continue;
                        var result=operations[i].Result;if(result.Length!=1||!result[0])throw new InvalidOperationException("Prepared chunk instantiation failed "+i);instance=result[0];
                    }
                    if(!instance)continue;
                    var chunk=instance.GetComponent<PreparedEnvironmentChunk>();
                    if(!chunk||chunk.sourceHash!=catalog.sourceHash||chunk.ordinal!=i)throw new InvalidOperationException("Prepared chunk source/ordinal mismatch "+i);
                    definitions[i]=chunk;prepared.chunks[i]=chunk.transform;requests[i]=null;operations[i]=null;if(bundled)bundledPrefabs[i]=null;complete++;active--;
                    // Start the next dependency read as soon as a slot frees,
                    // rather than leaving that slot idle until the next frame.
                    // The eight-request window and clone budget stay bounded.
                    QueueChunks();
                    if((Time.realtimeSinceStartupAsDouble-frameStarted)*1000>=24)break;
                }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if(Time.realtimeSinceStartupAsDouble>=nextReport||complete==count)
                {
                    Debug.Log($"LVIV_LOADING_PIPELINE async={asynchronous} bundled={bundled} requested={next} loaded={loaded} complete={complete} elapsed_ms={(Time.realtimeSinceStartupAsDouble-pipelineStarted)*1000:F1} resource_max_ms={resourceMaxMs:F1} instantiate_total_ms={instantiateTotalMs:F1} instantiate_max_ms={instantiateMaxMs:F1}");nextReport=Time.realtimeSinceStartupAsDouble+1;
                }
#endif
                if(complete<count)yield return null;
            }
            bundledPrefabs=null;preparedOperations.Clear();ReleasePreparedBundle();RestoreIntegrationBudget();LoadingStage("chunk_resources_integrated");
            var anchors=new Dictionary<string,Transform>(StringComparer.Ordinal){{"world",prepared.transform}};var scripts=new List<MonoBehaviour>();var enabled=new List<bool>();var visibility=new List<PreparedOcclusionData>();
            foreach(var chunk in definitions)
            {
                foreach(var anchor in chunk.GetComponentsInChildren<PreparedObjectAnchor>(true))if(!anchors.TryAdd(anchor.key,anchor.transform))throw new InvalidOperationException("Duplicate prepared object key "+anchor.key);
                if(chunk.behaviours==null||chunk.behaviourEnabled==null||chunk.behaviours.Length!=chunk.behaviourEnabled.Length)throw new InvalidOperationException("Prepared behaviour metadata invalid");
                scripts.AddRange(chunk.behaviours);enabled.AddRange(chunk.behaviourEnabled);
                if(chunk.visibility){if(!chunk.visibility.Valid||chunk.visibility.sourceHash!=catalog.sourceHash)throw new InvalidOperationException("Prepared visibility source mismatch");visibility.Add(chunk.visibility);}
                var overview=chunk.GetComponentInChildren<OverviewBatch>(true);if(overview){if(prepared.overview)throw new InvalidOperationException("Duplicate prepared overview");prepared.overview=overview;}
            }
            foreach(var chunk in definitions)foreach(var link in chunk.inspectionLinks)
            {
                if(!link.source||!anchors.TryGetValue(link.targetKey,out var target))throw new InvalidOperationException("Prepared inspection link missing: "+link.targetKey);link.source.viewTarget=target;
            }
            if(!prepared.overview||!prepared.overview.IsPrepared||visibility.Count==0)throw new InvalidOperationException("Prepared overview/visibility missing");
            prepared.sourceHash=catalog.sourceHash;prepared.behaviours=scripts.ToArray();prepared.behaviourEnabled=enabled.ToArray();prepared.visibilityChunks=visibility.ToArray();
            prepared.sourceObjects=catalog.objects;prepared.sourceRenderers=catalog.renderers;prepared.sourceColliders=catalog.colliders;prepared.sourceActions=catalog.actions;
            // Requests/operations no longer retain templates. Live scene references
            // keep their meshes, sprites, materials and immutable libraries alive.
            yield return Resources.UnloadUnusedAssets();LoadingStage("unused_templates_released");
        }
        void ReleasePreparedBundle()
        {
            if(preparedAssetBundle)
            {
                var pendingBundle=preparedAssetBundle;preparedAssetBundle=null;
                if(preparedBulkRequest!=null&&!preparedBulkRequest.isDone)preparedBulkRequest.completed+=operation=>{if(pendingBundle)pendingBundle.Unload(false);};
                else pendingBundle.Unload(false);
            }
            preparedBulkRequest=null;
            if(preparedBundleRequest!=null)
            {
                if(preparedBundleRequest.isDone){var bundle=preparedBundleRequest.assetBundle;if(bundle)bundle.Unload(false);}
                else preparedBundleRequest.completed+=operation=>{var bundle=((AssetBundleCreateRequest)operation).assetBundle;if(bundle)bundle.Unload(false);};
                preparedBundleRequest=null;
            }
        }
    }
}
