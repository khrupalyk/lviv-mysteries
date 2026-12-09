#if UNITY_EDITOR
using UnityEngine;

namespace LvivMysteries.Trams.Prototype
{
    public sealed class TramAudio : MonoBehaviour
    {
        public AudioClip motorLoop;
        public AudioClip bell;
        [Range(0, 1)] public float motorVolume = 0.14f;
        [Range(0, 1)] public float bellVolume = 0.23f;
        private AudioSource _motor;
        private AudioSource _bell;
        private void Awake()
        {
            _motor = gameObject.AddComponent<AudioSource>();
            _motor.spatialBlend = 1f;
            _motor.loop = true; _motor.playOnAwake = false;
            _motor.minDistance = 3f; _motor.maxDistance = 28f;
            _motor.clip = motorLoop; _motor.volume = motorVolume;
            _bell = gameObject.AddComponent<AudioSource>();
            _bell.spatialBlend = 1f; _bell.playOnAwake = false;
            _bell.minDistance = 4f; _bell.maxDistance = 35f;
            _bell.clip = bell; _bell.volume = bellVolume;
        }
        public void Begin()
        {
            if (_motor != null && motorLoop != null && !_motor.isPlaying) _motor.Play();
        }
        public void Chime()
        {
            if (_bell != null && bell != null) _bell.PlayOneShot(bell);
        }
        public void SetStopped(bool stopped)
        {
            if (_motor != null) _motor.pitch = stopped ? 0.85f : 1f;
        }
    }
}

#endif
