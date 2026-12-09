using System;
using UnityEngine;

namespace LvivMysteries
{
    // Ticked once by GameRoot after the existing motor. This is the sole pose/lens writer.
    [DisallowMultipleComponent] public sealed class ExplorationCameraController:MonoBehaviour
    {
        public Camera Output {get;private set;}
        public CameraProfile Profile {get;private set;}
        public CameraModeCoordinator Modes {get;private set;}
        public CameraPreferenceData Preferences {get;private set;}
        public bool PublicControlsEnabled {get;set;}
        public Action ViewTargetLost;
        public float Yaw=>targetYaw;
        public float Pitch=>targetPitch;
        public float Zoom=>targetSize;
        public double LastManualInputTime{get;private set;}=double.NegativeInfinity;
        public float AssistanceWeight=>assistWeight;
        public float EffectivePitch=>Mathf.Lerp(targetPitch,assistPitch,assistWeight);
        public float EffectiveZoom
        {
            get {float size=Mathf.Clamp(targetSize*Mathf.Lerp(1,assistZoomMultiplier,assistWeight),MinZoom,MaxZoom);return driving?Mathf.Lerp(size,Mathf.Max(size,18),driveWeight):size;}
        }
        bool ClosePreset=>Preferences!=null&&Preferences.closeOutdoorPreset&&ChapterTwoMap.Outdoor(Profile.scene);
        public float BaseZoom=>ClosePreset?8:Profile.size;
        public float MinZoom=>ClosePreset?3.2f:Profile.minSize;
        public float MaxZoom=>ClosePreset?12.8f:Profile.maxSize;
        public Vector3 Focus=>focus;
        Transform player;
        CameraFocusPolicy focusPolicy;
        Vector3 focus,worldOffset,viewFocus;
        float targetYaw,targetPitch,targetSize,currentYaw,currentPitch,yawVelocity,pitchVelocity,sizeVelocity,viewSize,viewDistance=150;
        bool dirty,resetting,restoredThisTick;
        double saveAfter;
        float resetElapsed,resetYaw,resetPitch,resetSize;
        float assistPitch=60,assistZoomMultiplier=1,assistWeight;
        bool driving;float driveWeight,driveTargetWeight;Vector3 driveAhead,driveTargetAhead;CameraStateSnapshot walkingState;

        public void BeginDriving()
        {if(driving)return;FlushPreferences();walkingState=Capture();driving=true;driveWeight=driveTargetWeight=0;driveAhead=driveTargetAhead=Vector3.zero;}
        public void SetDrivingMotion(Vector3 forward,float speedFraction)
        {if(!driving)return;driveTargetWeight=Mathf.Clamp01(speedFraction);driveTargetAhead=forward*5*driveTargetWeight;}
        public void EndDriving()
        {if(!driving)return;driving=false;driveWeight=driveTargetWeight=0;driveAhead=driveTargetAhead=Vector3.zero;dirty=false;Restore(walkingState);}

        public void Bind(Camera output,Transform playerTarget,CameraProfile profile)
        {
            Output=output;player=playerTarget;Profile=profile;focusPolicy=profile.focusPolicy;worldOffset=profile.worldOffset;
            Preferences=CameraPreferences.Read();targetYaw=profile.yaw;targetPitch=profile.pitch;targetSize=profile.size;
            if(Preferences.closeOutdoorPreset&&ChapterTwoMap.Outdoor(profile.scene)){targetPitch=55;targetSize=8;}
            var saved=Preferences.scenes.Find(p=>p.scene==profile.scene.ToString());
            if(saved!=null){targetYaw=CameraMath.Wrap(CameraMath.FiniteOr(saved.yaw,profile.yaw));targetPitch=Mathf.Clamp(CameraMath.FiniteOr(saved.pitch,profile.pitch),profile.minPitch,profile.maxPitch);targetSize=Mathf.Clamp(CameraMath.FiniteOr(saved.size,BaseZoom),MinZoom,MaxZoom);}
            currentYaw=targetYaw;currentPitch=targetPitch;
            Output.orthographic=true;Output.orthographicSize=targetSize;Output.nearClipPlane=profile.nearClip;Output.farClipPlane=profile.farClip;
            Output.transform.rotation=Quaternion.Euler(currentPitch,currentYaw,0);
            // Match the old startup pose; the first ticks then settle room framing.
            Output.transform.position=player.position+worldOffset-Output.transform.forward*profile.distance;
            Modes=new CameraModeCoordinator(this,playerTarget);
        }
        public void Tick(float delta,bool modal)
        {
            if(!Output||!player||Profile==null)return;
            if(driving){float t=1-Mathf.Exp(-delta/.4f);driveWeight=Mathf.Lerp(driveWeight,driveTargetWeight,t);driveAhead=Vector3.Lerp(driveAhead,driveTargetAhead,t);}
            Modes.ExternalLock=modal;
            if(Modes.TargetLost)ViewTargetLost?.Invoke();
            if(restoredThisTick){restoredThisTick=false;return;}
            if(Modes.HasView)
            {
                Output.orthographicSize=Mathf.Lerp(Output.orthographicSize,viewSize,1-Mathf.Exp(-6*delta));
                Output.transform.position=Vector3.Lerp(Output.transform.position,viewFocus-Output.transform.forward*viewDistance,1-Mathf.Exp(-7*delta));return;
            }
            if(resetting)
            {
                resetElapsed+=delta;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(resetElapsed/Mathf.Max(.01f,Profile.resetSeconds)));
                currentYaw=Mathf.LerpAngle(resetYaw,Profile.yaw,t);currentPitch=Mathf.Lerp(resetPitch,EffectivePitch,t);Output.orthographicSize=Mathf.Lerp(resetSize,EffectiveZoom,t);
                if(t>=1){resetting=false;currentYaw=targetYaw;currentPitch=EffectivePitch;}
            }
            else
            {
                currentYaw=Mathf.SmoothDampAngle(currentYaw,targetYaw,ref yawVelocity,Profile.orbitSeconds,float.PositiveInfinity,delta);
                currentPitch=Mathf.SmoothDampAngle(currentPitch,EffectivePitch,ref pitchVelocity,Profile.orbitSeconds,float.PositiveInfinity,delta);
                Output.orthographicSize=Mathf.SmoothDamp(Output.orthographicSize,EffectiveZoom,ref sizeVelocity,Profile.followSeconds,float.PositiveInfinity,delta);
            }
            Output.transform.rotation=Quaternion.Euler(currentPitch,currentYaw,0);
            focus=focusPolicy==CameraFocusPolicy.Room?Profile.roomCenter+Output.transform.up*Profile.roomVerticalBias:player.position;
            if(focusPolicy==CameraFocusPolicy.Room)
            {
                // Close finger zoom follows the actor instead of stranding them at a
                // cropped room edge. Full-room framing returns smoothly on zoom-out.
                float close=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Profile.size*.9f,Profile.size*.5f,Output.orthographicSize));
                focus=Vector3.Lerp(focus,player.position+Vector3.up,close);
                // Keep the established room composition until a close lens would crop
                // the actor. Apply only the minimum screen-plane correction needed.
                var framingDelta=player.position+Vector3.up-focus-worldOffset;var right=Output.transform.right;var up=Output.transform.up;
                float x=Vector3.Dot(framingDelta,right),y=Vector3.Dot(framingDelta,up),limitY=Mathf.Max(.5f,Output.orthographicSize-1.3f),limitX=Mathf.Max(.5f,Output.orthographicSize*Output.aspect-.9f);
                focus+=right*(x-Mathf.Clamp(x,-limitX,limitX))+up*(y-Mathf.Clamp(y,-limitY,limitY));
            }
            var target=focus+worldOffset+driveAhead-Output.transform.forward*Profile.distance;
            Output.transform.position=Vector3.Lerp(Output.transform.position,target,1-Mathf.Exp(-delta/Mathf.Max(.001f,Profile.followSeconds)));
            if(dirty&&Time.realtimeSinceStartupAsDouble>=saveAfter)FlushPreferences();
        }
        void Changed(){dirty=true;resetting=false;assistWeight=0;LastManualInputTime=Time.unscaledTimeAsDouble;saveAfter=Time.realtimeSinceStartupAsDouble+.5;}
        void TakeManualControl()
        {
            // Taking over a modified view starts at what the player actually sees.
            // Only this explicit manual takeover may make assisted framing a preference.
            if(assistWeight>0){targetPitch=currentPitch;targetSize=Mathf.Clamp(Output.orthographicSize,MinZoom,MaxZoom);assistWeight=0;}
        }
        public void SetStreetAssistance(float pitch,float zoomMultiplier,float weight)
        {
            if(!float.IsFinite(pitch)||!float.IsFinite(zoomMultiplier)||!float.IsFinite(weight))return;
            assistPitch=Mathf.Clamp(pitch,Profile.minPitch,Profile.maxPitch);assistZoomMultiplier=Mathf.Clamp(zoomMultiplier,.8f,1.2f);assistWeight=Mathf.Clamp01(weight);
        }
        public void Orbit(Vector2 degrees)
        {
            if(Modes.Mode!=ExplorationCameraMode.Explore||!float.IsFinite(degrees.x)||!float.IsFinite(degrees.y)||degrees.sqrMagnitude<.000001f)return;
            TakeManualControl();
            targetYaw=CameraMath.Wrap(targetYaw+degrees.x);targetPitch=Mathf.Clamp(targetPitch+degrees.y,Profile.minPitch,Profile.maxPitch);Changed();
        }
        public void ZoomBy(float multiplier)
        {
            if(Modes.Mode!=ExplorationCameraMode.Explore||!float.IsFinite(multiplier)||multiplier<=0)return;
            TakeManualControl();
            targetSize=Mathf.Clamp(targetSize*multiplier,MinZoom,MaxZoom);Changed();
        }
        public void ResetExplore()
        {
            if(Modes.Mode!=ExplorationCameraMode.Explore)return;
            resetYaw=currentYaw;resetPitch=currentPitch;resetSize=Output.orthographicSize;targetYaw=Profile.yaw;targetPitch=ClosePreset?55:Profile.pitch;targetSize=BaseZoom;Changed();resetElapsed=0;resetting=true;yawVelocity=pitchVelocity=sizeVelocity=0;
        }
        public void SetExplorePose(float yaw,float pitch,float size,bool snap=false)
        {
            if(Modes.HasView)return;
            targetYaw=CameraMath.Wrap(CameraMath.FiniteOr(yaw,Profile.yaw));targetPitch=Mathf.Clamp(CameraMath.FiniteOr(pitch,Profile.pitch),Profile.minPitch,Profile.maxPitch);targetSize=Mathf.Clamp(CameraMath.FiniteOr(size,BaseZoom),MinZoom,MaxZoom);Changed();
            if(snap){currentYaw=targetYaw;currentPitch=targetPitch;Output.transform.rotation=Quaternion.Euler(currentPitch,currentYaw,0);Output.orthographicSize=targetSize;yawVelocity=pitchVelocity=sizeVelocity=0;}
        }
        public CameraStateSnapshot Capture()=>new(){position=Output.transform.position,rotation=Output.transform.rotation,size=Output.orthographicSize,nearClip=Output.nearClipPlane,farClip=Output.farClipPlane,cullingMask=Output.cullingMask,focus=focus,worldOffset=worldOffset,focusPolicy=focusPolicy,yaw=targetYaw,pitch=targetPitch,targetSize=targetSize,assistPitch=assistPitch,assistZoomMultiplier=assistZoomMultiplier,assistWeight=assistWeight,lastManualInputTime=LastManualInputTime};
        public void Restore(CameraStateSnapshot state)
        {
            if(!Output)return;
            Output.transform.SetPositionAndRotation(state.position,state.rotation);Output.orthographicSize=state.size;Output.nearClipPlane=state.nearClip;Output.farClipPlane=state.farClip;Output.cullingMask=state.cullingMask;
            focus=state.focus;worldOffset=state.worldOffset;focusPolicy=state.focusPolicy;targetYaw=state.yaw;targetPitch=state.pitch;targetSize=state.targetSize;currentYaw=state.rotation.eulerAngles.y;currentPitch=state.rotation.eulerAngles.x;
            assistPitch=state.assistPitch;assistZoomMultiplier=state.assistZoomMultiplier;assistWeight=state.assistWeight;LastManualInputTime=state.lastManualInputTime;
            yawVelocity=pitchVelocity=sizeVelocity=0;resetting=false;restoredThisTick=true;
        }
        public void SetViewRotation(Quaternion rotation){if(Output&&Modes.HasView)Output.transform.rotation=rotation;}
        public void SetView(Vector3 target,float size,float distance=150,bool snap=true)
        {
            if(!Modes.HasView)return;viewFocus=target;viewSize=Mathf.Max(.1f,size);viewDistance=distance;
            if(snap){Output.transform.position=target-Output.transform.forward*distance;Output.orthographicSize=viewSize;}
        }
        public void SetClipping(float near,float far){if(Output){Output.nearClipPlane=Mathf.Max(.01f,near);Output.farClipPlane=Mathf.Max(Output.nearClipPlane+.1f,far);}}
        public void SetRenderingMask(int mask){if(Output)Output.cullingMask=mask;}
        public void FlushPreferences()
        {
            if(driving||!dirty||Profile==null||Preferences==null)return;
            var saved=Preferences.scenes.Find(p=>p.scene==Profile.scene.ToString());if(saved==null){saved=new SceneCameraPreference{scene=Profile.scene.ToString()};Preferences.scenes.Add(saved);}
            saved.yaw=targetYaw;saved.pitch=targetPitch;saved.size=targetSize;CameraPreferences.Save(Preferences);dirty=false;
        }
        void OnDestroy(){Modes?.Exit();FlushPreferences();if(Profile&&Profile.hideFlags==HideFlags.DontSave)Destroy(Profile);player=null;ViewTargetLost=null;}
    }
}
