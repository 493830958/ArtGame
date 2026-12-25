using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>可站立或阻挡的方块，形状取自 BoxCollider2D。oneWay 只能从上面站上去。</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Solid : MonoBehaviour
    {
        public static readonly List<Solid> All = new List<Solid>();
        public bool oneWay;
        [Tooltip("旋风冲刺可以穿过，例如丝柏的树干")] public bool soft;
        /// <summary>移动平台的逻辑位置（画面位置是插值出来的，不能用来算碰撞）。</summary>
        [NonSerialized] public Vector2? driven;
        BoxCollider2D box;

        void OnEnable() { box = GetComponent<BoxCollider2D>(); All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public Rect Rect
        {
            get
            {
                if (!box) box = GetComponent<BoxCollider2D>();
                Vector2 s = Vector2.Scale(box.size, transform.lossyScale), c = (driven ?? (Vector2)transform.position) + Vector2.Scale(box.offset, transform.lossyScale);
                return new Rect(c - s / 2, s);
            }
        }
    }

    /// <summary>轴对齐方块的扫掠移动。pos 是脚底中心。</summary>
    public static class Mover
    {
        const float Skin = .001f;
        /// <summary>为真时忽略 soft 的方块。</summary>
        public static bool PassSoft;
        /// <summary>走在斜坡上时，一步之内允许踩上去的高度差。</summary>
        public const float StepUp = .46f;

        public struct Result { public bool hitX, hitHead, grounded; public Solid ground; public HeightGround slope; }

        /// <summary>stick 大于 0 时，下坡会贴着地面走，不会一步一步地腾空。</summary>
        public static Result Move(ref Vector2 pos, Vector2 size, Vector2 d, bool ignoreOneWay = false, float stick = 0)
        {
            var res = new Result();
            float hw = size.x / 2;
            // 水平
            if (d.x != 0)
            {
                float target = pos.x + d.x;
                foreach (var s in Solid.All)
                {
                    if (s.oneWay || (s.soft && PassSoft)) continue;
                    var r = s.Rect;
                    if (pos.y >= r.yMax - Skin || pos.y + size.y <= r.yMin + Skin) continue;
                    if (d.x > 0 && pos.x + hw <= r.xMin + Skin && target + hw > r.xMin) { target = r.xMin - hw; res.hitX = true; }
                    if (d.x < 0 && pos.x - hw >= r.xMax - Skin && target - hw < r.xMax) { target = r.xMax + hw; res.hitX = true; }
                }
                foreach (var g in HeightGround.All)
                {
                    if (g.Contains(pos.x)) { if (g.Contains(target) && g.At(target) > pos.y + StepUp) { target = pos.x; res.hitX = true; } continue; }
                    if (d.x > 0 && pos.x < g.x0 && target + hw > g.x0 && pos.y < g.At(g.x0) - StepUp) { target = Mathf.Min(target, g.x0 - hw); res.hitX = true; }
                    if (d.x < 0 && pos.x > g.X1 && target - hw < g.X1 && pos.y < g.At(g.X1) - StepUp) { target = Mathf.Max(target, g.X1 + hw); res.hitX = true; }
                }
                pos.x = target;
            }
            // 垂直
            {
                float target = pos.y + d.y;
                foreach (var s in Solid.All)
                {
                    if (s.soft && PassSoft) continue;
                    var r = s.Rect;
                    if (pos.x + hw <= r.xMin + Skin || pos.x - hw >= r.xMax - Skin) continue;
                    if (d.y <= 0 && pos.y >= r.yMax - Skin && target <= r.yMax + Skin && !(s.oneWay && ignoreOneWay))
                    {
                        if (r.yMax >= target) target = r.yMax;
                        res.grounded = true; res.ground = s;
                    }
                    if (d.y > 0 && !s.oneWay && pos.y + size.y <= r.yMin + Skin && target + size.y > r.yMin) { target = r.yMin - size.y; res.hitHead = true; }
                }
                if (d.y <= 0)
                    foreach (var g in HeightGround.All)
                    {
                        if (pos.x < g.x0 - hw || pos.x > g.X1 + hw) continue;
                        float h = g.At(pos.x);
                        if (pos.y < h - StepUp || target > h + Skin + stick) continue;
                        if (h >= target || !res.grounded) { target = h; res.grounded = true; res.ground = null; res.slope = g; }
                    }
                pos.y = target;
            }
            return res;
        }

        /// <summary>同一高度上，两个横坐标之间有没有实心方块或山坡挡着。</summary>
        public static bool Blocked(float x0, float x1, float y)
        {
            float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1);
            foreach (var s in Solid.All)
            {
                if (s.oneWay) continue;
                var r = s.Rect;
                if (r.xMax > a && r.xMin < b && y > r.yMin && y < r.yMax) return true;
            }
            foreach (var g in HeightGround.All) for (float x = a; x < b; x += .5f) if (g.Contains(x) && g.At(x) > y) return true;
            return false;
        }

        /// <summary>x 处、y 以下最近的地面高度；没有则返回负无穷。</summary>
        public static float GroundBelow(float x, float y, bool passSoft = false)
        {
            float best = float.NegativeInfinity;
            foreach (var s in Solid.All)
            {
                if (s.soft && passSoft) continue;
                var r = s.Rect;
                if (x > r.xMin && x < r.xMax && r.yMax <= y + .05f && r.yMax > best) best = r.yMax;
            }
            foreach (var g in HeightGround.All) if (g.Contains(x)) { float h = g.At(x); if (h <= y + StepUp && h > best) best = h; }
            return best;
        }
    }
}
