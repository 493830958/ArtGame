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
        BoxCollider2D box;

        void OnEnable() { box = GetComponent<BoxCollider2D>(); All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public Rect Rect
        {
            get
            {
                Vector2 s = Vector2.Scale(box.size, transform.lossyScale), c = (Vector2)transform.position + Vector2.Scale(box.offset, transform.lossyScale);
                return new Rect(c - s / 2, s);
            }
        }
    }

    /// <summary>轴对齐方块的扫掠移动。pos 是脚底中心。</summary>
    public static class Mover
    {
        const float Skin = .001f;

        public struct Result { public bool hitX, hitHead, grounded; public Solid ground; }

        public static Result Move(ref Vector2 pos, Vector2 size, Vector2 d, bool ignoreOneWay = false)
        {
            var res = new Result();
            float hw = size.x / 2;
            // 水平
            if (d.x != 0)
            {
                float target = pos.x + d.x;
                foreach (var s in Solid.All)
                {
                    if (s.oneWay) continue;
                    var r = s.Rect;
                    if (pos.y >= r.yMax - Skin || pos.y + size.y <= r.yMin + Skin) continue;
                    if (d.x > 0 && pos.x + hw <= r.xMin + Skin && target + hw > r.xMin) { target = r.xMin - hw; res.hitX = true; }
                    if (d.x < 0 && pos.x - hw >= r.xMax - Skin && target - hw < r.xMax) { target = r.xMax + hw; res.hitX = true; }
                }
                pos.x = target;
            }
            // 垂直
            {
                float target = pos.y + d.y;
                foreach (var s in Solid.All)
                {
                    var r = s.Rect;
                    if (pos.x + hw <= r.xMin + Skin || pos.x - hw >= r.xMax - Skin) continue;
                    if (d.y <= 0 && pos.y >= r.yMax - Skin && target <= r.yMax + Skin && !(s.oneWay && ignoreOneWay))
                    {
                        if (r.yMax >= target) target = r.yMax;
                        res.grounded = true; res.ground = s;
                    }
                    if (d.y > 0 && !s.oneWay && pos.y + size.y <= r.yMin + Skin && target + size.y > r.yMin) { target = r.yMin - size.y; res.hitHead = true; }
                }
                pos.y = target;
            }
            return res;
        }

        /// <summary>同一高度上，两个横坐标之间有没有实心方块挡着。</summary>
        public static bool Blocked(float x0, float x1, float y)
        {
            float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1);
            foreach (var s in Solid.All)
            {
                if (s.oneWay) continue;
                var r = s.Rect;
                if (r.xMax > a && r.xMin < b && y > r.yMin && y < r.yMax) return true;
            }
            return false;
        }

        /// <summary>x 处、y 以下最近的地面高度；没有则返回负无穷。</summary>
        public static float GroundBelow(float x, float y)
        {
            float best = float.NegativeInfinity;
            foreach (var s in Solid.All)
            {
                var r = s.Rect;
                if (x > r.xMin && x < r.xMax && r.yMax <= y + .05f && r.yMax > best) best = r.yMax;
            }
            return best;
        }
    }
}
