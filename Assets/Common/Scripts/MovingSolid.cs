using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>会动的平台：上下起伏（Wave），或沿圆环缓慢转动（Orbit）。站在上面的主角会被带着走。</summary>
    [RequireComponent(typeof(Solid))]
    public class MovingSolid : Entity
    {
        public enum Mode { Wave, Orbit }
        static readonly List<MovingSolid> list = new List<MovingSolid>();
        public Mode mode; public SpriteRenderer body;
        [Header("起伏")] public float amplitude = 1.5f, period = 4f, phase;
        [Header("圆环（角度从正下方算起）")] public Vector2 center; public float radius = 10, angle, speed = .1f, halfArc = 40; [Tooltip("圆环上的图每转 1 度倾斜多少度；碰撞始终是平的，所以只给一点点")] public float tilt;
        Solid solid; Vector2 home; float alpha = 1;
        public Solid Solid => solid;

        protected override void OnEnable() { base.OnEnable(); solid = GetComponent<Solid>(); home = pos; list.Add(this); if (mode == Mode.Orbit) pos = prev = OrbitPos(); solid.driven = pos; }
        protected override void OnDisable() { base.OnDisable(); list.Remove(this); }
        Vector2 OrbitPos() { float a = (angle - 90) * Mathf.Deg2Rad; return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius; }

        /// <summary>在主角之前推进。</summary>
        public static void AdvanceAll(Player p, int tick) { for (int i = 0; i < list.Count; i++) list[i].Advance(p, tick); }

        void Advance(Player p, int tick)
        {
            var old = pos; float top0 = solid.Rect.yMax;
            if (mode == Mode.Wave) pos = home + new Vector2(0, amplitude * Mathf.Sin((tick / 60f / period + phase) * 2 * Mathf.PI));
            else
            {
                angle += speed / 60f; bool wrap = false;
                if (angle > halfArc) { angle -= 2 * halfArc; wrap = true; } else if (angle < -halfArc) { angle += 2 * halfArc; wrap = true; }
                pos = OrbitPos(); if (wrap) prev = old = pos;
                alpha = Mathf.Clamp01((halfArc - Mathf.Abs(angle)) * Mathf.Deg2Rad * radius / 2f);
            }
            solid.driven = pos; bool solidNow = alpha > .5f; if (solid.enabled != solidNow) solid.enabled = solidNow;
            if (!solidNow) return;
            var d = pos - old; var r = solid.Rect;
            if (p.Grounded && p.Ground == solid) p.pos += d;
            else if (d.y > 0 && p.VelY <= 0 && !p.Riding && p.pos.y >= top0 - .02f && p.pos.y <= r.yMax && p.pos.x + .31f > r.xMin && p.pos.x - .31f < r.xMax) p.pos.y = r.yMax;
        }

        /// <summary>自己正在淡出时，换成同一圈里最靠中间的那块。</summary>
        public Solid Substitute()
        {
            if (mode == Mode.Wave || (alpha >= 1 && solid.enabled && Mathf.Abs(angle) < halfArc * .7f)) return solid;
            var b = this; foreach (var o in list) if (o.mode == mode && Mathf.Abs(o.radius - radius) < .1f && Mathf.Abs(o.angle) < Mathf.Abs(b.angle)) b = o; return b.solid;
        }

        public override void Tick() { }
        public override void Sync(float a) { base.Sync(a); if (!body) return; body.color = new Color(1, 1, 1, alpha); if (tilt != 0) body.transform.localRotation = Quaternion.Euler(0, 0, angle * tilt); }
    }
}
