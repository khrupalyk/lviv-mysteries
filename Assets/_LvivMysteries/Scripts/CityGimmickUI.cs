using UnityEngine;
using UnityEngine.UI;
using Text = TMPro.TextMeshProUGUI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        public void ShowOperaMiniatureOverview(Transform model)
        {
            if(modal==null||model==null)return;
            var visited=new bool[3];
            var panel=Panel("Miniature inspection controls",modal,new Vector2(.73f,.17f),new Vector2(.99f,.82f),new Color(.12f,.13f,.17f,.94f));
            var info=Label(panel,"Оберни макет і оглянь три деталі. На справжній мініатюрі є інформація шрифтом Брайля; ігровий макет її не відтворює.",19,Color.white,TextAnchor.MiddleCenter,new Vector2(.07f,.75f),new Vector2(.93f,.96f));
            Button("◀",panel.transform,new Vector2(.07f,.63f),new Vector2(.46f,.73f),gold,()=>model.Rotate(Vector3.up,-45,Space.World),22);
            Button("▶",panel.transform,new Vector2(.54f,.63f),new Vector2(.93f,.73f),gold,()=>model.Rotate(Vector3.up,45,Space.World),22);
            string[] names={"КУПОЛ","АРКИ","СКУЛЬПТУРИ"};
            string[] descriptions={"Купол підноситься над серединою даху.","Арки позначають ритм головного входу.","Скульптурні силуети завершують фасад."};
            for(int i=0;i<3;i++)
            {
                int index=i;float top=.59f-i*.145f;
                var button=Button(names[i],panel.transform,new Vector2(.07f,top-.12f),new Vector2(.93f,top),dark,null,20);
                button.onClick.AddListener(()=>
                {
                    visited[index]=true;
                    button.GetComponent<Image>().color=accent;
                    button.GetComponentInChildren<Text>().text="✓ "+names[index];
                    info.text=descriptions[index];
                    if(visited[0]&&visited[1]&&visited[2])
                    {
                        bool first=!GameState.Current.evidence.Contains("opera.miniature.card");
                        GameState.Current.Evidence("opera.miniature.card");game.SavePosition();
                        info.text=first?"Три деталі оглянуто. Картку «Опера на долоні» додано до нотатника.":"Три деталі оглянуто. Картка вже є в нотатнику.";
                    }
                });
            }
        }

        public void ShowCitySouvenirs()
        {
            var s=GameState.Current;var p=Modal("МІСЬКІ СУВЕНІРИ");
            Label(p.gameObject,"Машинка чекає біля цирку на Городоцькій, 83. Сувеніри не потрібні для головної історії.",23,ink,TextAnchor.MiddleCenter,new Vector2(.07f,.72f),new Vector2(.93f,.82f));
            bool ride=s.evidence.Contains("circus.ride.postcard"),model=s.evidence.Contains("opera.miniature.card");
            var car=Button((ride?"✓ ":"○ ")+"ЛИСТІВКА З МАШИНКОЮ",p,new Vector2(.07f,.52f),new Vector2(.93f,.66f),ride?accent:dark,()=>ShowNotice("ЛИСТІВКА З МАШИНКОЮ","Три кольорові позначки біля цирку. Ця поїздка й машинка створені для гри; листівка зберігає веселу мить."),22);car.interactable=ride;
            var opera=Button((model?"✓ ":"○ ")+"ОПЕРА НА ДОЛОНІ",p,new Vector2(.07f,.35f),new Vector2(.93f,.49f),model?accent:dark,()=>ShowNotice("ОПЕРА НА ДОЛОНІ","Купол, арки та скульптурні силуети оглянуто на ігровому макеті. Справжня мініатюра перед театром містить інформацію шрифтом Брайля."),22);opera.interactable=model;
            bool complete=new ChapterTwoQuestService(s).Done("CH2_MAIN_04");
            Button("ТРИ ГОЛОСИ МІСТА",p,new Vector2(.07f,.19f),new Vector2(.93f,.32f),complete?gold:dark,()=>ShowOperaRecap(0),22).interactable=complete;
            Button("ЦИРК НА МАПІ",p,new Vector2(.07f,.045f),new Vector2(.47f,.15f),gold,()=>{s.mapDestination="LV_CIRCUS";s.mapArea="AllLviv";GameState.Save();ShowDistrictMap();},21);
            Button("ДО НОТАТНИКА",p,new Vector2(.53f,.045f),new Vector2(.93f,.15f),accent,ShowJournal,21);
        }
    }
}
