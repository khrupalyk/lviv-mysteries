using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        string CastleFolkSummary(string id,bool done)=>id=="CASTLE_PANORAMA"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Пройди стежкою, оглянь фрагмент муру, історичну картку й мальовану панораму. Сумісти три прорізи умовної рамки із силуетами міста. Замок лишається тільки на вигаданому ескізі.":id=="FOLK_LETTER"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Ганна підготувала п’ять клаптиків біля п’яти різних хат. Знайди їх, зістав умовні знаки з регіональними картками й віднови лист.":null;
        public void ShowCastleFolkTarget(ChapterTwoMissionTarget target)
        {
            var q=CityQuest;
            if(target.menu.StartsWith("castle.",StringComparison.Ordinal))
            {
                if(game.sceneKind!=SceneKind.HighCastleViewpoint||target.card<0||target.card>2)return;if(GameState.Current.Discover(HighCastleMap.Location))game.SavePosition();q.SuggestTracking("CASTLE_PANORAMA");q.InspectCastleEvidence(target.card);ShowCastleEvidence(target.card,target.GetComponent<MapInspection>());return;
            }
            if(game.sceneKind!=SceneKind.FolkMuseum)return;if(GameState.Current.Discover(FolkMuseumMap.Location))game.SavePosition();q.SuggestTracking("FOLK_LETTER");
            if(target.menu=="folk.keeper"){q.TalkFolkKeeper();ShowFolkKeeper();}else if(target.card>=0&&target.card<5){q.InspectFolkScrap(target.card);ShowFolkHouse(target.card,target.GetComponent<MapInspection>());}
        }
        void CastleFolkLook(Transform parent,MapInspection inspection,string title,Vector2 min,Vector2 max)
        {
            bool near=inspection&&Vector3.Distance(game.player.transform.position,inspection.transform.position)<inspection.GetComponent<WorldAction>().range+.5f;
            Button(title,parent,min,max,dark,()=>{game.StartInspectionView(inspection);},21).interactable=near;
        }
        void ShowCastleEvidence(int index,MapInspection inspection=null)
        {
            var p=Modal(index==2?"ПАНОРАМА · МАЛЬОВАНИЙ КРАЄВИД":"ВИСОКИЙ ЗАМОК · ІСТОРИЧНА ДОВІДКА");
            if(index==2)
            {
                var viewport=UI("Skyline evidence viewport",p,new Vector2(.07f,.39f),new Vector2(.93f,.79f),Vector2.zero,Vector2.zero);var image=UI("Existing original skyline evidence",viewport,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();image.texture=PixelArt.HillPanorama().texture;image.raycastTarget=false;image.gameObject.AddComponent<AspectRatioFitter>().aspectMode=AspectRatioFitter.AspectMode.FitInParent;image.GetComponent<AspectRatioFitter>().aspectRatio=2;
                ScientistsPotockiBody(p,"Це авторська композиція сучасних дахів, куполів і Ратуші. Ігрова рамка зіставляє малюнок; вона не вимірює реальний краєвид.",new Vector2(.07f,.23f),new Vector2(.93f,.36f),23);
            }
            else{MissionImage(p,CastleFolkArt.Sprite(5),new Vector2(.07f,.30f),new Vector2(.43f,.79f));ScientistsPotockiBody(p,CastleFolkEvidence.Data.castleHistory+"\n\nЛіворуч — вигаданий ескіз, а не історичний документ чи реконструкція. На сучасній горі немає цілого замку.",new Vector2(.48f,.30f),new Vector2(.93f,.79f),24);}
            if(index==2)CastleFolkLook(p,inspection,"ОГЛЯНУТИ ПАНОРАМУ",new Vector2(.07f,.05f),new Vector2(.57f,.18f));else Button("ДЖЕРЕЛА",p,new Vector2(.07f,.05f),new Vector2(.57f,.18f),dark,()=>ShowCastleSources(),22);
            Button("ЗІСТАВИТИ",p,new Vector2(.61f,.05f),new Vector2(.93f,.18f),accent,()=>ShowCastleAlignment(),23);
        }
        void ShowCastleSources()
        {
            var p=Modal("ВИСОКИЙ ЗАМОК · ДЖЕРЕЛА");ScientistsPotockiBody(p,CastleFolkEvidence.Data.castleHistory+"\n\nЦентр міської історії: lia.lvivcenter.org/en/objects/high-castle-ruins/\nОфіційний міський путівник: lviv.travel → Високий Замок.\n\nФотографії не включено. Мальований замок, рамка й листівка створені для гри.",new Vector2(.08f,.27f),new Vector2(.92f,.79f),25);Button("ДО РАМКИ",p,new Vector2(.12f,.05f),new Vector2(.88f,.18f),accent,()=>ShowCastleAlignment(),23);
        }
        void ShowCastleHints()
        {
            var q=CityQuest;string text=q.Hint("CASTLE_PANORAMA");var p=Modal("ПІДКАЗКА · "+q.Progress("CASTLE_PANORAMA").hints+" / 3");ScientistsPotockiBody(p,text,new Vector2(.08f,.28f),new Vector2(.92f,.79f),27);
            Button("ЩЕ ПІДКАЗКА",p,new Vector2(.07f,.05f),new Vector2(.39f,.18f),dark,ShowCastleHints,21);Button("ПОКАЗАТИ ОРІЄНТИРИ",p,new Vector2(.43f,.05f),new Vector2(.93f,.18f),accent,()=>ShowCastleAlignment(null,true),22);
        }
        void ShowCastleAlignment(string message=null,bool showGuides=false)
        {
            const string action="CASTLE_ALIGN_PANORAMA";var q=CityQuest;bool ready=q.Ready(action),done=q.Done("CASTLE_PANORAMA"),guides=showGuides||(q.Progress("CASTLE_PANORAMA",false)?.hints??0)>0;var p=Modal(done?"ПАНОРАМА · ЛИСТІВКУ ЗБЕРЕЖЕНО":"ЗАМОК І ПАНОРАМА · ОГЛЯДОВА РАМКА");
            string text=done?"Три прорізи узгоджено. Ескіз замку вигаданий; сучасний краєвид збережено в нотатнику.":ready?"Зсунь три прорізи до купола, Ратуші й правого шпиля. Стрілки або перетягування рухають усю рамку.":"Оглянь історичну картку, фрагмент муру й панораму на вершині. Докази: "+new[]{"CASTLE_READ_HISTORY","CASTLE_INSPECT_RUIN","CASTLE_OBSERVE_SKYLINE"}.Count(q.Recorded)+"/3.";
            var info=Label(p.gameObject,message??text,23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.76f),new Vector2(.94f,.84f));info.enableAutoSizing=true;info.fontSizeMin=20;info.fontSizeMax=23;
            MissionImage(p,CastleFolkArt.Sprite(5),new Vector2(.05f,.34f),new Vector2(.30f,.73f));Label(p.gameObject,"ВИГАДАНИЙ ЕСКІЗ\nНе історична реконструкція",18,ink,TextAnchor.MiddleCenter,new Vector2(.05f,.26f),new Vector2(.30f,.34f));
            var pane=UI("Current illustrated skyline alignment viewport",p,new Vector2(.34f,.35f),new Vector2(.95f,.73f),Vector2.zero,Vector2.zero);var image=UI("Current original skyline",pane,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();image.texture=PixelArt.HillPanorama().texture;image.raycastTarget=false;var fit=image.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=2;image.gameObject.AddComponent<RectMask2D>();
            var offsetLabel=Label(p.gameObject,q.CastleAlignment.ToString(),27,ink,TextAnchor.MiddleCenter,new Vector2(.60f,.20f),new Vector2(.70f,.30f));var overlay=UI("Native three-window panorama alignment",image.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero).gameObject.AddComponent<CastleAlignmentGraphic>();overlay.offset=q.CastleAlignment;overlay.editable=ready&&!done;overlay.guides=guides;overlay.changed=value=>{q.SetCastleAlignment(value);offsetLabel.text=q.CastleAlignment.ToString();info.text=text;};
            Button("ДОВІДКА",p,new Vector2(.05f,.17f),new Vector2(.30f,.25f),dark,()=>ShowCastleSources(),21);
            void Nudge(int direction){q.NudgeCastleAlignment(direction);ShowCastleAlignment(null,guides);}
            Button("← РАМКА",p,new Vector2(.34f,.20f),new Vector2(.58f,.30f),gold,()=>Nudge(-1),22).interactable=ready&&!done;Button("РАМКА →",p,new Vector2(.72f,.20f),new Vector2(.95f,.30f),gold,()=>Nudge(1),22).interactable=ready&&!done;
            Button("ПІДКАЗКА",p,new Vector2(.06f,.045f),new Vector2(.32f,.15f),dark,ShowCastleHints,22);Button(done?"СПРАВИ":"СКИНУТИ",p,new Vector2(.37f,.045f),new Vector2(.63f,.15f),gold,()=>{if(done)ShowChapterTwoCases();else{q.Reset(action);ShowCastleAlignment("Рамку скинуто; три спостереження залишилися.",guides);}},22).interactable=ready;
            Button(done?"ДЖЕРЕЛА":"ПЕРЕВІРИТИ",p,new Vector2(.68f,.045f),new Vector2(.94f,.15f),accent,()=>{if(done){ShowCastleSources();return;}var r=q.Submit(action);ShowCastleAlignment(r==ChapterTwoResult.Wrong?"Рамка ще не облягає всі три силуети. Зсунь її; докази збережені.":null,guides);},22).interactable=ready;
        }
        void FolkStamp(Transform parent,int index,Vector2 min,Vector2 max)
        {
            var plate=Panel("Invented game-stamp paper",parent,min,max,paper);var mark=UI("Invented game mark "+index,plate.transform,new Vector2(.08f,.08f),new Vector2(.92f,.92f),Vector2.zero,Vector2.zero).gameObject.AddComponent<FolkStampGraphic>();mark.index=index;mark.color=ink;mark.raycastTarget=false;
        }
        void ShowFolkKeeper()
        {
            var p=Modal("ГАННА · П’ЯТЬ КЛАПТИКІВ");ScientistsPotockiBody(p,"«Уляна залишила лист із п’яти клаптиків. Знайди різні хати й порівняй наші умовні знаки. Вони допоможуть з’єднати лист; це не справжні регіональні орнаменти».\n\n"+CastleFolkEvidence.Data.museumHistory,new Vector2(.08f,.28f),new Vector2(.92f,.79f),26);Button("КАРТКИ ХАТ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowFolkCards,23);Button("ВІДНОВИТИ ЛИСТ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowFolkMatching(),22);
        }
        void ShowFolkCards()
        {
            var q=CityQuest;var p=Modal("П’ЯТЬ ХАТ · ЗІБРАНІ КАРТКИ");Label(p.gameObject,"Новий клаптик отримай біля іншої хати. Картки перечитують уже зібране.",23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.73f),new Vector2(.94f,.82f));
            for(int i=0;i<5;i++){int index=i;var d=CastleFolkEvidence.Data.scraps[i];bool seen=q.FolkScrapSeen(i);float x=.05f+i*.18f;var b=Button(seen?d.region:"ЗНАЙДИ ХАТУ",p,new Vector2(x,.27f),new Vector2(x+.17f,.68f),dark,()=>ShowFolkHouse(index),18);b.interactable=seen;if(seen)MissionImage(b.transform,CastleFolkArt.Sprite(d.art),new Vector2(.02f,.25f),new Vector2(.98f,.98f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.24f);label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=18;}
            Button("ІСТОРИЧНІ ДЖЕРЕЛА",p,new Vector2(.07f,.05f),new Vector2(.55f,.18f),dark,ShowFolkSources,21);Button("ДО ЛИСТА",p,new Vector2(.59f,.05f),new Vector2(.93f,.18f),accent,()=>ShowFolkMatching(),23);
        }
        void ShowFolkHouse(int index,MapInspection inspection=null)
        {
            if(!CityQuest.FolkScrapSeen(index)){ShowFolkCards();return;}var d=CastleFolkEvidence.Data.scraps[index];var p=Modal(d.region.ToUpperInvariant()+" · КАРТКА ДО СПРАВИ");MissionImage(p,CastleFolkArt.Sprite(d.art),new Vector2(.07f,.29f),new Vector2(.45f,.79f));FolkStamp(p,d.stampIndex,new Vector2(.12f,.27f),new Vector2(.22f,.40f));
            ScientistsPotockiBody(p,d.note+"\n\nУмовний знак гри: "+d.stamp+".\nКлаптик листа: «"+d.fragment+"».",new Vector2(.50f,.29f),new Vector2(.93f,.79f),24);
            CastleFolkLook(p,inspection,"ОГЛЯНУТИ ХАТУ",new Vector2(.07f,.05f),new Vector2(.47f,.18f));Button("ДО ЛИСТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowFolkMatching(),23);
        }
        void ShowFolkSources()=>ShowFolkSourcesPage(0);
        void ShowFolkSourcesPage(int index)
        {
            var d=CastleFolkEvidence.Data.scraps[index];var p=Modal("ДЖЕРЕЛО · "+d.region.ToUpperInvariant());ScientistsPotockiBody(p,d.note+"\n\nОфіційний музейний опис:\n"+d.source.Replace(".org/",".org/\n")+"\n\nКартка поєднує довідку про регіон і матеріал справи. Умовні знаки не відтворюють музейні орнаменти.",new Vector2(.08f,.34f),new Vector2(.92f,.79f),25);
            Button("← ДЖЕРЕЛО",p,new Vector2(.07f,.21f),new Vector2(.39f,.31f),dark,()=>ShowFolkSourcesPage((index+4)%5),21);Label(p.gameObject,(index+1)+" / 5",24,ink,TextAnchor.MiddleCenter,new Vector2(.43f,.21f),new Vector2(.57f,.31f));Button("ДЖЕРЕЛО →",p,new Vector2(.61f,.21f),new Vector2(.93f,.31f),dark,()=>ShowFolkSourcesPage((index+1)%5),21);
            Button("КАРТКИ ХАТ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowFolkCards,23);Button("ДО ЛИСТА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowFolkMatching(),23);
        }
        void ShowFolkMatching(string message=null,int selected=0)
        {
            const string action="FOLK_MATCH_LETTER";var q=CityQuest;bool ready=q.Ready(action),done=q.Done("FOLK_LETTER");selected=Mathf.Clamp(selected,0,4);var p=Modal(done?"П’ЯТЬ СІЛ · ЛИСТ ВІДНОВЛЕНО":"П’ЯТЬ СІЛ — ОДИН ЛИСТ");
            if(done){MissionImage(p,CastleFolkArt.Sprite(0),new Vector2(.07f,.27f),new Vector2(.43f,.79f));ScientistsPotockiBody(p,CastleFolkEvidence.Data.letter+"\n\nП’ять регіональних карток і всі умовні знаки залишилися в нотатнику.",new Vector2(.48f,.27f),new Vector2(.93f,.79f),27);Button("КАРТКИ ХАТ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowFolkCards,23);Button("ДЖЕРЕЛА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,ShowFolkSources,23);return;}
            string text=ready?"Обери клаптик, потім регіон унизу. Його умовний знак порівняй із картками хат.":"Поговори з Ганною й оглянь п’ять різних хат. Клаптики: "+q.DistinctTargets("FOLK_COLLECT_5_SCRAPS")+"/5 · Розмова: "+(q.Recorded("FOLK_TALK_KEEPER")?"✓":"○");var info=Label(p.gameObject,message??text,23,ink,TextAnchor.MiddleCenter,new Vector2(.06f,.76f),new Vector2(.94f,.84f));info.enableAutoSizing=true;info.fontSizeMin=20;info.fontSizeMax=23;
            var current=CastleFolkEvidence.LetterAt(selected);int index=Array.IndexOf(CastleFolkEvidence.Data.scraps,current);bool seen=q.FolkScrapSeen(index);if(seen){MissionImage(p,CastleFolkArt.Sprite(current.art),new Vector2(.05f,.38f),new Vector2(.38f,.73f));FolkStamp(p,current.stampIndex,new Vector2(.08f,.36f),new Vector2(.18f,.49f));ScientistsPotockiBody(p,"«"+current.fragment+"»",new Vector2(.05f,.33f),new Vector2(.38f,.385f),23);}else Label(p.gameObject,"ЦЕЙ КЛАПТИК\nЩЕ НЕ ЗІБРАНО",24,ink,TextAnchor.MiddleCenter,new Vector2(.05f,.40f),new Vector2(.38f,.68f));Button("КАРТКИ ХАТ",p,new Vector2(.05f,.235f),new Vector2(.38f,.32f),dark,ShowFolkCards,20);
            var values=q.Puzzle(action,false)?.values;
            for(int i=0;i<5;i++){int row=i;float y=.65f-i*.095f;string chosen=values!=null&&values.Count>i?values[i]:"";string region=CastleFolkEvidence.Data.scraps.FirstOrDefault(s=>s.regionId==chosen)?.region??"обери регіон";Button((selected==i?"→ ":"")+"КЛАПТИК "+(i+1)+" · "+region,p,new Vector2(.42f,y),new Vector2(.95f,y+.085f),selected==i?accent:dark,()=>ShowFolkMatching(null,row),20).interactable=ready;}
            int selectedRow=selected;
            for(int i=0;i<5;i++){var d=CastleFolkEvidence.Data.scraps[i];float x=.05f+i*.18f;var b=Button(d.region,p,new Vector2(x,.14f),new Vector2(x+.17f,.23f),gold,()=>{bool same=q.Puzzle(action,false)?.values.ElementAtOrDefault(selectedRow)==d.regionId;bool changed=q.SetSlot(action,selectedRow,d.regionId);ShowFolkMatching(changed||same?null:"Цей регіон уже зайнятий або вибір не змінився. Зміни інший рядок чи скинь зіставлення.",selectedRow);},18);b.interactable=ready;var label=b.GetComponentInChildren<Text>();label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=18;}
            Button("ПІДКАЗКА",p,new Vector2(.06f,.02f),new Vector2(.32f,.125f),dark,()=>ShowCityMissionHint("FOLK_LETTER",()=>ShowFolkMatching(null,selectedRow)),21);Button("СКИНУТИ",p,new Vector2(.37f,.02f),new Vector2(.63f,.125f),gold,()=>{q.Reset(action);ShowFolkMatching("Вибір скинуто; п’ять клаптиків і розмову збережено.",selectedRow);},21).interactable=ready;Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.02f),new Vector2(.94f,.125f),accent,()=>{var r=q.Submit(action);ShowFolkMatching(r==ChapterTwoResult.Wrong?"Знаки ще не узгодилися з картками хат. Клаптики залишилися; спробуй інше зіставлення.":null,selectedRow);},21).interactable=ready;
        }
    }
}
