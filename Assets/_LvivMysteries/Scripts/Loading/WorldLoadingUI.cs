using System;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public partial class GameUI
    {
        TMPro.TextMeshProUGUI worldLoadingStage,worldLoadingCaption;
        public void ShowWorldLoading(string stage)
        {
            ClearModal();modal=UI("Native world loading",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            modal.gameObject.AddComponent<Image>().color=dark;
            var content=UI("Loading safe area",modal,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            ApplySafeArea(content);
            Label(content.gameObject,"ЛЬВІВСЬКІ ТАЄМНИЦІ",42,paper,TextAnchor.MiddleCenter,new Vector2(.1f,.53f),new Vector2(.9f,.68f));
            worldLoadingStage=Label(content.gameObject,stage,28,paper,TextAnchor.MiddleCenter,new Vector2(.1f,.35f),new Vector2(.9f,.49f));
            worldLoadingCaption=Label(content.gameObject,"Завантаження…",22,gold,TextAnchor.MiddleCenter,new Vector2(.1f,.23f),new Vector2(.9f,.32f));
        }
        public void SetWorldLoadingStage(string stage){if(worldLoadingStage)worldLoadingStage.text=stage;}
        public void CloseWorldLoading(){worldLoadingStage=null;worldLoadingCaption=null;ClearModal();}
        public void ShowWorldLoadFailure(Action returnToMenu)
        {
            SetWorldLoadingStage("Не вдалося підготувати локацію.");
            worldLoadingCaption.text="Твій прогрес збережено.";
            Button exit=null;
            exit=Button("ДО МЕНЮ",worldLoadingStage.transform.parent,new Vector2(.35f,.1f),new Vector2(.65f,.22f),gold,()=>{
                exit.interactable=false;
                returnToMenu();
            },25);
        }
    }
}
