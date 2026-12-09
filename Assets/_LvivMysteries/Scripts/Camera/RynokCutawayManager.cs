using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public sealed partial class CameraOcclusionManager
    {
        // Player plus front/rear/centre targets for the existing two-vehicle cap.
        readonly Vector4[] cutawayCenters=new Vector4[8],cutawayViewCenters=new Vector4[8],cutawayExtents=new Vector4[8];
        readonly Dictionary<Material,Material[]> localizedVariants=new();
        int cutawayFrame=-1,cutawayCount;
        static readonly int CutawayCountId=Shader.PropertyToID("_RynokCutawayCount"),CutawayCentersId=Shader.PropertyToID("_RynokCutawayCenters"),CutawayExtentsId=Shader.PropertyToID("_RynokCutawayExtents"),CutawayPixelId=Shader.PropertyToID("_RynokPixelSize");
        Shader architecture;
        void CutawayFrame(){if(cutawayFrame==Time.frameCount)return;cutawayFrame=Time.frameCount;cutawayCount=0;}
        void CutawayTarget(Vector3 center,Vector2 size)
        {
            if(cutawayCount>=8)return;cutawayCenters[cutawayCount]=new Vector4(center.x,center.y,center.z,0);cutawayExtents[cutawayCount]=new Vector4(size.x,size.y,0,0);cutawayCount++;
        }
        void PublishCutaway(Camera camera)
        {
            // Transform each subject once, instead of a view-matrix multiply for
            // every subject at every covered pixel. Keep world centres intact:
            // tram targets and the player may publish more than once per frame.
            var view=camera.worldToCameraMatrix;
            for(int i=0;i<cutawayCount;i++){var p=view.MultiplyPoint3x4(cutawayCenters[i]);cutawayViewCenters[i]=new Vector4(p.x,p.y,p.z,0);}
            Shader.SetGlobalVectorArray(CutawayCentersId,cutawayViewCenters);Shader.SetGlobalVectorArray(CutawayExtentsId,cutawayExtents);Shader.SetGlobalFloat(CutawayCountId,cutawayCount);
            Shader.SetGlobalFloat(CutawayPixelId,2*camera.orthographicSize/(camera.targetTexture?camera.targetTexture.height:360));
        }
        Material LocalizedVariant(Material source,int level)
        {
            if(!source)return source;
            if(!architecture)architecture=Resources.Load<Shader>("RynokArt/Architecture");
            if(!architecture||!architecture.isSupported)return Variant(source,level);
            if(!localizedVariants.TryGetValue(source,out var set))
            {
                set=new Material[8];localizedVariants.Add(source,set);
                for(int i=0;i<8;i++)
                {
                    var m=new Material(architecture){name=source.name+" · localized cutaway "+(i+1),hideFlags=HideFlags.DontSave,enableInstancing=true};
                    m.color=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.color;m.mainTexture=source.mainTexture;m.mainTextureScale=source.mainTextureScale;m.mainTextureOffset=source.mainTextureOffset;
                    m.SetFloat("_RynokVertexColors",source.HasProperty("_RynokVertexColors")?source.GetFloat("_RynokVertexColors"):0);
                    if(source.HasProperty("_RynokBakedLight")&&source.GetFloat("_RynokBakedLight")>.5f){m.SetFloat("_RynokBakedLight",1);m.EnableKeyword("RYNOK_BAKED_LIGHT");}
                    if(source.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",source.GetColor("_EmissionColor"));
                    m.EnableKeyword("RYNOK_CUTAWAY");m.SetFloat("_RynokCutaway",1);m.SetFloat("_Cutoff",1-(i+1)/8f*.75f);set[i]=m;
                }
            }
            return set[level-1];
        }
    }
}
