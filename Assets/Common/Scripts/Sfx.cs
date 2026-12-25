using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>音效。名字对应 Common/Audio 里的 Sfx_xxx。同一帧里重复的同名音效只播一次。</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx I; public AudioClip[] clips; [Range(0, 1)] public float volume = .8f;
        AudioSource[] src; int next; readonly Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>(); readonly Dictionary<string, int> lastTick = new Dictionary<string, int>();
        void Awake() { I = this; foreach (var c in clips) map[c.name.Substring(4)] = c; src = new AudioSource[12]; for (int i = 0; i < src.Length; i++) { src[i] = gameObject.AddComponent<AudioSource>(); src[i].playOnAwake = false; } }
        void OnDestroy() { if (I == this) I = null; }
        public static bool Has(string n) => I && I.map.ContainsKey(n);
        public static void Play(string n, float vol = 1, float pitch = 1)
        {
            if (!I || !I.map.TryGetValue(n, out var c)) return;
            int t = Game.I ? Game.I.TickCount : 0; if (I.lastTick.TryGetValue(n, out int l) && l == t && t > 0) return; I.lastTick[n] = t;
            var s = I.src[I.next++ % I.src.Length]; s.clip = c; s.volume = vol * I.volume; s.pitch = pitch * Random.Range(.96f, 1.04f); s.Play();
        }
        /// <summary>离主角越远声音越小，太远就不播。</summary>
        public static void PlayAt(string n, Vector2 p, float vol = 1) { if (!Game.I) return; float d = Vector2.Distance(p, Game.I.player.pos); if (d < 16) Play(n, vol * Mathf.Clamp01(1.2f - d / 16)); }
    }
}
