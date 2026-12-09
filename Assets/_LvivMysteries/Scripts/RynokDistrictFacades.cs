using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void RynokDistrictFacade(RynokBuildingArt art,Vector3 origin,float width,float height,Quaternion turn,Transform parent,FacadeGeometry draw,bool principal)
        {
            parent.name="Authored Rynok "+art.osmId+" wall";RynokVisibility(parent,OcclusionSurface.Wall);
            bool black=art.style=="black-house",palace=art.style=="korniakt",venetian=art.style=="venetian",renaissance=art.style=="bandinelli"||art.style=="heppner";
            var stone=RynokMat(black?"black carved sandstone":"carved warm limestone",black?"827b67":"e8dcc1",-1,true);var shadow=RynokMat("stone occluded recess","9a8f7b",-1,true);var glass=RynokMat("deep window glass","374e50",-1,true);var iron=RynokMat("weathered iron","414b48",-1,true);var frame=RynokMat("cream frames","bfbda3",-1,true);var wood=RynokMat("walnut portals","ffffff",5,true);
            void B(string name,Vector3 at,Vector3 size,Material material,float shade=1)=>draw.Box(name,origin+turn*at,size,material,turn,shade);
            void Bar(string name,Vector3 a,Vector3 b,float w,Material material){var p=origin+turn*a;var q=origin+turn*b;if((q-p).sqrMagnitude>.0001f)draw.Box(name,(p+q)/2,new Vector3(w,w,(q-p).magnitude),material,Quaternion.LookRotation(q-p));}
            void Arch(string name,float x,float y,float radius,float rise,float z,float thick,Material m){for(int i=0;i<10;i++){float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;Bar(name,new Vector3(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*rise,z),new Vector3(x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*rise,z),thick,m);}}
            void Pediment(float x,float y,float span){Bar("triangular window hood",new Vector3(x-span/2,y,.5f),new Vector3(x,y+.42f,.5f),.17f,stone);Bar("triangular window hood",new Vector3(x,y+.42f,.5f),new Vector3(x+span/2,y,.5f),.17f,stone);}
            void Window(float x,float y,float w,float h,int row)
            {
                B("window shadow pocket",new Vector3(x,y,.27f),new Vector3(w+.38f,h+.35f,.08f),shadow,.65f);B("window glass",new Vector3(x,y,.34f),new Vector3(w,h,.09f),glass);
                foreach(int side in new[]{-1,1})B("window carved jamb",new Vector3(x+side*(w/2+.1f),y,.46f),new Vector3(.18f,h+.36f,.32f),stone);
                B("window lintel",new Vector3(x,y+h/2+.14f,.47f),new Vector3(w+.55f,.2f,.38f),stone);B("projecting sill",new Vector3(x,y-h/2-.14f,.54f),new Vector3(w+.62f,.22f,.6f),stone);B("sill ambient shade",new Vector3(x,y-h/2-.3f,.3f),new Vector3(w+.35f,.1f,.10f),shadow,.7f);
                B("window mullion",new Vector3(x,y,.43f),new Vector3(.1f,h,.1f),frame);B("window transom",new Vector3(x,y+.2f,.43f),new Vector3(w,.10f,.1f),frame);
                if(principal&&(palace||renaissance||art.family==0)&&row==0)Pediment(x,y+h/2+.35f,w+.65f);
                if(principal&&art.family==3&&!palace&&!black)foreach(int side in new[]{-1,1}){var shutter=RynokMat("sage shutters","607660",-1,true);B("open timber shutter",new Vector3(x+side*(w/2+.36f),y,.43f),new Vector3(.38f,h,.17f),shutter);for(int k=0;k<4;k++)B("shutter horizontal rail",new Vector3(x+side*(w/2+.36f),y-h*.32f+k*h*.21f,.54f),new Vector3(.34f,.08f,.05f),stone,.7f);}
                if(principal&&(venetian||art.family==4)&&row==1)Arch("stone scroll hood",x,y+h/2+.2f,w*.45f,.25f,.5f,.13f,stone);
            }
            void Portal(float x,float w)
            {
                B("entrance dark recess",new Vector3(x,1.6f,.3f),new Vector3(w,3.2f,.12f),glass,.65f);B("entrance walnut panel",new Vector3(x,1.5f,.39f),new Vector3(w-.3f,3,.12f),wood);
                foreach(int side in new[]{-1,1}){B("entrance stone jamb",new Vector3(x+side*(w/2+.16f),1.6f,.52f),new Vector3(.32f,3.2f,.55f),stone);B("entrance panel stile",new Vector3(x+side*w*.22f,1.5f,.48f),new Vector3(.10f,2.8f,.06f),frame,.75f);}
                Arch("entrance voussoir",x,3.05f,w/2+.16f,.8f,.55f,.28f,stone);B("entrance keystone",new Vector3(x,3.96f,.6f),new Vector3(.35f,.4f,.35f),stone);B("entrance threshold",new Vector3(x,.1f,.45f),new Vector3(w+.5f,.15f,.7f),stone);
            }
            void Balcony(float x,float y,float w)
            {
                B("projecting balcony slab",new Vector3(x,y,.8f),new Vector3(w,.22f,1.2f),stone);B("balcony top rail",new Vector3(x,y+.9f,1.35f),new Vector3(w,.12f,.12f),iron);B("balcony base rail",new Vector3(x,y+.15f,1.35f),new Vector3(w,.1f,.1f),iron);
                for(float k=-w/2+.18f;k<w/2;k+=.34f)B("balcony upright",new Vector3(x+k,y+.5f,1.35f),new Vector3(.07f,.75f,.07f),iron);
                foreach(int side in new[]{-1,1})B("balcony carved corbel",new Vector3(x+side*w*.30f,y-.36f,.58f),new Vector3(.35f,.55f,.7f),shadow,.8f);
            }
            B("limestone plinth",new Vector3(0,.38f,.20f),new Vector3(width,.76f,.3f),black?stone:RynokMat("plinth masonry","ffffff",3,true),.86f);
            foreach(var band in new[]{(height-.42f,.22f,.42f),(height-.15f,.22f,.68f),(height+.05f,.18f,.88f)})B("layered crown cornice",new Vector3(0,band.Item1,band.Item3/2),new Vector3(width+.15f,band.Item2,band.Item3),stone);
            B("crown ambient shade",new Vector3(0,height-.67f,.25f),new Vector3(width,.14f,.1f),shadow,.65f);
            for(float x=-width/2+.35f;x<width/2;x+=.8f)B("cornice bracket",new Vector3(x,height-.45f,.52f),new Vector3(.2f,.3f,.3f),stone);
            B("roof rain gutter",new Vector3(0,height+.21f,.43f),new Vector3(width,.12f,.18f),iron);
            if(width<2.8f)return;
            int rows=palace?2:Mathf.Clamp(Mathf.RoundToInt(height/3.3f)-1,1,4),bays=principal?Mathf.Max(2,art.bays):Mathf.Clamp(Mathf.FloorToInt(width/4.2f),1,9);
            float spacing=(width-.9f)/bays,windowWidth=Mathf.Clamp(spacing-.8f,.35f,1.32f),floorHeight=(height-4.2f)/rows;
            if(black&&principal)
            {
                var block=RynokMat("black rusticated face","625f54",-1,true);var line=RynokMat("black rustication shade","3f403b",-1,true);
                for(float y=.9f;y<height-.8f;y+=.48f)for(float x=-width/2+.35f;x<width/2-.2f;x+=.64f){B("diamond sandstone block",new Vector3(x,y,.15f),new Vector3(.56f,.38f,.18f),block);B("rustication bevel",new Vector3(x,y-.15f,.27f),new Vector3(.51f,.055f,.06f),line);}
            }
            else if((palace||venetian||art.family==2)&&principal)for(float y=1;y<height-.8f;y+=.62f)B("restrained masonry course",new Vector3(0,y,.115f),new Vector3(width,.045f,.055f),shadow,.85f);
            for(int row=0;row<rows;row++)
            {
                float y=4.2f+floorHeight*(row+.5f);B("floor stone stringcourse",new Vector3(0,4.1f+floorHeight*row,.30f),new Vector3(width,.18f,.50f),stone);
                for(int k=0;k<bays;k++)Window((k+.5f)*spacing-(width-.9f)/2,y,windowWidth,Mathf.Min(2.15f,floorHeight-.8f),row);
            }
            if(principal&&art.style!="courtyard-wing")
            {
                float x=art.style=="heppner"?-width*.27f:venetian?width*.27f:0;Portal(x,Mathf.Min(2.4f,spacing+.3f));
                if(palace)Balcony(0,4.4f,width-.5f);
                else if(art.family==5||art.style=="secession")Balcony(0,4.25f,Mathf.Min(width-.7f,4.5f));
                foreach(int side in new[]{-1,1})if(Mathf.Abs(side*width*.34f-x)>1.8f){B("shop window recess",new Vector3(side*width*.34f,1.9f,.27f),new Vector3(1.35f,2.6f,.10f),glass);B("shop amber panes",new Vector3(side*width*.34f,1.9f,.36f),new Vector3(1.16f,2.35f,.07f),RynokMat("amber window","b89c68",-1,true));B("shop mullion",new Vector3(side*width*.34f,1.9f,.43f),new Vector3(.1f,2.35f,.1f),wood);}
                if(palace||black)
                {
                    B("sculptural attic",new Vector3(0,height+.55f,.10f),new Vector3(width,1.1f,.48f),stone);
                    int figures=palace?7:5;
                    for(int i=0;i<figures;i++){float px=(i/(float)(figures-1)-.5f)*(width-.5f);B("attic carved pedestal",new Vector3(px,height+1.3f,.15f),new Vector3(.50f,.5f,.55f),stone);var pos=origin+turn*new Vector3(px,height+1.8f,.15f);Carved("original attic sculptural silhouette",pos,new Vector3(.33f,.75f,.3f),stone,parent);Carved("attic sculpture head",pos+Vector3.up*.5f,Vector3.one*.25f,stone,parent);}
                }
                if(venetian)
                {
                    var pos=origin+turn*new Vector3(x,4.55f,.65f);Carved("winged lion architectural relief",pos,new Vector3(.9f,.35f,.24f),stone,parent);
                    foreach(int side in new[]{-1,1})Bar("winged lion carved wing",new Vector3(x,4.6f,.62f),new Vector3(x+side*.7f,5.05f,.62f),.22f,stone);
                }
                if(art.style=="heppner")Pediment(x,4.15f,3.5f);
                if(art.style=="secession"){for(int k=0;k<bays;k++){float xk=(k+.5f)*spacing-(width-.9f)/2;B("secession vertical pilaster",new Vector3(xk+spacing*.42f,height*.55f,.30f),new Vector3(.25f,height*.72f,.20f),stone);}Arch("secession roofline crown",0,height+.15f,width*.28f,1.25f,.35f,.25f,stone);}
            }
            foreach(int side in new[]{-1,1})B("rainwater downpipe",new Vector3(side*(width/2-.17f),height*.5f,.40f),new Vector3(.12f,height,.14f),iron);
        }
    }
}
