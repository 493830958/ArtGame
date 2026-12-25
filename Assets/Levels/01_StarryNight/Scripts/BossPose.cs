using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>丝柏的一个姿势。数据来自动作草图的 Boss 帧数据，由导出脚本写进 boss_poses.json。</summary>
    [Serializable] public class BossPose
    {
        public string name; public int ticks; public float w = 5.2f, h = 7.4f, lean, amp = 1, aw = 1, split; public int hand; public bool front; public int lit; public float[] R, L;
        [Serializable] class File { public BossPose[] items; }
        public static Dictionary<string, BossPose> Load(TextAsset t) { var d = new Dictionary<string, BossPose>(); foreach (var p in JsonUtility.FromJson<File>(t.text).items) d[p.name] = p; return d; }
        public BossPose Copy() { var p = (BossPose)MemberwiseClone(); p.R = (float[])R.Clone(); p.L = (float[])L.Clone(); return p; }
        /// <summary>从 a 过渡到 b。</summary>
        public void Mix(BossPose a, BossPose b, float t)
        {
            t = t * t * (3 - 2 * t); w = Mathf.Lerp(a.w, b.w, t); h = Mathf.Lerp(a.h, b.h, t); lean = Mathf.Lerp(a.lean, b.lean, t); amp = Mathf.Lerp(a.amp, b.amp, t); aw = Mathf.Lerp(a.aw, b.aw, t); split = Mathf.Lerp(a.split, b.split, t);
            for (int i = 0; i < R.Length; i++) R[i] = Mathf.Lerp(a.R[i], b.R[i], t); for (int i = 0; i < L.Length; i++) L[i] = Mathf.Lerp(a.L[i], b.L[i], t); hand = b.hand; lit = b.lit; front = t < .5f ? a.front : b.front;
        }
    }

    /// <summary>树根：地面先亮 30 帧，4 帧刺出，停 8 帧，10 帧缩回。</summary>
    public class BossRoot : Entity
    {
        const int Warn = 30, Up = 4, Stay = 8, Down = 10; SpriteRenderer body, mark; int t; float height; bool hit; /// <summary>还会伤人。</summary>
        public bool Dangerous => t < Warn + Up + Stay;
        public static BossRoot Spawn(Cypress b, float x, float h, int k)
        {
            var g = new GameObject("树根"); g.transform.position = new Vector3(x, b.pos.y); var r = g.AddComponent<BossRoot>(); r.height = h;
            r.mark = Fx.Make("预兆", Game.I.lib.Sprite("Glow"), new Vector2(x, b.pos.y + .06f), 4, Game.I.lib.glow); r.mark.transform.SetParent(g.transform, true); r.body = Fx.Make("根", b.rootSprites[k % b.rootSprites.Length], new Vector2(x, b.pos.y), 5, Game.I.lib.actor); r.body.transform.SetParent(g.transform, true); r.body.enabled = false; return r;
        }
        float K => t < Warn ? 0 : t < Warn + Up ? (t - Warn + 1) / (float)Up : t < Warn + Up + Stay ? 1 : Mathf.Clamp01(1 - (t - Warn - Up - Stay) / (float)Down);
        public override void Tick()
        {
            if (t == Warn) { Sfx.PlayAt("Root", pos); Fx.Burst(pos, 4, .5f, false); }
            float k = K; var p = Game.I.player; if (!hit && t >= Warn && k > .3f && new Rect(pos.x - .42f, pos.y, .84f, height * k * .92f).Overlaps(p.HurtRect)) hit = p.TakeDamage(1, p.pos.x >= pos.x ? 1 : -1);
            if (++t >= Warn + Up + Stay + Down) { Destroy(gameObject); gameObject.SetActive(false); }
        }
        public override void Sync(float a)
        {
            float k = K; body.enabled = k > 0; body.transform.localScale = new Vector3(1, Mathf.Max(.01f, k * height / 2.1f), 1);
            float m = t < Warn ? Mathf.Clamp01(t / 8f) : Mathf.Clamp01(1 - (t - Warn) / 10f); mark.color = new Color(1, .82f, .2f, .95f * m); mark.transform.localScale = new Vector3(.95f, .5f, 1) * (.8f + .2f * Mathf.Sin(t * .5f));
        }
    }

    /// <summary>叶刃：飞到落点上空，悬停，再以 14 单位/秒落下，插在地上。</summary>
    public class BossBlade : Entity
    {
        const float Speed = 14f, Hover = 8f; SpriteRenderer body, mark; Sprite lit, dull; Vector2 from; float x, tilt; int t, hoverAt, fallAt, i; bool hit, stuck; int stuckAt; Cypress boss; public float LandX => x; public bool Stuck => stuck;
        public static BossBlade Spawn(Cypress b, Vector2 from, float x, int i, int hover, int fall)
        {
            var g = new GameObject("叶刃"); g.transform.position = from; var r = g.AddComponent<BossBlade>(); r.from = from; r.x = x; r.i = i; r.hoverAt = hover; r.fallAt = fall; r.lit = b.bladeLit; r.dull = b.bladeDull; r.boss = b;
            r.body = Fx.Make("叶", r.lit, from, 12, Game.I.lib.actor); r.body.transform.SetParent(g.transform, true); r.mark = Fx.Make("预兆", Game.I.lib.Sprite("Glow"), new Vector2(x, b.pos.y + .06f), 4, Game.I.lib.glow); return r;
        }
        protected override void OnDisable() { base.OnDisable(); if (mark) Destroy(mark.gameObject); }
        public override void Tick()
        {
            float gy = boss.pos.y; t++;
            if (t < hoverAt) { float q = Mathf.SmoothStep(0, 1, t / (float)hoverAt); pos = Vector2.Lerp(from, new Vector2(x, gy + Hover), q) + Vector2.up * 1.1f * Mathf.Sin(Mathf.PI * q); tilt = 70 * (1 - q); }
            else if (t < fallAt) { pos = new Vector2(x, gy + Hover + .06f * Mathf.Sin(t * .5f + i)); tilt = 0; }
            else if (!stuck)
            {
                if (t == fallAt && i == 0) Sfx.Play("Blade"); pos.y -= Speed / 60f; var p = Game.I.player;
                if (!hit && new Rect(x - .22f, pos.y, .44f, 1.2f).Overlaps(p.HurtRect)) hit = p.TakeDamage(1, p.pos.x >= x ? 1 : -1);
                if (pos.y <= gy - .12f) { pos.y = gy - .12f; stuck = true; stuckAt = t; tilt = new[] { -6, 5, -4, 7 }[i % 4]; body.sprite = dull; Fx.Burst(new Vector2(x, gy), 3, .4f, false); if (i == 1) { Sfx.Play("Root", .7f); Game.I.cam.Shake(.08f, 6); } }
            }
            else if (t > stuckAt + 34) { pos.y -= .05f; if (t > stuckAt + 60) { Destroy(gameObject); gameObject.SetActive(false); } }
        }
        public override void Sync(float a) { base.Sync(a); transform.rotation = Quaternion.Euler(0, 0, tilt); float m = stuck ? 0 : Mathf.Clamp01((t - hoverAt) / 10f); if (mark) { mark.color = new Color(1, .82f, .2f, .9f * m); mark.transform.localScale = new Vector3(.95f, .5f, 1); } }
    }
}
