using UnityEngine;
namespace LvivMysteries
{
    public class SteamMotion:MonoBehaviour
    {
        Vector3 origin;void Start(){origin=transform.localPosition;}
        void Update(){float t=Mathf.Repeat(Time.time*.5f,1);transform.localPosition=origin+Vector3.up*t*.6f;transform.localScale=Vector3.one*(.13f+t*.2f);}
    }
}
