using System.Linq;
using UnityEngine;

namespace LvivMysteries
{
    public partial class GameUI
    {
        void ShowCaseSteps(string id,int page=0)
        {
            var q=CityQuest;var steps=ChapterTwoCaseInformation.Steps(id,q);int pages=Mathf.Max(1,(steps.Length+3)/4);page=Mathf.Clamp(page,0,pages-1);int current=page;
            var panel=Modal("КРОКИ СПРАВИ");
            Label(panel.gameObject,ChapterTwoQuestCatalog.Definition(id).name,25,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.72f),new Vector2(.93f,.81f));
            int row=0;foreach(var step in steps.Skip(page*4).Take(4))
            {
                float top=.69f-row++*.105f;
                Label(panel.gameObject,step.label,23,ink,TextAnchor.MiddleLeft,new Vector2(.07f,top-.095f),new Vector2(.61f,top));
                Label(panel.gameObject,step.status,21,ink,TextAnchor.MiddleRight,new Vector2(.64f,top-.095f),new Vector2(.93f,top));
            }
            Button("‹ СТОРІНКА",panel,new Vector2(.07f,.17f),new Vector2(.34f,.27f),dark,()=>ShowCaseSteps(id,current-1),21).interactable=page>0;
            Label(panel.gameObject,(page+1)+" / "+pages,22,ink,TextAnchor.MiddleCenter,new Vector2(.37f,.17f),new Vector2(.63f,.27f));
            Button("ДАЛІ",panel,new Vector2(.66f,.17f),new Vector2(.93f,.27f),dark,()=>ShowCaseSteps(id,current+1),21).interactable=page+1<pages;
            Button("ДО СПРАВИ",panel,new Vector2(.07f,.045f),new Vector2(.93f,.145f),accent,()=>BackOrOpen(nameof(ShowCityCase),()=>ShowCityCase(id)),23);
        }
    }
}
