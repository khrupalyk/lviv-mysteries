using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LvivMysteries
{
    public partial class GameUI
    {
        PointerEventData pointerProbe;readonly List<RaycastResult> pointerHits=new(64);
        public bool PointerOverUI(Vector2 position)
        {
            if(EventSystem.current==null)return false;
            pointerProbe??=new PointerEventData(EventSystem.current);pointerProbe.position=position;pointerHits.Clear();EventSystem.current.RaycastAll(pointerProbe,pointerHits);
            for(int i=0;i<pointerHits.Count;i++)if(pointerHits[i].module is GraphicRaycaster)return true;return false;
        }
        public void ResetMovementInput(){if(stick)stick.ResetInput();}
        public void BackFromExploration()
        {
            if(worldLoadingStage)return;
            ResetMovementInput();game.InputRouter?.CancelAll();
            if(game.overview)game.EndOverview();
            else if(modal)RestoreParentPanel();
            else if(game.ExplorationInputAllowed)ShowPause();
        }
        void ShowCameraSettings()
        {
            var p=Modal("КАМЕРА Й РУХ");var c=game.CameraController;var prefs=c.Preferences;
            string controls=Application.isMobilePlatform
                ?"Праворуч проведи вбік для обертання, вгору або вниз для нахилу. Масштаб — два пальці. Для дії торкнись кнопки «Оглянути»."
                :"Права кнопка миші — обертання й нахил · коліщатко — масштаб\nE — дія поруч · F — дія з вибраним об’єктом";
            Label(p.gameObject,controls,22,ink,TextAnchor.MiddleCenter,new Vector2(.08f,.67f),new Vector2(.92f,.82f));
            Button(prefs.tapToWalk?"РУХ ДОТИКОМ: ТАК":"РУХ ДОТИКОМ: НІ",p,new Vector2(.08f,.50f),new Vector2(.92f,.63f),dark,()=>{prefs.tapToWalk=!prefs.tapToWalk;CameraPreferences.Save(prefs);ShowCameraSettings();},22);
            Button(prefs.streetAssist?"ДОПОМОГА НА ВУЛИЦЯХ: ТАК":"ДОПОМОГА НА ВУЛИЦЯХ: НІ",p,new Vector2(.08f,.34f),new Vector2(.92f,.47f),dark,()=>{prefs.streetAssist=!prefs.streetAssist;CameraPreferences.Save(prefs);ShowCameraSettings();},22);
            Button(prefs.closeOutdoorPreset?"ПРОФІЛЬ: НАБЛИЖЕНИЙ":"ПРОФІЛЬ: КЛАСИЧНИЙ",p,new Vector2(.08f,.18f),new Vector2(.92f,.31f),dark,()=>{prefs.closeOutdoorPreset=!prefs.closeOutdoorPreset;CameraPreferences.Save(prefs);if(game.outdoor)c.SetExplorePose(c.Profile.yaw,prefs.closeOutdoorPreset?55:c.Profile.pitch,prefs.closeOutdoorPreset?8:c.Profile.size);ShowCameraSettings();},22);
            Button("ПОВЕРНУТИСЯ",p,new Vector2(.25f,.035f),new Vector2(.75f,.14f),accent,()=>BackOrOpen(nameof(ShowPause),ShowPause),22);
        }
    }
}
