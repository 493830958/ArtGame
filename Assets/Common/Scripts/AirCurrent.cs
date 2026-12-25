using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>一片气流：横向的会推着人走，向上的会把人托起来。笔触流动的方向就是推力的方向。</summary>
    public class AirCurrent : Entity
    {
        static readonly List<AirCurrent> list = new List<AirCurrent>();
        public Vector2 size = new Vector2(8, 3), velocity = new Vector2(3, 0); public bool on = true; public int strokes = 14; public float strokeScale = .8f; public int order = 6;
        [Tooltip("大笔触的气流画（箭头朝右）。留空则用细笔触")] public Sprite[] art;
        SpriteRenderer[] r; float[] u, v, sp; float k; int t;
        public Rect Rect => new Rect(pos - size / 2, size);

        protected override void OnEnable() { base.OnEnable(); list.Add(this); }
        protected override void OnDisable() { base.OnDisable(); list.Remove(this); }

        public static Vector2 At(Vector2 p) { var o = Vector2.zero; foreach (var c in list) if (c.on && c.Rect.Contains(p)) o += c.velocity; return o; }
        public void MoveTo(Vector2 c) { pos = prev = c; }

        bool Big => art != null && art.Length > 0;
        void Build()
        {
            r = new SpriteRenderer[strokes]; u = new float[strokes]; v = new float[strokes]; sp = new float[strokes]; var rnd = new System.Random(name.GetHashCode() ^ strokes);
            for (int i = 0; i < strokes; i++)
            {
                r[i] = Fx.Make("气流笔触", Big ? art[i % art.Length] : Game.I.lib.Sprite("Stroke_" + i % 4), pos, order, Game.I.lib.actor); r[i].transform.SetParent(transform, true);
                u[i] = (float)rnd.NextDouble(); v[i] = (i + .5f) / strokes; sp[i] = .8f + .5f * (float)rnd.NextDouble();
            }
        }
        public override void Tick() { t++; k = Mathf.MoveTowards(k, on ? 1 : 0, 1 / 24f); if (r == null) Build(); }
        public override void Sync(float a)
        {
            base.Sync(a); if (r == null) return;
            bool up = Mathf.Abs(velocity.y) > Mathf.Abs(velocity.x); float len = up ? size.y : size.x, wid = up ? size.x : size.y, vel = up ? velocity.y : velocity.x;
            for (int i = 0; i < r.Length; i++)
            {
                float q = Mathf.Repeat(u[i] + (t + a) / 60f * Mathf.Abs(vel) * sp[i] / len, 1); if (vel < 0) q = 1 - q;
                float w = (v[i] - .5f) * wid * .86f + .16f * Mathf.Sin(q * 9 + i * 2), l = (q - .5f) * len; bool vis = k > .01f; if (r[i].enabled != vis) r[i].enabled = vis; if (!vis) continue;
                r[i].transform.localPosition = up ? new Vector3(w, l) : new Vector3(l, w); r[i].transform.localRotation = Quaternion.Euler(0, 0, up ? 90 : 0); r[i].transform.localScale = new Vector3(strokeScale, strokeScale, 1);
                r[i].color = new Color(1, 1, 1, k * (Big ? Mathf.Clamp01(Mathf.Sin(q * Mathf.PI) * 1.8f) * .95f : .8f * Mathf.Sin(q * Mathf.PI)));
                if (!Big) continue;
                r[i].flipX = vel < 0; if (up) continue;
                // 贴着坡面吹：低处的笔触沿着地面起伏
                float x = pos.x + l; foreach (var h in HeightGround.All) if (h.Contains(x)) { float g = h.At(x) + .55f, y = pos.y + w; if (y < g + 1.2f) r[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(h.At(x + 1) - h.At(x - 1), 2) * Mathf.Rad2Deg); if (y < g) r[i].transform.localPosition = new Vector3(l, g - pos.y); break; }
            }
        }
    }
}
