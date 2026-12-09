using System;
using System.Collections.Generic;
using UnityEngine;

namespace LvivMysteries
{
    public static class CircusReviewOptions {public static bool Sample;}
    public static partial class WorldBuilder
    {
        static void CircusPathSurface(CircusPath path)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();bool closed=(path.Point(0)-path.Point(path.Count-1)).sqrMagnitude<.01f;
            for(int i=0;i<path.Count;i++)
            {
                var prior=path.Point(i==0?(closed?path.Count-2:0):i-1);var next=path.Point(i==path.Count-1?(closed?1:i):i+1);var right=Vector3.Cross(Vector3.up,(next-prior).normalized);
                foreach(int side in new[]{-1,1}){var p=path.Point(i)+right*(path.width/2+.12f)*side;p.y=.065f;v.Add(p);uv.Add(new Vector2(p.x,p.z)/4);}
                if(i>0){int n=i*2;ix.AddRange(new[]{n-2,n,n-1,n-1,n,n+1});}
            }
            var g=HillMesh(path.id+" continuous paving",v,ix,uv,CircusMat("park paving",path.driving?"ded6c6":"efe3c9",2),false);var colors=new Color[v.Count];Array.Fill(colors,Color.white);g.GetComponent<MeshFilter>().sharedMesh.colors=colors;
            // The short low edging sections are omitted at junctions so paths remain connected.
            if(!path.driving)return;
            for(int i=1;i<path.Count;i+=2)
            {
                var a=path.Point(i-1);var b=path.Point(i);var dir=(b-a).normalized;var right=Vector3.Cross(Vector3.up,dir);
                foreach(int side in new[]{-1,1})
                {
                    var p=(a+b)/2+right*path.width*.5f*side;bool junction=false;
                    foreach(var other in CircusAreaDefinition.Current.paths)if(other!=path&&other.Distance(p)<other.width/2+1)junction=true;
                    var d=CircusAreaDefinition.Current;if(p.x>d.plaza[0]-1&&p.x<d.plaza[1]+1&&p.z>d.plaza[2]-1&&p.z<d.plaza[3]+1)junction=true;
                    if(junction||d.InJunction(p,-1.5f))continue;var curb=CircusBox("park low stone curb",p+Vector3.up*.14f,new Vector3(.22f,.28f,(b-a).magnitude+.1f),CircusMat("curb limestone","d3c7ac",0),true);curb.transform.localRotation=Quaternion.LookRotation(dir);
                }
            }
        }
        static void CircusPond()
        {
            var d=CircusAreaDefinition.Current;var p=new Vector3(d.pond[0],0,d.pond[1]);
            var basin=C2Group("Circus fictional garden pond",p,()=>
            {
                var surface=Profile("park pond still water",Vector3.up*.08f,new[]{new Vector2(1,0),new Vector2(0,0)},CircusMat("quiet pond","637e79"),root,48);surface.transform.localScale=new Vector3(d.pond[2],1,d.pond[3]);
                for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;var x=new Vector3(Mathf.Sin(a)*d.pond[2],.22f,Mathf.Cos(a)*d.pond[3]);var y=new Vector3(Mathf.Sin(b)*d.pond[2],.22f,Mathf.Cos(b)*d.pond[3]);var edge=CircusBox("pond protective stone coping",(x+y)/2,new Vector3(.6f,.44f,(y-x).magnitude+.2f),CircusMat("pond weathered edge","c6bc9f",0),true);edge.transform.localRotation=Quaternion.LookRotation(y-x);if(i%4==0)ParkPlant(x*1.14f,2,.8f);}
                for(int i=0;i<14;i++){float a=i*2.4f;var g=CircusBox("pond quiet reflection",new Vector3(Mathf.Sin(a)*5,.095f,Mathf.Cos(a)*7),new Vector3(1.3f+i%3,.018f,.12f),CircusMat("pond silver","9da994"));g.AddComponent<ParkWaterGlint>();g.AddComponent<CityGimmickVisual>();}
            });
            // Solid trigger-free barrier excludes walking and driving from the water.
            var barrier=new GameObject("pond collision exclusion",typeof(CapsuleCollider));barrier.transform.SetParent(basin,false);barrier.transform.localPosition=new Vector3(0,.4f,0);var c=barrier.GetComponent<CapsuleCollider>();c.direction=2;c.radius=d.pond[2];c.height=d.pond[3]*2;barrier.transform.localScale=new Vector3(1,.18f,1);
        }
        static void CircusKiosk(Vector3 at,bool rental)
        {
            var g=C2Group(rental?"Circus car station pavilion":"Circus fictional park cafe",at,()=>
            {
                var wood=RynokMat("pavilion walnut","ffffff",5,true);var paint=CircusMat("pavilion sage","849482");
                CircusBox("pavilion lower wall",new Vector3(0,.8f,0),new Vector3(5.4f,1.6f,3),wood,true);
                foreach(int sign in new[]{-1,1}){CircusBox("pavilion carved upright",new Vector3(sign*2.6f,2.1f,0),new Vector3(.25f,4.2f,3.1f),paint);CircusBox("pavilion cornice",new Vector3(0,3.5f,sign*1.5f),new Vector3(5.7f,.25f,.25f),paint);}
                CircusBox("pavilion counter",new Vector3(0,1.8f,-1.3f),new Vector3(5.7f,.22f,1),CircusMat("counter stone","d7c5a5",0));
                CircusBox("pavilion roof canopy",new Vector3(0,3.8f,0),new Vector3(6.4f,.4f,4.2f),CircusMat("pavilion zinc","ffffff",1));
                for(int i=-3;i<=3;i++)CircusBox("pavilion striped awning",new Vector3(i*.8f,3.5f,-2),new Vector3(.8f,.16f,1.4f),CircusMat("awning stripe",i%2==0?"c38c69":"e5d7b8"));
                CircusBox("pavilion sign panel",new Vector3(0,2.9f,-1.62f),new Vector3(3.8f,.8f,.15f),CircusMat("sign dark","465c5c"));
                if(rental){CircusBox("original car pictogram",new Vector3(0,2.92f,-1.74f),new Vector3(1.7f,.3f,.05f),C2Brass);foreach(int sign in new[]{-1,1})CircusBox("original car pictogram wheel",new Vector3(sign*.55f,2.7f,-1.76f),new Vector3(.24f,.24f,.05f),C2Brass);}
                else for(int i=-2;i<=2;i++)Profile("original cafe cup",new Vector3(i*.45f,1.92f,-1.25f),new[]{new Vector2(.13f,0),new Vector2(.18f,.3f),new Vector2(.15f,.32f)},C2Stone,root,8);
            });
            CircusGroundShadow(g);C2ContactShadow(at,new Vector2(7,5));
        }
        static void CircusPergola()
        {
            var g=C2Group("Circus garden pergola",new Vector3(52,0,23),()=>
            {
                var wood=RynokMat("pergola walnut","bfb49a",5,true);
                foreach(int side in new[]{-1,1})for(int i=-1;i<=1;i++)CircusBox("pergola post",new Vector3(side*3,1.8f,i*3),new Vector3(.26f,3.6f,.26f),wood,true);
                foreach(int side in new[]{-1,1})CircusBox("pergola roof long beam",new Vector3(side*3,3.6f,0),new Vector3(.3f,.3f,8),wood);
                for(int i=-5;i<=5;i++)CircusBox("pergola roof crossbeam",new Vector3(0,3.8f,i*.7f),new Vector3(7,.25f,.18f),wood);
                C2StreetBench(new Vector3(0,0,2.6f),180);
                foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)Carved("pergola broad vine clusters",new Vector3(side*3,3.7f,i*1.8f-2.8f),new Vector3(1.7f,.6f,1.8f),CircusMat("vine leaf","788651"),root);
            });CircusGroundShadow(g);
        }
        static Transform CircusCar(out Transform[] steering,out Transform[] wheels)
        {
            var turns=new List<Transform>();var spins=new List<Transform>();
            var car=C2Group("Circus original rounded electric car",CircusAreaDefinition.Current.Parking-CircusAreaDefinition.Current.Origin,()=>
            {
                var red=CircusMat("car enamel vermilion","bd5948");var bright=CircusMat("car edge highlight","da8264");
                var v=new List<Vector3>();var ix=new List<int>();var uv=new List<Vector2>();
                var outline=new[]{new Vector2(-.58f,-1.05f),new Vector2(.58f,-1.05f),new Vector2(.8f,-.78f),new Vector2(.8f,.78f),new Vector2(.58f,1.08f),new Vector2(-.58f,1.08f),new Vector2(-.8f,.78f),new Vector2(-.8f,-.78f)};
                for(int ring=0;ring<2;ring++)foreach(var p in outline){v.Add(new Vector3(p.x*(ring==0?1:.93f),ring==0?.26f:.65f,p.y));uv.Add(new Vector2(p.x,p.y));}
                for(int i=0;i<8;i++){int next=(i+1)%8;ix.AddRange(new[]{i,next,i+8,next,next+8,i+8});}for(int i=1;i<7;i++)ix.AddRange(new[]{8,8+i+1,8+i});
                var body=HillMesh("car bevelled body",v,ix,uv,red,false);var colors=new Color[v.Count];for(int i=0;i<v.Count;i++)colors[i]=i<8?new Color(.65f,.65f,.65f):Color.white;body.GetComponent<MeshFilter>().sharedMesh.colors=colors;
                CircusBox("car bonnet",new Vector3(0,.71f,.66f),new Vector3(1.35f,.17f,.66f),bright);
                CircusBox("car rear seat cushion",new Vector3(0,.7f,-.48f),new Vector3(.98f,.2f,.58f),CircusMat("seat leather","54443d"));
                CircusBox("car seat back",new Vector3(0,.91f,-.77f),new Vector3(1.05f,.52f,.14f),CircusMat("seat leather","54443d"));
                CircusBox("car windscreen",new Vector3(0,.98f,.3f),new Vector3(1.12f,.42f,.07f),CircusMat("windscreen blue","91b1af"));
                foreach(int sign in new[]{-1,1}){CircusBox("car windscreen frame",new Vector3(sign*.59f,.99f,.3f),new Vector3(.08f,.49f,.11f),C2Brass);CircusBox("car headlight chrome",new Vector3(sign*.52f,.53f,1.09f),new Vector3(.33f,.25f,.1f),C2Brass);CircusBox("car headlight warm lens",new Vector3(sign*.52f,.53f,1.15f),new Vector3(.23f,.16f,.04f),CircusMat("lamp ivory","f0dab2"));}
                CircusBox("car front bumper",new Vector3(0,.3f,1.15f),new Vector3(1.5f,.14f,.16f),CircusMat("bumper silver","b6b5a1"));
                CircusBox("car driver shoulders",new Vector3(0,1.02f,-.35f),new Vector3(.63f,.4f,.34f),CircusMat("driver coat","786759"));
                Carved("car driver head",new Vector3(0,1.37f,-.35f),new Vector3(.42f,.45f,.40f),CircusMat("driver skin","d4aa81"),root);
                Carved("car driver hair",new Vector3(0,1.56f,-.38f),new Vector3(.43f,.18f,.41f),CircusMat("driver hair","594536"),root);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                {
                    var pivot=C2Group("car steering pivot",new Vector3(x*.77f,.30f,z*.68f),()=>{});if(z>0)turns.Add(pivot);
                    var spin=new GameObject("car wheel spin").transform;spin.SetParent(pivot,false);spins.Add(spin);
                    var tyre=Profile("car round tyre",Vector3.zero,new[]{new Vector2(0,-.13f),new Vector2(.28f,-.13f),new Vector2(.30f,-.09f),new Vector2(.30f,.09f),new Vector2(.28f,.13f),new Vector2(0,.13f)},CircusMat("tyre rubber","30383b"),spin,12);tyre.transform.localPosition=Vector3.zero;tyre.transform.localRotation=Quaternion.Euler(0,0,90);
                    var hub=Profile("car wheel hub",Vector3.zero,new[]{new Vector2(.15f,-.15f),new Vector2(.15f,.15f)},C2Brass,spin,8);hub.transform.localPosition=Vector3.zero;hub.transform.localRotation=Quaternion.Euler(0,0,90);
                }
            },180);
            car.gameObject.AddComponent<CityGimmickVisual>();steering=turns.ToArray();wheels=spins.ToArray();return car;
        }
        static void C2CircusPark()
        {
            var d=CircusAreaDefinition.Current;
            C2Group("Circus fictional scenic park",d.Origin,()=>
            {
                CircusBox("circus continuous park ground",new Vector3(0,-.18f,0),new Vector3(500,.36f,500),CircusMat("quiet lawn","ffffff",3),true,8);
                CircusBox("circus entrance plaza paving",new Vector3((d.plaza[0]+d.plaza[1])/2,.035f,(d.plaza[2]+d.plaza[3])/2),new Vector3(d.plaza[1]-d.plaza[0],.07f,d.plaza[3]-d.plaza[2]),CircusMat("plaza limestone paving","ffffff",2),false,4);
                foreach(var path in d.paths)CircusPathSurface(path);
                foreach(var path in d.paths)if(path.driving&&(path.Point(0)-path.Point(path.Count-1)).sqrMagnitude>.01f)foreach(var p in new[]{path.Point(0),path.Point(path.Count-1)})
                {
                    var v=new List<Vector3>{p+Vector3.up*.066f};var uv=new List<Vector2>{new Vector2(p.x,p.z)/4};var ix=new List<int>();
                    for(int j=0;j<=32;j++){float a=j*Mathf.PI/16;var q=p+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*CircusAreaDefinition.JunctionRadius;q.y=.066f;v.Add(q);uv.Add(new Vector2(q.x,q.z)/4);if(j>0)ix.AddRange(new[]{0,j,j+1});}
                    var apron=HillMesh("park junction turning apron",v,ix,uv,CircusMat("park paving","ded6c6",2),false);var apronColors=new Color[v.Count];Array.Fill(apronColors,Color.white);apron.GetComponent<MeshFilter>().sharedMesh.colors=apronColors;
                }
                for(int bed=0;bed<d.beds.Length;bed+=4)
                {
                    float x=(d.beds[bed]+d.beds[bed+1])/2,z=(d.beds[bed+2]+d.beds[bed+3])/2,w=d.beds[bed+1]-d.beds[bed],h=d.beds[bed+3]-d.beds[bed+2];
                    CircusBox("plaza planted island soil",new Vector3(x,.12f,z),new Vector3(w,.24f,h),CircusMat("garden soil","726a4e"));
                    foreach(int sign in new[]{-1,1}){CircusBox("garden protective edge",new Vector3(x+sign*w/2,.19f,z),new Vector3(.3f,.38f,h+.3f),CircusMat("garden limestone","c9bd9e",0),true);CircusBox("garden protective edge",new Vector3(x,.19f,z+sign*h/2),new Vector3(w,.38f,.3f),CircusMat("garden limestone","c9bd9e",0),true);}
                    for(float xx=x-w/2+1;xx<x+w/2;xx+=1.3f)for(float zz=z-h/2+1;zz<z+h/2;zz+=1.4f)
                    {
                        float variation=Mathf.Sin(xx*7+zz*11);var pos=new Vector3(xx+variation*.15f,.38f,zz);var leaf=CircusMat("garden shrub",variation>.1f?"66825a":"7d925f");Carved("garden connected shrub cushion",pos,new Vector3(1.7f,.7f,1.8f),leaf,root);
                        if(variation>.15f)for(int fl=0;fl<3;fl++)Carved("garden restrained blossom cluster",pos+new Vector3((fl-1)*.26f,.46f,.18f*(fl%2)),new Vector3(.33f,.25f,.35f),CircusMat("garden blossom",bed%8==0?"c98a92":"d3bc8f"),root);
                    }
                    if(h>6){ParkTree(new Vector3(x,0,z),bed+2,1.05f);ParkTree(new Vector3(x+1,0,z+3.5f),bed+1,.85f);}
                }
                var hall=CircusHall();
                for(int i=0;i<d.buildings.Length;i++)if(!CircusReviewOptions.Sample||i==2)CircusFacade(d.buildings[i]);
                CircusKiosk(new Vector3(-8,0,-3),true);
                foreach(var point in new[]{new Vector3(-12,0,-10),new Vector3(12,0,-10)})
                {
                    CircusBox("car station stone bollard",point+Vector3.up*.4f,new Vector3(.55f,.8f,.55f),CircusMat("bollard pale stone","c6baa0",0),true);
                    var sign=new GameObject("Original park route sign",typeof(TMPro.TextMeshPro));sign.transform.SetParent(root,false);sign.transform.localPosition=point+new Vector3(0,1.4f,0);var label=sign.GetComponent<TMPro.TextMeshPro>();label.font=Resources.Load<TMPro.TMP_FontAsset>("Fonts/LvivUI");label.text=point.x<0?"ПАРК ←":"→ КОЛО";label.fontSize=3;label.alignment=TMPro.TextAlignmentOptions.Center;label.color=PixelArt.Hex("354d48");label.rectTransform.sizeDelta=new Vector2(4,1);
                }
                if(!CircusReviewOptions.Sample){CircusPond();CircusPergola();CircusKiosk(new Vector3(38,0,-24),false);}
                int seed=0;
                for(int x=-110;x<=110;x+=14)for(int z=-85;z<=85;z+=14)
                {
                    var p=new Vector3(x+Mathf.Sin(z*3)*1.7f,0,z+Mathf.Cos(x*2)*1.8f);
                    if(CircusReviewOptions.Sample&&(p.x< -30||p.x>30||p.z< -20||p.z>15))continue;
                    if(p.x>d.plaza[0]-4&&p.x<d.plaza[1]+4&&p.z>d.plaza[2]-4&&p.z<d.plaza[3]+4||d.InPond(p,3)||Vector3.Distance(p,new Vector3(d.hall[0],0,d.hall[1]))<d.hall[2]+5||Vector3.Distance(p,new Vector3(52,0,23))<10||Vector3.Distance(p,new Vector3(38,0,-24))<8)continue;
                    bool clear=!d.InJunction(p,-3.4f);foreach(var path in d.paths)if(path.Distance(p)<path.width/2+3.4f)clear=false;
                    foreach(var house in d.buildings){var local=Quaternion.Inverse(Quaternion.Euler(0,house.yaw,0))*(p-house.Position);if(Mathf.Abs(local.x)<house.width/2+3&&Mathf.Abs(local.z)<house.depth/2+3)clear=false;}
                    if(clear){ParkTree(p,seed++,1.1f+(seed%5)*.12f);if(seed%3==0)ParkPlant(p+new Vector3(1.2f,0,1),seed%8,.85f);}
                }
                foreach(var p in new[]{new Vector3(-23,0,-4),new Vector3(23,0,-4),new Vector3(-26,0,-39),new Vector3(28,0,-41),new Vector3(-63,0,26),new Vector3(63,0,30)})
                {C2StreetBench(p,180,1.1f);C2ContactShadow(p,new Vector2(4,2.5f));StreetLight(p+new Vector3(3,0,1));CWModel("FlowerPlanter",p+new Vector3(-3,0,1),0,1.2f);}
                var car=CircusCar(out var turns,out var wheels);var start=Action("circus.ride.start",ActionKind.Chapter,"Сісти в машинку",d.Parking-d.Origin,3.5f);
                var station=start.gameObject.AddComponent<CircusRideStation>();station.car=car;station.frontWheels=turns;station.wheels=wheels;station.markers=new Transform[3];
                string[] colors={"d3a163","81a59a","bf8270"};
                for(int i=0;i<3;i++){int index=i;station.markers[i]=C2Group("ride route marker "+(i+1),d.Checkpoint(i)-d.Origin,()=>{CircusBox("ride marker coloured paving",Vector3.up*.087f,new Vector3(5,.035f,5),CircusMat("marker "+index,colors[index]));for(int stripe=0;stripe<=index;stripe++)CircusBox("ride marker readable stripe",new Vector3(stripe*.6f-index*.3f,.115f,0),new Vector3(.28f,.025f,2.4f),CircusMat("marker cream","efdfbf"));});station.markers[i].gameObject.AddComponent<CityGimmickVisual>();}
                var inspect=C2Inspect("circus.landmark","LV_CIRCUS","Львівський цирк","Городоцька, 83. Скляний фасад і пологий купол упізнаються здалеку. Парк, доріжки й прогулянка на машинці — авторська фантазія для гри, не реальний парк або прокат. Арена під дахом — умовна декорація, без входу всередину.",new Vector3(-14,0,-14),3.5f).GetComponent<MapInspection>();inspect.viewTarget=hall;inspect.viewYawOffset=0;inspect.viewButtonTitle="ОГЛЯНУТИ ЦИРК";
                Portal("circus.return",ActionKind.DoorOut,"Повернутися до центру",d.At(d.returnPoint)-d.Origin,"OldTown","town.start",4);C2Wayfinding(d.At(d.returnPoint)-d.Origin+Vector3.right*3);
            });
        }
    }
}
