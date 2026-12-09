using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static bool RynokGroundShadow(GeoBuilding b)
        {
            Transform building=null;
            if(b.id=="relation/3578153")building=root.GetComponentInChildren<TownHallLandmark>()?.transform;
            else building=root.Find("OSM building "+b.id);
            if(!building)return false;
            var vertices=new List<Vector3>();var indices=new List<int>();
            // This is the same ray direction used by the existing45/-35 sun.
            var sunRay=Quaternion.Euler(45,-35,0)*Vector3.forward;
            foreach(var filter in building.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.sharedMesh||filter.name.Contains("shadow"))continue;
                string name=filter.name;
                bool structural=name.StartsWith("Slope-aligned painted roof")||name=="plaster wall"||name=="stone masonry"||name.StartsWith("passage wall")||name=="tower gallery"||name=="tower lantern"||name=="tower upper cap"||name.StartsWith("Plastered roof return walls");
                if(!structural)continue;
                var mesh=filter.sharedMesh;var points=mesh.vertices;var triangles=mesh.triangles;int at=vertices.Count;
                foreach(var local in points){var p=filter.transform.TransformPoint(local);p+=sunRay*((.089f-p.y)/sunRay.y);p.y=.089f;vertices.Add(p);}
                foreach(int index in triangles)indices.Add(at+index);
            }
            var data=new Mesh{name="Sun-aligned architecture shadow "+b.id,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};data.SetVertices(vertices);data.SetTriangles(indices,0);data.RecalculateBounds();
            var go=new GameObject(data.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=data;
            const string key="Rynok nonoverlapping static shadow";
            if(!mats.TryGetValue(key,out var material)||!material){material=new Material(Resources.Load<Shader>("RynokArt/StaticShadow")){name=key};mats[key]=material;}
            go.GetComponent<MeshRenderer>().sharedMaterial=material;return true;
        }
        static void RynokDestinationProps(Transform parent)
        {
            var wood=RynokMat("book cart walnut","ffffff",5,true);var paper=RynokMat("book page blocks","ded3b7",-1,true);var iron=RynokMat("cart iron","454e4b",-1,true);
            using var draw=new FacadeGeometry(parent);var at=new Vector3(55.4f,0,-23.7f);
            draw.Box("Levko book cart",at+Vector3.up*.95f,new Vector3(2.1f,.2f,1.15f),wood);
            foreach(int side in new[]{-1,1}){draw.Box("book cart endboard",at+new Vector3(side,1.1f,0),new Vector3(.12f,.25f,1.15f),wood);draw.Box("book cart support",at+new Vector3(side*.82f,.5f,0),new Vector3(.12f,.8f,.8f),wood);}
            string[] covers={"7f5b49","64765a","58787c","a58458","8a6370"};
            for(int stack=0;stack<5;stack++)for(int book=0;book<2+stack%2;book++)
            {
                var pos=at+new Vector3((stack-2)*.38f,1.12f+book*.16f,stack%2*.27f-.14f);var color=RynokMat("book cover "+stack,covers[stack],-1,true);
                draw.Box("original book cloth cover",pos,new Vector3(.34f,.13f,.48f),color);draw.Box("book cream page block",pos+new Vector3(0,.01f,-.025f),new Vector3(.29f,.085f,.45f),paper);draw.Box("book original gold spine",pos+new Vector3(-.155f,0,0),new Vector3(.025f,.09f,.42f),color);
            }
            foreach(int side in new[]{-1,1}){var wheel=Profile("book cart wooden wheel",at+new Vector3(side*1.04f,.38f,0),new[]{new Vector2(0,-.05f),new Vector2(.35f,-.05f),new Vector2(.35f,.05f),new Vector2(0,.05f)},iron,parent,12);wheel.transform.rotation=Quaternion.Euler(0,0,90);}
            // Original abstract souvenir print sits inside the existing easel.
            var print=new Vector3(54,.75f,7.87f);draw.Box("souvenir print frame",print,new Vector3(1.35f,1.2f,.055f),wood);draw.Box("souvenir paper",print+Vector3.back*.035f,new Vector3(1.15f,1,.03f),paper);
            draw.Box("souvenir original tower illustration",print+new Vector3(0,0,-.06f),new Vector3(.18f,.65f,.02f),iron);draw.Box("souvenir original roof illustration",print+new Vector3(0,-.24f,-.06f),new Vector3(.7f,.22f,.02f),RynokMat("souvenir roof ink","8e6851",-1,true));
            draw.Box("camera bellows trim",new Vector3(56,1.6f,6.68f),new Vector3(.54f,.37f,.1f),iron);draw.Box("camera finder",new Vector3(56.18f,1.94f,7),new Vector3(.2f,.14f,.2f),iron);
        }
        static void RynokStreetDressing()
        {
            if(RynokArtCatalog.Find("40887647")==null)return;
            var parent=new GameObject("Authored Coffee Mine terrace details").transform;parent.SetParent(root,false);
            RynokDestinationProps(parent);
            var ceramic=RynokMat("terrace ceramic","ddd4b8");var coffee=RynokMat("terrace coffee","423025");var clay=RynokMat("terrace flower pots","a66c51");
            foreach(var p in new[]{new Vector3(82,0,2),new Vector3(77,0,5)})
            {
                foreach(int side in new[]{-1,1})
                {
                    var at=p+new Vector3(side*.42f,1.35f,.20f);Round("ceramic saucer",at,new Vector3(.34f,.018f,.34f),ceramic,parent);Round("coffee cup",at+Vector3.up*.12f,new Vector3(.21f,.10f,.21f),ceramic,parent);Round("coffee surface",at+Vector3.up*.225f,new Vector3(.16f,.006f,.16f),coffee,parent);
                }
                var menu=Cube("original folded cafe menu",p+new Vector3(.23f,1.52f,-.30f),new Vector3(.35f,.34f,.055f),RynokMat("terrace paper","e3cd9e"),false,parent);menu.transform.rotation=Quaternion.Euler(0,-20,0);
            }
            // Decorative pots stay within the established terrace, away from the
            // door approach and tram tracks. They introduce no movement colliders.
            foreach(var p in new[]{new Vector3(79.8f,0,3.1f),new Vector3(74.8f,0,6.1f)})
            {
                Profile("tapered terrace planter",p,new[]{new Vector2(.36f,.05f),new Vector2(.51f,.72f),new Vector2(.55f,.77f),new Vector2(.55f,.89f),new Vector2(.43f,.89f)},clay,parent,12);
                foreach(int side in new[]{-1,1}){Carved("geranium leaves",p+new Vector3(side*.2f,.99f,0),new Vector3(.55f,.3f,.65f),RynokMat("terrace leaves","637c50"),parent);for(int k=0;k<3;k++)Carved("geranium coral clusters",p+new Vector3(side*.2f+(k-1)*.16f,1.15f,k%2*.16f-.08f),Vector3.one*.17f,RynokMat("terrace coral","cc806b"),parent);}
            }
        }
    }
}
