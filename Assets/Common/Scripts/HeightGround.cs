using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>起伏的地面：等间距的高度采样，两点之间线性插值。两端是竖直的崖壁。</summary>
    public class HeightGround : MonoBehaviour
    {
        public static readonly List<HeightGround> All = new List<HeightGround>();
        public float x0, step = .25f; public float[] h; [Tooltip("落在这块地上的颜料画在第几层")] public int splatOrder = -10;
        public float X1 => x0 + step * (h.Length - 1);
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public bool Contains(float x) => x >= x0 && x <= X1;
        public float At(float x) { float k = Mathf.Clamp((x - x0) / step, 0, h.Length - 1.0001f); int i = (int)k; return Mathf.Lerp(h[i], h[i + 1], k - i); }
    }
}
