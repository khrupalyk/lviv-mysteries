using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        string ScientistsPotockiSummary(string id,bool done)=>id=="SCIENTISTS_WITNESS"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Три учасники демонстрації чекають на різних рівнях сходової зали. Збери свідчення, оглянь раму й поверни оглядову схему.":id=="POTOCKI_PROVENANCE"?done?ChapterTwoQuestCatalog.Rule(id).completion:"Порівняй картину й три каталоги до справи. Номер і форма мазків допоможуть обрати художницю.":null;
        public void ShowScientistsPotockiTarget(ChapterTwoMissionTarget target)
        {
            var q=CityQuest;
            if(target.menu.StartsWith("scientists.",StringComparison.Ordinal))
            {
                if(game.sceneKind!=SceneKind.ScientistsHall)return;if(GameState.Current.Discover("LV_SCIENTISTS"))game.SavePosition();q.SuggestTracking("SCIENTISTS_WITNESS");
                if(target.menu=="scientists.witness"&&target.card>=0&&target.card<3){q.InspectScientistsWitness(target.card);ShowScientistsWitness(target.card);}else if(target.menu=="scientists.mirror"){q.InspectScientistsMirror();ShowScientistsPerspective();}return;
            }
            if(game.sceneKind!=SceneKind.PotockiGallery)return;if(GameState.Current.Discover("LV_POTOCKI"))game.SavePosition();q.SuggestTracking("POTOCKI_PROVENANCE");
            if(target.menu=="potocki.curator"){q.TalkPotockiCurator();ShowPotockiCurator();}
            else if(target.menu=="potocki.painting"){q.InspectPotockiPainting();ShowPotockiPainting();}
            else if(target.menu=="potocki.catalog"&&target.card>=0&&target.card<3){q.InspectPotockiCatalog(target.card);ShowPotockiCatalog(target.card);}
        }
        Text ScientistsPotockiBody(Transform parent,string text,Vector2 min,Vector2 max,int size=25)
        {
            var body=Label(parent.gameObject,text,size,ink,TextAnchor.MiddleLeft,min,max);body.enableAutoSizing=true;body.fontSizeMin=size-3;body.fontSizeMax=size;return body;
        }
        void ShowScientistsWitnesses()
        {
            var q=CityQuest;var p=Modal("ТРИ СВІДЧЕННЯ · ОГЛЯДОВА СХЕМА");
            Label(p.gameObject,"Картки лише перечитують зібране. Нове свідчення отримай у розмові в залі.",24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.81f));
            for(int i=0;i<3;i++)
            {
                int index=i;var w=ScientistsPotockiEvidence.Data.witnesses[i];float x=.07f+i*.30f;bool seen=q.ScientistWitnessSeen(i);
                var b=Button(seen?w.name:"ЩЕ НЕ ЗНАЙДЕНО",p,new Vector2(x,.26f),new Vector2(x+.26f,.65f),dark,()=>ShowScientistsWitness(index),22);b.interactable=seen;
                if(seen)MissionImage(b.transform,ScientistsPotockiArt.Sprite(w.art),new Vector2(.04f,.25f),new Vector2(.96f,.96f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.24f);
            }
            Button("ОГЛЯДОВА СХЕМА",p,new Vector2(.07f,.05f),new Vector2(.60f,.18f),accent,()=>ShowScientistsPerspective(),23);Button("СПРАВИ",p,new Vector2(.64f,.05f),new Vector2(.93f,.18f),dark,ShowChapterTwoCases,23);
        }
        void ShowScientistsWitness(int index)
        {
            var q=CityQuest;if(!q.ScientistWitnessSeen(index)){ShowScientistsWitnesses();return;}var w=ScientistsPotockiEvidence.Data.witnesses[index];var p=Modal(w.name.ToUpperInvariant()+" · СВІДЧЕННЯ");
            MissionImage(p,ScientistsPotockiArt.Sprite(w.art),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,w.role+"\n\n«"+w.text+"»",new Vector2(.52f,.26f),new Vector2(.93f,.79f));
            Button("УСІ СВІДЧЕННЯ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowScientistsWitnesses,23);Button("ОГЛЯДОВА СХЕМА",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowScientistsPerspective(),22);
        }
        void ShowScientistsPerspective(string message=null,float? animateFrom=null)
        {
            const string action="SCIENTISTS_ALIGN_PERSPECTIVE";var q=CityQuest;bool ready=q.Ready(action),done=q.Done("SCIENTISTS_WITNESS");var p=Modal(done?"СХОДИ · СПОСТЕРЕЖЕННЯ ЗБЕРЕЖЕНО":"СХОДИ · ОГЛЯДОВА СХЕМА");
            int angle=int.TryParse(q.Puzzle(action,false)?.values.FirstOrDefault(),out int value)?value:0;
            string body=done?ChapterTwoQuestCatalog.Rule("SCIENTISTS_WITNESS").completion:ready?"Умовний ракурс паперових знаків. Поверни схему, щоб три свідчення погодилися.":"Спершу поговори з трьома учасниками на різних рівнях і оглянь раму. Свідчення: "+q.DistinctTargets("SCIENTISTS_TALK_3")+"/3 · Рама: "+(q.Recorded("SCIENTISTS_INSPECT_MIRROR")?"✓":"○");
            var info=Label(p.gameObject,message??body,24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.82f));info.enableAutoSizing=true;info.fontSizeMin=21;info.fontSizeMax=24;
            var view=UI("Fictional virtual-camera marker overlay",p,new Vector2(.07f,.33f),new Vector2(.93f,.68f),Vector2.zero,Vector2.zero).gameObject.AddComponent<ScientistsPerspectiveGraphic>();view.Configure(animateFrom??angle,angle);view.markerLabels=new RectTransform[3];
            for(int i=0;i<3;i++)
            {
                var marker=ScientistsPotockiEvidence.Data.markers[i];var label=UI("Native marker label "+marker.id,view.transform,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);label.sizeDelta=new Vector2(150,36);Label(label.gameObject,marker.name,22,Color.white,TextAnchor.MiddleCenter);view.markerLabels[i]=label;
            }
            view.UpdateLabels();
            void Rotate(int direction){if(q.RotatePuzzle(action,0,direction))ShowScientistsPerspective(null,angle);}
            Button("РАКУРС ←",p,new Vector2(.07f,.19f),new Vector2(.29f,.30f),gold,()=>Rotate(-1),22).interactable=ready&&!done;Label(p.gameObject,angle+"°",28,ink,TextAnchor.MiddleCenter,new Vector2(.30f,.19f),new Vector2(.46f,.30f));Button("РАКУРС →",p,new Vector2(.47f,.19f),new Vector2(.69f,.30f),gold,()=>Rotate(1),22).interactable=ready&&!done;
            Button("СВІДЧЕННЯ",p,new Vector2(.73f,.19f),new Vector2(.93f,.30f),dark,ShowScientistsWitnesses,21);
            if(done){Button("СПРАВИ",p,new Vector2(.12f,.045f),new Vector2(.88f,.16f),accent,ShowChapterTwoCases,23);return;}
            Button("ПІДКАЗКА",p,new Vector2(.07f,.045f),new Vector2(.32f,.16f),dark,()=>ShowCityMissionHint("SCIENTISTS_WITNESS",()=>ShowScientistsPerspective()),22);Button("СКИНУТИ",p,new Vector2(.37f,.045f),new Vector2(.63f,.16f),gold,()=>{q.Reset(action);ShowScientistsPerspective("Ракурс скинуто; усі зібрані свідчення й огляд рами збережено.",angle);},22).interactable=ready;Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.045f),new Vector2(.93f,.16f),accent,()=>{var result=q.Submit(action);ShowScientistsPerspective(result==ChapterTwoResult.Wrong?"Спостереження ще не погодилися. Зірка праворуч, а ключ має опинитися між книгою та зіркою. Докази збережено.":null);},22).interactable=ready;
        }
        void ShowPotockiCurator()
        {
            var p=Modal("КАТЕРИНА · СПРАВА КАРТИНИ");var art=UI("Existing original game painting",p,new Vector2(.07f,.25f),new Vector2(.47f,.79f),Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();art.texture=PixelArt.PalacePainting(0);art.raycastTarget=false;
            ScientistsPotockiBody(p,"«Порівняй картину «Дахи в сутінках» із трьома каталогами до справи. Самого сюжету замало: зверни увагу на номер і зразок мазків».\n\nМатеріали справи не є каталогом справжньої музейної збірки.",new Vector2(.52f,.26f),new Vector2(.93f,.79f));Button("КАТАЛОЖНІ КАРТКИ",p,new Vector2(.07f,.05f),new Vector2(.57f,.18f),dark,ShowPotockiCatalogs,22);Button("ЗІСТАВИТИ",p,new Vector2(.61f,.05f),new Vector2(.93f,.18f),accent,()=>ShowPotockiProvenance(),23);
        }
        void ShowPotockiPainting()
        {
            if(!CityQuest.Recorded("POTOCKI_INSPECT_PAINTING")){ShowPotockiProvenance();return;}var p=Modal("ДАХИ В СУТІНКАХ · КАРТИНА ДО СПРАВИ");var image=UI("Existing original painting evidence",p,new Vector2(.07f,.25f),new Vector2(.47f,.79f),Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();image.texture=PixelArt.PalacePainting(0);image.raycastTarget=false;
            ScientistsPotockiBody(p,"Умовний інвентар: "+ScientistsPotockiEvidence.Data.paintingNumber+".\nСюжет: дахи.\nНавчальний зразок: три короткі скісні риски охри.\n\nКартину, запис і зразок створено для гри; це не музейний паспорт.",new Vector2(.52f,.40f),new Vector2(.93f,.79f),24);var brush=UI("Native original brushwork study",p,new Vector2(.57f,.25f),new Vector2(.88f,.37f),Vector2.zero,Vector2.zero).gameObject.AddComponent<PotockiBrushStudyGraphic>();brush.raycastTarget=false;Button("КАТАЛОГИ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowPotockiCatalogs,23);Button("ЗІСТАВИТИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowPotockiProvenance(),23);
        }
        void ShowPotockiCatalogs()
        {
            var q=CityQuest;var p=Modal("ТРИ КАТАЛОГИ · ХУДОЖНИЦІ");Label(p.gameObject,"Нове свідчення отримай біля відповідного стенда. Картки перечитують уже зібране.",24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.82f));
            for(int i=0;i<3;i++)
            {
                int index=i;var c=ScientistsPotockiEvidence.Data.catalogs[i];bool seen=q.PotockiCatalogSeen(i);float x=.07f+i*.30f;var b=Button(seen?c.number+" · "+c.name:"ЗНАЙДИ СТЕНД",p,new Vector2(x,.26f),new Vector2(x+.26f,.65f),dark,()=>ShowPotockiCatalog(index),20);b.interactable=seen;if(seen)MissionImage(b.transform,ScientistsPotockiArt.Sprite(c.art),new Vector2(.04f,.25f),new Vector2(.96f,.96f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.24f);
            }
            Button("КАРТИНА",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowPotockiPainting,23).interactable=q.Recorded("POTOCKI_INSPECT_PAINTING");Button("ЗІСТАВИТИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowPotockiProvenance(),23);
        }
        void ShowPotockiCatalog(int index)
        {
            if(!CityQuest.PotockiCatalogSeen(index)){ShowPotockiCatalogs();return;}var c=ScientistsPotockiEvidence.Data.catalogs[index];var p=Modal(c.number+" · "+c.name.ToUpperInvariant());MissionImage(p,ScientistsPotockiArt.Sprite(c.art),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,c.text,new Vector2(.52f,.26f),new Vector2(.93f,.79f));Button("УСІ КАТАЛОГИ",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowPotockiCatalogs,23);Button("ЗІСТАВИТИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,()=>ShowPotockiProvenance(),23);
        }
        void ShowPotockiProvenance(string message=null)
        {
            const string action="POTOCKI_MATCH_ARTIST";var q=CityQuest;bool done=q.Done("POTOCKI_PROVENANCE"),ready=q.Ready(action);var p=Modal(done?"КАРТИНА · ЗАПИС ЗБЕРЕЖЕНО":"КАРТИНА БЕЗ ПІДПИСУ");
            if(done)
            {
                var c=ScientistsPotockiEvidence.Data.catalogs.First(c=>c.artist==ChapterTwoQuestCatalog.Action(action).solution[0]);MissionImage(p,ScientistsPotockiArt.Sprite(c.art),new Vector2(.07f,.25f),new Vector2(.47f,.79f));ScientistsPotockiBody(p,ChapterTwoQuestCatalog.Rule("POTOCKI_PROVENANCE").completion,new Vector2(.52f,.26f),new Vector2(.93f,.79f));Button("КАРТИНА",p,new Vector2(.07f,.05f),new Vector2(.47f,.18f),dark,ShowPotockiPainting,23);Button("КАТАЛОГИ",p,new Vector2(.53f,.05f),new Vector2(.93f,.18f),accent,ShowPotockiCatalogs,23);return;
            }
            string text=ready?"Зістав номер і форму мазків. На двох картках є дахи, але лише одна відповідає обом ознакам.":"Поговори з кураторкою, оглянь картину та три різні стенди. Каталоги: "+q.DistinctTargets("POTOCKI_INSPECT_CATALOGS")+"/3 · Картина: "+(q.Recorded("POTOCKI_INSPECT_PAINTING")?"✓":"○")+" · Розмова: "+(q.Recorded("POTOCKI_TALK_CURATOR")?"✓":"○");var info=Label(p.gameObject,message??text,24,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.70f),new Vector2(.93f,.82f));info.enableAutoSizing=true;info.fontSizeMin=21;info.fontSizeMax=24;string chosen=q.Puzzle(action,false)?.values.FirstOrDefault();
            for(int i=0;i<3;i++)
            {
                var c=ScientistsPotockiEvidence.Data.catalogs[i];float x=.07f+i*.30f;bool seen=q.PotockiCatalogSeen(i);var b=Button(seen?c.name:"ЩЕ НЕ ОГЛЯНУТО",p,new Vector2(x,.28f),new Vector2(x+.26f,.65f),chosen==c.artist?accent:dark,()=>{q.SetSlot(action,0,c.artist);ShowPotockiProvenance();},21);b.interactable=ready;if(seen)MissionImage(b.transform,ScientistsPotockiArt.Sprite(c.art),new Vector2(.04f,.25f),new Vector2(.96f,.96f));var label=b.GetComponentInChildren<Text>();label.rectTransform.anchorMin=new Vector2(.02f,.01f);label.rectTransform.anchorMax=new Vector2(.98f,.24f);
            }
            Button("КАРТИНА",p,new Vector2(.07f,.17f),new Vector2(.47f,.26f),dark,ShowPotockiPainting,21).interactable=q.Recorded("POTOCKI_INSPECT_PAINTING");Button("КАТАЛОГИ",p,new Vector2(.53f,.17f),new Vector2(.93f,.26f),dark,ShowPotockiCatalogs,21);
            Button("ПІДКАЗКА",p,new Vector2(.07f,.035f),new Vector2(.32f,.145f),dark,()=>ShowCityMissionHint("POTOCKI_PROVENANCE",()=>ShowPotockiProvenance()),22);Button("СКИНУТИ",p,new Vector2(.37f,.035f),new Vector2(.63f,.145f),gold,()=>{q.Reset(action);ShowPotockiProvenance("Вибір скинуто; картина, каталоги й розмова збережені.");},22).interactable=ready;Button("ПЕРЕВІРИТИ",p,new Vector2(.68f,.035f),new Vector2(.93f,.145f),accent,()=>{var r=q.Submit(action);ShowPotockiProvenance(r==ChapterTwoResult.Wrong?"Ця картка ще не узгоджує номер і форму мазків. Перечитай зібрані докази; вони збережені.":null);},22).interactable=ready;
        }
    }
}
