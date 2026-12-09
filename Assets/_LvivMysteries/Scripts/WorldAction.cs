using System;
using System.Collections.Generic;
using UnityEngine;
namespace LvivMysteries
{
    public class WorldAction : MonoBehaviour
    {
        public ActionKind kind;
        public string prompt;
        public string stableId, destinationScene, destinationSpawn;
        public float range = 4;
    }
}
