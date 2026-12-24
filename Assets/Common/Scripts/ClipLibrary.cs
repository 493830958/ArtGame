using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    [Serializable] public class Frame { public Sprite sprite; public int ticks = 3; public string label; }
    [Serializable] public class Clip { public string name; public Frame[] frames; }

    /// <summary>逐帧动画与特效图。由菜单“ArtGame”从 manifest.json 生成，时长单位是 1/60 秒。</summary>
    public class ClipLibrary : ScriptableObject
    {
        public Clip[] clips;
        public Sprite[] sprites;
        public Material actor, glow, painted;

        Dictionary<string, Clip> clipMap;
        Dictionary<string, Sprite> spriteMap;

        void OnEnable() { clipMap = null; spriteMap = null; }

        public Clip Clip(string n)
        {
            if (clipMap == null) { clipMap = new Dictionary<string, Clip>(); foreach (var c in clips) clipMap[c.name] = c; }
            return clipMap[n];
        }

        public Sprite Sprite(string n)
        {
            if (spriteMap == null) { spriteMap = new Dictionary<string, Sprite>(); foreach (var s in sprites) spriteMap[s.name] = s; }
            return spriteMap[n];
        }
    }

    /// <summary>按逻辑帧推进的逐帧动画。可以只播放片段中的一段。</summary>
    public class SpriteAnim
    {
        readonly SpriteRenderer r;
        Clip clip; int from, count; bool loop;
        public int Index { get; private set; }      // 在整个片段中的序号
        public int FrameTick { get; private set; }  // 当前这张已经显示了几帧
        public bool Done { get; private set; }
        public string Name => clip?.name;

        public SpriteAnim(SpriteRenderer r) { this.r = r; }

        public void Play(Clip c, bool loop = false, int from = 0, int count = -1, bool restart = true)
        {
            if (count < 0) count = c.frames.Length - from;
            if (!restart && clip == c && this.from == from && this.count == count) return;
            clip = c; this.loop = loop; this.from = from; this.count = count;
            Index = from; FrameTick = 0; Done = false; Show();
        }

        public void Hold(Clip c, int index)
        {
            clip = c; from = index; count = 1; loop = true; Done = false;
            if (Index != index) { Index = index; FrameTick = 0; }
            Show();
        }

        public void Tick()
        {
            if (clip == null || Done) return;
            if (++FrameTick < clip.frames[Index].ticks) return;
            if (Index + 1 < from + count) { Index++; FrameTick = 0; }
            else if (loop) { Index = from; FrameTick = 0; }
            else { Done = true; return; }
            Show();
        }

        void Show() { r.sprite = clip.frames[Index].sprite; }
    }
}
