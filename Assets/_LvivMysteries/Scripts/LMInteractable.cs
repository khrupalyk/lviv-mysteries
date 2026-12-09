using UnityEngine;

namespace LvivMysteries
{
    /// <summary>Clickable / proximity evidence prop; id is stable across saves.</summary>
    public class LMInteractable : MonoBehaviour
    {
        public string actionId;
        public string displayName = "Inspect";
        public float interactRange = 2.7f;
        public bool repeatable = true;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRange);
        }
    }
}
