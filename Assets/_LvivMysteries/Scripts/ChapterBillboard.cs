using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace LvivMysteries
{
    public class ChapterBillboard:MonoBehaviour {void LateUpdate(){if(Camera.main!=null)transform.rotation=Camera.main.transform.rotation;}}
}
