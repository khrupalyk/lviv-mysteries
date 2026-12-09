using UnityEngine;
using TMPro;
namespace LvivMysteries.Trams
{
    // Explicitly ticked by one scene coordinator, never statically batched.
    public sealed class TramModel:MonoBehaviour
    {
        public Transform front,rear,connector,frontBogie,rearBogie;public Transform[] doorPanels;public TextMeshPro sign;public Mesh[] serviceFrontMeshes;
        Vector3[] closed;float doorBlend;AudioSource motor,bell;float volume=.7f;
        public float DoorBlend=>doorBlend;
        public int DoorGroups=>doorPanels.Length/2;
        public void InitializeAudio()
        {
            closed=new Vector3[doorPanels.Length];for(int i=0;i<closed.Length;i++)closed[i]=doorPanels[i].localPosition;
            motor=gameObject.AddComponent<AudioSource>();motor.clip=Resources.Load<AudioClip>("Trams/Audio/tram_motor_loop_original");motor.spatialBlend=1;motor.minDistance=3;motor.maxDistance=35;motor.loop=true;motor.playOnAwake=false;
            bell=gameObject.AddComponent<AudioSource>();bell.clip=Resources.Load<AudioClip>("Trams/Audio/tram_bell_original");bell.spatialBlend=1;bell.minDistance=4;bell.maxDistance=35;bell.playOnAwake=false;
        }
        public void ResetModel(string number,string destination,float master)
        {
            volume=master;if(serviceFrontMeshes?.Length==2)front.GetComponent<MeshFilter>().sharedMesh=serviceFrontMeshes[number=="2"?1:0];doorBlend=0;for(int i=0;i<closed.Length;i++)doorPanels[i].localPosition=closed[i];if(sign)sign.text="<b>"+number+"</b> <size=28%>"+(destination=="Залізничний вокзал"?"ВОКЗАЛ":destination.ToUpperInvariant())+"</size>";motor.volume=.14f*volume;bell.volume=.23f*volume;motor.Play();
        }
        public void SetVolume(float master){volume=master;motor.volume=.14f*volume;bell.volume=.23f*volume;}
        public void SetSuspended(bool value){if(value){motor.Pause();bell.Pause();}else{motor.UnPause();bell.UnPause();}}
        public void Chime(){if(bell&&bell.clip&&volume>0)bell.PlayOneShot(bell.clip);}
        public void Retire(){motor.Stop();bell.Stop();gameObject.SetActive(false);}
        public void Doors(bool open,float dt)
        {
            doorBlend=Mathf.MoveTowards(doorBlend,open?1:0,dt*1.6f);
            for(int i=0;i<closed.Length;i++)doorPanels[i].localPosition=closed[i]+Vector3.forward*((i%2==0?-1:1)*.38f*doorBlend);
        }
        public float SetPose(TramRouteDefinition route,float distance,float speed)
        {
            transform.position=(route.Sample(distance+4.6f)+route.Sample(distance-4.6f))*.5f;
            front.SetPositionAndRotation(route.Sample(distance+4.6f),route.Rotation(distance+4.6f));rear.SetPositionAndRotation(route.Sample(distance-4.6f),route.Rotation(distance-4.6f));
            frontBogie.SetPositionAndRotation(front.position,front.rotation);rearBogie.SetPositionAndRotation(rear.position,rear.rotation);
            var a=front.TransformPoint(new Vector3(0,0,-4.2f));var b=rear.TransformPoint(new Vector3(0,0,4.2f));var gap=a-b;connector.SetPositionAndRotation((a+b)*.5f,gap.sqrMagnitude>.001f?Quaternion.LookRotation(gap):front.rotation);connector.localScale=new Vector3(1,1,Mathf.Max(.15f,gap.magnitude)/.8f);
            motor.pitch=Mathf.Lerp(.8f,1.1f,Mathf.Clamp01(speed/3.5f));return gap.magnitude;
        }
    }
}
