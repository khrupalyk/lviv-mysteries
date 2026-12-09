#if UNITY_EDITOR
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    public sealed class TramDoors : MonoBehaviour
    {
        public Transform leftPanel;
        public Transform rightPanel;
        public float slideDistance = 0.35f;
        public float animationSpeed = 3f;
        private bool _open;
        private float _blend;
        private Vector3 _leftClosed, _rightClosed;
        private void Awake()
        {
            if (leftPanel != null) _leftClosed = leftPanel.localPosition;
            if (rightPanel != null) _rightClosed = rightPanel.localPosition;
        }
        public void SetOpen(bool open) => _open = open;
        private void Update()
        {
            _blend = Mathf.MoveTowards(_blend, _open ? 1f : 0f,
                animationSpeed * Time.deltaTime);
            if (leftPanel != null)
                leftPanel.localPosition = _leftClosed + Vector3.forward * (-slideDistance * _blend);
            if (rightPanel != null)
                rightPanel.localPosition = _rightClosed + Vector3.forward * (slideDistance * _blend);
        }
    }
}

#endif
