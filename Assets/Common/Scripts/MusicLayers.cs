using UnityEngine;

namespace ArtGame
{
    /// <summary>分层音乐：所有层同时循环，只调各层音量，所以随时叠加都合拍。</summary>
    public class MusicLayers : MonoBehaviour
    {
        public AudioClip[] layers; [Range(0, 1)] public float volume = .7f; public float fadeSeconds = 3f;
        AudioSource[] src; bool[] on; float pitch = 1, pitchTo = 1;
        void Awake()
        {
            src = new AudioSource[layers.Length]; on = new bool[layers.Length]; double t = AudioSettings.dspTime + .2;
            for (int i = 0; i < layers.Length; i++) { var s = src[i] = gameObject.AddComponent<AudioSource>(); s.clip = layers[i]; s.loop = true; s.volume = 0; s.PlayScheduled(t); }
        }
        public void Set(int i, bool v) { if (i < on.Length) on[i] = v; }
        public bool IsOn(int i) => i < on.Length && on[i];
        public void Only(params int[] keep) { for (int i = 0; i < on.Length; i++) on[i] = System.Array.IndexOf(keep, i) >= 0; }
        public void Pitch(float p) { pitchTo = p; }
        void Update()
        {
            pitch = Mathf.MoveTowards(pitch, pitchTo, Time.unscaledDeltaTime * .25f);
            for (int i = 0; i < src.Length; i++) { src[i].volume = Mathf.MoveTowards(src[i].volume, on[i] ? volume : 0, Time.unscaledDeltaTime * volume / fadeSeconds); src[i].pitch = pitch; }
        }
    }
}
