using UnityEngine;
using LvivMysteries.Trams;
namespace LvivMysteries
{
    public enum TrafficPauseReason { None, Pause, Notebook, Map, Credits }
    public partial class GameUI
    {
        TrafficPauseReason trafficPause;
        public bool TrafficPaused=>trafficPause!=TrafficPauseReason.None;
        void ShowTramAudioSettings()
        {
            var p=Modal("ЗВУК ТРАМВАЇВ");trafficPause=TrafficPauseReason.Pause;float value=PlayerPrefs.GetFloat(TramSystem.VolumeKey,.7f);
            Label(p.gameObject,"Гучність дзвінка та руху\n"+Mathf.RoundToInt(value*100)+"%",32,ink,TextAnchor.MiddleCenter,new Vector2(.12f,.52f),new Vector2(.88f,.78f));
            void Set(float next){next=Mathf.Clamp01(next);if(game.Trams)game.Trams.SetVolume(next);else{PlayerPrefs.SetFloat(TramSystem.VolumeKey,next);PlayerPrefs.Save();}ShowTramAudioSettings();}
            Button("−",p,new Vector2(.14f,.29f),new Vector2(.43f,.48f),dark,()=>Set(value-.1f),38);Button("+",p,new Vector2(.57f,.29f),new Vector2(.86f,.48f),accent,()=>Set(value+.1f),38);
            Button("ВИМКНУТИ",p,new Vector2(.14f,.08f),new Vector2(.47f,.23f),dark,()=>Set(0),23);Button("ПОВЕРНУТИСЯ",p,new Vector2(.53f,.08f),new Vector2(.86f,.23f),accent,()=>BackOrOpen(nameof(ShowPause),ShowPause),23);
        }
    }
}
