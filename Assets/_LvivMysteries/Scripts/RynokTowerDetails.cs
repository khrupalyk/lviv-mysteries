using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void RynokClockSurround(Vector3 center,Quaternion turn,Transform parent)
        {
            var part=new GameObject("Carved clock surround").transform;part.SetParent(parent,false);RynokVisibility(part,OcclusionSurface.Ornament);
            using var draw=new FacadeGeometry(part);var stone=RynokMat("clock limestone","d9c9ac",-1,true);var rim=RynokMat("clock rim shadow","786b57",-1,true);
            for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;var p=center+turn*new Vector3(Mathf.Cos(a)*2.92f,Mathf.Sin(a)*2.92f,.05f);var q=center+turn*new Vector3(Mathf.Cos(b)*2.92f,Mathf.Sin(b)*2.92f,.05f);draw.Box("clock moulded rim",(p+q)/2,new Vector3(.19f,.28f,(q-p).magnitude),stone,Quaternion.LookRotation(q-p));}
            foreach(int side in new[]{-1,1})draw.Box("clock surround pilaster",center+turn*new Vector3(side*3.32f,0,.04f),new Vector3(.26f,6.7f,.22f),stone,turn);
            draw.Box("clock cornice shade",center+turn*new Vector3(0,3.58f,.05f),new Vector3(7,.18f,.22f),rim,turn,.8f);draw.Box("clock cornice",center+turn*new Vector3(0,3.8f,.15f),new Vector3(7.25f,.32f,.55f),stone,turn);
        }
        static void RynokGalleryTrim(Vector3 center,Transform parent)
        {
            using var draw=new FacadeGeometry(parent);var stone=RynokMat("gallery limestone","e5dac0",-1,true);var shade=RynokMat("gallery underside","938975",-1,true);
            for(int side=0;side<4;side++){var q=Quaternion.Euler(0,side*90,0);draw.Box("gallery continuous handrail",center+q*new Vector3(0,46.87f,7),new Vector3(14.7f,.22f,.48f),stone,q);draw.Box("gallery deep underside",center+q*new Vector3(0,44.4f,7),new Vector3(15.2f,.26f,.8f),shade,q,.75f);for(int i=-6;i<=6;i+=2)draw.Box("gallery stone console",center+q*new Vector3(i,44.35f,6.8f),new Vector3(.4f,.7f,.85f),stone,q);}
        }
        static void RynokTowerTrim(Transform parent,float[] points)
        {
            foreach(var part in parent.GetComponentsInChildren<OcclusionPart>()){var s=part.GetComponent<OcclusionSemantic>();if(!s)s=part.gameObject.AddComponent<OcclusionSemantic>();s.localizedCutaway=true;}
            using var draw=new FacadeGeometry(parent);var stone=RynokMat("tower ashlar","ffffff",3,true);int[] corners={0,3,4,6};
            for(int i=0;i<4;i++){int a=corners[i]*2,c=corners[(i+1)%4]*2;var p=new Vector3(points[a],0,points[a+1]);var q=new Vector3(points[c],0,points[c+1]);var d=q-p;var turn=Quaternion.LookRotation(new Vector3(-d.z,0,d.x));for(int k=0;k<5;k++)draw.Box("tower base ashlar belt",(p+q)/2+Vector3.up*(16+k*.45f),new Vector3(d.magnitude,.08f,.48f),stone,turn);}
        }
    }
}
