using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        string ArsenalBoimSummary(string id,bool done)=>id=="ARSENAL_WALLS"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Андрій пропонує навчальний макет із п’яти фрагментів. Збери п’ять різних карток, зістав місця й повороти.":id=="BOIM_SYMBOLS"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Оглянь три архітектурні деталі каплиці з рівня вулиці й зістав їх із малюнками. Історичний контекст — на окремій картці.":null;
        public void ShowArsenalBoimTarget(ChapterTwoMissionTarget target)
        {
            var q=CityQuest;
            if(target.menu.StartsWith("arsenal.",StringComparison.Ordinal))
            {
                if(game.sceneKind!=SceneKind.ArsenalExhibit)return;if(GameState.Current.Discover("LV_ARSENAL"))game.SavePosition();q.SuggestTracking("ARSENAL_WALLS");
                if(target.menu=="arsenal.guide"){q.TalkArsenalGuide();ShowArsenalGuide();}else if(target.menu=="arsenal.board"){q.InspectArsenalModel();ShowArsenalBoard();}else if(target.card>=0&&target.card<5){q.InspectArsenalPiece(target.card);ShowArsenalPiece(target.card);}return;
            }
            if(game.sceneKind!=SceneKind.OldTown)return;if(GameState.Current.Discover("LV_BOIM"))game.SavePosition();q.SuggestTracking("BOIM_SYMBOLS");
            if(target.menu=="boim.context"){q.ReadBoimContext();ShowBoimContext(target.GetComponent<MapInspection>());}else if(target.card>=0&&target.card<3){q.InspectBoimFeature(target.card);ShowBoimFeature(target.card,target.GetComponent<MapInspection>());}
        }
        void ShowArsenalGuide()
        {
            var p=Modal("АНДРІЙ · ПЛАН УКРІПЛЕНЬ");MissionImage(p,ArsenalBoimArt.Sprite(8),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,"«На столі п’ять фрагментів. Їхні картки підкажуть місця й напрями. Обирай фрагмент, тоді клітинку, або перетягни його на схемі. Кнопки зі стрілками теж допоможуть».\n\n"+ArsenalBoimEvidence.Data.arsenalHistory,new Vector2(.52f,.25f),new Vector2(.93f,.80f),24);Button("КАРТКИ ФРАГМЕНТІВ",p,new Vector2(.07f,.05f),new Vector2(.56f,.18f),dark,ShowArsenalCards,22);Button("ДО МАКЕТА",p,new Vector2(.60f,.05f),new Vector2(.93f,.18f),accent,()=>ShowArsenalBoard(),23);
        }
        void ShowArsenalCards()
        {
            var q=CityQuest;var p=Modal("П’ЯТЬ ФРАГМЕНТІВ · КАРТКИ");Label(p.gameObject,"Картки перечитують зібране. Новий фрагмент знайди біля окремого стенда або рельєфу.",23,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.82f));
            for(int i=0;i<5;i++){int index=i;var d=ArsenalBoimEvidence.Data.pieces[i];float x=.055f+i*.18f;bool seen=q.ArsenalPieceSeen(i);var b=Button(seen?(i+1)+" · "+d.name:"ЗНАЙДИ КАРТКУ",p,new Vector2(x,.27f),new Vector2(x+.17f,.65f),dark,()=>ShowArsenalPiece(index),18);b.interactable=seen;if(seen)MissionImage(b.transform,ArsenalBoimArt.Sprite(d.art),new Vector2(.03f,.27f),new Vector2(.97f,.97f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.26f);label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=18;}
            Button("ДО МАКЕТА",p,new Vector2(.07f,.05f),new Vector2(.56f,.18f),accent,()=>ShowArsenalBoard(),23);Button("СПРАВИ",p,new Vector2(.60f,.05f),new Vector2(.93f,.18f),dark,ShowChapterTwoCases,23);
        }
        void ShowArsenalPiece(int index)
        {
            if(!CityQuest.ArsenalPieceSeen(index)){ShowArsenalCards();return;}var d=ArsenalBoimEvidence.Data.pieces[index];var p=Modal((index+1)+" · "+d.name.ToUpperInvariant());MissionImage(p,ArsenalBoimArt.Sprite(d.art),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,d.clue+"\n\nКартка навчального макета; не археологічний план.",new Vector2(.52f,.26f),new Vector2(.93f,.79f));Button("УСІ КАРТКИ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowArsenalCards,23);Button("ДО МАКЕТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowArsenalBoard(null,index),23);
        }
        void ShowArsenalBoard(string message=null,int selected=0)
        {
            var q=CityQuest;selected=Mathf.Clamp(selected,0,4);bool ready=q.Ready("ARSENAL_FIT_WALLS"),done=q.Done("ARSENAL_WALLS");var p=Modal(done?"АРСЕНАЛ · МАКЕТ ЗБЕРЕЖЕНО":"АРСЕНАЛ · НАВЧАЛЬНИЙ МАКЕТ");
            string status=done?"П’ять фрагментів узгоджено. Схема збережена; картки можна перечитати.":ready?"Обери фрагмент, тоді клітинку або перетягни його.":"Спершу поговори з Андрієм, оглянь стіл і п’ять різних карток. Зібрано: "+q.DistinctTargets("ARSENAL_COLLECT_5_PIECES")+"/5.";var info=Label(p.gameObject,message??status,23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.785f),new Vector2(.94f,.85f));info.enableAutoSizing=true;info.fontSizeMin=19;info.fontSizeMax=23;
            int current=selected;var board=UI("Native wall-plan grid",p,new Vector2(.035f,.30f),new Vector2(.71f,.78f),Vector2.zero,Vector2.zero).gameObject.AddComponent<ArsenalBoardGraphic>();board.quest=q;board.selected=selected;board.editable=ready&&!done;board.place=(i,cell)=>{q.PlaceWallPiece(i,cell.x,cell.y);ShowArsenalBoard(null,i);};board.SetVerticesDirty();Canvas.ForceUpdateCanvases();
            void GridLabel(string text,float x,float z){var rt=UI("Visible grid coordinate "+text,board.transform,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);rt.sizeDelta=new Vector2(44,42);rt.anchoredPosition=board.CellPoint(x,z);var l=Label(rt.gameObject,text,16,ink,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one);l.raycastTarget=false;}
            for(int x=0;x<=12;x+=2)GridLabel(x.ToString(),x,-.78f);for(int z=0;z<=8;z+=2)GridLabel(z.ToString(),-.95f,z);
            for(int i=0;i<5;i++){var target=ArsenalBoimEvidence.Data.pieces[i];GridLabel((i+1).ToString(),target.x+.38f,target.z+.38f);}
            for(int i=0;i<5;i++)
            {
                int index=i;var d=ArsenalBoimEvidence.Data.pieces[i];float x=.045f+i*.134f;var b=Button((i+1)+" · "+d.name,p,new Vector2(x,.18f),new Vector2(x+.126f,.285f),i==selected?accent:dark,()=>ShowArsenalBoard(null,index),17);var label=b.GetComponentInChildren<Text>();label.enableAutoSizing=true;label.fontSizeMin=15;label.fontSizeMax=17;
            }
            var pose=q.WallPose(selected);string location=pose.placed?"X "+pose.x+" · Y "+pose.z:"ЩЕ НЕ ПОКЛАДЕНО";Label(p.gameObject,(selected+1)+" · "+ArsenalBoimEvidence.Data.pieces[selected].name+"\n"+location+" · "+pose.rotation+"°",21,ink,TextAnchor.MiddleCenter,new Vector2(.73f,.67f),new Vector2(.95f,.79f));Button("КАРТКА",p,new Vector2(.73f,.55f),new Vector2(.95f,.65f),dark,()=>ShowArsenalPiece(current),21).interactable=q.ArsenalPieceSeen(selected);
            void Nudge(int dx,int dz){q.NudgeWallPiece(current,dx,dz);ShowArsenalBoard(null,current);}void Turn(int direction){q.RotateWallPiece(current,direction);ShowArsenalBoard(null,current);}
            Button("↑",p,new Vector2(.805f,.42f),new Vector2(.885f,.53f),gold,()=>Nudge(0,1),28).interactable=ready&&!done;Button("←",p,new Vector2(.715f,.30f),new Vector2(.795f,.41f),gold,()=>Nudge(-1,0),28).interactable=ready&&!done;Button("↓",p,new Vector2(.805f,.30f),new Vector2(.885f,.41f),gold,()=>Nudge(0,-1),28).interactable=ready&&!done;Button("→",p,new Vector2(.895f,.30f),new Vector2(.975f,.41f),gold,()=>Nudge(1,0),28).interactable=ready&&!done;Button("−90°",p,new Vector2(.73f,.18f),new Vector2(.835f,.285f),dark,()=>Turn(-1),21).interactable=ready&&!done;Button("+90°",p,new Vector2(.85f,.18f),new Vector2(.955f,.285f),dark,()=>Turn(1),21).interactable=ready&&!done;
            Button("ПІДКАЗКА",p,new Vector2(.06f,.035f),new Vector2(.32f,.145f),dark,()=>ShowCityMissionHint("ARSENAL_WALLS",()=>ShowArsenalBoard(null,current)),22);Button(done?"СПРАВИ":"СКИНУТИ",p,new Vector2(.37f,.035f),new Vector2(.63f,.145f),gold,()=>{if(done)ShowChapterTwoCases();else{q.ResetWallPlan();ShowArsenalBoard("Фрагменти скинуто; розмова, огляд і п’ять карток збережені.",current);}},22).interactable=ready;Button(done?"УСІ КАРТКИ":"ПЕРЕВІРИТИ",p,new Vector2(.68f,.035f),new Vector2(.94f,.145f),accent,()=>{if(done){ShowArsenalCards();return;}var r=q.SubmitWallPlan();ShowArsenalBoard(r==ChapterTwoResult.Wrong?"Місця або повороти ще не збігаються. Перечитай картки; докази лишилися.":null,current);},21).interactable=ready;
        }
        void BoimViewButton(Transform p,MapInspection inspection,Vector2 min,Vector2 max)
        {
            bool near=inspection&&game.sceneKind==SceneKind.OldTown&&Vector3.Distance(game.player.transform.position,inspection.transform.position)<3.2f;
            Button("ОГЛЯНУТИ СПОРУДУ",p,min,max,dark,()=>{game.StartInspectionView(inspection);},21).interactable=near;
        }
        void ShowBoimContext(MapInspection inspection=null)
        {
            var p=Modal("БОЇМИ · ІСТОРІЯ ТА СПОСТЕРЕЖЕННЯ");ScientistsPotockiBody(p,ArsenalBoimEvidence.Data.boimHistory+"\n\nДжерело історичного контексту: офіційний туристичний сайт Львова. Малюнки, зіставлення й відзнака створені для гри.",new Vector2(.08f,.28f),new Vector2(.92f,.79f),26);BoimViewButton(p,inspection,new Vector2(.07f,.05f),new Vector2(.57f,.18f));Button("ЗІСТАВИТИ",p,new Vector2(.61f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBoimMatching(),23);
        }
        void ShowBoimFeature(int index,MapInspection inspection=null)
        {
            if(!CityQuest.BoimFeatureSeen(index)){ShowBoimMatching();return;}var d=ArsenalBoimEvidence.Data.features[index];var p=Modal(d.name.ToUpperInvariant()+" · МАЛЮНОК ДО СПРАВИ");MissionImage(p,ArsenalBoimArt.Sprite(d.art),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,d.note,new Vector2(.52f,.26f),new Vector2(.93f,.79f));BoimViewButton(p,inspection,new Vector2(.07f,.05f),new Vector2(.57f,.18f));Button("ЗІСТАВИТИ",p,new Vector2(.61f,.05f),new Vector2(.93f,.18f),accent,()=>ShowBoimMatching(),23);
        }
        void ShowBoimMatching(string message=null,int selected=0)
        {
            const string action="BOIM_MATCH_SYMBOLS";var q=CityQuest;bool done=q.Done("BOIM_SYMBOLS"),ready=q.Ready(action);selected=Mathf.Clamp(selected,0,2);var p=Modal(done?"БОЇМИ · СПОСТЕРЕЖЕННЯ ЗБЕРЕЖЕНО":"БОЇМИ · ЗІСТАВ АРХІТЕКТУРНІ ФОРМИ");
            if(done){MissionImage(p,ArsenalBoimArt.Sprite(7),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,ChapterTwoQuestCatalog.Rule("BOIM_SYMBOLS").completion,new Vector2(.52f,.26f),new Vector2(.93f,.79f));Button("ІСТОРИЧНИЙ КОНТЕКСТ",p,new Vector2(.07f,.05f),new Vector2(.59f,.18f),dark,()=>ShowBoimContext(),21);Button("СПРАВИ",p,new Vector2(.63f,.05f),new Vector2(.93f,.18f),accent,ShowChapterTwoCases,23);return;}
            string prompt=ready?"Обери рядок малюнка, потім назву деталі внизу. Зіставляй форму; колір не є підказкою.":"Спершу прочитай контекст біля порталу й оглянь три різні деталі з рівня вулиці. Оглянуто: "+q.DistinctTargets("BOIM_INSPECT_3_FEATURES")+"/3.";var info=Label(p.gameObject,message??prompt,23,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.82f));info.enableAutoSizing=true;info.fontSizeMin=20;info.fontSizeMax=23;var values=q.Puzzle(action,false)?.values;
            for(int i=0;i<3;i++)
            {
                int row=i;float y=.54f-i*.145f;var drawing=ArsenalBoimEvidence.Data.features.First(f=>f.id==ArsenalBoimEvidence.Data.notebookOrder[i]);bool seen=q.BoimFeatureSeen(Array.IndexOf(ArsenalBoimEvidence.Data.features,drawing));var b=Button((selected==i?"→ ":"")+"МАЛЮНОК "+(i+1),p,new Vector2(.07f,y),new Vector2(.43f,y+.13f),selected==i?accent:dark,()=>ShowBoimMatching(null,row),21);if(seen)MissionImage(b.transform,ArsenalBoimArt.Sprite(drawing.art),new Vector2(.02f,.04f),new Vector2(.33f,.96f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.35f,.02f);label.rectTransform.anchorMax=new Vector2(.98f,.98f);string chosen=values!=null&&values.Count>i?values[i]:"";Label(p.gameObject,ArsenalBoimEvidence.Data.features.FirstOrDefault(f=>f.id==chosen)?.name??"ОБЕРИ ДЕТАЛЬ",23,ink,TextAnchor.MiddleCenter,new Vector2(.47f,y),new Vector2(.93f,y+.13f));b.interactable=ready;
            }
            int current=selected;for(int i=0;i<3;i++){var f=ArsenalBoimEvidence.Data.features[i];float x=.07f+i*.30f;Button(f.name,p,new Vector2(x,.15f),new Vector2(x+.26f,.25f),gold,()=>{var old=q.Puzzle(action,false)?.values;bool same=old!=null&&old.Count>current&&old[current]==f.id;bool changed=q.SetSlot(action,current,f.id);ShowBoimMatching(changed||same?null:"Цю деталь уже обрано в іншому рядку. Зміни вибір або скинь зіставлення.",current);},19).interactable=ready;}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.025f),new Vector2(.32f,.13f),dark,()=>ShowCityMissionHint("BOIM_SYMBOLS",()=>ShowBoimMatching(null,current)),21);Button("СКИНУТИ",p,new Vector2(.37f,.025f),new Vector2(.63f,.13f),gold,()=>{q.Reset(action);ShowBoimMatching("Вибір скинуто; історичний контекст і всі оглянуті деталі збережені.",current);},21).interactable=ready;Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.025f),new Vector2(.93f,.13f),accent,()=>{var r=q.Submit(action);ShowBoimMatching(r==ChapterTwoResult.Wrong?"Силуети ще не узгодилися. Широка округла форма відрізняється від вертикальних опор і листя. Спробуй ще раз.":null,current);},21).interactable=ready;
        }
    }
}
