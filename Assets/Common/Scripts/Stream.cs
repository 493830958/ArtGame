using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>可以乘坐的气流通道：一条由点连成的路。主角碰到就被带着飞，可以在通道里换位置、冲刺或跳出去。</summary>
    public class Stream : MonoBehaviour
    {
        public static readonly List<Stream> All = new List<Stream>();
        public Vector2[] pts; public float speedIn = 9, speedOut = 9, catchRadius = 1.7f, lane = 1.4f; public bool on = true;
        [Tooltip("乘坐时的镜头大小；0 表示不改变")] public float zoomIn, zoomOut;
        [Tooltip("每多少单位一条笔触")] public float spacing = .9f; public int order = 5; public float strokeScale = .95f;
        [Tooltip("大笔触的气流画（箭头朝右）。留空则用细笔触")] public Sprite[] art;
        [Tooltip("飞行时音乐升调")] public bool raisePitch;
        float[] cum; SpriteRenderer[] r; float[] off, sp, at; float k; bool Big => art != null && art.Length > 0;
        public float Length { get; private set; }

        void OnEnable() { All.Add(this); Prepare(); }
        void OnDisable() { All.Remove(this); }
        void Prepare() { cum = new float[pts.Length]; for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Vector2.Distance(pts[i - 1], pts[i]); Length = cum[pts.Length - 1]; }
        int Seg(float s) { int a = 0, b = pts.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (cum[m] <= s) a = m; else b = m; } return a; }
        public Vector2 At(float s) { int i = Seg(s); return Vector2.LerpUnclamped(pts[i], pts[i + 1], Mathf.Clamp01((s - cum[i]) / (cum[i + 1] - cum[i]))); }
        public Vector2 Tangent(float s) => (At(Mathf.Min(s + .5f, Length)) - At(Mathf.Max(s - .5f, 0))).normalized;
        public float Speed(float s) => Mathf.Lerp(speedIn, speedOut, s / Length);
        public float Zoom(float s) => zoomIn <= 0 ? 0 : Mathf.Lerp(zoomIn, zoomOut, s / Length);

        public float Nearest(Vector2 p, out float dist)
        {
            float best = float.MaxValue, bs = 0;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                var d = pts[i + 1] - pts[i]; float q = Mathf.Clamp01(Vector2.Dot(p - pts[i], d) / d.sqrMagnitude), m = (pts[i] + d * q - p).sqrMagnitude;
                if (m < best) { best = m; bs = cum[i] + q * d.magnitude; }
            }
            dist = Mathf.Sqrt(best); return bs;
        }

        void LateUpdate()
        {
            if (!Game.I) return;
            if (r == null)
            {
                k = on ? 1 : 0;
                int n = Mathf.Max(6, (int)(Length / spacing)); r = new SpriteRenderer[n]; off = new float[n]; sp = new float[n]; at = new float[n]; var rnd = new System.Random(pts.Length * 31 + n);
                for (int i = 0; i < n; i++) { r[i] = Fx.Make("通道笔触", Big ? art[i % art.Length] : Game.I.lib.Sprite("Stroke_" + i % 4), pts[0], order, Game.I.lib.actor); r[i].transform.SetParent(transform, true); at[i] = (i + (float)rnd.NextDouble() * .7f) / n; off[i] = ((float)rnd.NextDouble() * 2 - 1) * (lane + .3f); sp[i] = .75f + .3f * (float)rnd.NextDouble(); }
            }
            k = Mathf.MoveTowards(k, on ? 1 : 0, Time.deltaTime * 2); Vector2 c = Game.I.cam.transform.position; float far = Game.I.cam.cam.orthographicSize * Game.I.cam.cam.aspect + 3, time = Game.I.TickCount / 60f;
            for (int i = 0; i < r.Length; i++)
            {
                // 每条笔触在自己附近的一小段路上循环，整条通道看起来都在流动
                const float Run = 9f; float s0 = at[i] * (Length - Run), q = Mathf.Repeat(time * Speed(s0) * sp[i] * .6f / Run + i * .37f, 1), s = Mathf.Max(0, s0) + q * Mathf.Min(Run, Length); var p = At(s);
                bool vis = k > .01f && Mathf.Abs(p.x - c.x) < far && Mathf.Abs(p.y - c.y) < far; if (r[i].enabled != vis) r[i].enabled = vis; if (!vis) continue;
                var t = Tangent(s); r[i].transform.position = p + new Vector2(-t.y, t.x) * off[i]; r[i].transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg); r[i].transform.localScale = Vector3.one * strokeScale; r[i].color = new Color(1, 1, 1, k * (Big ? Mathf.Clamp01(Mathf.Sin(q * Mathf.PI) * 1.8f) * .95f : .85f * Mathf.Sin(q * Mathf.PI))); if (Big) r[i].flipY = t.x < 0;
            }
        }
    }
}
