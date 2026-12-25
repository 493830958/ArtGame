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

        /// <summary>挥击弧：先浓后淡，跟着主角走。</summary>
        public static void Slash(Player p, string name)
        {
            var r = Make(name, Lib.Sprite(name + "_0"), p.pos, 15, Lib.actor); r.flipX = p.Facing < 0;
            var f = r.gameObject.AddComponent<FadeSprite>(); f.follow = p; f.offset = Vector2.zero; f.second = Lib.Sprite(name + "_1"); f.switchAt = 5; f.life = 12; f.r = r;
        }

        public static void Afterimage(SpriteRenderer src)
        {
            var r = Make("Afterimage", src.sprite, Game.I.player.pos, 9, Lib.actor); r.flipX = src.flipX;
            var f = r.gameObject.AddComponent<FadeSprite>(); f.life = 12; f.switchAt = 99; f.r = r; f.startAlpha = .45f; f.tint = new Color(.55f, .78f, 1f);
        }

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

    public class FadeSprite : Entity
    {
        public SpriteRenderer r; public Sprite second; public int switchAt = 5, life = 12; public Entity follow; public Vector2 offset; public float startAlpha = 1; public Color tint = Color.white;
        int t;
        public override void Tick()
        {
            if (follow) pos = follow.pos + offset;
            t++;
            if (t == switchAt && second) r.sprite = second;
            if (t >= life) { Destroy(gameObject); gameObject.SetActive(false); }
        }
        public override void Sync(float a)
        {
            base.Sync(a);
            float k = second ? Mathf.Clamp01((life - t) / (float)(life - switchAt)) : 1 - t / (float)life;
            var c = tint; c.a = startAlpha * k; r.color = c;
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
            float g = vel.y < 0 ? Mover.GroundBelow(pos.x, pos.y) : float.NegativeInfinity;
            if (next.y <= g + .02f)
            {
                rest = true; pos = prev = new Vector2(next.x, g + .02f); r.sprite = Game.I.lib.Sprite("Splat_" + kind); r.sortingOrder = -10; r.transform.localScale = new Vector3(scale, scale, 1);
                resting.Enqueue(this);
                while (resting.Count > MaxResting) { var o = resting.Dequeue(); if (o) Destroy(o.gameObject); }
                return;
            }
            pos = next;
            if (++t > 240) { Destroy(gameObject); gameObject.SetActive(false); }
        }
    }

    /// <summary>泼彩：18 单位/秒，最远 10 单位，略微下坠，伤害 3。</summary>
    public class Shot : Entity
    {
        const float Speed = 18f, Range = 10f; const int Damage = 3;
        int dir; float flown; SpriteRenderer r;
        public static void Spawn(Vector2 p, int dir)
        {
            var r = Fx.Make("Shot", Game.I.lib.Sprite("Shot"), p, 16, Game.I.lib.actor); r.flipX = dir < 0; r.transform.localScale = Vector3.one * 1.15f;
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
            if (flown >= Range) End();
        }
        void End() { Sfx.PlayAt("Splat", pos); Fx.Burst(pos, 8, .7f); Destroy(gameObject); gameObject.SetActive(false); }
    }
}
