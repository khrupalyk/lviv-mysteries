// Working authoring source outside Assets. Not compiled, registered or delivered.
// Import only after the geographically connected western district and all dependencies are reviewed.
using UnityEngine;
namespace LvivMysteries
{
    public static partial class PixelArt
    {
        static readonly Texture2D[] scientistsTiles=new Texture2D[4];
        public static Texture2D ScientistsTile(int index)=>scientistsTiles[index]?scientistsTiles[index]:scientistsTiles[index]=SampleArchitecture("ChapterTwo/scientists-ornament-v2",new Rect(index%2*.5f,index<2?.5f:0,.5f,.5f),192,96);
        static Texture2D scientistsParquet;
        public static Texture2D ScientistsParquet()
        {
            if(scientistsParquet)return scientistsParquet;const int n=64;var pixels=new Color32[n*n];
            string[] tones={"8f623d","a37449","b18a57","9d7048","bb925e","a27b4f"};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int bx=x/16,by=y/16;bool vertical=(bx+by)%2==0;int across=vertical?x%16:y%16,along=vertical?y%16:x%16;
                string tone=across%8==0||along==0?"5c4535":across%8==1?"c19a68":tones[(bx*3+by*2+across/8)%tones.Length];
                if(across%8==5&&along>3&&along<12)tone=tones[(bx*3+by*2+across/8+1)%tones.Length];pixels[y*n+x]=Hex(tone);
            }
            scientistsParquet=Texture(n,n,pixels);scientistsParquet.name="Original clustered walnut basket-weave parquet";return scientistsParquet;
        }
        static Texture2D scientistsCarpet;
        public static Texture2D ScientistsCarpet()
        {
            if(scientistsCarpet)return scientistsCarpet;const int n=64;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){int edge=Mathf.Min(x,n-1-x),diamond=Mathf.Abs(x-32)+Mathf.Abs(y%32-16);pixels[y*n+x]=Hex(edge<3?"452d37":edge<6?"c79957":edge<9?"6e3c42":diamond<6?"b98b50":diamond<10?"5b3640":"823f48");}
            scientistsCarpet=Texture(n,n,pixels);scientistsCarpet.name="Original burgundy stair runner";return scientistsCarpet;
        }
    }
    public static partial class WorldBuilder
    {
        static Material ScientistsWood=>Mat("Scientists original carved panelling",Color.white,PixelArt.ScientistsTile(1));
        static Material ScientistsCarpet=>Mat("Scientists original stair runner",Color.white,PixelArt.ScientistsCarpet());
        static Material scientistsPiercedWood;
        static Material ScientistsPiercedWood
        {
            get{if(scientistsPiercedWood)return scientistsPiercedWood;scientistsPiercedWood=new Material(Resources.Load<Material>("WorldFade")){name="Original pierced walnut",color=Color.white,mainTexture=PixelArt.ScientistsTile(2)};return scientistsPiercedWood;}
        }
        static void ScientistsRail(Vector3 a,Vector3 b,bool collision=true)
        {
            var d=b-a;float length=d.magnitude;var direction=d.normalized;var side=Vector3.Cross(Vector3.up,direction).normalized;
            Limb("Scientists carved rail top",a+Vector3.up*1.14f,b+Vector3.up*1.14f,.17f,C2Wood,root);
            int count=Mathf.Max(2,Mathf.CeilToInt(length/1.2f));
            for(int i=0;i<=count;i++){
                var p=Vector3.Lerp(a,b,(float)i/count);Profile("Scientists turned rail support",p,new[]{new Vector2(.13f,0),new Vector2(.13f,.12f),new Vector2(.085f,.25f),new Vector2(.12f,.45f),new Vector2(.075f,.68f),new Vector2(.12f,.9f),new Vector2(.12f,1.05f)},C2Wood,root,10);
            }
            // A shallow clear collision plane follows the visible railing, with openings at the landings.
            if(collision){var stop=Cube("Scientists visible rail boundary",(a+b)/2+Vector3.up*.6f,new Vector3(.12f,1.1f,length),C2Wood,true);stop.transform.rotation=Quaternion.LookRotation(d);stop.GetComponent<Renderer>().enabled=false;}
            for(int i=0;i<count;i++){
                var p=Vector3.Lerp(a,b,(float)i/count);var q=Vector3.Lerp(a,b,(float)(i+1)/count);var vertices=new System.Collections.Generic.List<Vector3>{p+Vector3.up*.12f,q+Vector3.up*.12f,q+Vector3.up*1.04f,p+Vector3.up*1.04f};
                ArsenalMesh("Scientists original carved pierced rail panel",vertices,new System.Collections.Generic.List<int>{0,1,2,0,2,3,2,1,0,3,2,0},new System.Collections.Generic.List<Vector2>{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},ScientistsPiercedWood);
            }
        }
        static void ScientistsFlight(Vector3 p,float run,float rise,float yaw)
        {
            const float width=2.8f;C2Group("Scientists walkable carved timber flight",p,()=>{
                const int count=19;
                for(int i=0;i<count;i++){
                    float z=(i+.5f)*run/count,top=rise*(1f-(float)i/count);Cube("Scientists walnut stair tread",new Vector3(0,top-.07f,z),new Vector3(width,.14f,run/count+.015f),C2Wood,false);
                    Cube("Scientists woven carpet on tread",new Vector3(0,top+.015f,z),new Vector3(1.35f,.024f,run/count),ScientistsCarpet,false);
                    Cube("Scientists stair riser face",new Vector3(0,top-rise/count/2,(i+1)*run/count),new Vector3(width,rise/count,.065f),ScientistsWood,false);
                }
                var mesh=new Mesh{name="Scientists upward walkable stair support"};mesh.vertices=new[]{new Vector3(-width/2,rise,0),new Vector3(width/2,rise,0),new Vector3(width/2,0,run),new Vector3(-width/2,0,run)};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();var support=new GameObject(mesh.name,typeof(MeshCollider));support.transform.SetParent(root,false);support.GetComponent<MeshCollider>().sharedMesh=mesh;
                for(int side=-1;side<=1;side+=2)ScientistsRail(new Vector3(side*(width/2-.1f),rise,0),new Vector3(side*(width/2-.1f),0,run));
                foreach(int side in new[]{-1,1}){var stringer=Cube("Scientists sloping carved stair stringer",new Vector3(side*(width/2-.1f),rise/2-.22f,run/2),new Vector3(.24f,.4f,Mathf.Sqrt(run*run+rise*rise)),C2Wood,false);stringer.transform.localRotation=Quaternion.Euler(Mathf.Atan2(rise,run)*Mathf.Rad2Deg,0,0);}
            },yaw);
        }
        static void ScientistsChandelier(Vector3 p)
        {
            C2Group("Scientists original amber chandelier",p,()=>{
                Limb("Scientists chandelier chain",Vector3.up*.4f,Vector3.up*2,.07f,C2Dark,root);
                Profile("Scientists chandelier turned center",Vector3.zero,new[]{new Vector2(.08f,0),new Vector2(.24f,.18f),new Vector2(.16f,.6f),new Vector2(.1f,.9f)},C2Brass,root,12);
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var end=new Vector3(Mathf.Cos(a),.2f,Mathf.Sin(a));Limb("Scientists chandelier curved arm",new Vector3(0,.5f,0),end*.65f,.07f,C2Brass,root);Limb("Scientists chandelier rising arm",end*.65f,end+Vector3.up*.2f,.07f,C2Brass,root);Profile("Scientists chandelier warm candle",end+Vector3.up*.35f,new[]{new Vector2(.07f,0),new Vector2(.07f,.35f)},Mat("Scientists candle ivory",PixelArt.Light),root,8);}
                root.gameObject.AddComponent<OcclusionPart>();var trigger=root.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=Vector3.up*.7f;trigger.size=new Vector3(2.5f,2.7f,2.5f);
            });
        }
        static void C2ScientistsHall()
        {
            // Fictional composition. Two connected, walkable flights; original portraits and art only.
            var floor=Cube("Scientists original basket-weave parquet floor",new Vector3(0,-.12f,0),new Vector3(22,.24f,18),Mat("Scientists parquet",Color.white,PixelArt.ScientistsParquet()));
            var floorMesh=floor.GetComponent<MeshFilter>().mesh;var floorVertices=floorMesh.vertices;var floorUv=floorMesh.uv;for(int i=0;i<floorUv.Length;i++){var world=floor.transform.TransformPoint(floorVertices[i]);floorUv[i]=new Vector2(world.x,world.z)*.24f;}floorMesh.uv=floorUv;
            var wall=Mat("Scientists warm wall backing",PixelArt.Hex("725137"),PixelArt.CarvedWalnut());
            Cube("Scientists rear timber wall",new Vector3(0,4.4f,9),new Vector3(22,8.8f,.35f),wall,true);
            var east=C2Group("Scientists fading eastern panelling",Vector3.zero,()=>{
                Cube("Scientists east timber wall",new Vector3(11,4.4f,0),new Vector3(.35f,8.8f,18),wall,true);
                for(int i=0;i<3;i++)PaintedPanel("Scientists original eastern wall panels",new Vector3(10.78f,2.15f,-6+i*6),Quaternion.Euler(0,-90,0),new Vector2(6,4.2f),PixelArt.ScientistsTile(1),root);
            });east.gameObject.AddComponent<OcclusionPart>();
            for(int i=0;i<3;i++)foreach(float y in new[]{2.15f,6.6f})PaintedPanel("Scientists original rear wall panels",new Vector3(-7.3f+i*7.3f,y,8.78f),Quaternion.Euler(0,180,0),new Vector2(7.2f,4.2f),PixelArt.ScientistsTile(1),root);
            foreach(float x in new[]{-10.8f,-3.65f,3.65f,10.8f})foreach(float y in new[]{2.2f,6.6f}){Cube("Scientists raised walnut pilaster",new Vector3(x,y,8.5f),new Vector3(.28f,4.1f,.4f),C2Wood,false);foreach(float cap in new[]{-1.9f,1.9f})Cube("Scientists carved pilaster capital",new Vector3(x,y+cap,8.4f),new Vector3(.6f,.22f,.6f),C2Wood,false);}
            foreach(float y in new[]{.2f,4.25f,4.55f,8.5f,8.8f})Cube("Scientists layered timber entablature",new Vector3(0,y,8.5f),new Vector3(22,.18f,.65f),C2Wood,false);
            Cube("Scientists lower western cutaway",new Vector3(-11,.27f,0),new Vector3(.3f,.54f,18),C2Wood,true);Cube("Scientists southern cutaway",new Vector3(0,.27f,-9),new Vector3(22,.54f,.3f),C2Wood,true);
            // Top-to-bottom local stair direction; first flight rises north, then the second turns east.
            ScientistsFlight(new Vector3(0,0,1.6f),5.8f,2.1f,180);
            Cube("Scientists intermediate landing",new Vector3(.1f,1.95f,3.1f),new Vector3(3.2f,.3f,3),C2Wood,true);
            ScientistsFlight(new Vector3(7.5f,2.1f,3.1f),5.8f,2.5f,270);
            Cube("Scientists upper east gallery",new Vector3(9.3f,4.45f,1.6f),new Vector3(3.4f,.3f,14.2f),C2Wood,true);
            Cube("Scientists upper rear gallery",new Vector3(0,4.45f,7.35f),new Vector3(22,.3f,3.3f),C2Wood,true);
            ScientistsRail(new Vector3(7.6f,4.6f,-5.5f),new Vector3(7.6f,4.6f,1.65f));ScientistsRail(new Vector3(7.6f,4.6f,4.55f),new Vector3(7.6f,4.6f,5.7f));ScientistsRail(new Vector3(-10.8f,4.6f,5.7f),new Vector3(7.6f,4.6f,5.7f));
            PaintedPanel("Scientists original framed mirror",new Vector3(-10.75f,2.8f,-1),Quaternion.Euler(0,90,0),new Vector2(4.2f,2.7f),PixelArt.ScientistsTile(3),root);
            ScientistsChandelier(new Vector3(-4.4f,5.2f,-.5f));ScientistsChandelier(new Vector3(5.4f,7.2f,6.5f));
            foreach(int side in new[]{-1,1}){Cube("Scientists walnut visiting bench",new Vector3(side*7,.45f,-6.4f),new Vector3(3,.2f,.85f),C2Wood,true);foreach(int leg in new[]{-1,1})Cube("Scientists carved bench leg",new Vector3(side*7+leg*1.1f,.2f,-6.4f),new Vector3(.16f,.4f,.7f),C2Wood,false);}
            C2Npc("map.scientists.host","LV_SCIENTISTS","Лідія · доглядачка",new Vector3(-6,0,-3.8f),1,"Ця зала та її оповідь вигадані для гри. Роздивіться різьблене дерево й підніміться обома маршами до галереї.");
            C2Inspect("map.scientists.panels","LV_SCIENTISTS","Різьблене дерево","Авторські дерев’яні панелі та орнамент. Це ігрова інтерпретація матеріалів історичного інтер’єру.",new Vector3(-8.4f,0,2.2f),2.4f);
            C2Inspect("map.scientists.mirror","LV_SCIENTISTS","Дзеркальна рама","Рама й абстрактне відбиття створені для гри. Майбутня оптична загадка поки не активована.",new Vector3(-8.4f,0,-1),2.4f);
            C2Inspect("map.scientists.landing","LV_SCIENTISTS","Проміжний майданчик","Звідси видно другий марш. Планування цієї кімнати — вигадане, а не обмір справжньої будівлі.",new Vector3(0,2.1f,3.1f),1.9f);
            C2Inspect("map.scientists.upper-rail","LV_SCIENTISTS","Верхня дерев’яна галерея","Авторська різьблена огорожа й огляд з висоти. Обидва марші залишаються прохідними.",new Vector3(9.2f,4.6f,4.6f),2.2f);
        }
    }
}
