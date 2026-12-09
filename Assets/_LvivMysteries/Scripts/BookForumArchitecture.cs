using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] forumTiles=new Texture2D[9];
        static readonly Sprite[] forumCovers=new Sprite[6];static Texture2D forumMetal;
        public static Sprite ForumCover(int index)=>forumCovers[index]?forumCovers[index]:forumCovers[index]=Sprite.Create(ForumTile(index),new Rect(0,0,128,176),Vector2.one*.5f,128);
        public static Texture2D ForumMetalRoof()
        {
            if(forumMetal)return forumMetal;const int n=64;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int seam=x%16;pixels[y*n+x]=Hex(seam==0?"717774":seam==1?"969b94":x/16%2==0?"858b84":"81867f");}
            forumMetal=Texture(n,n,pixels);forumMetal.name="Original quiet standing-seam rear roof";return forumMetal;
        }
        public static Texture2D ForumTile(int index)
        {
            if(forumTiles[index])return forumTiles[index];
            // The original sheet has unequal row heights. Crop observed boundaries,
            // rather than mixing the covers with neighbouring publisher banners.
            float bottom=index<3?1086f/1536:index<6?641f/1536:0;
            float height=index<3?450f/1536:index<6?445f/1536:641f/1536;
            return forumTiles[index]=SampleArchitecture("ChapterTwo/bookforum-covers-v1",new Rect(index%3/3f,bottom,1f/3,height),128,index<6?176:240);
        }
    }
    public static partial class WorldBuilder
    {
        static Material ForumStone=>Mat("Arts Palace original ivory masonry",PixelArt.Hex("e8dfc9"),PixelArt.SquarePlaster());
        static Material ForumTrim=>Mat("Arts Palace original pale carved trim",PixelArt.Hex("eee2c7"),PixelArt.CarvedLimestone());
        static void ForumSegmentalArch(float x,float radius,float spring,float rise,float z,float top)
        {
            var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int n=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});n=v.Count;v.AddRange(new[]{d,c,b,a});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                Vector3 P(float theta,float extra,float depth)=>new Vector3(x+Mathf.Cos(theta)*(radius+extra),spring+Mathf.Sin(theta)*(rise+extra),z+depth);
                var a0=P(a,0,.24f);var b0=P(b,0,.24f);var a1=P(a,.25f,.24f);var b1=P(b,.25f,.24f);
                Quad(a0,b0,b1,a1);Quad(a0-Vector3.forward*.55f,a0,b0,b0-Vector3.forward*.55f);
                Quad(a1,b1,new Vector3(b1.x,top,b1.z),new Vector3(a1.x,top,a1.z));
            }
            ArsenalMesh("Arts Palace open segmental arch and spandrel",v,t,uv,ForumTrim);
        }
        static void ForumBalustrade(float width,float y,float z)
        {
            Cube("Arts Palace balustrade base",new Vector3(0,y,z),new Vector3(width,.2f,.6f),ForumTrim,false);
            int count=Mathf.FloorToInt(width/.52f);
            for(int i=0;i<=count;i++)Profile("Arts Palace turned baluster",new Vector3(Mathf.Lerp(-width/2+.15f,width/2-.15f,(float)i/count),y+.1f,z),new[]{new Vector2(.13f,0),new Vector2(.075f,.18f),new Vector2(.14f,.4f),new Vector2(.075f,.67f),new Vector2(.14f,.82f)},ForumTrim,root,8);
            Cube("Arts Palace balustrade coping",new Vector3(0,y+1,z),new Vector3(width+.25f,.18f,.6f),ForumTrim,false);
        }
        static void ForumArcade(float length,float depth,int bays)
        {
            float bay=length/bays;
            Cube("Arts Palace recessed arcade rear wall",new Vector3(0,3.7f,-depth),new Vector3(length,7.4f,.45f),ForumStone,true);
            Cube("Arts Palace shaded arcade ceiling",new Vector3(0,7.1f,-depth/2),new Vector3(length,.35f,depth),ForumTrim,false);
            C2ContactShadow(new Vector3(0,0,-depth/2),new Vector2(length,depth));
            for(int i=0;i<=bays;i++){
                float x=-length/2+i*bay;
                Cube("Arts Palace square arcade pier",new Vector3(x,3.1f,0),new Vector3(.95f,6.2f,.95f),ForumStone,true);
                foreach(float y in new[]{.2f,.48f,5.8f,6.05f})Cube("Arts Palace stepped pier capital",new Vector3(x,y,0),new Vector3(y>5?1.35f:1.15f,.18f,1.2f),ForumTrim,false);
                Carved("Arts Palace original pier rosette",new Vector3(x,6.55f,.58f),new Vector3(.35f,.35f,.18f),ForumTrim,root);
                if(i==bays)continue;float center=x+bay/2;
                ForumSegmentalArch(center,(bay-.95f)/2,5.3f,.75f,0,7.15f);
                Cube("Arts Palace recessed arcade glazing",new Vector3(center,2.4f,-depth+.3f),new Vector3(bay-1.5f,3.6f,.08f),Mat("Arts Palace muted arcade glass",PixelArt.Hex("667975")),false);
                foreach(int side in new[]{-1,1})Cube("Arts Palace rear window reveal",new Vector3(center+side*(bay-1.4f)/2,2.4f,-depth+.4f),new Vector3(.15f,3.9f,.3f),ForumTrim,false);
                Cube("Arts Palace rear glazing transom",new Vector3(center,2.8f,-depth+.4f),new Vector3(bay-1.4f,.13f,.2f),ForumTrim,false);
                Cube("Arts Palace recessed limestone window sill",new Vector3(center,.5f,-depth+.42f),new Vector3(bay-1.1f,.2f,.6f),ForumTrim,false);
            }
            foreach(float y in new[]{7.2f,7.45f})Cube("Arts Palace arcade projecting cornice",new Vector3(0,y,.2f),new Vector3(length+.4f,.18f,1.2f),ForumTrim,false);
            ForumBalustrade(length,7.55f,.1f);
        }
        static void ForumDormer(float x)
        {
            C2Group("Arts Palace original roof dormer",new Vector3(x,8.8f,-.9f),()=>{
                Cube("Arts Palace dormer cheek",new Vector3(0,1.3f,-.35f),new Vector3(1.7f,2.6f,.9f),ForumStone,false);
                Cube("Arts Palace tall dormer glass",new Vector3(0,1.3f,.15f),new Vector3(.75f,2.15f,.12f),Mat("Arts Palace roof window",PixelArt.Hex("536866")),false);
                foreach(int side in new[]{-1,1})Cube("Arts Palace dormer pilaster",new Vector3(side*.6f,1.3f,.25f),new Vector3(.24f,2.65f,.35f),ForumTrim,false);
                foreach(float y in new[]{.05f,2.6f,2.8f})Cube("Arts Palace dormer moulding",new Vector3(0,y,.2f),new Vector3(1.95f,.16f,.6f),ForumTrim,false);
                C2Arch(new Vector3(0,2.75f,.2f),.7f,0,.45f,root,ForumTrim);
            });
        }
        static void C2BookForumExterior(GeoBuilding building)
        {
            var place=ChapterTwoMap.Place(BookForumEvent.LocationId);var p=building.points;float signed=0;
            for(int i=0;i<p.Length;i+=2){int j=(i+2)%p.Length;signed+=p[i]*p[j+1]-p[j]*p[i+1];}
            var model=C2Group("Authored Palace of Arts OSM way/160741190",Vector3.zero,()=>{
                for(int i=0;i<p.Length/2;i++){
                    int edge=i,j=(i+1)*2%p.Length;var a=new Vector3(p[i*2],0,p[i*2+1]);var b=new Vector3(p[j],0,p[j+1]);var d=b-a;float length=d.magnitude;if(length<.3f)continue;
                    var normal=new Vector3(d.z,0,-d.x).normalized*Mathf.Sign(signed);
                    var facade=C2Group("Arts Palace source wall edge "+edge,(a+b)/2,()=>{
                        if(edge==0||edge==16){ForumArcade(length,edge==0?5.3f:3.5f,Mathf.Max(2,Mathf.RoundToInt(length/5.7f)));return;}
                        if(edge==17){
                            foreach(int side in new[]{-1,1})Cube("Arts Palace entrance flanking wall",new Vector3(side*(length/4+.85f),4.8f,0),new Vector3(length/2-1.7f,9.6f,.45f),ForumStone,true);
                            Cube("Arts Palace entrance lintel wall",new Vector3(0,6.75f,0),new Vector3(3.4f,5.7f,.45f),ForumStone,true);
                            foreach(int side in new[]{-1,1})Cube("Arts Palace portal reveal",new Vector3(side*1.85f,1.9f,.35f),new Vector3(.35f,3.8f,.9f),ForumTrim,false);
                            ForumSegmentalArch(0,1.7f,3.35f,.55f,.3f,4.4f);
                            Cube("Arts Palace warm recessed doors",new Vector3(0,1.7f,-.8f),new Vector3(3.2f,3.4f,.1f),Mat("Arts Palace doorway amber",PixelArt.Hex("aa8760")),true);
                            // Original open-book medallion replaces the photographed figurative artwork.
                            foreach(int side in new[]{-1,1}){var leaf=Cube("Arts Palace original open book medallion",new Vector3(side*.5f,6.25f,.45f),new Vector3(.95f,1.15f,.22f),ForumTrim,false);leaf.transform.localRotation=Quaternion.Euler(0,side*18,side*6);}
                            Cube("Arts Palace original medallion binding",new Vector3(0,6.25f,.6f),new Vector3(.13f,1.2f,.12f),C2Brass,false);
                        }else Cube("Arts Palace source boundary masonry",new Vector3(0,4.1f,0),new Vector3(length,8.2f,.45f),ForumStone,true);
                        for(int row=1;row<13;row++){
                            float y=row*.65f;if(edge==17&&y<4.5f)continue;
                            Cube("Arts Palace quiet rustication joint",new Vector3(0,y,.25f),new Vector3(length,.04f,.07f),Mat("Arts Palace soft masonry joint",PixelArt.Hex("c3bbaa")),false);
                        }
                        foreach(float y in new[]{.3f,8.15f,8.4f,edge==17?9.6f:8.6f})Cube("Arts Palace layered boundary cornice",new Vector3(0,y,.18f),new Vector3(length+.1f,.18f,.8f),ForumTrim,false);
                    },Quaternion.LookRotation(normal).eulerAngles.y);facade.gameObject.AddComponent<OcclusionPart>();
                }
                C2Group("Arts Palace separately fading roofs",Vector3.zero,()=>{
                    // The rear service wing stays lower and quieter than the authored
                    // steep arcade roof; avoid the generic capped-hip plateau here.
                    RoofMesh("Arts Palace lower source-ring service roof",building.roofVertices,building.roofTriangles,8.3f,Mat("Arts Palace quiet rear metal roof",Color.white,PixelArt.ForumMetalRoof()),root);
                    foreach(int edge in new[]{0,16}){
                        int j=(edge+1)*2%p.Length;var a=new Vector3(p[edge*2],0,p[edge*2+1]);var b=new Vector3(p[j],0,p[j+1]);var d=b-a;var normal=new Vector3(d.z,0,-d.x).normalized*Mathf.Sign(signed);
                        C2Group("Arts Palace steep source-aligned arcade wing "+edge,(a+b)/2,()=>{
                            float half=d.magnitude/2+.25f,depth=edge==0?18:12.5f,ridge=edge==0?14.4f:13.7f,center=(.3f-depth)/2;
                            var v=new List<Vector3>{new(-half,8.6f,.3f),new(half,8.6f,.3f),new(half,8.6f,-depth),new(-half,8.6f,-depth),new(-half+5,ridge,center),new(half-5,ridge,center)};
                            ArsenalMesh("Arts Palace authored long hipped slate wing",v,new List<int>{0,1,5,0,5,4,1,2,5,2,3,4,2,4,5,3,0,4},v.Select(a=>new Vector2(a.x,a.z)*.5f).ToList(),Mat("Arts Palace original slate",Color.white,PixelArt.Painted(3)));
                            int count=edge==0?3:5;for(int i=0;i<count;i++)ForumDormer(Mathf.Lerp(-half+7,half-7,(float)i/(count-1)));
                        },Quaternion.LookRotation(normal).eulerAngles.y);
                    }
                }).gameObject.AddComponent<OcclusionPart>();
            });
            var q=Quaternion.Euler(0,place.yaw,0);var inspection=C2Inspect("map.bookforum.frontage",BookForumEvent.LocationId,"Палац мистецтв","Світлі пілони, балюстрада й стрімкий дах позначають Палац мистецтв. Біля дверей відкрий «Книжкові зустрічі», щоб оглянути три видавничі столи.",place.Position+q*new Vector3(5,0,4),3);
            inspection.GetComponent<MapInspection>().viewTarget=model;inspection.GetComponent<MapInspection>().viewYawOffset=place.yaw-20;
        }
        static void ForumPublisherStall(int index,Vector3 p)
        {
            string[] colors={"355e58","63536f","974d3f"};
            C2Group("BookForum fictional publisher stall "+index,p,()=>{
                Cube("BookForum publisher counter",new Vector3(0,.8f,0),new Vector3(5,1.6f,1.2f),C2Wood,true);
                Cube("BookForum counter cloth",new Vector3(0,.95f,.64f),new Vector3(4.5f,1.3f,.08f),Mat("BookForum original publisher cloth "+index,PixelArt.Hex(colors[index])),false);
                foreach(int side in new[]{-1,1})Cube("BookForum tall banner pole",new Vector3(side*2.4f,2.85f,-1.8f),new Vector3(.13f,5.7f,.13f),C2Brass,false);
                Cube("BookForum banner crossbar",new Vector3(0,5.7f,-1.8f),new Vector3(5,.13f,.13f),C2Brass,false);
                PaintedPanel("BookForum original publisher banner "+index,new Vector3(0,4.2f,-1.72f),Quaternion.identity,new Vector2(2.2f,3),PixelArt.ForumTile(6+index),root);
                for(int row=0;row<3;row++){
                    Cube("BookForum walnut bookshelf",new Vector3(0,.65f+row*.65f,-1.5f),new Vector3(4.3f,.12f,.55f),C2Wood,false);
                    for(int book=0;book<11;book++)Cube("BookForum original coloured book spine",new Vector3(-1.8f+book*.35f,.92f+row*.65f,-1.45f),new Vector3(.24f,.4f+(book%3)*.05f,.3f),Mat("BookForum spine colour "+(book+row+index)%5,PixelArt.Hex(new[]{"9a6650","bfa66c","526f64","665f7b","c6b79b"}[(book+row+index)%5])),false);
                }
                for(int book=0;book<2;book++){
                    float x=book==0?-1.2f:1.2f;Cube("BookForum standing book binding",new Vector3(x,2.45f,.25f),new Vector3(1.2f,1.65f,.15f),C2Dark,false);
                    PaintedPanel("BookForum original cover "+(index+book*3),new Vector3(x,2.45f,.34f),Quaternion.identity,new Vector2(1.17f,1.62f),PixelArt.ForumTile(index+book*3),root);
                    C2BookStack(new Vector3(x,1.62f,-.3f),index*2+book);
                }
            },180);
        }
        static void C2BookForumHall()
        {
            C2Floor(24,18,false);var wall=Mat("BookForum sage plaster",PixelArt.Hex("a8b7a2"),PixelArt.SquarePlaster());
            Cube("BookForum rear hall wall",new Vector3(0,3.6f,9),new Vector3(24,7.2f,.4f),wall,true);
            C2Group("BookForum fading east hall",Vector3.zero,()=>{Cube("BookForum east hall wall",new Vector3(12,3.6f,0),new Vector3(.4f,7.2f,18),wall,true);}).gameObject.AddComponent<OcclusionPart>();
            Cube("BookForum west cutaway skirting",new Vector3(-12,.25f,0),new Vector3(.3f,.5f,18),ForumTrim,true);Cube("BookForum south cutaway skirting",new Vector3(0,.25f,-9),new Vector3(24,.5f,.3f),ForumTrim,true);
            foreach(float y in new[]{.35f,1,6.55f,6.85f,7.1f})Cube("BookForum rear carved cornice",new Vector3(0,y,8.65f),new Vector3(24,.16f,.5f),ForumTrim,false);
            foreach(float x in new[]{-11.3f,-3.5f,3.5f,11.3f})Cube("BookForum ivory hall pilaster",new Vector3(x,3.6f,8.6f),new Vector3(.45f,7.2f,.55f),ForumTrim,false);
            string[] names={"Липова полиця","Місячна друкарня","Тихий берег"};string[] lines={"Листя, ліхтар і кам’яна брама — мотиви «Липової полиці».","Місяць над дахами та кіт на карнизі — мотиви «Місячної друкарні».","Ріка, човен і ранковий міст — обкладинки «Тихого берега»."};
            for(int i=0;i<3;i++){
                float x=-7+i*7;ForumPublisherStall(i,new Vector3(x,0,5.6f));
                C2Npc("map.bookforum.publisher."+i,BookForumEvent.LocationId,names[i],new Vector3(x-1.6f,0,3),i+1,lines[i]+" Тут можна погортати обкладинки й перепочити.");
                var covers=C2Inspect("map.bookforum.covers."+i,BookForumEvent.LocationId,"Обкладинки · "+names[i],lines[i]+" Розглянь парні мотиви та окремий знак кожного видавництва.",new Vector3(x+1.5f,0,3),2.1f);covers.gameObject.AddComponent<BookForumCoverInspection>().publisher=i;
            }
            for(int i=0;i<3;i++)C2Group("BookForum original framed reading illustration "+i,new Vector3(11.65f,3.7f,-5+i*5),()=>{
                Cube("BookForum brass poster frame",Vector3.zero,new Vector3(2.4f,3.3f,.2f),C2Brass,false);PaintedPanel("BookForum original framed cover art",new Vector3(0,0,.13f),Quaternion.identity,new Vector2(2.15f,3),PixelArt.ForumTile(3+i),root);
            },-90);
            foreach(int side in new[]{-1,1}){
                CWModel("UpholsteredBench",new Vector3(side*4.8f,0,-4.8f),0,1.2f,collider:true);
                var table=new Vector3(side*8,0,-.8f);C2Table(table);C2BookStack(table+new Vector3(.3f,1.1f,0),side+3);
                for(int card=0;card<3;card++){var paper=Cube("BookForum original reading bookmark",table+new Vector3(-.65f+card*.25f,1.07f,-.25f),new Vector3(.18f,.02f,.5f),Mat("BookForum bookmark paper",PixelArt.Paper),false);paper.transform.localRotation=Quaternion.Euler(0,card*8,0);}
            }
            ScientistsChandelier(new Vector3(-4.5f,5.3f,1.6f));ScientistsChandelier(new Vector3(4.5f,5.3f,1.6f));
            var manage=Action("map.bookforum.event",ActionKind.Chapter,"Керувати книжковими зустрічами",new Vector3(-4,0,-6.5f),2.5f);manage.gameObject.AddComponent<BookForumVenue>();
            C2Group("BookForum fictional event desk",new Vector3(-4,0,-7.7f),()=>{Cube("BookForum event desk",new Vector3(0,.7f,0),new Vector3(2.4f,1.4f,.75f),C2Wood,true);C2BookStack(new Vector3(-.6f,1.4f,0),4);});
            C2ForumMissions();
        }
    }
}
