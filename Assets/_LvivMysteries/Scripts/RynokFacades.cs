using UnityEngine;
namespace LvivMysteries
{
    public static partial class WorldBuilder
    {
        static void RynokFacade(RynokBuildingArt art,Vector3 origin,float width,float height,Quaternion q,Transform parent,FacadeGeometry draw,bool principal)
        {
            if(art.style!="lubomirski"&&art.style!="archbishop"&&art.style!="bernatowicz"){RynokDistrictFacade(art,origin,width,height,q,parent,draw,principal);return;}
            parent.name=art.osmId=="40887647"&&principal?"Coffee Mine authored frontage":"Authored Rynok "+art.osmId+" wall";
            RynokVisibility(parent,OcclusionSurface.Wall);if(width<3)return;
            var stone=RynokMat("carved warm limestone","e8dcc1",-1,true);var shade=RynokMat("stone occluded recess","9a8f7b",-1,true);var dark=RynokMat("deep window glass","374e50",-1,true);var frame=RynokMat("cream frames","bfbda3",-1,true);var iron=RynokMat("weathered iron","414b48",-1,true);var timber=RynokMat("walnut portals","ffffff",5,true);
            void B(string name,Vector3 p,Vector3 size,Material mat,float ambient=1)=>draw.Box(name,origin+q*p,size,mat,q,ambient);
            void Bar(string name,Vector3 a,Vector3 b,float thickness,Material mat)
            {var da=origin+q*a;var db=origin+q*b;draw.Box(name,(da+db)/2,new Vector3(thickness,thickness,(db-da).magnitude),mat,Quaternion.LookRotation(db-da));}
            void Arch(string name,float x,float bottom,float radius,float rise,float z,float thick,Material mat)
            {for(int i=0;i<12;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;Bar(name,new Vector3(x+Mathf.Cos(a)*radius,bottom+Mathf.Sin(a)*rise,z),new Vector3(x+Mathf.Cos(b)*radius,bottom+Mathf.Sin(b)*rise,z),thick,mat);}}
            void Window(float x,float y,float w=1.25f,float h=2.05f,bool embellished=false)
            {
                B("window shadow pocket",new Vector3(x,y,.27f),new Vector3(w+.44f,h+.43f,.08f),shade,.72f);
                B("window glass",new Vector3(x,y,.33f),new Vector3(w,h,.08f),dark);
                foreach(int s in new[]{-1,1}){B("window deep jamb",new Vector3(x+s*(w/2+.12f),y,.47f),new Vector3(.20f,h+.44f,.34f),stone);B("window frame",new Vector3(x+s*(w/2-.045f),y,.40f),new Vector3(.09f,h,.09f),frame);}
                B("window lintel",new Vector3(x,y+h/2+.16f,.49f),new Vector3(w+.65f,.25f,.4f),stone);
                B("projecting sill",new Vector3(x,y-h/2-.15f,.54f),new Vector3(w+.66f,.24f,.65f),stone);
                B("sill underside shadow",new Vector3(x,y-h/2-.31f,.32f),new Vector3(w+.32f,.12f,.19f),shade,.7f);
                B("window mullion",new Vector3(x,y,.42f),new Vector3(.1f,h,.08f),frame);
                B("window transom",new Vector3(x,y+.18f,.42f),new Vector3(w,.10f,.08f),frame);
                B("upper glass sky reflection",new Vector3(x-w*.20f,y+h*.30f,.38f),new Vector3(w*.30f,h*.23f,.03f),RynokMat("window quiet reflection","627d7c",-1,true),.9f);
                if(embellished)
                {
                    Arch("carved festoon",x,y-h/2-.33f,w*.44f,-.30f,.42f,.10f,stone);
                    B("window keystone",new Vector3(x,y+h/2+.3f,.53f),new Vector3(.25f,.30f,.23f),stone);
                }
            }
            void Portal(float x,float w,bool coffee=false)
            {
                B("entrance dark recess",new Vector3(x,1.7f,.3f),new Vector3(w,3.4f,.10f),RynokMat("door shadow","3c3a34",-1,true),.75f);
                B("entrance walnut door",new Vector3(x,1.6f,.36f),new Vector3(w-.35f,3.1f,.08f),timber);
                foreach(int s in new[]{-1,1})
                {
                    B("entrance stone jamb",new Vector3(x+s*(w/2+.16f),1.65f,.55f),new Vector3(.36f,3.3f,.58f),stone);
                    B("entrance panel stile",new Vector3(x+s*w*.22f,1.5f,.43f),new Vector3(.09f,2.8f,.07f),RynokMat("walnut panel edge","9c7d54",-1,true));
                }
                Arch("entrance arch voussoir",x,3.2f,w/2+.16f,1.1f,.55f,.36f,stone);
                Arch("entrance fanlight rim",x,3.2f,w/2-.15f,.8f,.40f,.12f,iron);
                B("entrance keystone",new Vector3(x,4.32f,.65f),new Vector3(.44f,.55f,.45f),stone);
                B("entrance threshold",new Vector3(x,.1f,.6f),new Vector3(w+.7f,.18f,1.1f),stone);
                B("entrance door division",new Vector3(x,1.6f,.45f),new Vector3(.12f,3.2f,.12f),shade);
                if(coffee)
                {
                    var brass=RynokMat("coffee sign brass","d9b36a",-1,true);
                    B("original coffee mining sign",new Vector3(x,4.75f,.65f),new Vector3(4.5f,.65f,.24f),iron);
                    B("original coffee cup sign",new Vector3(x-.6f,4.74f,.80f),new Vector3(.7f,.36f,.06f),brass);
                    Arch("original coffee cup handle",x-.2f,4.70f,.17f,.18f,.80f,.08f,brass);
                    Bar("original coffee mining pick",new Vector3(x+.6f,4.5f,.8f),new Vector3(x+.95f,4.95f,.8f),.09f,brass);
                    Bar("original coffee pick head",new Vector3(x+.55f,4.92f,.8f),new Vector3(x+1.18f,4.82f,.8f),.1f,brass);
                }
            }
            void Balcony(float x,float y,float w)
            {
                B("balcony projecting slab",new Vector3(x,y,1),new Vector3(w,.25f,1.6f),stone);
                foreach(int s in new[]{-1,1})B("balcony bracket",new Vector3(x+s*w*.3f,y-.42f,.65f),new Vector3(.30f,.65f,.65f),shade,.85f);
                B("balcony iron top rail",new Vector3(x,y+1,1.7f),new Vector3(w,.12f,.12f),iron);
                B("balcony iron bottom rail",new Vector3(x,y+.25f,1.7f),new Vector3(w,.10f,.10f),iron);
                for(float i=-w/2+.15f;i<w/2;i+=.37f){B("balcony upright",new Vector3(x+i,y+.62f,1.7f),new Vector3(.075f,.8f,.075f),iron);Arch("balcony iron scroll",x+i,y+.55f,.14f,.20f,1.7f,.06f,iron);}
            }
            B("limestone plinth",new Vector3(0,.38f,.27f),new Vector3(width,.75f,.16f),RynokMat("plinth masonry","ffffff",3,true),.90f);
            foreach(var band in new[]{(height-.45f,.22f,.42f),(height-.17f,.20f,.67f),(height+.03f,.16f,.85f)})B("layered crown cornice",new Vector3(0,band.Item1,band.Item3/2),new Vector3(width+.2f,band.Item2,band.Item3),stone);
            B("crown ambient shadow",new Vector3(0,height-.67f,.29f),new Vector3(width,.16f,.12f),shade,.65f);
            for(float x=-width/2+.4f;x<width/2-.2f;x+=.75f)B("cornice bracket",new Vector3(x,height-.48f,.53f),new Vector3(.22f,.26f,.35f),stone);
            foreach(float yy in new[]{4.8f,height-3.2f}){B("projecting floor belt",new Vector3(0,yy,.32f),new Vector3(width,.22f,.55f),stone);B("floor belt ambient shade",new Vector3(0,yy-.19f,.26f),new Vector3(width,.12f,.12f),shade,.72f);}
            bool coffee=art.style=="lubomirski";int bays=principal?(art.style=="bernatowicz"?3:6):Mathf.Max(1,Mathf.FloorToInt(width/3.6f));int floors=coffee?2:3;
            if(!coffee&&principal)B("pale upper storey",new Vector3(0,11.7f,.24f),new Vector3(width,3,.035f),RynokMat("pale upper plaster","eee2c8",4,true));
            for(int floor=0;floor<floors;floor++)for(int bay=0;bay<bays;bay++)
            {
                float x=(bay+.5f)/bays*(width-1.2f)-(width-1.2f)/2;
                float y=coffee?7.05f+floor*4.45f:5.55f+floor*3.05f;
                Window(x,y,coffee?1.30f:1.16f,coffee?2.2f:1.8f,coffee&&principal);
            }
            if(coffee&&principal)
            {
                for(int i=0;i<4;i++)
                {
                    float x=(i/3f-.5f)*(width-.9f);B("palace giant pilaster",new Vector3(x,9.5f,.37f),new Vector3(.55f,9.1f,.25f),stone);
                    B("palace capital shadow",new Vector3(x,13.85f,.35f),new Vector3(.9f,.5f,.28f),shade,.8f);
                    foreach(int s in new[]{-1,1})Arch("capital stone scroll",x+s*.25f,14.05f,.2f,.22f,.58f,.14f,stone);
                }
                Portal(0,2.8f,true);Balcony(-width*.31f,5.7f,3.2f);Balcony(width*.31f,5.7f,3.2f);
                B("palace attic wall",new Vector3(0,height+.65f,.05f),new Vector3(width,1.25f,.40f),RynokMat("palace attic plaster",art.plaster,4,true));
                B("palace attic coping",new Vector3(0,height+1.3f,.12f),new Vector3(width+.3f,.25f,.65f),stone);
                foreach(int s in new[]{-1,1})
                {
                    float x=s*width*.25f;B("attic sculpted oval backing",new Vector3(x,height+1.55f,.08f),new Vector3(2.1f,2.25f,.43f),RynokMat("palace attic plaster",art.plaster,4,true));B("oval attic dark center",new Vector3(x,height+1.4f,.36f),new Vector3(.8f,1.3f,.1f),dark);
                    Arch("oval attic upper surround",x,height+1.4f,.65f,.85f,.47f,.25f,stone);Arch("oval attic lower surround",x,height+1.4f,.65f,-.85f,.47f,.25f,stone);
                    Arch("attic scroll crown",x,height+2.2f,1.0f,.38f,.48f,.18f,stone);
                    B("attic medallion",new Vector3(x,height+2.65f,.42f),new Vector3(.35f,.3f,.27f),stone);
                }
            }
            else if(principal)
            {
                float door=art.style=="archbishop"?width*.27f:0;Portal(door,2.1f);
                if(art.style=="archbishop")
                {
                    foreach(int s in new[]{-1,1}){B("portal Corinthian column",new Vector3(door+s*1.45f,1.8f,.75f),new Vector3(.38f,3.5f,.45f),stone);B("portal column capital",new Vector3(door+s*1.45f,3.55f,.76f),new Vector3(.65f,.35f,.65f),stone);}
                    B("central broad pilaster",new Vector3(0,8.5f,.32f),new Vector3(.7f,6.8f,.16f),stone);
                }
                else
                {
                    Balcony(0,4.65f,width-.85f);
                    foreach(int side in new[]{-1,1})B("heavy ground storey pier",new Vector3(side*(width/2-.4f),2.15f,.40f),new Vector3(.75f,4.25f,.48f),stone);
                    for(int bay=0;bay<3;bay++){float x=(bay-1)*(width-1.2f)/3;B("carved relief field",new Vector3(x,7.3f,.36f),new Vector3(1.35f,.63f,.20f),shade,.9f);for(int k=-1;k<=1;k++)B("original floral relief",new Vector3(x+k*.3f,7.3f,.48f),new Vector3(.19f,.30f,.14f),stone);}
                    Bar("central triangular window hood",new Vector3(-.85f,9.85f,.52f),new Vector3(0,10.25f,.52f),.16f,stone);Bar("central triangular window hood",new Vector3(0,10.25f,.52f),new Vector3(.85f,9.85f,.52f),.16f,stone);
                }
            }
            // Shop glazing and restrained shutters are hand placed; no solid glow slabs.
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*width*.36f;B("shop window recess",new Vector3(x,2.2f,.27f),new Vector3(1.65f,2.7f,.10f),shade,.65f);
                B("shop amber panes",new Vector3(x,2.2f,.36f),new Vector3(1.4f,2.45f,.07f),RynokMat("amber window","b89c68",-1,true),.86f);
                B("shop window mullion",new Vector3(x,2.2f,.43f),new Vector3(.10f,2.45f,.10f),timber);B("shop transom",new Vector3(x,2.6f,.43f),new Vector3(1.4f,.12f,.10f),timber);
                B("rainwater downpipe",new Vector3(s*(width*.5f-.15f),height*.5f,.4f),new Vector3(.12f,height,.15f),iron);
            }
        }
    }
}
