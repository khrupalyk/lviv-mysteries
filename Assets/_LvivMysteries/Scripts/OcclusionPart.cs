using UnityEngine;
using System.Linq;
using UnityEngine.Rendering;
namespace LvivMysteries
{
    public class OcclusionPart:MonoBehaviour
    {
        float obstructUntil;
        int obstructedFrame=-2;
        public OcclusionPart sharedOwner;
        CameraOcclusionManager manager;int managedIndex=-1;
        public void AttachManager(CameraOcclusionManager value,int index){manager=value;managedIndex=index;enabled=false;}
        public bool AllowsSightline=>sharedOwner?sharedOwner.AllowsSightline:manager?manager.Faded(managedIndex):opacity<.8f;
        void Awake(){enabled=false;}
        public void Obstruct(){if(sharedOwner!=null){sharedOwner.Obstruct();return;}if(manager){manager.Request(managedIndex);return;}obstructUntil=Time.time+.18f;obstructedFrame=Time.frameCount;enabled=true;}
        Renderer[] renderers;Material[][] originals,faded;SpriteRenderer[] canopies;Color[] canopyColors;float opacity=1;
        static Color SurfaceColor(Material material)=>material.HasProperty("_BaseColor")?material.GetColor("_BaseColor"):material.HasProperty("_Color")?material.GetColor("_Color"):Color.white;
        void Prepare()
        {
            if(renderers!=null)return;canopies=GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name=="Painted linden canopy").ToArray();canopyColors=canopies.Select(r=>r.color).ToArray();renderers=GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.GetComponentInParent<TMPro.TMP_Text>()==null&&r.sharedMaterials.All(m=>m!=null&&(m.HasProperty("_BaseColor")||m.HasProperty("_Color")))).Cast<Renderer>().ToArray();originals=new Material[renderers.Length][];faded=new Material[renderers.Length][];
            for(int i=0;i<renderers.Length;i++)
            {
                originals[i]=renderers[i].sharedMaterials;faded[i]=new Material[originals[i].Length];
                for(int j=0;j<faded[i].Length;j++)
                {
                    var source=originals[i][j];var m=new Material(Resources.Load<Material>("WorldFade"));
                    m.color=SurfaceColor(source);m.mainTexture=source.mainTexture;m.mainTextureScale=source.mainTextureScale;m.mainTextureOffset=source.mainTextureOffset;
                    m.SetShaderPassEnabled("DepthOnly",false);m.SetShaderPassEnabled("ShadowCaster",false);faded[i][j]=m;
                }
            }
        }
        void Update()
        {
            // Camera checks run in LateUpdate. Keep the following Update obstructed even
            // when a slow frame exceeds the time hysteresis, otherwise the wall flashes opaque.
            float target=Time.time<obstructUntil||Time.frameCount-obstructedFrame<=1?.2f:1;
            if(target==1&&opacity==1){enabled=false;return;}Prepare();opacity=Mathf.MoveTowards(opacity,target,Time.deltaTime*4);
            ApplyOpacity();
        }
        void ApplyOpacity()
        {
            for(int i=0;i<canopies.Length;i++){if(!canopies[i])continue;var c=canopyColors[i];c.a*=opacity;canopies[i].color=c;}
            for(int i=0;i<renderers.Length;i++)
            {
                if(!renderers[i])continue;
                if(opacity>=1){renderers[i].sharedMaterials=originals[i];continue;}
                for(int j=0;j<faded[i].Length;j++){var c=SurfaceColor(originals[i][j]);c.a=opacity;faded[i][j].color=c;}
                renderers[i].sharedMaterials=faded[i];
            }
        }
        public void RefreshContents()
        {
            if(sharedOwner!=null){sharedOwner.RefreshContents();return;}
            if(renderers!=null)for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].sharedMaterials=originals[i];
            if(canopies!=null)for(int i=0;i<canopies.Length;i++)if(canopies[i])canopies[i].color=canopyColors[i];
            if(faded!=null)foreach(var row in faded)foreach(var material in row)Destroy(material);
            renderers=null;originals=null;faded=null;canopies=null;canopyColors=null;
            if(enabled||opacity<1){Prepare();ApplyOpacity();}
        }
        void OnDestroy(){if(manager)manager.OwnerDestroyed(managedIndex);if(faded!=null)foreach(var row in faded)foreach(var m in row)Destroy(m);}
    }
}
