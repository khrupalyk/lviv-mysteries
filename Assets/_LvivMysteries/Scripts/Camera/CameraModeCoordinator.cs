using UnityEngine;

namespace LvivMysteries
{
    public enum ExplorationCameraMode { Explore, Inspect, Locked }

    public struct CameraStateSnapshot
    {
        public Vector3 position,focus,worldOffset;
        public Quaternion rotation;
        public float size,nearClip,farClip,yaw,pitch,targetSize;
        public float assistPitch,assistZoomMultiplier,assistWeight;
        public double lastManualInputTime;
        public int cullingMask;
        public CameraFocusPolicy focusPolicy;
    }

    public sealed class CameraModeCoordinator
    {
        readonly ExplorationCameraController controller;
        readonly SpriteRenderer[] sprites;
        readonly bool[] spriteVisibility;
        CameraStateSnapshot previous;
        Transform activatedTarget,watchedTarget;bool previousActive,watchTarget;
        OverviewBatch overviewBatch;
        ExplorationCameraMode viewMode;
        public bool HasView {get;private set;}
        public bool ExternalLock {get;set;}
        public ExplorationCameraMode Mode=>HasView?viewMode:ExternalLock?ExplorationCameraMode.Locked:ExplorationCameraMode.Explore;
        public CameraStateSnapshot Previous=>previous;

        public CameraModeCoordinator(ExplorationCameraController owner,Transform player)
        {
            controller=owner;sprites=player?player.GetComponentsInChildren<SpriteRenderer>(true):System.Array.Empty<SpriteRenderer>();spriteVisibility=new bool[sprites.Length];
        }
        public bool Enter(ExplorationCameraMode mode,bool hidePlayer,Transform target=null)
        {
            if(HasView||mode==ExplorationCameraMode.Explore)return false;
            previous=controller.Capture();HasView=true;viewMode=mode;watchedTarget=target;watchTarget=target!=null;
            for(int i=0;i<sprites.Length;i++)if(sprites[i]){spriteVisibility[i]=sprites[i].enabled;if(hidePlayer)sprites[i].enabled=false;}
            return true;
        }
        public void Activate(Transform target)
        {
            if(!HasView||!target)return;activatedTarget=target;previousActive=target.gameObject.activeSelf;target.gameObject.SetActive(true);
        }
        public void UseOverview(OverviewBatch batch,Vector3 focus,float size)
        {
            if(!HasView||batch==null)return;overviewBatch=batch;batch.Show(true,controller.Output,focus,size);
        }
        public bool TargetLost=>HasView&&watchTarget&&!watchedTarget;
        public void Exit()
        {
            if(!HasView)return;
            // Restore the small walking frustum BEFORE exposing full city detail.
            controller.Restore(previous);
            if(overviewBatch)overviewBatch.Show(false);
            // Overview and illustrated-view adapters must not replace the snapshot mask.
            controller.SetRenderingMask(previous.cullingMask);
            if(activatedTarget)activatedTarget.gameObject.SetActive(previousActive);
            for(int i=0;i<sprites.Length;i++)if(sprites[i])sprites[i].enabled=spriteVisibility[i];
            activatedTarget=null;watchedTarget=null;overviewBatch=null;watchTarget=false;HasView=false;
        }
    }
}
