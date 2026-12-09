using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace LvivMysteries
{
    public partial class GameUI
    {
        GameObject selectionPanel;TextMeshProUGUI selectedTitle;Button selectedUse,selectedApproach,selectedFacade;WorldAction displayedAction;FacadeInspectionTarget displayedFacade;
        Button[] facadeAnchors;GameObject portalDescription;
        void CreateSelectionHud()
        {
            selectionPanel=Panel("Selected world object",safe,new Vector2(.58f,.30f),new Vector2(.99f,.53f),dark);
            selectedTitle=Label(selectionPanel,"",23,Color.white,TextAnchor.MiddleCenter,new Vector2(.03f,.48f),new Vector2(.97f,.96f));
            selectedUse=Button(Application.isMobilePlatform?"ДІЯ":"ДІЯ · F",selectionPanel.transform,new Vector2(.03f,.07f),new Vector2(.32f,.43f),accent,()=>game.Selection?.InteractSelected(),22);
            selectedApproach=Button("ПІДІЙТИ",selectionPanel.transform,new Vector2(.355f,.07f),new Vector2(.645f,.43f),gold,()=>game.Selection?.Approach(),22);
            selectedFacade=Button("ФАСАД",selectionPanel.transform,new Vector2(.68f,.07f),new Vector2(.97f,.43f),accent,()=>game.Selection?.InspectFacade(),22);selectionPanel.SetActive(false);
        }
        void UpdateSelectionHud()
        {
            if(!selectionPanel)return;var selected=game.Selection;bool visible=selected&&selected.HasSelection&&game.CameraController.PublicControlsEnabled&&!ModalOpen&&!game.overview;
            if(selectionPanel.activeSelf!=visible)selectionPanel.SetActive(visible);if(!visible)return;
            if(displayedAction!=selected.Action||displayedFacade!=selected.Facade){displayedAction=selected.Action;displayedFacade=selected.Facade;selectedTitle.text=displayedAction?displayedAction.prompt:displayedFacade.title;}
            selectedUse.interactable=selected.Action&&selected.InReach;selectedFacade.interactable=selected.Facade;
        }
        public void ShowFacadeOverview(FacadeInspectionTarget target,int index)
        {
            ShowOverview(target.title);facadeAnchors=new Button[target.anchors.Length];
            for(int i=0;i<target.anchors.Length;i++){int selected=i;float x=.19f+i*.155f;facadeAnchors[i]=Button(target.anchors[i].title,modal,new Vector2(x,.19f),new Vector2(x+.145f,.29f),i==index?accent:dark,()=>game.SelectFacadeAnchor(selected),21);}
            Button("НАБЛИЗИТИ",modal,new Vector2(.81f,.045f),new Vector2(.985f,.155f),dark,()=>game.ZoomFacade(.82f),21);
            Button("ВІДДАЛИТИ",modal,new Vector2(.015f,.045f),new Vector2(.19f,.155f),dark,()=>game.ZoomFacade(1.22f),21);
            if(!string.IsNullOrEmpty(target.architecturalHotspot))
            {
                var description=Panel("Non-quest portal architecture",modal,new Vector2(.02f,.31f),new Vector2(.34f,.56f),paper);Label(description,target.architecturalHotspot,22,ink,TextAnchor.MiddleLeft);portalDescription=description;description.SetActive(false);
                Button("ПРО ПОРТАЛ",modal,new Vector2(.015f,.57f),new Vector2(.23f,.67f),dark,()=>portalDescription.SetActive(!portalDescription.activeSelf),21);
            }
        }
        public void RefreshFacadeAnchor(int index)
        {if(facadeAnchors==null)return;for(int i=0;i<facadeAnchors.Length;i++)if(facadeAnchors[i])facadeAnchors[i].targetGraphic.color=i==index?accent:dark;}
    }
}
