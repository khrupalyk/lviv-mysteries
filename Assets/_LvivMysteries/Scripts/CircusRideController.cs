using UnityEngine;

namespace LvivMysteries
{
    // Arcade motion remains independent of scene/UI state so acceleration and steering can be checked directly.
    public sealed class CircusDriveMotion
    {
        public const float MaxSpeed=16,Acceleration=10,Braking=20,Radius=1.3f;
        public float Speed {get;private set;} public float Heading {get;private set;}
        public Vector3 Forward=>Quaternion.Euler(0,Heading,0)*Vector3.forward;
        public void Reset(float heading){Speed=0;Heading=heading;}
        public void Stop()=>Speed=0;
        public void Step(Vector3 input,float seconds)
        {
            float magnitude=Mathf.Clamp01(input.magnitude);bool intent=magnitude>.01f;
            float desired=intent?Mathf.Atan2(input.x,input.z)*Mathf.Rad2Deg:Heading;
            float difference=Mathf.Abs(Mathf.DeltaAngle(Heading,desired));
            bool reversing=intent&&difference>100&&Speed>.2f;
            float target=intent&&!reversing?MaxSpeed*magnitude*Mathf.Lerp(.42f,1,Mathf.Clamp01(1-difference/100)):0;
            Speed=Mathf.MoveTowards(Speed,target,(target>Speed?Acceleration:Braking)*seconds);
            if(intent&&!reversing)Heading=Mathf.MoveTowardsAngle(Heading,desired,Mathf.Lerp(260,115,Speed/MaxSpeed)*seconds);
        }
    }

    [DisallowMultipleComponent] public sealed class CircusRideController:MonoBehaviour
    {
        public bool Active {get;private set;}
        public float Speed=>motion.Speed;public int Checkpoint {get;private set;}
        public string Objective=>!Active?null:Checkpoint<3?"Машинка · позначка "+(Checkpoint+1)+"/3":"Машинка · вільна прогулянка";
        public CircusRideStation Station {get;private set;}
        GameRoot game;CharacterController motor;SpriteRenderer actor;CircusDriveMotion motion=new();
        Vector3 parked,center;Quaternion parkedRotation;float radius,height,step,slope;bool keyboardReleased=true;
        public void Bind(GameRoot owner,CircusRideStation station,SpriteRenderer sprite)
        {game=owner;motor=owner.player;Station=station;actor=sprite;parked=station.car.position;parkedRotation=station.car.rotation;}
        public void Begin()
        {
            if(Active||!Station||game.sceneKind!=SceneKind.CircusPlaza)return;
            radius=motor.radius;height=motor.height;center=motor.center;step=motor.stepOffset;slope=motor.slopeLimit;
            game.Navigation?.Cancel(WalkCancelReason.Modal);game.ui.ResetMovementInput();
            motor.enabled=false;motor.height=2.6f;motor.radius=CircusDriveMotion.Radius;motor.center=Vector3.up*1.3f;motor.stepOffset=.08f;motor.slopeLimit=20;motor.transform.position=CircusAreaDefinition.Current.Parking;motor.enabled=true;
            Active=true;Checkpoint=0;actor.enabled=false;motion.Reset(parkedRotation.eulerAngles.y);
            foreach(var marker in Station.markers)marker.gameObject.SetActive(true);
            Station.car.position=motor.transform.position;game.CameraController.BeginDriving();game.ui.RefreshHud();game.SavePosition();
        }
        public void StopForInterruption()
        {if(!Active)return;motion.Stop();keyboardReleased=false;game.ui.ResetMovementInput();game.CameraController.SetDrivingMotion(Vector3.zero,0);}
        public void Tick(Vector2 input,float seconds)
        {
            if(!Active)return;
            if(!keyboardReleased){if(input.sqrMagnitude>.001f)return;keyboardReleased=true;}
            var desired=CameraMath.GroundDirection(game.worldCamera.transform.rotation,input);
            // Bound each movement slice even when a frame is delayed.
            float remaining=Mathf.Min(seconds,.2f);while(remaining>0)
            {
                float dt=Mathf.Min(remaining,.0125f);remaining-=dt;motion.Step(desired,dt);
                var before=motor.transform.position;var displacement=motion.Forward*motion.Speed*dt;
                if(!CircusAreaDefinition.Current.Driveable(before+displacement,CircusDriveMotion.Radius)){motion.Stop();displacement=Vector3.zero;}
                var hit=motor.Move(displacement+Vector3.down*5*dt);
                if((hit&CollisionFlags.Sides)!=0)motion.Stop();
                if(!CircusAreaDefinition.Current.Driveable(motor.transform.position,CircusDriveMotion.Radius))
                {motor.enabled=false;motor.transform.position=before;motor.enabled=true;motion.Stop();}
                TryCheckpoint();
                if(game.ui.ModalOpen){StopForInterruption();break;}
            }
            Station.car.SetPositionAndRotation(motor.transform.position,Quaternion.Euler(0,motion.Heading,0));
            GameState.Current.facing=motion.Heading;Station.Animate(motion.Speed,desired,seconds);
            game.CameraController.SetDrivingMotion(motion.Forward,motion.Speed/CircusDriveMotion.MaxSpeed);
        }
        void TryCheckpoint()
        {
            if(Checkpoint>=Station.markers.Length)return;
            var d=motor.transform.position-Station.markers[Checkpoint].position;d.y=0;if(d.sqrMagnitude>3.2f*3.2f)return;
            Station.markers[Checkpoint++].gameObject.SetActive(false);game.ui.RefreshHud();
            if(Checkpoint!=Station.markers.Length)return;
            bool first=!GameState.Current.evidence.Contains("circus.ride.postcard");GameState.Current.Evidence("circus.ride.postcard");game.SavePosition();
            game.ui.ShowNotice("ПАРКОВА ПРОГУЛЯНКА",first?"Усі три позначки позаду. Листівку з машинкою додано до нотатника. Продовжуй кататися — у парку є ще дві дороги.":"Коло завершено. Листівка вже в нотатнику. Можеш кататися далі або завершити проїзд.");
        }
        public void End(bool save=true)
        {
            if(!Active)return;Active=false;motion.Stop();Checkpoint=0;
            Station.car.SetPositionAndRotation(parked,parkedRotation);Station.Animate(0,Vector3.zero,0);
            foreach(var marker in Station.markers)marker.gameObject.SetActive(true);
            motor.enabled=false;motor.radius=radius;motor.height=height;motor.center=center;motor.stepOffset=step;motor.slopeLimit=slope;motor.transform.position=CircusAreaDefinition.Current.Arrival;motor.enabled=true;
            actor.enabled=true;game.CameraController.EndDriving();game.ui.ResetMovementInput();if(save)game.SavePosition();game.ui.RefreshHud();
        }
    }
}
