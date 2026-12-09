using System;
using System.Linq;
using UnityEngine;
namespace LvivMysteries
{
    public sealed class ChapterTwoRewardVisual:MonoBehaviour
    {
        [SerializeField] string reward;[SerializeField] GameObject display,cover;bool? previous;
        public void Initialize(string id,GameObject revealed,GameObject covered=null){reward=id;display=revealed;cover=covered;previous=null;bool has=GameState.Current?.chapterTwo?.rewards?.Contains(reward)==true;display.SetActive(has);if(cover!=null)cover.SetActive(!has);}
        void LateUpdate()=>Refresh();
        void Refresh(){if(display==null)return;bool has=GameState.Current?.chapterTwo?.rewards?.Contains(reward)==true;if(previous==has)return;previous=has;display.SetActive(has);if(cover!=null)cover.SetActive(!has);var occlusion=GetComponentInParent<OcclusionPart>();if(occlusion!=null)occlusion.RefreshContents();}
    }
}
