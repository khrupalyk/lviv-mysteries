using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] environment14=new Texture2D[8];
        public static Texture2D Environment14(int tile)
        {
            if(environment14[tile])return environment14[tile];var t=SampleArchitecture("ChapterTwoArt/environment14-atlas-v1",new Rect(tile%4*.25f+.002f,(tile<4?.5f:0)+.002f,.246f,.496f),128,128);t.name="Original environment14 material "+tile;t.wrapMode=tile==0||tile==3||tile==4?TextureWrapMode.Repeat:TextureWrapMode.Clamp;return environment14[tile]=t;
        }
    }
    public static partial class WorldBuilder
    {
        static Material E14Walnut=>Mat("Environment14 layered walnut",Color.white,PixelArt.Environment14(1));
        static Material E14Bronze=>Mat("Environment14 sculpted bronze",PixelArt.Hex("b9b899"),PixelArt.Environment14(3));
        static Material E14Copper=>Mat("Environment14 warm hammered copper",PixelArt.Hex("b97b48"));
        static void E14LightPool(Vector3 p,Vector2 size,float alpha=.12f)
        {
            var sprite=PixelArt.SoftDisc(new Color(1,.65f,.25f,alpha));var g=new GameObject("Authored warm floor light pool",typeof(SpriteRenderer));g.transform.SetParent(root,false);g.transform.localPosition=p+Vector3.up*.17f;g.transform.localRotation=Quaternion.Euler(90,0,0);g.transform.localScale=new Vector3(size.x/4,size.y/4,1);g.GetComponent<SpriteRenderer>().sprite=sprite;
        }
        static void E14Jars(Vector3 origin,int count)
        {
            for(int i=0;i<count;i++)
            {
                var p=origin+Vector3.right*(i*.43f);var ceramic=Mat("Environment14 ceramic "+(i%3),PixelArt.Hex(new[]{"d9c7a2","9b9b78","ad8163"}[i%3]));float h=.31f+(i%3)*.09f;
                Profile("original ceramic coffee jar",p,new[]{new Vector2(.13f,0),new Vector2(.16f,.07f),new Vector2(.15f,h-.06f),new Vector2(.12f,h)},ceramic,root,8);Profile("jar stepped lid",p+Vector3.up*h,new[]{new Vector2(.16f,0),new Vector2(.16f,.05f),new Vector2(.08f,.07f)},C2Brass,root,8);
            }
        }
        static void C2StallArt14(int variant)
        {
            // Raised bindings fit within the existing table footprint;no new collision.
            if(variant%2==1)
            {
                PaintedPanel("environment14 original bindings backing",new Vector3(0,1.84f,.465f),Quaternion.Euler(0,180,0),new Vector2(2.72f,1.14f),PixelArt.Environment14(7),root);
                for(int i=0;i<7;i++)
                {
                    float h=.42f+(i%3)*.13f,x=-1.12f+i*.34f;var cover=Mat("Environment14 book binding "+(i%4),PixelArt.Hex(new[]{"743e3d","5f705d","a07742","515c72"}[i%4]));
                    Cube("standing original book volume",new Vector3(x,1.26f+h/2,.28f),new Vector3(.25f,h,.22f),cover,false);foreach(float fraction in new[]{.15f,.8f})Cube("broad gold spine band",new Vector3(x,1.26f+h*fraction,.155f),new Vector3(.25f,.035f,.025f),C2Brass,false);
                }
            }
            if(variant%3==0)
            {
                Cube("folding book-rack lower shelf",new Vector3(-.9f,1.44f,.48f),new Vector3(1.2f,.1f,.35f),E14Walnut,false);Cube("folding book-rack upper shelf",new Vector3(-.9f,2.07f,.54f),new Vector3(1.2f,.1f,.3f),E14Walnut,false);
                foreach(int side in new[]{-1,1})Cube("folding book-rack stile",new Vector3(-.9f+side*.61f,1.72f,.58f),new Vector3(.09f,1.36f,.1f),C2Wood,false);
                PaintedPanel("original raised book display",new Vector3(-.9f,1.75f,.43f),Quaternion.Euler(0,180,0),new Vector2(1.1f,.55f),PixelArt.Environment14(7),root);
            }
            if(variant%4==1)
            {
                Cube("original postcard display oak backing",new Vector3(1.14f,1.57f,-.2f),new Vector3(.62f,.82f,.1f),C2Wood,false);
                for(int row=0;row<2;row++)for(int col=0;col<2;col++)PaintedPanel("original roofscape postcard",new Vector3(.99f+col*.3f,1.38f+row*.35f,-.27f),Quaternion.Euler(0,180,0),new Vector2(.26f,.31f),PixelArt.ChapterPaint(4),root);
            }
            if(variant%3==2)E14Jars(new Vector3(1.0f,1.14f,.2f),1);
        }
        static void C2FedorovFolio14()
        {
            C2Group("printer open folio",new Vector3(.85f,4.08f,-.58f),()=>{
                foreach(int side in new[]{-1,1})
                {
                    var page=Cube("sculpted open folio leaf",new Vector3(side*.28f,.035f,0),new Vector3(.59f,.13f,.88f),E14Bronze,false);page.transform.localRotation=Quaternion.Euler(0,0,side*14);
                    for(int line=0;line<3;line++)Limb("restrained sculpted folio line",new Vector3(side*.10f,.13f,-.22f+line*.18f),new Vector3(side*.48f,.21f,-.22f+line*.18f),.025f,C2Dark,root);
                }
                Cube("deep folio central hinge",new Vector3(0,.05f,0),new Vector3(.07f,.09f,.9f),C2Dark,false);
            }).localRotation=Quaternion.Euler(-26,0,12);
        }
        static void C2FedorovArt14()
        {
            var dark=Mat("Environment14 recessed bronze",PixelArt.Hex("424e43"));var edge=Mat("Environment14 bronze edge",PixelArt.Hex("a19d73"));
            Carved("printer broad shoulder mantle",new Vector3(0,4.48f,-.02f),new Vector3(1.4f,.42f,.89f),E14Bronze,root);
            for(int side=-1;side<=1;side+=2)
            {
                Limb("sculpted robe opening edge",new Vector3(side*.32f,4.49f,-.47f),new Vector3(side*.10f,3.5f,-.64f),.10f,edge,root);Carved("printer rounded hair mass",new Vector3(side*.24f,5.3f,-.03f),new Vector3(.19f,.35f,.5f),dark,root);
                Carved("printer sculpted cheek",new Vector3(side*.18f,5.13f,-.47f),new Vector3(.23f,.27f,.14f),edge,root);
            }
            for(int i=0;i<5;i++){float x=(i-2)*.10f;Carved("clustered bronze beard",new Vector3(x,4.99f-Mathf.Abs(i-2)*.035f,-.56f),new Vector3(.14f,.37f+(.1f-Mathf.Abs(x)*.25f),.12f),i%2==0?E14Bronze:dark,root);}
            Cube("granite pedestal recessed front field",new Vector3(0,1.05f,-1.415f),new Vector3(2.2f,.84f,.035f),dark,false);foreach(float y in new[]{.57f,1.53f})Cube("pedestal dressed granite edge",new Vector3(0,y,-1.44f),new Vector3(2.8f,.10f,.12f),C2Stone,false);
            C2FedorovFolio14();
        }
        static void C2VirmenkaArt14()
        {
            PaintedPanel("original invented café rug",new Vector3(-.2f,.125f,-1.65f),Quaternion.Euler(90,0,0),new Vector2(4.8f,3.45f),PixelArt.Environment14(2),root);
            for(int i=0;i<3;i++)PaintedPanel("carved walnut counter panel14",new Vector3(-6.75f+i*2.25f,.83f,2.82f),Quaternion.Euler(0,180,0),new Vector2(2.18f,1.34f),PixelArt.Environment14(1),root);
            C2Group("original grinder and coffee-service display",new Vector3(-5.8f,1.75f,3.6f),()=>{
                Cube("coffee grinder layered timber drawer",new Vector3(0,.2f,0),new Vector3(.62f,.4f,.6f),E14Walnut,false);Cube("grinder small brass pull",new Vector3(0,.19f,-.33f),new Vector3(.18f,.07f,.05f),C2Brass,false);
                Profile("grinder copper hopper",new Vector3(0,.4f,0),new[]{new Vector2(.14f,0),new Vector2(.29f,.37f),new Vector2(.31f,.43f)},E14Copper,root,12);Limb("grinder original crank",new Vector3(0,.84f,0),new Vector3(.42f,.88f,0),.055f,C2Dark,root);Carved("grinder crank handle",new Vector3(.43f,.93f,0),new Vector3(.13f,.17f,.13f),C2Wood,root);E14Jars(new Vector3(.7f,0,.1f),3);
            });
            for(int i=0;i<2;i++)PaintedPanel("original coffee-shelf material14",new Vector3(-7+i*2.6f,3.5f,6.64f),Quaternion.Euler(0,180,0),new Vector2(2.45f,2.8f),PixelArt.Environment14(5),root);
            // Larger amber masses read at the walking resolution;small lamps stay restrained.
            E14LightPool(new Vector3(-5,0,2.6f),new Vector2(7,5),.16f);E14LightPool(new Vector3(5,0,-1.4f),new Vector2(5,4),.10f);
            var fill=GameObject.Find("Static amber room fill");if(fill){fill.GetComponent<Light>().color=new Color(1,.67f,.34f);fill.GetComponent<Light>().intensity=2.4f;fill.GetComponent<Light>().range=12;fill.transform.position=new Vector3(-4,3.7f,3.5f);}
            var second=new GameObject("Static café table amber fill");second.transform.SetParent(root,false);second.transform.localPosition=new Vector3(5,3.5f,-1);var light=second.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.76f,.46f);light.intensity=1.35f;light.range=9;light.shadows=UnityEngine.LightShadows.None;
        }
        static void C2CourtyardBayArt14(float x,float y)
        {
            var trim=Mat("Environment14 dressed courtyard stone",PixelArt.Hex("cbbd9f"),PixelArt.Environment14(0));var recess=Mat("Environment14 courtyard recess",PixelArt.Hex("68564a"));
            foreach(int side in new[]{-1,1})Cube("courtyard recessed doorway jamb",new Vector3(x+side*.92f,y+1.43f,9.53f),new Vector3(.24f,2.92f,.36f),trim,false);
            Cube("courtyard deep door lintel",new Vector3(x,y+2.94f,9.48f),new Vector3(2.13f,.25f,.43f),trim,false);Cube("courtyard worn doorway threshold",new Vector3(x,y+.13f,9.4f),new Vector3(2.05f,.16f,.65f),trim,false);
            PaintedPanel("courtyard original carved walnut door",new Vector3(x,y+1.43f,9.49f),Quaternion.Euler(0,180,0),new Vector2(1.52f,2.68f),PixelArt.Environment14(1),root);
            Cube("arcade deep cornice shadow",new Vector3(x,y+3.84f,6.03f),new Vector3(3.96f,.17f,.2f),recess,false);Cube("arcade layered cornice coping",new Vector3(x,y+3.99f,5.95f),new Vector3(3.98f,.13f,.47f),trim,false);
            PaintedPanel("original courtyard acanthus frieze",new Vector3(x,y+3.64f,9.65f),Quaternion.Euler(0,180,0),new Vector2(3.5f,.57f),PixelArt.Environment14(6),root);
        }
        static void C2CourtyardEastArt14(float y)
        {
            var stone=Mat("Environment14 dressed courtyard stone",PixelArt.Hex("cbbd9f"),PixelArt.Environment14(0));
            Cube("east arcade layered cornice",new Vector3(0,y+3.99f,-.06f),new Vector3(14,.15f,.48f),stone,false);Cube("east arcade cornice undershadow",new Vector3(0,y+3.84f,.04f),new Vector3(14,.15f,.18f),C2Dark,false);
            if(y<1)return;
            for(int i=0;i<18;i++)Profile("east gallery carved stone baluster",new Vector3(-6.6f+i*.76f,y+.3f,-.15f),new[]{new Vector2(.13f,0),new Vector2(.09f,.22f),new Vector2(.14f,.5f),new Vector2(.07f,.8f)},stone,root,6);
            Cube("east balustrade layered coping",new Vector3(0,y+1.15f,-.15f),new Vector3(14,.16f,.38f),stone,false);
        }
        static void C2CourtyardGroundArt14()
        {
            C2ContactShadow(new Vector3(0,0,7.9f),new Vector2(24,4));C2ContactShadow(new Vector3(10,0,0),new Vector2(4,18));C2ContactShadow(new Vector3(-7,0,2.5f),new Vector2(3.5f,3.6f));
            var m=new ArchitecturalMesh();var vine=Mat("Environment14 courtyard ivy shadow",PixelArt.Hex("52684b"));var leaf=Mat("Environment14 courtyard ivy lit",PixelArt.Hex("829063"));
            foreach(int side in new[]{-1,1})for(int branch=0;branch<8;branch++)
            {
                var p=new Vector3(side*11.5f,1.6f+branch*.39f,9.63f);m.Rod(vine,p,p+new Vector3(side*.12f,.45f,0),.07f);for(int i=0;i<3;i++)m.Box(i%2==0?vine:leaf,p+new Vector3((i-1)*.20f,.13f+i*.07f,-.03f),new Vector3(.32f,.21f,.07f),Quaternion.Euler(0,0,i%2==0?25:-20));
            }
            m.Build("Original sparse courtyard ivy clusters",root);
        }
        static void C2DzygaArt14()
        {
            var paper=Mat("Environment14 gallery label paper",PixelArt.Hex("d4c5a9"));var fixtures=new ArchitecturalMesh();
            for(int i=0;i<6;i++)
            {
                float x=-8+i*3.15f;fixtures.Rod(C2Dark,new Vector3(x,5.2f,5.8f),new Vector3(x,4.88f,5.8f),.08f);fixtures.Box(C2Dark,new Vector3(x,4.8f,5.94f),new Vector3(.31f,.32f,.55f),Quaternion.Euler(30,0,0));fixtures.Box(C2Brass,new Vector3(x,4.62f,6.04f),new Vector3(.25f,.08f,.3f));fixtures.Box(paper,new Vector3(x,1.54f,6.54f),new Vector3(.94f,.23f,.08f));
            }
            fixtures.Build("Gallery articulated tracks and original exhibit labels",root);
            C2Group("original curator desk details",new Vector3(-7,1.42f,-2),()=>{C2BookStack(new Vector3(-.65f,0,.06f),2);Cube("fictional exhibition catalog laid open",new Vector3(.36f,.04f,-.05f),new Vector3(.62f,.06f,.45f),paper,false);Cube("curator blotter",new Vector3(.9f,.015f,.08f),new Vector3(.5f,.02f,.54f),C2Dark,false);Profile("curator original ink jar",new Vector3(.96f,.03f,.2f),new[]{new Vector2(.10f,0),new Vector2(.11f,.2f),new Vector2(.07f,.23f)},C2Brass,root,8);Limb("original desk pen",new Vector3(.94f,.25f,.2f),new Vector3(1.07f,.68f,.25f),.04f,C2Dark,root);});
            C2ContactShadow(new Vector3(0,0,5.3f),new Vector2(18,2.7f));C2ContactShadow(new Vector3(-7,0,-2),new Vector2(5.2f,3.5f));
            var fill=GameObject.Find("Static amber room fill");if(fill){var l=fill.GetComponent<Light>();fill.transform.position=new Vector3(-4,4.2f,4.7f);l.color=new Color(1,.85f,.65f);l.intensity=2.2f;l.range=11;}
            var second=new GameObject("Static gallery eastern artwork fill");second.transform.SetParent(root,false);second.transform.localPosition=new Vector3(5,4.1f,4.7f);var light=second.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.86f,.68f);light.intensity=2.1f;light.range=10;light.shadows=UnityEngine.LightShadows.None;
            E14LightPool(new Vector3(-4,0,4),new Vector2(7,4),.12f);E14LightPool(new Vector3(5,0,4),new Vector2(6,4),.11f);
        }
    }
}
