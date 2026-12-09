using UnityEngine;

namespace LvivMysteries
{
    // These two small props rotate or move during play, so static batching must leave them intact.
    public sealed class CityGimmickVisual : MonoBehaviour {}
    public sealed class CircusRideStation : MonoBehaviour
    {
        public Transform car;
        public Transform[] markers;
        public Transform[] frontWheels,wheels;
        float spin;
        public void Animate(float speed,Vector3 desired,float seconds)
        {
            spin+=speed*seconds*150;
            float turn=desired.sqrMagnitude>.001f?Mathf.Clamp(Vector3.SignedAngle(car.forward,desired,Vector3.up),-30,30):0;
            if(frontWheels!=null)foreach(var wheel in frontWheels)if(wheel)wheel.localRotation=Quaternion.Euler(0,turn,0);
            if(wheels!=null)foreach(var wheel in wheels)if(wheel)wheel.localRotation=Quaternion.Euler(spin,0,0);
        }
    }
    public sealed class OperaMiniatureStation : MonoBehaviour
    {
        public Transform model;
    }

    public static partial class WorldBuilder
    {
        static void C2CircusPlaza()=>C2CircusPark();

        static void C2OperaMiniature(Vector3 front,Quaternion facing)
        {
            var point=front+facing*new Vector3(18,0,30);
            var model=C2Group("Opera architectural miniature",point,()=>
            {
                Cube("miniature bronze pedestal",new Vector3(0,.55f,0),new Vector3(3.25f,1.1f,2.45f),C2Stone);
                Cube("miniature public description plate",new Vector3(0,1.13f,-1.12f),new Vector3(2.3f,.06f,.38f),C2Brass,false);
                var bronze=Mat("Opera miniature patinated bronze",PixelArt.Hex("82917e"));
                Cube("miniature main hall",new Vector3(0,1.55f,0),new Vector3(2.2f,.72f,1.45f),bronze,false);
                Cube("miniature portico",new Vector3(0,1.53f,-.84f),new Vector3(2.65f,.79f,.35f),bronze,false);
                for(int i=-2;i<=2;i++)Cube("miniature facade arch",new Vector3(i*.44f,1.48f,-1.045f),new Vector3(.24f,.39f,.05f),C2Dark,false);
                Cube("miniature pediment",new Vector3(0,2.04f,-.8f),new Vector3(2.8f,.2f,.7f),bronze,false);
                Profile("miniature dome",new Vector3(0,1.94f,.28f),new[]{new Vector2(.58f,0),new Vector2(.58f,.19f),new Vector2(.45f,.42f),new Vector2(.24f,.59f),new Vector2(0,.67f)},bronze,root,16);
                for(int i=-1;i<=1;i++)Cube("miniature roof sculpture",new Vector3(i*.83f,2.25f,-.8f),new Vector3(.16f,.31f,.16f),C2Brass,false);
            },facing.eulerAngles.y);
            model.gameObject.AddComponent<CityGimmickVisual>();
            var action=Action("opera.miniature",ActionKind.Chapter,"Оглянути мініатюру Опери",point+facing*new Vector3(0,0,-2.25f),3);
            action.gameObject.AddComponent<OperaMiniatureStation>().model=model;
        }
    }
}
