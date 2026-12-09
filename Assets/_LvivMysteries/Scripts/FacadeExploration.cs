using UnityEngine;
namespace LvivMysteries
{
    public partial class GameRoot
    {
        public FacadeSceneRegistry Facades{get;private set;}
        public WorldSelection Selection{get;private set;}
        public FacadeInspectionTarget ActiveFacade{get;private set;}
        public int FacadeAnchorIndex{get;private set;}float facadeZoom=1;
        void InitializeExploration(Transform world)
        {
            Facades=gameObject.AddComponent<FacadeSceneRegistry>();Facades.Initialize(world,sceneKind);
            Selection=gameObject.AddComponent<WorldSelection>();Selection.Bind(this,Facades,actions);
        }
        public void InteractWith(WorldAction action)
        {
            if(!WorldReady||!action||ui.ModalOpen||overview||(action.transform.position-player.transform.position).sqrMagnitude>action.range*action.range)return;
            var previous=nearest;nearest=action;Interact();nearest=previous;
        }
        public void StartFacadeView(FacadeInspectionTarget target)
        {
            if(!WorldReady||!outdoor||overview||!target||!CameraController.Modes.Enter(ExplorationCameraMode.Inspect,true,target.transform))return;
            InputRouter?.CancelAll();ui.ResetMovementInput();
            overview=true;arrivalOverview=false;ActiveFacade=target;FacadeAnchorIndex=0;facadeZoom=1;inspectionLandmark=null;ApplyFacadeAnchor(true);
        }
        public void SelectFacadeAnchor(int index)
        {
            if(!ActiveFacade||index<0||index>=ActiveFacade.anchors.Length)return;FacadeAnchorIndex=index;facadeZoom=1;ApplyFacadeAnchor();
        }
        public void ZoomFacade(float multiplier)
        {
            if(!ActiveFacade||!float.IsFinite(multiplier)||multiplier<=0)return;facadeZoom=Mathf.Clamp(facadeZoom*multiplier,.5f,1.6f);ApplyFacadeAnchor();
        }
        void ApplyFacadeAnchor(bool first=false)
        {
            if(!ActiveFacade)return;var anchor=ActiveFacade.anchors[FacadeAnchorIndex];var rotation=Quaternion.Euler(anchor.pitch,anchor.yaw,0);CameraController.SetViewRotation(rotation);
            float size=FacadeAnchorIndex==3?anchor.size:FacadeMath.FrameSize(ActiveFacade.facadeBounds,rotation,worldCamera.aspect);
            overviewTarget=anchor.focus-worldCamera.transform.up*size*.06f;overviewSize=Mathf.Max(1.5f,size*facadeZoom);CameraController.SetView(overviewTarget,overviewSize);
            CameraController.SetClipping(Mathf.Max(.3f,150-FacadeMath.Span(ActiveFacade.facadeBounds,worldCamera.transform.forward)-4),worldCamera.farClipPlane);
            FadeLandmarkForeground(ActiveFacade.transform);if(first)ui.ShowFacadeOverview(ActiveFacade,FacadeAnchorIndex);else ui.RefreshFacadeAnchor(FacadeAnchorIndex);
        }
        void ClearFacadeInspection(){ActiveFacade=null;FacadeAnchorIndex=0;facadeZoom=1;}
    }
}
