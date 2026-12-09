using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace LvivMysteries
{
    public partial class GameRoot
    {
        float integrationBudget;bool integrationBudgetChanged;ThreadPriority loadingPriority;bool loadingPriorityChanged;
        int previousUploadSlice,previousUploadBuffer;bool uploadBudgetChanged;
        IEnumerator LoadPreparedWorld(Transform placeholder,ExplorationConfiguration configuration)
        {
            var steps=LoadPreparedSteps(placeholder,configuration);
            while(true)
            {
                bool more;try{more=steps.MoveNext();}catch(Exception error){LoadRequestMetrics.Cancel();ReleasePreparedBundle();RestoreIntegrationBudget();Debug.LogException(error);ui.ShowWorldLoadFailure(ReturnToTitleAfterLoadFailure);yield break;}
                if(!more)yield break;yield return steps.Current;
            }
        }
        IEnumerator LoadPreparedSteps(Transform placeholder,ExplorationConfiguration configuration)
        {
            yield return null; // Present native UI before loading any heavy asset.
            LoadingStage("native_ui_presented");
            var catalog=Resources.Load<PreparedEnvironmentCatalog>("Exploration/Prepared/OldTown");
            if(!catalog||!catalog.Valid)throw new InvalidOperationException("Prepared OldTown catalog is missing or invalid");
            var world=placeholder;var prepared=world.gameObject.AddComponent<PreparedEnvironment>();
            ui.SetWorldLoadingStage("Відкриваємо вулиці міста…");
            var integration=ReadPreparedChunks(catalog,prepared);while(integration.MoveNext())yield return integration.Current;
            var chunks=prepared.ActivateChunks();while(chunks.MoveNext())yield return chunks.Current;
            LoadingStage("chunks_activated");
            ui.SetWorldLoadingStage("Готуємо освітлення й видимість…");
            overviewBatch=prepared.overview;
            if(configuration.completeInteriorSurfaces)
            {
                if(prepared.visibilityChunks==null||prepared.visibilityChunks.Length==0)throw new InvalidOperationException("Prepared visibility missing");
                OcclusionManager=gameObject.AddComponent<CameraOcclusionManager>();var visibility=OcclusionManager.BindPrepared(prepared.visibilityChunks);
                while(visibility.MoveNext())yield return visibility.Current;
            }
            LoadingStage("visibility_ready");
            // Activation is synchronous in the hierarchy; global scene discovery
            // can lag registration until the next player loop. Bind directly.
            actions=world.GetComponentsInChildren<WorldAction>();
            if(actions.Length!=catalog.actions)throw new InvalidOperationException("Prepared action binding incomplete");
            BuildCharacters(actions);
            foreach(var renderer in world.GetComponentsInChildren<Renderer>())if(renderer.enabled)BuiltWorldRenderers++;
            ui.SetWorldLoadingStage("Знаходимо безпечне місце для повернення…");
            InitializeExploration(world);
            if(configuration.navigationEnabled||PreparedEnvironmentOptions.UpgradeQA){Navigation=gameObject.AddComponent<TapToWalkController>();Navigation.Bind(this);}
            StreetAssistance=gameObject.AddComponent<NarrowStreetAssistance>();StreetAssistance.Bind(this,world);
            LoadingStage("navigation_facades_ready");
            var behaviours=prepared.EnableBehaviours();while(behaviours.MoveNext())yield return behaviours.Current;
            // Let Start/LateUpdate reconstruct caches and current-save visual states
            // while movement, interactions, world rendering and saving remain locked.
            yield return null;yield return null;
            LoadingStage("state_reconciled");
            if(!RestorePosition())throw new InvalidOperationException("Prepared OldTown has no safe return point");
            CameraController.SetRenderingMask(loadingCameraMask);
            loadingWorld=false;WorldReady=true;ui.CloseWorldLoading();StartReadyWorld(true);
            Debug.Log($"LVIV_SCENE_READY {sceneKind} build_ms={(Time.realtimeSinceStartupAsDouble-loadStarted)*1000:F1} launch_elapsed_ms={Time.realtimeSinceStartupAsDouble*1000:F1} prepared=1 max_loading_frame_ms={loadingMaxFrameMs:F1} world_renderers={BuiltWorldRenderers} engine_allocated_mb={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f:F1}");
        }
        void ReturnToTitleAfterLoadFailure(){loadingWorld=false;GameState.Current=null;SceneManager.LoadScene("OldTown");}
        void LoadingStage(string stage)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"LVIV_LOADING_STAGE {stage} elapsed_ms={(Time.realtimeSinceStartupAsDouble-loadStarted)*1000:F1} frame={Time.frameCount} max_frame_ms={loadingMaxFrameMs:F1}");
#endif
        }
        void RestoreIntegrationBudget()
        {
            if(integrationBudgetChanged){AsyncInstantiateOperation.SetIntegrationTimeMS(integrationBudget);integrationBudgetChanged=false;}
            if(loadingPriorityChanged){Application.backgroundLoadingPriority=loadingPriority;loadingPriorityChanged=false;}
            if(uploadBudgetChanged){QualitySettings.asyncUploadTimeSlice=previousUploadSlice;QualitySettings.asyncUploadBufferSize=previousUploadBuffer;uploadBudgetChanged=false;}
        }
        void OnDestroy(){foreach(var operation in preparedOperations)if(!operation.isDone)operation.Cancel();preparedOperations.Clear();ReleasePreparedBundle();RestoreIntegrationBudget();}
    }
}
