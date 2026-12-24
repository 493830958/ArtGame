using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>点亮后才出现的灯光（窗户、光晕）。按离星星的距离依次亮起。</summary>
    public class LitWindow : MonoBehaviour
    {
        public static readonly List<LitWindow> All = new List<LitWindow>();
        public SpriteRenderer r; public float alpha = 1;
        void OnEnable() { All.Add(this); Set(0); }
        void OnDisable() { All.Remove(this); }
        public void Set(float k) { var c = r.color; c.a = alpha * k; r.color = c; }
    }
}
