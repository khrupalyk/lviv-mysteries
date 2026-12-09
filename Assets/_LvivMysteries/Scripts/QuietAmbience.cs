using UnityEngine;
namespace LvivMysteries
{
    public class QuietAmbience:MonoBehaviour
    {
        public void Initialize(SceneKind scene)
        {
            const int rate=12000;var data=new float[rate*6];var rng=new System.Random(47+(int)scene);float filtered=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;filtered=Mathf.Lerp(filtered,(float)rng.NextDouble()*2-1,.025f);
                float fade=Mathf.Min(1,t*3,(6-t)*3);
                float hum=scene==SceneKind.CoffeeCafe?Mathf.Sin(t*Mathf.PI*2*72)*.05f:0;
                float drip=scene==SceneKind.CoffeeMine?Mathf.Sin(t*Mathf.PI*2*960)*Mathf.Exp(-Mathf.Repeat(t,2)*22)*.08f:0;
                data[i]=(filtered*.2f+hum+drip)*fade;
            }
            var clip=AudioClip.Create("Original quiet ambience",data.Length,1,rate,false);clip.SetData(data,0);var source=gameObject.AddComponent<AudioSource>();source.clip=clip;source.loop=true;source.volume=.18f;source.Play();
        }
    }
}
