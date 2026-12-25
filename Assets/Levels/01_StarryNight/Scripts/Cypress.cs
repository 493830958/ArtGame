using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>Boss 丝柏。三个阶段：扎根、燃烧、紧抱。时序照动作草图的对打预览，数值见关卡方案第 8 节。
    /// 位置都以树干底部中央为原点；side 为 1 表示主角在右边。招式写成一步一帧的协程，由逻辑帧推进。</summary>
    public class Cypress : LevelGoal
    {
        public enum State { Waiting, Fighting, Freed, Cleared }
        [Header("数值")] public int maxHp = 60; public float suction = 4f; public int barkDamage = 1;
        [Header("场地（世界坐标）")] public float left = -62, right = -38; public Vector2 cam = new Vector2(-50, 5.2f); public float camSize = 6.75f; public Solid[] walls; public Solid trunk;
        [Header("素材")] public TextAsset poseData; public WarpMesh body, halfL, halfR, armR, armL; public SpriteRenderer hollow, core, handR, handL; public SpriteRenderer[] stars, vines, starGlow; public Sprite starDim, starLit, coreNormal, coreHit, bladeLit, bladeDull; public Sprite[] rootSprites, bodySkins, armRSkins, armLSkins, halfLSkins, halfRSkins; public SpriteRenderer sweep;
        public BossPart[] parts; public AirCurrent updraft, suck; public MainStar star; public SpriteRenderer freeStar; public GameObject bar; public Transform barFill;

        public State Current { get; private set; }
        public override bool Cleared => Current == State.Cleared;
        public int Hp { get; private set; }
        public int Phase { get; private set; } = 1;
        /// <summary>破绽：手爪卡住、树冠可及或树心露出。</summary>
        public bool Exposed { get; private set; }
        public bool CoreOpen { get; private set; }
        public string Move { get; private set; } = "";
        public int Side => side;
        public System.Action<int> onPhase; public System.Action onStart, onReset, onFreed;

        static readonly float[] RootX = { 3, 5, 7, 9, 11 }, RootH = { 1.7f, 2f, 2.2f, 2f, 1.7f }, BladeX = { 3.6f, 5.8f, 8f, 10.2f };
        static readonly Vector3[] StarAt = { new Vector3(-.20f, 4.5f, .42f), new Vector3(.68f, 3f, .34f), new Vector3(-.78f, 2.55f, .31f), new Vector3(.20f, 1.55f, .29f), new Vector3(.03f, 6f, .27f) };
        Dictionary<string, BossPose> poses; BossPose from, to, now; int mixT, mixN = 1, t, side = 1, hitT, lastHit = -99, skin = -1, round, sweepT = 99; float ph, phaseSpeed = .075f, sideK = 1, litK, calm, treeAlpha = 1; bool introDone, wantOpen, hugging; float lastPlayerX;
        Stack<IEnumerator> seq = new Stack<IEnumerator>(); readonly Curve cR = new Curve(), cL = new Curve(); Vector2[] pR, pL;

        void Awake() { poses = BossPose.Load(poseData); now = poses["呼吸 · 一"].Copy(); from = now.Copy(); to = poses["呼吸 · 一"]; pR = new Vector2[now.R.Length / 2]; pL = new Vector2[now.L.Length / 2]; Hp = maxHp; }
        void Start() { foreach (var p in parts) p.boss = this; SetWalls(false); updraft.on = suck.on = false; bar.SetActive(false); freeStar.enabled = false; Draw(); }
        void SetWalls(bool on) { foreach (var w in walls) w.gameObject.SetActive(on); }
        void Pose(string n, int trans) { from = now.Copy(); to = poses[n]; mixT = 0; mixN = Mathf.Max(1, trans); }
        Vector2 W(float x, float y) => pos + new Vector2(x * side, y);
        float PlayerX => (Game.I.player.pos.x - pos.x) * side;
        /// <summary>姿势参数把标准坐标映到当前树形。</summary>
        Vector2 M(float x, float y) => new Vector2(x * now.w / 5.2f + now.lean * sideK * now.h * Mathf.Pow(Mathf.Max(0, y) / 7.4f, 1.7f), y * now.h / 7.4f);

        // ---------------------------------------------------------------- 推进
        public override void Tick()
        {
            t++; if (hitT > 0) hitT--; if (mixT < mixN) mixT++; now.Mix(from, to, mixT / (float)mixN); ph += phaseSpeed; sweepT++;
            sideK = Mathf.MoveTowards(sideK, side, 1 / 12f); litK = Mathf.MoveTowards(litK, now.lit != 0 ? 1 : 0, 1 / 8f);
            var p = Game.I.player;
            switch (Current)
            {
                case State.Waiting:
                    phaseSpeed = .075f; if (t % 80 == 1) Pose(t % 160 == 1 ? "呼吸 · 一" : "呼吸 · 二", 40);
                    if (p.pos.x < right - 1.5f && p.pos.x > left && p.pos.y < pos.y + 6 && p.Grounded) Begin();
                    break;
                case State.Fighting:
                    PassThrough(p); if (seq.Count > 0) Advance(); lastPlayerX = p.pos.x; KeepOut(p); break;
                case State.Freed: if (seq.Count > 0) Advance(); break;
            }
        }
        void Advance() { while (seq.Count > 0) { var e = seq.Peek(); if (!e.MoveNext()) { if (seq.Count > 0 && seq.Peek() == e) seq.Pop(); continue; } if (e.Current is IEnumerator c) { seq.Push(c); continue; } return; } }
        void Run(IEnumerator e) { seq.Clear(); seq.Push(e); }
        static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }

        void Begin()
        {
            Current = State.Fighting; Hp = maxHp; Phase = 1; round = 0; SetWalls(true); Game.I.cam.Lock(cam, camSize); bar.SetActive(true); lastPlayerX = Game.I.player.pos.x; side = 1; onStart?.Invoke(); Run(Fight());
        }

        /// <summary>树干挡人；旋风冲刺在第三阶段穿过中心，就会让它松手露出树心。</summary>
        void PassThrough(Player p)
        {
            bool crossed = (lastPlayerX - pos.x) * (p.pos.x - pos.x) < 0; if (crossed && p.Whirling && Phase == 3 && !CoreOpen && !wantOpen) { wantOpen = true; Run(Open()); }
        }
        void KeepOut(Player p) { bool solid = !CoreOpen; if (trunk.gameObject.activeSelf != solid) { trunk.gameObject.SetActive(solid); if (solid && !p.Whirling && Mathf.Abs(p.pos.x - pos.x) < 1.95f && p.pos.y < pos.y + 5) p.pos.x = pos.x + (p.pos.x >= pos.x ? 1.95f : -1.95f); } }
        void FacePlayer() { side = Game.I.player.pos.x >= pos.x ? 1 : -1; }

        // ---------------------------------------------------------------- 招式
        IEnumerator Fight()
        {
            Sfx.Play("Roar"); Game.I.cam.Shake(.1f, 30); Pose("呼吸 · 二", 20); yield return Wait(introDone ? 30 : 70); introDone = true;
            while (Phase == 1)
            {
                FacePlayer(); int k = round++; if (k == 0) yield return Roots(36); else if (k == 1) yield return Sweep(); else { bool combo = k >= 4; yield return Roots(combo ? 6 : 30); yield return Sweep(); }
            }
        }
        /// <summary>一段招式结束后，血量够低就换阶段。</summary>
        bool NextPhase() { int want = Hp <= 0 ? 4 : Hp <= maxHp / 3 ? 3 : Hp <= maxHp * 2 / 3 ? 2 : 1; if (want <= Phase || want > 3) return false; Phase = want; round = 0; Exposed = CoreOpen = false; updraft.on = suck.on = false; Run(want == 2 ? Burn() : Hug()); return true; }

        IEnumerator Roots(int rest)
        {
            Move = "树根"; Pose("扎枝", 14); Sfx.Play("Tell"); yield return Wait(14); Pose("地面亮起", 12);
            float shift = PlayerX < 2.9f ? -1.1f : 0;                     // 贴着树干站也躲不开
            for (int i = 0; i < 5; i++) { float x = RootX[i] + shift; if (pos.x + x * side > left && pos.x + x * side < right + .5f) BossRoot.Spawn(this, W(x, 0).x, RootH[i], i); if (i == 2) Pose("树根依次刺出", 8); yield return Wait(10); }
            yield return Wait(26); Pose("呼吸 · 一", 24); Move = ""; yield return Wait(rest);
        }
        IEnumerator Sweep()
        {
            FacePlayer(); Move = "横扫"; Pose("收臂", 14); Sfx.Play("Tell"); yield return Wait(14); Pose("蓄满", 14); yield return Wait(22); Pose("横扫 · 起", 4); yield return Wait(4); Pose("横扫", 4); Sfx.Play("Sweep"); sweepT = 0; bool hit = false; var p = Game.I.player;
            for (int i = 0; i < 12; i++) { float reach = Mathf.Lerp(2.8f, 6.8f, i / 8f), x = PlayerX; if (!hit && x > 0 && x < reach && p.pos.y < pos.y + 1.2f) hit = p.TakeDamage(1, side); if (i == 4) Pose("横扫 · 卡住", 4); yield return null; }
            Game.I.cam.Shake(.12f, 9); Sfx.Play("Crash", .6f); Exposed = true; yield return Wait(34); Pose("挣扎", 14); yield return Wait(30); Pose("横扫 · 卡住", 14); yield return Wait(56); Exposed = false; Pose("拔出", 14); yield return Wait(18); Pose("呼吸 · 一", 20); Move = ""; yield return Wait(26);
        }

        void EnterPhase(int n) { Sfx.Play("Roar"); Game.I.cam.Shake(.16f, 26); Game.I.player.Heal(1); Fx.Burst(pos + Vector2.up * 4, 16, 1.2f, false); onPhase?.Invoke(n); }

        IEnumerator Burn()
        {
            EnterPhase(2); Move = ""; Pose("收紧", 20); yield return Wait(24); Pose("拉高", 16); yield return Wait(20); phaseSpeed = .13f; Pose("燃烧 · 一", 16); yield return Wait(40);
            while (true)
            {
                FacePlayer(); int k = round++; float off = k == 0 ? 0 : new[] { -.9f, .7f, 0f }[k % 3]; int gap = new[] { 1, 2, 1, 2 }[k % 4];
                Move = "叶刃"; Pose("抖动树冠", 14); Sfx.Play("Tell"); for (int i = 0; i < 4; i++) BossBlade.Spawn(this, W(1.6f + .5f * i, 8.6f + .35f * i), W(BladeX[i] + off, 0).x, i, 30, 60);
                yield return Wait(30); Pose("叶刃悬停", 14); yield return Wait(30); Pose("叶刃落下", 16); yield return Wait(36); Pose("叶刃插地", 14); yield return Wait(20);
                Move = "气流"; updraft.MoveTo(W(BladeX[gap] + off, 4.1f)); updraft.on = true; Exposed = true; Sfx.Play("Gust"); Pose("气流涌出", 10); yield return Wait(180); updraft.on = false; yield return Wait(40); Exposed = false; Pose("重新燃起", 24); Move = ""; yield return Wait(34);
                if (k >= 1) yield return Roots(24);         // 单独用过以后再组合
            }
        }

        IEnumerator Hug()
        {
            EnterPhase(3); Game.I.player.FillPaint(3); phaseSpeed = .075f; Pose("矮下身", 20); yield return Wait(50);
            yield return HugLoop();
        }
        IEnumerator HugLoop()
        {
            var p = Game.I.player;
            while (true)
            {
                FacePlayer(); Move = "吸"; p.FillPaint(1); Pose("张开双臂", 18); Sfx.Play("Tell"); yield return Wait(36); suck.MoveTo(W(8.2f, 2.4f)); suck.velocity = new Vector2(-suction * side, 0); suck.on = true; Sfx.Play("Gust");
                for (int i = 0; i < 150; i++)
                {
                    if (i % 50 == 0) Pose(i % 100 == 0 ? "吸 · 一" : "吸 · 二", 20); if (i % 50 == 6) { float x = Mathf.Clamp(PlayerX - 2, 2.2f, 13); BossRoot.Spawn(this, W(x, 0).x, 2.1f, i / 50); }
                    yield return null;
                }
                suck.on = false; Move = "抱紧"; Pose("抱紧前", 14); Sfx.Play("Tell"); yield return Wait(20); Pose("抱紧", 8); bool hit = false; Sfx.Play("Sweep", .8f);
                for (int i = 0; i < 8; i++) { if (!hit && Mathf.Abs(p.pos.x - pos.x) < 3.8f && p.pos.y < pos.y + 4f) hit = p.TakeDamage(1, p.pos.x >= pos.x ? 1 : -1); yield return null; }
                yield return Wait(24); Pose("矮下身", 20); Move = ""; p.FillPaint(1); yield return Wait(70);
            }
        }
        IEnumerator Open()
        {
            Move = "树心"; suck.on = false; hitT = 17; Game.I.cam.Shake(.2f, 14); Sfx.Play("Break"); Pose("旋风冲刺穿过", 8); yield return Wait(17); Pose("树干裂开", 10); CoreOpen = Exposed = true; yield return Wait(14);
            Pose("露出树心", 20); yield return Wait(180); Pose("合上", 24); yield return Wait(16); CoreOpen = Exposed = wantOpen = false; yield return Wait(10); FacePlayer(); Pose("矮下身", 20); yield return Wait(40); yield return HugLoop();
        }

        // ---------------------------------------------------------------- 受伤
        public Rect PartRect(BossPart.Kind k)
        {
            var none = new Rect(-9999, -9999, 0, 0); if (Current != State.Fighting) return none;
            switch (k)
            {
                case BossPart.Kind.Trunk: return CoreOpen ? none : new Rect(pos.x - 1.7f, pos.y, 3.4f, 5.2f);
                case BossPart.Kind.Hand: if (Phase != 1 || !Exposed) return none; var h = pos + new Vector2(now.R[8] * sideK, now.R[9]); return new Rect(h.x - (side > 0 ? 2.4f : .9f), pos.y, 3.3f, 1.6f);
                case BossPart.Kind.Crown: if (Phase != 2) return none; var c = pos + M(.1f, 5.6f); return new Rect(c.x - 1.35f, c.y - 1.5f, 2.7f, 3f);
                default: return CoreOpen ? new Rect(pos.x - 1.1f, pos.y + .4f, 2.2f, 2.9f) : none;
            }
        }
        public bool Damage(BossPart.Kind k, int dmg, HitKind how)
        {
            if (Current != State.Fighting || Game.I.TickCount - lastHit < 5) return false; lastHit = Game.I.TickCount;       // 一次挥击碰到两个部位只算一次
            if (k == BossPart.Kind.Crown) dmg *= 2;
            else if (k == BossPart.Kind.Trunk && (Phase == 3 || !Exposed)) dmg = Mathf.Min(dmg, how == HitKind.Melee ? barkDamage : 2);
            Hp = Mathf.Max(0, Hp - dmg); hitT = 8; var r = PartRect(k); Fx.Burst(new Vector2(Mathf.Clamp(Game.I.player.pos.x, r.xMin, r.xMax), Mathf.Clamp(Game.I.player.pos.y + 1, r.yMin, r.yMax)), 5, .6f);
            if (Hp <= 0) { Defeat(); return true; }
            NextPhase(); return true;
        }

        void Defeat() { Current = State.Freed; Exposed = CoreOpen = false; suck.on = updraft.on = false; Clear(); bar.SetActive(false); Move = ""; Game.I.HitStop(14); Game.I.cam.Shake(.2f, 30); Sfx.Play("Break"); trunk.gameObject.SetActive(false); onFreed?.Invoke(); Run(Free()); }
        void Clear() { for (int i = All.Count - 1; i >= 0; i--) if (i < All.Count && (All[i] is BossRoot || All[i] is BossBlade)) { var g = All[i].gameObject; g.SetActive(false); Destroy(g); } }

        /// <summary>击败不碎裂：松开枝条，星光飞回天上，变回原画里的丝柏。</summary>
        IEnumerator Free()
        {
            phaseSpeed = .045f; calm = 1; Pose("松开枝条", 30); yield return Wait(40); Pose("星光飞起", 50); Sfx.Play("Star");
            var at = new Vector2[5]; for (int i = 0; i < 5; i++) at[i] = pos + M(StarAt[i].x, StarAt[i].y); var fly = new SpriteRenderer[5]; for (int i = 0; i < 5; i++) { fly[i] = Fx.Make("飞回天上的星光", freeStar.sprite, at[i], 14, Game.I.lib.actor); stars[i].enabled = vines[i].enabled = starGlow[i].enabled = false; }
            for (int k = 0; k < 90; k++) { for (int i = 0; i < 5; i++) { float q = Mathf.Max(0, k / 80f * 1.35f - i * .08f); fly[i].transform.position = at[i] + new Vector2((.25f + i * .42f) * q, q * q * 7f + q * .6f); fly[i].transform.localScale = Vector3.one * (.45f + .1f * Mathf.Sin(k * .3f + i)); fly[i].color = new Color(1, 1, 1, Mathf.Clamp01((1.3f - q) * 3)); } yield return null; }
            foreach (var f in fly) Destroy(f.gameObject);
            star.Light(); Pose("枝条收回", 44); yield return Wait(50); Pose("安静的丝柏", 40); yield return Wait(130);
            SetWalls(false); walls[0].gameObject.SetActive(true); Current = State.Cleared;
        }

        public override void ResetFight()
        {
            if (Current != State.Fighting) return;
            seq.Clear(); Clear(); updraft.on = suck.on = false; Exposed = CoreOpen = wantOpen = false; SetWalls(false); Game.I.cam.Unlock(); bar.SetActive(false); Hp = maxHp; Phase = 1; side = 1; t = 0; phaseSpeed = .075f; Move = ""; trunk.gameObject.SetActive(true); Pose("呼吸 · 一", 1); Current = State.Waiting; onReset?.Invoke();
        }

        /// <summary>测试用：把血量压到某个值，看阶段切换。</summary>
        public void DebugHp(int hp) { Hp = hp + 1; lastHit = -99; Damage(BossPart.Kind.Trunk, 1, HitKind.Melee); }
        /// <summary>结尾画面里，真实的树淡出，换成画里的树。</summary>
        public void FadeTree(float a) { treeAlpha = a; body.Fade(a); armR.Fade(a); armL.Fade(a); if (a <= 0) { body.Visible = armR.Visible = armL.Visible = false; } }

        // ---------------------------------------------------------------- 画面
        public override void Sync(float a) { Draw(); }
        void Draw()
        {
            int s = calm > 0 ? 2 : hitT > 0 ? 1 : 0; if (s != skin) { skin = s; body.Show(bodySkins[s]); armR.Show(armRSkins[s]); armL.Show(armLSkins[s]); int h = Mathf.Min(s, 1); halfL.Show(halfLSkins[h]); halfR.Show(halfRSkins[h]); core.sprite = s == 1 ? coreHit : coreNormal; }
            bool open = now.split > .02f; float sp = now.split; if (treeAlpha > 0) body.Visible = !open; halfL.Visible = halfR.Visible = hollow.enabled = core.enabled = open;
            Vector2 Sway(Vector2 q, float k) { float u = Mathf.Max(0, q.y) / 7.4f; return new Vector2(now.amp * k * u * Mathf.Sin(q.y * .85f - ph) + now.amp * .05f * u * Mathf.Sin(q.x * 2 + ph * 1.7f), 0); }
            if (!open) body.Warp(q => M(q.x, q.y) + (q.y < 0 ? new Vector2(0, q.y * (1 - now.h / 7.4f)) : Vector2.zero) + Sway(q, .20f));
            else
            {
                float o = 1.0f + 1.15f * sp, ln = .13f * sp; halfL.Warp(q => new Vector2(q.x - o - ln * Mathf.Max(0, q.y) * Mathf.Max(0, q.y) / 7.4f, q.y * now.h / 7.4f) + Sway(q, .14f)); halfR.Warp(q => new Vector2(q.x + o + ln * Mathf.Max(0, q.y) * Mathf.Max(0, q.y) / 7.4f, q.y * now.h / 7.4f) + Sway(q, .14f));
                hollow.transform.localScale = new Vector3((.35f + 1.5f * sp) / 1.85f, now.h / 7.4f, 1); core.transform.localPosition = M(0, 1.95f); core.transform.localScale = Vector3.one * (.30f + .46f * sp) / .76f * (1 + .04f * Mathf.Sin(t * .15f)); core.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Floor(t / 7.5f) * 5);
            }
            Arm(armR, cR, pR, now.R, 6.8f); Arm(armL, cL, pL, now.L, 5.4f); int ord = now.front ? 3 : -3; armR.Order = ord; armL.Order = ord - 1;
            handR.enabled = now.hand >= 1; handL.enabled = now.hand >= 2; Color y = new Color(1, .82f, .2f, .75f * litK); handR.transform.localPosition = pR[pR.Length - 1]; handL.transform.localPosition = pL[pL.Length - 1]; handR.color = handL.color = y;
            bool tied = !open && calm == 0;
            for (int i = 0; i < 5; i++) { var p = M(StarAt[i].x, StarAt[i].y) + Sway(StarAt[i], .20f); bool lit = (now.lit & 1 << i) != 0 && Current == State.Fighting; stars[i].enabled = vines[i].enabled = tied; starGlow[i].enabled = tied && lit; stars[i].sprite = lit ? starLit : starDim; stars[i].transform.localPosition = vines[i].transform.localPosition = starGlow[i].transform.localPosition = p; starGlow[i].color = y; float k = StarAt[i].z / .42f; stars[i].transform.localScale = Vector3.one * k * (lit ? 1.12f : 1); vines[i].transform.localScale = Vector3.one * k; }
            sweep.enabled = sweepT < 14; if (sweep.enabled) { sweep.flipX = side < 0; sweep.transform.localPosition = new Vector3(2.2f * side, .05f); sweep.transform.localScale = new Vector3(Mathf.Clamp01(sweepT / 7f + .2f), 1, 1); sweep.color = new Color(1, 1, 1, sweepT < 8 ? .9f : .9f * (14 - sweepT) / 6f); }
            if (bar.activeSelf) barFill.localScale = new Vector3(Mathf.MoveTowards(barFill.localScale.x, Hp / (float)maxHp, .01f), 1, 1);
        }
        void Arm(WarpMesh m, Curve c, Vector2[] p, float[] f, float len)
        {
            if (now.aw < .08f || treeAlpha <= 0) { m.Visible = false; return; }
            m.Visible = true; for (int i = 0; i < p.Length; i++) { float u = i / (float)(p.Length - 1); p[i] = new Vector2(f[i * 2] * sideK + .06f * u * Mathf.Sin(ph * 1.3f + i), Mathf.Max(.1f, f[i * 2 + 1] + .10f * u * Mathf.Sin(ph + i * .8f))); }
            c.Set(p); float k = c.Length / len, aw = now.aw, sg = sideK >= 0 ? 1 : -1; m.Warp(q => { c.At(q.x * k, out var o, out var d); var r = o + new Vector2(-d.y, d.x) * q.y * aw * sg; return new Vector2(r.x, Mathf.Max(0.02f, r.y)); });
        }
    }
}
