using System;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>丝柏的画面。变形公式和画的先后照定稿程序 概念图/丝柏标准/tree.py，部件由 export_cypress.py 导出。只管画，不影响招式和判定。
    /// 三张一组的图依次是：平时、受击、平静。</summary>
    public class CypressView : MonoBehaviour
    {
        [Serializable] class Rig { public float[] slim; public float tailR, tailL; }
        public TextAsset rigData; public Material material;
        [Header("树身和手臂")] public Sprite[] body, halfL, halfR, armR, armL, vine, starVine;
        [Header("星和树心")] public Sprite hollow, starDim, starGold, ring, halo; public Sprite[] core, rays;
        [Header("厚颜料笔触")] public Sprite gold, air, trail;

        /// <summary>从丝柏身上飞走的星，0 起；小于 0 表示还缠着。</summary>
        [NonSerialized] public float freed = -1;
        [NonSerialized] public int sweepT = 99; [NonSerialized] public float alpha = 1;
        static readonly Vector3[] StarAt = Cypress.StarAt; const float CoreY = 1.95f;
        // 缠在树身上的三根长枝条，坐标是没有摆动时的树身坐标
        static readonly Vector2[][] Vines = { new[] { V(-2.5f, 2.10f), V(-1.3f, 1.84f), V(.6f, .98f), V(2.4f, .50f) }, new[] { V(2.1f, 4.20f), V(.9f, 3.92f), V(-.6f, 3.42f), V(-2.2f, 3.34f) }, new[] { V(-1.35f, 5.72f), V(-.3f, 5.46f), V(1.2f, 4.95f) } };
        static readonly Vector2[] HoleVine = { V(1f, 1.5f), V(3.4f, 3f), V(4.3f, 4.6f) };
        static readonly float[,] Gusts = { { .7f, 0, 2.6f }, { 1.7f, .35f, 3.2f }, { 2.7f, .7f, 2.8f }, { 3.7f, .15f, 3f }, { 1.2f, .55f, 2.4f }, { 4.6f, .45f, 2.6f }, { 5.4f, .8f, 2.8f } };

        Rig rig; WarpMesh main, mainCalm, hl, hr, hlCalm, hrCalm, hole; readonly WarpMesh[] back = new WarpMesh[3], limb = new WarpMesh[2], limbCalm = new WarpMesh[2], vines = new WarpMesh[3], holeVines = new WarpMesh[3], swing = new WarpMesh[2], lift = new WarpMesh[15], curl = new WarpMesh[3], gust = new WarpMesh[7], tails = new WarpMesh[5];
        SpriteRenderer coreR, raysR; readonly SpriteRenderer[] dim = new SpriteRenderer[5], lit = new SpriteRenderer[5], rings = new SpriteRenderer[5], tie = new SpriteRenderer[5], halos = new SpriteRenderer[2];
        readonly Curve[] arm = { new Curve(), new Curve() }, path = { new Curve(), new Curve(), new Curve() }; readonly float[] litK = new float[5], handK = new float[2]; float calmK, tieK = 1, upK, upT, suckK, t; Vector2[] pts = new Vector2[5];
        BossPose K; float ph, sk;      // 当前姿势、摆动的相位、朝向（1 朝右，−1 朝左）
        static Vector2 V(float x, float y) => new Vector2(x, y);

        void Awake()
        {
            rig = JsonUtility.FromJson<Rig>(rigData.text); WarpMesh M(string n, Sprite s, int nx, int ny, int o, bool f = false) => WarpMesh.Make(transform, n, s, nx, ny, o, material, f); SpriteRenderer S(string n, Sprite s, int o) { var r = Fx.Make(n, s, transform.position, o, material); r.transform.SetParent(transform, true); return r; }
            for (int i = 0; i < 2; i++) { halos[i] = S("手边的预兆" + i, halo, -45); limb[i] = M("手臂" + i, (i == 0 ? armR : armL)[0], 44, 5, -42 - i); limbCalm[i] = M("手臂（平静）" + i, (i == 0 ? armR : armL)[2], 44, 5, -42 - i); }
            hole = M("树洞", hollow, 4, 8, -40); for (int i = 0; i < 3; i++) holeVines[i] = M("树洞里的枝条" + i, vine[0], 8, 2, -39); raysR = S("树心的光芒", rays[0], -38); coreR = S("树心", core[0], -37);
            hl = M("左半", halfL[0], 6, 18, -36); hlCalm = M("左半（平静）", halfL[2], 6, 18, -36); hr = M("右半", halfR[0], 6, 18, -35); hrCalm = M("右半（平静）", halfR[2], 6, 18, -35);
            for (int i = 0; i < 3; i++) { back[i] = M("衬底" + i, body[0], 8, 18, -34 + i, i != 1); vines[i] = M("长枝条" + i, vine[0], 17, 2, -28); }
            main = M("树身", body[0], 8, 18, -30); mainCalm = M("树身（平静）", body[2], 8, 18, -29);
            for (int i = 0; i < 5; i++) { rings[i] = S("星的光圈" + i, ring, -24); dim[i] = S("暗淡的星" + i, starDim, -23); lit[i] = S("亮起的星" + i, starGold, -22); tie[i] = S("缠住星的枝条" + i, starVine[0], -21); tails[i] = M("星光的尾巴" + i, trail, 8, 2, 13); }
            for (int i = 0; i < 2; i++) swing[i] = M("横扫" + i, gold, 23, 2, 9);
            for (int i = 0; i < 15; i++) lift[i] = M("上升气流" + i, air, 25, 2, -46); for (int i = 0; i < 3; i++) curl[i] = M("气流的卷" + i, air, 19, 2, -46); for (int i = 0; i < 7; i++) gust[i] = M("吸力" + i, air, 11, 2, -46);
        }

        // ---------------------------------------------------------------- 逻辑帧：只推进渐变
        public void Step(BossPose k, bool calm, bool fighting, bool up, bool suck)
        {
            t++; for (int i = 0; i < 5; i++) litK[i] = Mathf.MoveTowards(litK[i], fighting && (k.lit & 1 << i) != 0 ? 1 : 0, 1 / 8f); for (int i = 0; i < 2; i++) handK[i] = Mathf.MoveTowards(handK[i], k.hand > i ? 1 : 0, 1 / 8f);
            calmK = calm ? Mathf.MoveTowards(calmK, 1, 1 / 30f) : 0; tieK = freed >= 0 ? Mathf.MoveTowards(tieK, 0, 1 / 50f) : 1; if (up && upK <= 0) upT = 0; upT++; upK = Mathf.MoveTowards(upK, up ? 1 : 0, 1 / 18f); suckK = Mathf.MoveTowards(suckK, suck ? 1 : 0, 1 / 8f); sweepT++;
        }

        // ---------------------------------------------------------------- 画
        /// <summary>树身的摆动：底部不动，越往上摆得越大；缠着的星和枝条跟着走。</summary>
        Vector2 Warp(float x, float y, float p) { float v = Mathf.Max(0, y) / 7.4f; return new Vector2(x * K.w / 5.2f + K.lean * sk * K.h * Mathf.Pow(v, 1.7f) + .26f * K.amp * v * Mathf.Sin(5 * v - p), v * K.h); }
        float Slim(float v) { float k = Mathf.Clamp01(v) * (rig.slim.Length - 1); int i = Mathf.Min((int)k, rig.slim.Length - 2); return Mathf.Lerp(rig.slim[i], rig.slim[i + 1], k - i); }
        /// <summary>把整片树身贴到摆动的网格上；边上的火舌另外多晃一点。</summary>
        void Sheet(WarpMesh m, float u0, float u1, float lag, float top, float lean, float bulge, float leanK = 1)
        {
            float p = ph - lag, c = (u0 + u1) / 2; m.Map((u, v) =>
            {
                float X = c + (u0 + (u1 - u0) * u - c) * (1 + bulge * (Slim(v) - 1)) - .40f * bulge * v * v * v * v * v; var w = Warp(0, v * 7.4f * top, p); w.x -= (1 - leanK) * K.lean * sk * K.h * Mathf.Pow(v * top, 1.7f);
                return new Vector2(w.x + X + lean * K.h * Mathf.Pow(v, 1.7f) + .085f * K.amp * Mathf.Sin(7.5f * v + 3.2f * X - 1.7f * p) * Mathf.Pow(v, .7f), w.y + .05f * K.amp * Mathf.Sin(4 * X + p * 1.3f) * v);
            });
        }
        static void Place(SpriteRenderer r, Vector2 p, float scale, float deg, float a) { bool on = a > .004f; if (r.enabled != on) r.enabled = on; if (!on) return; r.transform.localPosition = p; r.transform.localScale = new Vector3(scale, scale, 1); r.transform.localRotation = Quaternion.Euler(0, 0, deg); r.color = new Color(1, 1, 1, Mathf.Min(1, a)); }
        static float Bow(float z) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(z));

        /// <summary>R、L 是画面上的两条手臂；up、pull 是两股气流相对树干的横向位置。</summary>
        public void Draw(BossPose pose, float[] R, float[] L, float phase, float face, bool hit, float upX)
        {
            K = pose; ph = phase; sk = face; int m = hit ? 1 : 0; float sp = K.split, whole = sp <= .02f ? 1 : Mathf.Clamp01((.30f - sp) / .26f), c = hit ? 0 : calmK, hw = K.w / 2 * 1.04f; bool open = sp > .02f;
            // 树身：三片深色衬底各晃各的，正面一片盖在上面
            for (int i = 0; i < 3; i++) { float a = i == 0 ? -.08f : i == 1 ? -1.04f : -.70f, b = i == 0 ? 1.04f : i == 1 ? .02f : .70f; back[i].Show(body[hit ? 1 : c > .5f ? 2 : 0]); if (back[i].Tint(i == 0 ? .64f : i == 1 ? .56f : .48f, whole * alpha)) Sheet(back[i], a * hw, b * hw, i == 0 ? 1.5f : i == 1 ? .8f : 2.1f, i == 0 ? .79f : i == 1 ? .68f : .97f, .035f * (a + b), 1); }
            main.Show(body[m]); if (main.Tint(1, c >= .99f ? 0 : whole * alpha)) Sheet(main, -hw * .95f, hw * .95f, 0, 1, 0, 1); if (mainCalm.Tint(1, c * whole * alpha)) Sheet(mainCalm, -hw * .95f, hw * .95f, 0, 1, 0, 1);
            Arm(0, R, hit, c); Arm(1, L, hit, c); Hole(open, sp, m); Tied(open, hit); Strokes(upX);
        }
        void Arm(int i, float[] f, bool hit, float c)
        {
            float a = K.aw < .10f ? 0 : alpha, sgn = i == 0 ? 1 : -1, aw = K.aw; int o = K.front ? -12 : -42; limb[i].Order = limbCalm[i].Order = o - i; limb[i].Show((i == 0 ? armR : armL)[hit ? 1 : 0]); bool x = limb[i].Tint(1, c >= .99f ? 0 : a), y = limbCalm[i].Tint(1, a * c);
            int n = f.Length / 2; if (pts.Length != n) pts = new Vector2[n]; float fr = Mathf.Clamp01((f[f.Length - 1] - .4f) / .8f), dx = Warp(0, Mathf.Min(f[1], 7) * 7.4f / K.h, ph).x;
            for (int j = 0; j < n; j++) { float u = j / (float)(n - 1); pts[j] = new Vector2(f[j * 2] * sk + dx * Mathf.Lerp(1, 0, u / .75f) + fr * .12f * u * Mathf.Sin(ph * 1.1f + u * 2.4f + (i == 0 ? 0 : 1.6f)), f[j * 2 + 1] + fr * .13f * u * Mathf.Cos(ph * .9f + u * 2)); }
            // 手边的预兆画在手的后面
            var q = pts[n - 1] - pts[n - 2]; Place(halos[i], pts[n - 1] - q.normalized * .6f, 1.25f, ph * .3f * Mathf.Rad2Deg, handK[i] * alpha); if (!x && !y) return;
            var cv = arm[i]; cv.Set(pts); float w = (i == 0 ? .72f : .66f) * aw * sgn * (sk >= 0 ? 1 : -1), tail = 1.45f * aw, tk = i == 0 ? rig.tailR : rig.tailL, len = cv.Length; if (tail > len * .6f) tail = len * .6f;
            // 爪子的长度固定，只有前面的枝条跟着伸缩
            Vector2 At(float u, float v) { cv.At(u < 1 - tk ? u / (1 - tk) * (len - tail) : len - tail + (u - 1 + tk) / tk * tail, out var p, out var d); return p + new Vector2(-d.y, d.x).normalized * w * (v * 2 - 1); }
            if (x) limb[i].Map(At); if (y) limbCalm[i].Map(At);
        }
        void Hole(bool open, float sp, int m)
        {
            float a = open ? alpha : 0, s = Mathf.Min(sp, 1.15f), g = .10f + 1.55f * s, H = K.h * .74f, b = K.w * .53f, side = a * Mathf.Clamp01((sp - .03f) / .14f), R = .30f + .46f * s;
            if (hole.Tint(1, a)) hole.Map((u, v) => new Vector2((u * 2 - 1) * g * 1.12f, v * H));
            for (int i = 0; i < 3; i++) { if (!holeVines[i].Tint(1, a)) continue; var q = HoleVine[i]; float r = g * 1.05f * Mathf.Min(1, 1.35f - q.x / 6.5f); holeVines[i].Ribbon(z => new Vector2((z * 2 - 1) * r, Mathf.Lerp(q.x, q.y, z) - .28f * (1 - (z * 2 - 1) * (z * 2 - 1))), z => .10f); }
            raysR.sprite = rays[m]; coreR.sprite = core[m]; Place(raysR, V(0, CoreY), R / .76f, ph * .12f * Mathf.Rad2Deg, a); Place(coreR, V(0, CoreY), R / .76f, ph * .25f * Mathf.Rad2Deg, a); hlCalm.Tint(1, 0); hrCalm.Tint(1, 0);
            for (int j = 0; j < 2; j++) { var h = j == 0 ? hl : hr; float d = j == 0 ? -1 : 1, i = d * 1.06f * s, o = i + d * b * (.99f - .06f * s); h.Show((j == 0 ? halfL : halfR)[m]); if (h.Tint(1, side)) Sheet(h, Mathf.Min(i, o), Mathf.Max(i, o), 0, j == 0 ? .98f : .93f, d * .075f * s, 0, .4f); }
        }
        void Tied(bool open, bool hit)
        {
            for (int i = 0; i < 3; i++)
            {
                vines[i].Show(vine[hit ? 1 : 0]); if (!vines[i].Tint(1, open ? 0 : tieK * alpha)) continue; var p = new Vector2[Vines[i].Length]; for (int j = 0; j < p.Length; j++) p[j] = Warp(Vines[i][j].x, Vines[i][j].y, ph);
                var cv = path[i]; cv.Set(p); vines[i].Ribbon(z => { cv.At(z * cv.Length, out var q, out _); return q; }, z => .13f);
            }
            for (int i = 0; i < 5; i++)
            {
                float R = StarAt[i].z, k = R / .42f, a = open ? 0 : alpha, f = hit ? 0 : litK[i]; Vector2 p = Warp(StarAt[i].x, StarAt[i].y, ph); tie[i].sprite = starVine[hit ? 1 : 0]; Place(tie[i], p, k, 0, freed < 0 ? a : 0); int o = freed < 0 ? 0 : 38; rings[i].sortingOrder = -24 + o; dim[i].sortingOrder = -23 + o; lit[i].sortingOrder = -22 + o;
                if (freed < 0) { tails[i].Tint(1, 0); Place(rings[i], p, R * 3.3f, ph * .2f * Mathf.Rad2Deg, f * a); Place(dim[i], p, k, 0, f < .99f ? a : 0); Place(lit[i], p, k, 0, f * a); continue; }
                // 星光离开枝条，飞回天上
                float q = Mathf.Max(0, freed * 1.35f - i * .08f); Vector2 b = p; Vector2 At(float z) => b + new Vector2((.25f + i * .42f) * z, z * z * (6.5f - .25f * b.y) + z * .6f); var h = At(q); float on = h.y < 13 ? alpha : 0; Place(rings[i], h, R * 3.3f, q * 1.2f * Mathf.Rad2Deg, on); Place(dim[i], h, k, 0, 0); Place(lit[i], h, k, 0, on);
                if (tails[i].Tint(1, q > .04f ? on : 0)) tails[i].Ribbon(z => At(Mathf.Max(0, q - .36f * (1 - z))), z => R * Mathf.Lerp(.05f, .85f, z));
            }
        }
        /// <summary>横扫的颜料、叶落后的上升气流、吸向树干的气流。</summary>
        void Strokes(float upX)
        {
            float d = sk >= 0 ? 1 : -1, c = Mathf.Lerp(2.9f, 6.7f, (sweepT + 1) / 8f), a = Mathf.Max(1.9f, c - 3.6f), f = Mathf.Clamp01((13 - sweepT) / 6f);
            for (int i = 0; i < 2; i++) { float h = i == 0 ? .26f : .66f, w = i == 0 ? .21f : .085f, z0 = i == 0 ? 0 : .30f; if (swing[i].Tint(1, f * (i == 0 ? 1 : .85f))) swing[i].Ribbon(z => { float q = z0 + (1 - z0) * z; return new Vector2((a + (c - a) * q) * d, Mathf.Max(h * (.30f + .70f * Mathf.Sin(Mathf.PI * Mathf.Pow(q, 1.2f) * .62f)), .05f)); }, z => w * d * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(z, .02f, .985f), 1.9f)), .8f)); }
            float top = 8.2f * Mathf.Min(1, upT / 16f);
            for (int n = 0; n < 15; n++)
            {
                if (!lift[n].Tint(1, upK * .92f)) continue; int i = n / 3, j = n % 3; float o = -.85f + 1.7f * i / 4, s = Mathf.Repeat(j / 3f + upT * .030f + i * .27f, 1), wd = i % 2 == 1 ? .13f : .085f;
                lift[n].Ribbon(u => { float z = s + .40f * u, y = Mathf.Min(z, 1.03f) * top; return new Vector2(upX + o * (1 - .18f * z) + .30f * Mathf.Sin(y * .95f - upT * .16f + i * .35f), y); }, u => { float z = s + .40f * u; return wd * Mathf.Pow(Bow(Mathf.Lerp(.03f, .97f, u)), .6f) * Mathf.Clamp01(Mathf.Min(z * 9, (1.02f - z) * 6)) + .001f; });
            }
            for (int j = 0; j < 3; j++) { float y = Mathf.Repeat(j / 3f + upT * .026f, 1) * top; if (curl[j].Tint(1, upK * Bow(y / top))) curl[j].Ribbon(u => { float q = u * 4.8f, r = .46f * (1 - q / 5.8f); return new Vector2(upX + (j % 2 == 0 ? .42f : -.42f) + r * Mathf.Cos(q + j), y + r * Mathf.Sin(q + j)); }, u => .070f * Mathf.Lerp(1, .25f, u)); }
            for (int i = 0; i < 7; i++) { float q = 1 - Mathf.Repeat(Gusts[i, 1] + t * .0288f, 1), x = 2.6f + 8.9f * q, y = Gusts[i, 0], l = Gusts[i, 2]; if (gust[i].Tint(1, suckK * Mathf.Min(1, Mathf.Min((1 - q) * 6, q * 5 + .1f)))) gust[i].Ribbon(u => { float z = 1 - u; return new Vector2((x + z * l) * d, y + .18f * Mathf.Sin(z * 5 + i) + z * .25f); }, u => .085f * d * Mathf.Pow(Mathf.Lerp(.15f, 1, u), .8f) * (1 - .5f * Mathf.Pow(u, 6))); }
        }
    }
}
