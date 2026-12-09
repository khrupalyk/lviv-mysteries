using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using RecordedTouch=UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace LvivMysteries
{
    // UI/joystick keep pointer ownership. Only eligible world fingers join pinch.
    [DefaultExecutionOrder(-40)] public sealed class ExplorationInputRouter:MonoBehaviour
    {
        GameRoot game;ExplorationCameraController cameraController;ExplorationConfiguration settings;
        readonly WorldPointerGesture[] touches=new WorldPointerGesture[10];WorldPointerGesture mouse;
        bool mouseOrbit;float pinchDistance;int pinchA=-1,pinchB=-1;
        int cancelledThroughFrame=-1;
        public event Action<Vector2> WorldTapped;
        public event Action SelectedInteraction;
        public event Action GesturesCancelled;
#if UNITY_EDITOR
        public bool TouchInputForTests {get;set;}
#endif
        public bool GestureActive=>mouseOrbit||pinchA>=0||AnyWorldDrag();
        public void Bind(GameRoot root,ExplorationConfiguration configuration)
        {game=root;cameraController=root.CameraController;settings=configuration;}
        void OnEnable(){EnhancedTouchSupport.Enable();}
        float DpScale=>Screen.dpi>0?Mathf.Max(.5f,Screen.dpi/160):1;
        bool AnyWorldDrag(){for(int i=0;i<touches.Length;i++)if(touches[i].active&&touches[i].owner==WorldGestureOwner.World&&touches[i].dragged)return true;return false;}
        void Update()
        {
            using var allocations=new ExplorationAllocations.Scope(ExplorationAllocationArea.Input);
            if(!game||!game.ui)return;
            var keyboard=Keyboard.current;
            if(keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame){game.ui.BackFromExploration();return;}
            if(!cameraController||!cameraController.PublicControlsEnabled)return;
            if(!game.ExplorationInputAllowed)
            {
                if(game.ActiveFacade)
                {
                    if(Time.frameCount<=cancelledThroughFrame)return;
                    bool facadeTouch=Application.isMobilePlatform;
#if UNITY_EDITOR
                    facadeTouch|=TouchInputForTests;
#endif
                    if(facadeTouch)TouchInput();else if(Mouse.current!=null&&!game.ui.PointerOverUI(Mouse.current.position.ReadValue()))
                    {float scroll=Mouse.current.scroll.ReadValue().y;if(Mathf.Abs(scroll)>.01f)game.ZoomFacade(Mathf.Exp(-scroll*.001f));}
                    return;
                }
                CancelAll();return;
            }
            // Android can retain a rapid Began/Ended across input updates after
            // the UI click has already removed its panel. Do not adopt that
            // closing contact as a new world gesture in the following updates.
            if(Time.frameCount<=cancelledThroughFrame)return;
            cameraController.Modes.ExternalLock=false;
            if(keyboard!=null)
            {
                if(keyboard.fKey.wasPressedThisFrame)SelectedInteraction?.Invoke();
            }
            bool touch=Application.isMobilePlatform;
#if UNITY_EDITOR
            touch|=TouchInputForTests;
#endif
            if(touch)TouchInput();else MouseInput();
        }
        void MouseInput()
        {
            var device=Mouse.current;if(device==null)return;var position=device.position.ReadValue();double now=Time.unscaledTimeAsDouble;
            if(device.rightButton.wasPressedThisFrame){mouseOrbit=!game.ui.PointerOverUI(position);if(mouseOrbit&&mouse.active)mouse.suppressed=true;}
            if(mouseOrbit&&device.rightButton.isPressed)
            {var delta=device.delta.ReadValue()/DpScale;cameraController.Orbit(new Vector2(delta.x*settings.yawDegreesPerDp,delta.y*settings.pitchDegreesPerDp));}
            if(device.rightButton.wasReleasedThisFrame)mouseOrbit=false;
            if(device.leftButton.wasPressedThisFrame)mouse.Begin(0,position,now,game.ui.PointerOverUI(position)||mouseOrbit,true);
            if(mouse.active&&device.leftButton.isPressed)mouse.Move(position,settings.tapDistanceDp*DpScale);
            if(device.leftButton.wasReleasedThisFrame&&mouse.active&&mouse.End(position,now,settings.tapDistanceDp*DpScale,settings.tapSeconds,game.ui.PointerOverUI(position))&&!mouseOrbit)WorldTapped?.Invoke(position);
            float scroll=device.scroll.ReadValue().y;
            if(Mathf.Abs(scroll)>.01f&&!game.ui.PointerOverUI(position))Zoom(Mathf.Exp(-scroll*.001f));
        }
        void Zoom(float multiplier){if(game.ActiveFacade)game.ZoomFacade(multiplier);else cameraController.ZoomBy(multiplier);}
        int Find(int id){for(int i=0;i<touches.Length;i++)if(touches[i].active&&touches[i].id==id)return i;return -1;}
        int Free(){for(int i=0;i<touches.Length;i++)if(!touches[i].active)return i;return -1;}
        void TouchInput()
        {
            var screen=Touchscreen.current;if(screen==null)return;float threshold=settings.tapDistanceDp*DpScale;
            // Enhanced Touch retains Began/Ended even when both events arrive in
            // one input update. Polling raw TouchControls loses those quick taps.
            var contacts=RecordedTouch.activeTouches;
            // Register new contacts first, so a second finger claims pinch before
            // either contact can emit an orbit delta or a release tap this frame.
            foreach(var touch in contacts)
            {
                if(touch.screen!=screen||touch.phase!=UnityEngine.InputSystem.TouchPhase.Began)continue;int id=touch.touchId;if(Find(id)>=0)continue;int slot=Free();if(slot<0)continue;
                var p=touch.screenPosition;touches[slot].Begin(id,p,touch.time,game.ui.PointerOverUI(p),p.x>=Screen.width*.5f);
            }
            int a=-1,b=-1;
            for(int i=0;i<touches.Length;i++)if(touches[i].active&&touches[i].owner==WorldGestureOwner.World){if(a<0)a=i;else if(b<0)b=i;}
            bool pinching=a>=0&&b>=0;
            if(pinching)
            {
                if(pinchA!=touches[a].id||pinchB!=touches[b].id){pinchA=touches[a].id;pinchB=touches[b].id;pinchDistance=0;}
                for(int i=0;i<touches.Length;i++)if(touches[i].active&&touches[i].owner==WorldGestureOwner.World)touches[i].suppressed=true;
            }
            else if(pinchA>=0){pinchA=pinchB=-1;pinchDistance=0;}
            foreach(var touch in contacts)
            {
                if(touch.screen!=screen)continue;int slot=Find(touch.touchId);if(slot<0)continue;var phase=touch.phase;var position=touch.screenPosition;
                if(phase==UnityEngine.InputSystem.TouchPhase.Ended||phase==UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    bool tap=touches[slot].End(position,touch.time,threshold,settings.tapSeconds,game.ui.PointerOverUI(position));
                    if(tap&&phase!=UnityEngine.InputSystem.TouchPhase.Canceled&&game.ui.Joystick.sqrMagnitude<.001f)WorldTapped?.Invoke(position);continue;
                }
                var delta=touches[slot].Move(position,threshold)/DpScale;
                if(!pinching&&touches[slot].owner==WorldGestureOwner.World&&touches[slot].rightSide&&touches[slot].dragged&&!touches[slot].suppressed)
                    cameraController.Orbit(new Vector2(delta.x*settings.yawDegreesPerDp,delta.y*settings.pitchDegreesPerDp));
            }
            if(pinching&&touches[a].active&&touches[b].active)
            {
                float distance=Vector2.Distance(touches[a].previous,touches[b].previous);
                if(pinchDistance>1&&distance>1)Zoom(Mathf.Clamp(pinchDistance/distance,.5f,2));pinchDistance=distance;
            }
        }
        public void CancelAll()
        {
            cancelledThroughFrame=Time.frameCount+2;
            GesturesCancelled?.Invoke();
            mouse.active=false;mouseOrbit=false;pinchA=pinchB=-1;pinchDistance=0;
            for(int i=0;i<touches.Length;i++)touches[i].active=false;
        }
        void OnDisable(){CancelAll();EnhancedTouchSupport.Disable();}
        void OnApplicationFocus(bool focus){if(!focus){CancelAll();game?.ui.ResetMovementInput();}}
        void OnApplicationPause(bool paused){if(paused){CancelAll();game?.ui.ResetMovementInput();}}
    }
}
