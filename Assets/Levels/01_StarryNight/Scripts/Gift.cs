using System;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>结尾：安静下来的丝柏把树心里的小漩涡递给主角，全长 300 帧，没有文字、不接受操作。
    /// 时间点和画法照定稿程序 概念图/丝柏标准/gift.py，素材由 export_finale.py 导出。时间从主角在树前站定算起。</summary>
    public class Gift : MonoBehaviour
    {
        [Serializable] class Data { public float[] x, y, turn, reach; }
        public const int Length = 300; const int Shine = 20, Out = 52, Caught = 104, Lower = 122, Leave = 172, Land = 186, Loop = 84; const float R = .25f, Speed = 1.6f * 1.752f / 24, Brake = Speed * 4.5f;
        public Cypress boss; public ClipLibrary clips; public TextAsset data; public Sprite whirl, stroke; [Tooltip("主角站在树干右侧多远")] public float standX = 3.75f;

        public bool Walking { get; private set; }
        /// <summary>站定以后的第几帧；还没站定时小于 0。</summary>
        public int T { get; private set; } = -1;
        public bool Given => T >= Land;
        public Vector2 ItemPos => p;
        Data d; Vector2 stand, p, pPrev; float r, left, dir; int ready; bool slide; readonly Vector2[] past = new Vector2[17]; SpriteRenderer item; readonly WarpMesh[] rays = new WarpMesh[13], gust = new WarpMesh[3]; WarpMesh tail;

        void Awake()
        {
            d = JsonUtility.FromJson<Data>(data.text); var m = clips.actor; item = Fx.Make("小漩涡", whirl, transform.position, 13, m); item.transform.SetParent(transform, true); item.enabled = false;
            WarpMesh M(string n, int nx) { var w = WarpMesh.Make(transform, n, stroke, nx, 2, 12, m); w.Tint(1, 0); return w; }
            for (int i = 0; i < 13; i++) rays[i] = M("小漩涡的光芒" + i, 5); for (int i = 0; i < 3; i++) gust[i] = M("落到手里的风" + i, 11); tail = M("小漩涡的拖尾", 13);
        }
        static float Sm(float t, float a, float b) => Mathf.SmoothStep(0, 1, (t - a) / (b - a));
        static float Bow(float a, float b, float z) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(a, b, z)), .6f);

        /// <summary>接过操作，主角自己走到树前站定。</summary>
        public void Begin()
        {
            var h = Game.I.player; h.BeginAct(); Walking = true; stand = new Vector2(boss.pos.x + standX, h.pos.y); float x = h.pos.x - stand.x; dir = x >= 0 ? 1 : -1; slide = Mathf.Abs(x) <= Brake; ready = 0;
            left = slide ? Mathf.Abs(x) : 9 + (Mathf.Abs(x) - Brake) / Speed; boss.FaceRight();
        }
        /// <summary>每个逻辑帧调用一次；站定、演完以后主角一直拿着小漩涡呼吸。</summary>
        public void Step()
        {
            var h = Game.I.player;
            if (Walking)
            {
                if (slide)      // 已经站在附近：把画笔放低，顺势挪到位
                {
                    if (ready < 8) { ready++; h.Act(stand + new Vector2(dir * left * (1 - Sm(ready, 0, 8)), 0), -1, clips.Clip("Gift_Ready"), ready - 1); return; }
                }
                else
                {
                    left -= 1;      // 还要跑几帧；最后 9 帧刹住，步子正好接上
                    if (left > 9) { h.Act(stand + new Vector2(dir * Speed * (left - 4.5f), 0), (int)-dir, Game.I.lib.Clip("Hero_Run"), Mathf.Repeat(8 - left, 24)); return; }
                    if (left > 0) { h.Act(stand + new Vector2(dir * Speed * left * left / 18, 0), (int)-dir, clips.Clip("Gift_Stop"), 9 - left); return; }
                }
                Walking = false;
            }
            T++; int t = T, k = t < Length + Loop ? t : Length + Loop + (t - Length) % Loop;
            if (t < Length) h.Act(stand, -1, clips.Clip("Gift_Take"), t); else if (t < Length + Loop) h.Act(stand, -1, clips.Clip("Gift_Keep"), t - Length); else h.Act(stand, -1, clips.Clip("Gift_Hold"), (t - Length) % Loop);
            if (t <= Length) boss.Give(t);
            if (t == Shine) Sfx.Play("Star", .5f); if (t == Leave) Sfx.Play("Gust", .4f); if (t == Land) Sfx.Play("Power", .7f);

            // 从树心浮出来 → 飘到爪子里 → 落到主角手上
            Vector2 a = boss.Heart, c = boss.Claw, hand = stand + new Vector2(-d.x[k], d.y[k]); float s = Sm(t, Shine, Out), q = Sm(t, Out, Caught), w = Sm(t, Leave, Land + 4), arc = Mathf.Sin(Mathf.PI * q); pPrev = t == 0 ? a : p;
            p = Vector2.Lerp(a + (c - a) * q + new Vector2(.25f, .35f) * arc, hand, w) + Vector2.up * (.035f * Mathf.Lerp(1, .5f, w) * Mathf.Sin(2 * Mathf.PI * t / 72)); r = R * s * (1 + (q < 1 ? .35f * arc : 0));
            if (t == 0) for (int i = 0; i < past.Length; i++) past[i] = p; for (int i = past.Length - 1; i > 0; i--) past[i] = past[i - 1]; past[0] = p;
        }
        /// <summary>主角换到画的前面时，小漩涡跟着换。</summary>
        public void Draw(float a)
        {
            bool on = T >= 0 && r > .02f; item.enabled = on; if (T < 0) return; int o = Game.I.player.body.sortingOrder; var at = Vector2.Lerp(pPrev, p, a); float t = T, W = R + (r - R);
            item.sortingOrder = o + 3; item.transform.position = at; item.transform.localScale = Vector3.one * (W / R); item.transform.rotation = Quaternion.Euler(0, 0, -2.5f * (t + a)); Vector2 me = transform.position, q = at - me;
            // 叶子间透出来的光：一圈短厚的浅蓝笔触往外推
            float k = on ? Sm(t, Shine, Out + 10) * (1 - Sm(t, Out + 10, Out + 40)) : 0;
            for (int i = 0; i < 13; i++) { if (!rays[i].Tint(1, k > .02f ? k : 0)) continue; float g = i * 2 * Mathf.PI / 13 + d.turn[i] + t * .01f, b = r * 1.25f + .12f + .10f * Mathf.Sin(t * .12f + i), l = d.reach[i] * k; var u = new Vector2(Mathf.Cos(g), Mathf.Sin(g)); rays[i].Ribbon(z => q + u * (b + l * z), z => .040f * Bow(.12f, .95f, z)); }
            float v = (past[0] - past[1]).magnitude; if (tail.Tint(1, on && t > Out + 4 && t < Length ? Mathf.Clamp01((v - .012f) / .02f) * .9f : 0)) { tail.Order = o + 2; tail.Ribbon(z => past[Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(15, 2, z)), 0, 16)] - me, z => r * .42f * Mathf.Lerp(.08f, .95f, z)); }
            // 落到手里带起的一小阵风，在主角身后
            float e = (t - Land) / 26f; for (int i = 0; i < 3; i++) { if (!gust[i].Tint(1, e > 0 && e < 1 ? Mathf.Sin(Mathf.PI * Mathf.Min(1, e + .12f)) * .95f : 0)) continue; gust[i].Order = o - 1; float g = i * 2.1f - .11f * t, n = 1.25f * (1 - .4f * e), f = r * (1.35f + 1.5f * e); gust[i].Ribbon(z => q + new Vector2(f * Mathf.Cos(g + n * z), f * .9f * Mathf.Sin(g + n * z)), z => .050f * (1 - .6f * e) * Bow(.06f, .94f, z)); }
        }
    }
}
