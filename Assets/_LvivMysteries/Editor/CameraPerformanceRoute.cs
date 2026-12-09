using UnityEngine;
using UnityEngine.EventSystems;

namespace LvivMysteries.Editor
{
    // Same two walking routes as CAM-00, through the existing Canvas joystick.
    // Setup poses happen before warmup. This component never moves a transform.
    public sealed class CameraPerformanceRoute
    {
        GameRoot root;Vector3[] points;int point;VirtualStick stick;PointerEventData pointer;
        public void Begin(GameRoot game,Vector3[] route)
        {
            root=game;points=route;stick=Object.FindAnyObjectByType<VirtualStick>();pointer=new PointerEventData(EventSystem.current){pointerId=781};
            var rect=(RectTransform)stick.transform;pointer.position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));stick.OnPointerDown(pointer);
        }
        public void Tick()
        {
            if(!root||!root.WorldReady||root.ui.ModalOpen||root.overview)return;
            var delta=points[point]-root.player.transform.position;delta.y=0;if(delta.magnitude<1){point=(point+1)%points.Length;delta=points[point]-root.player.transform.position;delta.y=0;}
            var forward=root.worldCamera.transform.forward;forward.y=0;forward.Normalize();var right=root.worldCamera.transform.right;right.y=0;right.Normalize();
            var input=new Vector2(Vector3.Dot(delta.normalized,right),Vector3.Dot(delta.normalized,forward));var rect=(RectTransform)stick.transform;
            pointer.position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center+input*stick.TravelRadius));stick.OnDrag(pointer);
        }
        public void Stop(){if(stick&&pointer!=null)stick.OnPointerUp(pointer);}
    }
}
