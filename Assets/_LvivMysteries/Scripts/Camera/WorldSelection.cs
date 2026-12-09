using System;
using UnityEngine;
namespace LvivMysteries
{
    public sealed class WorldSelection:MonoBehaviour
    {
        GameRoot game;FacadeSceneRegistry facades;WorldAction[] actions;
        public WorldAction Action{get;private set;}public FacadeInspectionTarget Facade{get;private set;}
        public bool HasSelection=>Action||Facade;
        public bool InReach=>Action&&game.player&&(game.player.transform.position-Action.transform.position).sqrMagnitude<=Action.range*Action.range;
        public event System.Action<Vector3> GroundRequested;
        readonly RaycastHit[] hits=new RaycastHit[256];
        public void Bind(GameRoot root,FacadeSceneRegistry registry,WorldAction[] bindings){game=root;facades=registry;actions=bindings;root.InputRouter.WorldTapped+=SelectAt;root.InputRouter.SelectedInteraction+=InteractSelected;}
        public void Clear(){Action=null;Facade=null;}
        public void Select(WorldAction action){Action=action;Facade=action?facades.ForAction(action):null;}
        public void Select(FacadeInspectionTarget facade){Action=null;Facade=facade;}
        public void SelectAt(Vector2 screen)
        {
            if(!game.ExplorationInputAllowed||game.ui.PointerOverUI(screen))return;
            var camera=game.worldCamera;float scale=Screen.dpi>0?Mathf.Max(.5f,Screen.dpi/160):1;float best=32*scale;WorldAction candidate=null;
            foreach(var action in actions)
            {
                if(!action||!action.gameObject.activeInHierarchy||(action.transform.position-game.player.transform.position).sqrMagnitude>900)continue;
                var p=camera.WorldToViewportPoint(action.transform.position+Vector3.up*.9f);if(p.z<camera.nearClipPlane||p.x<0||p.x>1||p.y<0||p.y>1)continue;
                float d=Vector2.Distance(screen,new Vector2(p.x*Screen.width,p.y*Screen.height));if(d<best&&Visible(action,p)){best=d;candidate=action;}
            }
            if(candidate){Select(candidate);return;}
            var ray=camera.ViewportPointToRay(new Vector3(screen.x/Screen.width,screen.y/Screen.height,0));int count=Physics.RaycastNonAlloc(ray,hits,1000,~(CameraOcclusionManager.QueryMask|Trams.TramSystem.BodyMask),QueryTriggerInteraction.Ignore);
            int closest=-1;float distance=float.MaxValue;
            for(int i=0;i<count;i++){if(hits[i].collider==game.player)continue;if(hits[i].distance<distance){distance=hits[i].distance;closest=i;}}
            if(closest<0){Clear();return;}var hit=hits[closest];var selected=hit.collider.GetComponentInParent<FacadeInspectionTarget>();
            if(selected){facades.AlignFallback(selected,hit.point);Select(selected);return;}
            Clear();GroundRequested?.Invoke(hit.point);
        }
        bool Visible(WorldAction action,Vector3 viewport)
        {
            var ray=game.worldCamera.ViewportPointToRay(viewport);float reach=Mathf.Max(0,viewport.z-game.worldCamera.nearClipPlane-1.3f);
            int count=Physics.RaycastNonAlloc(ray,hits,reach,~(CameraOcclusionManager.QueryMask|Trams.TramSystem.BodyMask),QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var collider=hits[i].collider;if(collider==game.player||collider.GetComponentInParent<WorldAction>()==action)continue;
                var part=collider.GetComponentInParent<OcclusionPart>();if(part&&part.AllowsSightline)continue;return false;
            }
            return true;
        }
        public void Approach()
        {
            if(!game.ExplorationInputAllowed)return;
            if(!HasSelection)return;
            var position=Action?Action.transform.position:Facade.entrance;
            float range=Action?Action.range:2;
            if(!game.Navigation||!game.Navigation.RequestApproach(position,range))
                game.ui.ShowNavigationFeedback("Не вдалося прокласти шлях. Спробуй підійти джойстиком.");
        }
        public void InteractSelected()
        {
            if(!game.ExplorationInputAllowed)return;
            if(Action){if(InReach)game.InteractWith(Action);return;}
            if(Facade)game.StartFacadeView(Facade);
        }
        public void InspectFacade(){if(Facade&&!game.ui.ModalOpen&&!game.overview)game.StartFacadeView(Facade);}
    }
}
