using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>生成一次性特效的入口。</summary>
    public static class Fx
    {
        static ClipLibrary Lib => Game.I.lib;

        public static SpriteRenderer Make(string name, Sprite s, Vector2 p, int order, Material m)
        {
            var g = new GameObject(name); g.transform.position = p;
            var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = m; return r;
        }

        /// <summary>按片段逐帧播放一次的颜料。stay 为空时一直跟着 follow；stay 为真时留在原地。</summary>
        public static ClipFx Play(ClipLibrary lib, string clip, Vector2 p, int dir, int order, Entity follow = null, System.Func<bool> stay = null, int hold = 0, int fade = 0)
        {
            var c = lib.Clip(clip); var r = Make(clip, c.At(0), p, order, Lib.actor); r.flipX = dir < 0;
            var f = r.gameObject.AddComponent<ClipFx>(); f.r = r; f.clip = c; f.length = c.Length; f.follow = follow; f.stay = stay; f.hold = hold; f.fade = fade; return f;
        }
        /// <summary>跟着主角的笔触：挥笔、甩笔、冲刺拖尾。</summary>
        public static ClipFx Stroke(Player p, string clip, int order = 15, System.Func<bool> stay = null) => Play(Lib, clip, p.pos, p.Facing, order, p, stay);

        /// <summary>颜料飞溅。yellow 为假时不用黄色（黄色留给敌人的攻击预兆）。</summary>
        public static void Burst(Vector2 p, int n, float power, bool yellow = true)
        {
            for (int i = 0; i < n; i++)
            {
                int k = Random.Range(0, 6); if (!yellow && k == 4) k = 1;
                var r = Make("Paint", Lib.Sprite("Blob_" + k), p, 14, Lib.actor);
                float s = Random.Range(.25f, .75f) * Mathf.Lerp(.7f, 1.1f, power); r.transform.localScale = Vector3.one * s;
                var d = r.gameObject.AddComponent<Droplet>(); d.kind = k; d.r = r; d.scale = s;
                float a = Random.Range(.12f, .88f) * Mathf.PI; d.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 1.25f) * Random.Range(3f, 8f) * power;
            }
        }
    }

    public class ClipFx : Entity
    {
        public SpriteRenderer r; public Clip clip; public Entity follow; public System.Func<bool> stay; public int length, hold, fade;
        int t;
        public override void Tick()
        {
            if (follow && stay != null && stay()) follow = null;
            if (follow) pos = follow.pos;
            if (++t < length) { r.sprite = clip.At(t); return; }
            if (t >= length + hold + fade) { Destroy(gameObject); gameObject.SetActive(false); }
        }
        public override void Sync(float a)
        {
            if (follow) { prev = follow.prev; pos = follow.pos; }      // 和主角用同一段位移插值，不会前后错开
            base.Sync(a); if (fade > 0) r.color = new Color(1, 1, 1, Mathf.Clamp01((length + hold + fade - t) / (float)fade));
        }
    }

    /// <summary>飞溅的颜料，落地后摊成一小片留在地上。</summary>
    public class Droplet : Entity
    {
        static readonly Queue<Droplet> resting = new Queue<Droplet>();
        const int MaxResting = 70;
        public SpriteRenderer r; public int kind; public float scale; public Vector2 vel;
        bool rest; int t;
        public override void Tick()
        {
            if (rest) return;
            vel.y -= 24f / 60f; var next = pos + vel / 60f;
            float g = vel.y < 0 ? Mover.GroundBelow(pos.x, pos.y, true) : float.NegativeInfinity;
            if (next.y <= g + .02f)
            {
                rest = true; pos = prev = new Vector2(next.x, g + .02f); transform.rotation = Quaternion.identity; r.sprite = Game.I.lib.Sprite("Splat_" + kind); r.sortingOrder = -10; foreach (var h in HeightGround.All) if (h.Contains(pos.x) && Mathf.Abs(h.At(pos.x) - g) < .1f) { r.sortingOrder = h.splatOrder; break; } r.transform.localScale = new Vector3(scale, scale, 1);
                resting.Enqueue(this);
                while (resting.Count > MaxResting) { var o = resting.Dequeue(); if (o) Destroy(o.gameObject); }
                return;
            }
            pos = next; transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);      // 尾巴拖在飞来的方向
            if (++t > 240) { Destroy(gameObject); gameObject.SetActive(false); }
        }
    }

    /// <summary>脚步带起的一点颜料：往后上方扬起，约四分之一秒散掉，不会留在地上。</summary>
    public class Puff : Entity
    {
        SpriteRenderer r; Vector2 vel; float scale; int t, life;
        public static void Spawn(Vector2 p, int dir, float power)
        {
            var r = Fx.Make("Puff", Game.I.lib.Sprite("Blob_" + Random.Range(0, 3)), p, 12, Game.I.lib.painted); r.flipX = dir > 0;
            var f = r.gameObject.AddComponent<Puff>(); f.r = r; f.scale = Random.Range(.26f, .44f) * power; f.life = Random.Range(12, 18); f.vel = new Vector2(dir * Random.Range(1f, 2.6f), Random.Range(1.2f, 2.8f)) * power; f.Sync(1);
        }
        public override void Tick() { vel.y -= 9f / 60f; vel.x *= .94f; pos += vel / 60f; if (++t >= life) { Destroy(gameObject); gameObject.SetActive(false); } }
        public override void Sync(float a) { base.Sync(a); float k = t / (float)life; transform.localScale = Vector3.one * scale * (1 - .5f * k); r.color = new Color(1, 1, 1, .85f * (1 - k * k)); }
    }

    /// <summary>泼彩：18 单位/秒，最远 10 单位，略微下坠，伤害 3。</summary>
    public class Shot : Entity
    {
        const float Speed = 18f, Range = 10f; const int Damage = 3;
        int dir; float flown; SpriteRenderer r;
        public static void Spawn(Vector2 p, int dir)
        {
            var r = Fx.Make("Shot", Game.I.lib.Sprite("Shot"), p, 16, Game.I.lib.actor); r.flipX = dir < 0;
            var s = r.gameObject.AddComponent<Shot>(); s.dir = dir; s.r = r;
        }
        public override void Tick()
        {
            flown += Speed / 60f; pos += new Vector2(dir * Speed / 60f, -flown * .0018f);
            var box = new Rect(pos.x - .35f, pos.y - .3f, .7f, .6f);
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] is IHittable h && h.HitRect.Overlaps(box) && h.TakeHit(Damage, dir, HitKind.Shot)) { Game.I.HitStop(3); End(); return; }
            foreach (var s in Solid.All) if (!s.oneWay && s.Rect.Overlaps(box)) { End(); return; }
            foreach (var g in HeightGround.All) if (g.Contains(pos.x) && pos.y < g.At(pos.x) && pos.y > g.At(pos.x) - 2f) { End(); return; }
            if (flown >= Range) { Sfx.PlayAt("Splat", pos, .6f); Fx.Play(Game.I.lib, "ShotDrops", pos, dir, 16); Remove(); }
        }
        void End() { Sfx.PlayAt("Splat", pos); Fx.Burst(pos, 8, .7f, false); Remove(); }
        void Remove() { Destroy(gameObject); gameObject.SetActive(false); }
    }
}
