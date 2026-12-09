using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    [Serializable] public class DianaTableEvidence {public string id,name,item;public int hour,minute,art;public string Time=>hour.ToString("00")+":"+minute.ToString("00");}
    [Serializable] public class TramRouteEvidence {public string id,name;public string[] symbols;}
    [Serializable] public class DianaTramEvidenceFile {public int schemaVersion,receiptHour,receiptMinute;public bool fictional;public string receiptItem;public DianaTableEvidence[] tables;public string[] ticketSymbols,symbolNames,symbolIds;public TramRouteEvidence[] routes;}
    public static class DianaTramEvidence
    {
        static DianaTramEvidenceFile data;public static DianaTramEvidenceFile Data=>data??=JsonUtility.FromJson<DianaTramEvidenceFile>(Resources.Load<TextAsset>("ChapterTwoMissions/diana-tram-evidence").text);
        public static string Symbol(string id){int i=Array.IndexOf(Data.symbolIds,id);return i<0?"?":Data.symbolNames[i];}
        public static string ReceiptTime=>Data.receiptHour.ToString("00")+":"+Data.receiptMinute.ToString("00");
        public static void Validate()
        {
            var d=Data;if(d.schemaVersion!=1||!d.fictional||d.tables?.Length!=3||d.routes?.Length!=3||d.ticketSymbols?.Length!=2||d.symbolIds?.Length!=5||d.symbolNames?.Length!=5)throw new Exception("Diana/tram evidence schema mismatch");
            if(d.tables.Select(t=>t.id).Distinct().Count()!=3||d.tables.Any(t=>t.hour<0||t.hour>23||t.minute<0||t.minute>59||t.art<0||t.art>2)||!ChapterTwoQuestCatalog.Action("DIANA_INSPECT_3_TABLES").targets.SequenceEqual(d.tables.Select(t=>t.id)))throw new Exception("Invalid authored distinct table evidence");
            var match=d.tables.Where(t=>t.hour==d.receiptHour&&t.minute==d.receiptMinute&&t.item==d.receiptItem).ToArray();if(match.Length!=1||!ChapterTwoQuestCatalog.Action("DIANA_COMPARE_RECEIPT").solution.SequenceEqual(new[]{match[0].id}))throw new Exception("Receipt answer must match one authored time and object");
            if(d.symbolIds.Distinct().Count()!=5||d.ticketSymbols.Any(s=>!d.symbolIds.Contains(s))||d.routes.Select(r=>r.id).Distinct().Count()!=3||d.routes.Any(r=>r.symbols?.Length!=3||r.symbols.Any(s=>!d.symbolIds.Contains(s))))throw new Exception("Invalid fictional tram diagram symbols");
            var route=d.routes.Where(r=>r.symbols.First()==d.ticketSymbols[0]&&r.symbols.Last()==d.ticketSymbols[1]).ToArray();var rule=ChapterTwoQuestCatalog.Action("TRAM_CHECK_ROUTE");if(route.Length!=1||!rule.options.SequenceEqual(d.routes.Select(r=>r.id))||!rule.solution.SequenceEqual(new[]{route[0].id}))throw new Exception("Tram answer must match authored ticket endpoints");
        }
    }
    public static partial class PixelArt
    {
        public static Texture2D DianaTramPaint(int i)=>SampleArchitecture("ChapterTwoMissions/diana-tram-atlas-v1",new Rect(i%3/3f+.003f,i<3?.503f:.003f,1/3f-.006f,.494f),160,160);
    }
    public static class DianaTramArt
    {
        static readonly Texture2D[] textures=new Texture2D[6];static readonly Sprite[] sprites=new Sprite[6];
        public static Texture2D Texture(int i)=>textures[i]?textures[i]:textures[i]=PixelArt.DianaTramPaint(i);
        public static Sprite Sprite(int i)=>sprites[i]?sprites[i]:sprites[i]=UnityEngine.Sprite.Create(Texture(i),new Rect(0,0,160,160),Vector2.one*.5f,100);
    }
    public static partial class WorldBuilder
    {
        static WorldAction DianaTarget(string id,string action,string menu,string title,Vector3 p,int card=-1)
        {
            var a=C2Inspect(id,"LV_DIANA_CAFE",title,"Зістав час і предмет із чека зі столиками. Фонтан і вода не потрібні для розв’язання.",p,2.4f);var target=a.gameObject.AddComponent<ChapterTwoMissionTarget>();target.menu=menu;target.card=card;var lm=a.gameObject.AddComponent<LMInteractable>();lm.actionId=action;lm.displayName=a.prompt;lm.interactRange=2.4f;return a;
        }
        static void DianaTableProps(Vector3 p,int i)
        {
            var t=DianaTramEvidence.Data.tables[i];C2Group("Diana fictional table evidence "+t.id,p,()=>{
                if(i<2){var color=Mat("Diana notebook red",PixelArt.Hex("8d3e3b"));Cube("original closed/open book cover",new Vector3(-.2f,1.23f,-.12f),new Vector3(i==0?.56f:.82f,.09f,.53f),i==0?color:C2Wood,false);if(i==0){Cube("closed notebook pages",new Vector3(-.2f,1.29f,-.12f),new Vector3(.50f,.07f,.48f),Mat("Diana ivory pages",PixelArt.Paper),false);Cube("closed notebook red upper cover",new Vector3(-.2f,1.34f,-.12f),new Vector3(.56f,.035f,.53f),color,false);Cube("notebook broad strap",new Vector3(-.2f,1.37f,-.12f),new Vector3(.10f,.025f,.55f),C2Dark,false);}else{foreach(int side in new[]{-1,1}){var page=Cube("open cream book page",new Vector3(-.2f+side*.20f,1.31f,-.12f),new Vector3(.40f,.055f,.48f),Mat("Diana open book ivory",PixelArt.Paper),false);page.transform.localRotation=Quaternion.Euler(0,0,side*9);}Cube("blue bookmark broad readable ribbon",new Vector3(-.02f,1.35f,-.18f),new Vector3(.10f,.025f,.65f),Mat("Diana blue bookmark",PixelArt.Hex("416c9b")),false);}}
                else{var umbrella=C2Group("fictional folded striped umbrella",new Vector3(-.50f,.28f,.45f),()=>{Carved("folded umbrella cream body",new Vector3(0,.58f,0),new Vector3(.31f,1.15f,.31f),Mat("Diana umbrella ivory",PixelArt.Paper),root);foreach(int side in new[]{-1,1})Limb("folded umbrella sage stripe",new Vector3(side*.1f,.12f,-.13f),new Vector3(side*.1f,1.04f,-.13f),.05f,Mat("Diana umbrella sage",PixelArt.Hex("70816a")),root);Limb("umbrella wooden stem",new Vector3(0,1,0),new Vector3(0,1.4f,0),.06f,C2Wood,root);Limb("umbrella curved handle",new Vector3(0,1.4f,0),new Vector3(.18f,1.48f,0),.08f,C2Wood,root);});umbrella.localRotation=Quaternion.Euler(0,0,-13);}
                // Native inspection repeats these exact authored clock values at full UI resolution.
                C2Group("fictional table clock "+t.Time,new Vector3(.05f,1.58f,.48f),()=>{Profile("clock brass rim",Vector3.zero,new[]{new Vector2(.25f,0),new Vector2(.25f,.05f),new Vector2(.22f,.08f)},C2Brass,root,12).transform.localRotation=Quaternion.Euler(-90,0,0);Cube("clock cream face",new Vector3(0,0,-.02f),new Vector3(.40f,.40f,.03f),Mat("Diana clock ivory",PixelArt.Paper),false);foreach(float angle in new[]{0f,90f,180f,270f}){float a=angle*Mathf.Deg2Rad;Cube("clock quarter mark",new Vector3(Mathf.Sin(a)*.17f,Mathf.Cos(a)*.17f,-.045f),new Vector3(.035f,.035f,.02f),C2Dark,false);}foreach(bool hour in new[]{true,false}){float angle=(hour?(t.hour%12+t.minute/60f)*30:t.minute*6)*Mathf.Deg2Rad;Limb(hour?"authored hour hand":"authored minute hand",new Vector3(0,0,-.065f),new Vector3(Mathf.Sin(angle)*(hour?.10f:.15f),Mathf.Cos(angle)*(hour?.10f:.15f),-.065f),hour?.028f:.018f,C2Dark,root);}});
            });
            DianaTarget("diana."+t.id,"DIANA_INSPECT_3_TABLES","diana.table","Столик "+(i+1)+" · "+t.name,p+Vector3.back*1.7f,i);
        }
        static void C2DianaMissions(Vector3 diana)
        {
            BindMarketMission("map.diana.barista","diana.barista");for(int i=0;i<3;i++)DianaTableProps(diana+new Vector3(8+i*4,0,-1),i);
            var ticket=diana+new Vector3(4.8f,0,-.3f);C2Group("fictional tram ticket cafe stand",ticket,()=>{Cube("ticket reading lectern",new Vector3(0,.64f,0),new Vector3(.85f,1.28f,.5f),C2Wood,false);PaintedPanel("original blank fictional ticket",new Vector3(0,1.30f,-.28f),Quaternion.Euler(0,180,0),new Vector2(.85f,.65f),DianaTramArt.Texture(4),root);});DianaTarget("TRAM_FIND_TICKET","TRAM_FIND_TICKET","diana.ticket","Старий квиток",ticket+Vector3.back*1.4f);
            var diagram=diana+new Vector3(18,0,1);C2Group("fictional historical tram diagram stand",diagram,()=>{Cube("diagram narrow walnut stand",new Vector3(0,.9f,0),new Vector3(.16f,1.8f,.16f),C2Wood,false);Cube("diagram framed ivory board",new Vector3(0,2.1f,0),new Vector3(2.3f,1.65f,.15f),C2Wood,false);Cube("diagram broad paper field",new Vector3(0,2.1f,-.1f),new Vector3(2.12f,1.47f,.03f),Mat("fictional tram diagram ivory",PixelArt.Paper),false);for(int i=0;i<3;i++){var m=Mat("fictional tram route line "+i,i==0?PixelArt.Hex("8a645d"):i==1?PixelArt.Hex("637c6a"):PixelArt.Hex("826b8a"));Cube("diagram static route line",new Vector3(0,2.55f-i*.45f,-.14f),new Vector3(1.6f,.06f,.025f),m,false);foreach(float x in new[]{-.8f,0,.8f})Carved("diagram large route node",new Vector3(x,2.55f-i*.45f,-.17f),new Vector3(.18f,.18f,.04f),m,root);}});DianaTarget("TRAM_CHECK_ROUTE","TRAM_CHECK_ROUTE","diana.diagram","Трамвайна схема до справи",diagram+Vector3.back*1.8f);
        }
    }
}
