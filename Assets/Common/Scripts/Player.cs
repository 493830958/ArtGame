using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>主角。数值来自《第一关-星月夜-关卡方案.md》第 6 节；时长以 1/60 秒为单位。</summary>
    public class Player : Entity
    {
        public enum State { Wake, Normal, Attack, Dash, Cast, Hurt, Down, Whirl, Ride, Act }

        [Header("移动")]
        public float runSpeed = 7f;
        public float jumpHeight = 3.2f;
        public int riseTicks = 23, fallTicks = 19;
        public int coyoteTicks = 6, jumpBufferTicks = 7;
        public float shortHopCut = .45f, maxFall = 22f;
        [Header("冲刺")]
        public float dashDistance = 4.5f;
        public int dashTicks = 11, dashSafeTicks = 9, dashCooldown = 36;
        [Header("旋风冲刺")]
        public float whirlDistance = 8f;
        public int whirlTicks = 17, whirlFreeAt = 21, whirlDamage = 2;
        [Header("战斗")]
        public int maxHp = 5, maxPaint = 3, hitsPerPaint = 6;
        public int hurtSafeTicks = 60;
        public float hurtDistance = 1.2f;

        public SpriteRenderer body; [Tooltip("身后很淡的亮光，让深色衣服不陷进夜色")] public SpriteRenderer halo; const float HaloAlpha = .08f;
        public Vector2 size = new Vector2(.62f, 1.45f);
        [Tooltip("开场还没有画笔：只能走和跳")] public bool startBare;

        public State Current { get; private set; }
        public int Hp { get; private set; }
        public int Paint { get; private set; }
        public int PaintHits { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public float VelY => vel.y;
        public int ComboStage => stage;
        /// <summary>脚下的平台；站在山坡上时为空。</summary>
        public Solid Ground { get; private set; }
        public bool Bare { get; private set; }
        public bool HasWhirl { get; private set; }
        public bool Riding => Current == State.Ride;
        public Stream RidingOn => Riding ? stream : null;
        public float RideS => rideS;
        public float RideZoom => Riding ? stream.Zoom(rideS) : 0;
        public bool Whirling => Current == State.Whirl && t < whirlTicks || Riding && boost > 0;
        /// <summary>这一帧被外力推动的速度（例如 Boss 的吸力），每帧用完清零。</summary>
        [System.NonSerialized] public float push;
        /// <summary>挥出第一笔时触发。</summary>
        public System.Action onFirstStroke;
        public Rect HurtRect => new Rect(pos.x - .28f, pos.y + .05f, .56f, 1.4f);
        public bool Invincible => safe > 0 || Current == State.Down || Current == State.Wake || Current == State.Act || (Current == State.Dash && t < dashSafeTicks) || Whirling;

        ClipLibrary lib;
        SpriteAnim anim;
        MaterialPropertyBlock mpb;
        InputFrame inp;
        Vector2 vel;
        int t, stage, coyote, jumpBuf, atkBuf, dashBuf, castBuf, dashCd, safe, dropTicks, slowFall, landed = 99, airTicks;
        bool airDashed, jumping, hoverUsed, hovering, stroked; int whirlBuf, rideBlock, boost, groundTicks; float rideS, rideW, flingX; Stream stream, blocked;
        Vector2 safePos; Solid safeSolid; string tail; float airShown; bool airNew = true; int fading;
        string Hero(string n) => Bare ? n + "Bare" : n;
        readonly HashSet<IHittable> struck = new HashSet<IHittable>();

        static readonly int[] StageFrom = { 0, 3, 6 }, StageCount = { 3, 3, 4 }, StageActive = { 1, 4, 8 }, StageDamage = { 1, 1, 2 }, StageStop = { 2, 2, 5 }, StageLunge = { 6, 6, 15 };
        static readonly float[] StageMove = { .4f, .4f, .9f };

        float RiseTime => riseTicks / 60f;
        float FallTime => fallTicks / 60f;
        float JumpVel => 2 * jumpHeight / RiseTime;

        void Start()
        {
            lib = Game.I.lib; anim = new SpriteAnim(body); mpb = new MaterialPropertyBlock();
            Hp = maxHp; Grounded = true; Bare = startBare; safePos = pos; Enter(State.Wake);
        }

        /// <summary>捡起画笔。</summary>
        public void TakeBrush() { Bare = false; }
        /// <summary>获得旋风冲刺，并把颜料补满。</summary>
        public void LearnWhirl() { HasWhirl = true; FillPaint(maxPaint); }
        public void FillPaint(int to) { if (Paint < to) { Paint = Mathf.Min(maxPaint, to); Game.I.hud.PulsePaint(); } }
        public void Heal(int n) { Hp = Mathf.Min(maxHp, Hp + n); Game.I.hud.PulseHp(); }
        /// <summary>过场开始：不再接受操作，位置、朝向和动作都由剧情用 Act 逐帧给出。</summary>
        public void BeginAct() { Enter(State.Act); vel = Vector2.zero; flingX = 0; jumping = false; safe = 0; jumpBuf = atkBuf = dashBuf = castBuf = whirlBuf = 0; }
        /// <summary>过场里的一帧：站在哪里、朝哪边、整段动作放到第几帧。</summary>
        public void Act(Vector2 at, int facing, Clip c, float time) { pos = at; Facing = facing; anim.HoldAt(c, 0, time); }
        /// <summary>被弹开：向后退一小段，不受伤。</summary>
        public void Knock(float d) { Mover.Move(ref pos, size, new Vector2(d, 0)); }

        // ---------------------------------------------------------------- 输入缓冲
        public void ReadInput(InputFrame f)
        {
            if (Current == State.Act) { inp = default; return; }
            inp = f;
            if (f.jump) jumpBuf = jumpBufferTicks + 1;
            if (Bare) return;
            if (f.whirl) { if (HasWhirl) whirlBuf = 8; else dashBuf = 8; }
            if (f.attack) atkBuf = 10;
            if (f.dash) dashBuf = 8;
            if (f.cast) castBuf = 8;
        }

        // ---------------------------------------------------------------- 状态
        void Enter(State s)
        {
            Current = s; t = 0; tail = null; fading = 0; airNew = true; body.color = Color.white;
            switch (s)
            {
                case State.Wake: vel = Vector2.zero; flingX = 0; anim.Play(lib.Clip(Hero("Hero_Wake"))); break;
                case State.Dash:
                    dashBuf = 0; dashCd = dashCooldown; vel = Vector2.zero; flingX = 0; jumping = false; Sfx.Play("Dash");
                    if (!Grounded) airDashed = true;
                    if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
                    anim.Play(lib.Clip("Hero_Dash")); Fx.Stroke(this, "DashTrail", 9, () => !(Current == State.Dash && t < dashTicks));
                    break;
                case State.Cast:
                    castBuf = 0; vel.x = 0; if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
                    if (!Grounded) slowFall = 12;
                    anim.Play(lib.Clip("Hero_Cast"));
                    break;
                case State.Whirl:
                    whirlBuf = 0; dashCd = dashCooldown; vel = Vector2.zero; flingX = 0; jumping = false; struck.Clear();
                    if (!Grounded) airDashed = true;
                    if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
                    anim.Play(lib.Clip("Hero_Whirl")); Swirl(); Sfx.Play("Whirl");
                    break;
                case State.Hurt: anim.Play(lib.Clip("Hero_Hurt")); break;
                case State.Down: anim.Play(lib.Clip("Hero_Down")); break;
            }
        }

        /// <summary>绕着身体的三股天空颜料，一半在身后、一半在身前；刹停后留在原地散掉。</summary>
        void Swirl() { Fx.Stroke(this, "WhirlB", 9, () => !Whirling); Fx.Stroke(this, "WhirlF", 11, () => !Whirling); }
        /// <summary>动作做完后回到站立的收尾。只是画面，任何按键都会立刻打断它。</summary>
        void Rest(string clip) { landed = 99; Current = State.Normal; tail = clip; airNew = true; }

        void StartAttack(int s)
        {
            tail = null; airNew = true; atkBuf = 0; stage = s; Current = State.Attack; t = 0; struck.Clear();
            if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
            anim.Play(lib.Clip("Hero_Combo"), false, StageFrom[s], StageCount[s]);
            if (Grounded) hovering = false; else if (s == 0) { hovering = !hoverUsed; hoverUsed = true; }
            Sfx.Play("Slash" + (s + 1));
        }

        public override void Tick()
        {
            if (jumpBuf > 0) jumpBuf--;
            if (atkBuf > 0) atkBuf--;
            if (dashBuf > 0) dashBuf--;
            if (castBuf > 0) castBuf--;
            if (dashCd > 0) dashCd--;
            if (safe > 0) safe--;
            if (dropTicks > 0) dropTicks--;
            if (slowFall > 0) slowFall--;
            if (whirlBuf > 0) whirlBuf--;
            if (rideBlock > 0 && --rideBlock == 0) blocked = null;

            switch (Current)
            {
                case State.Wake: Physics(0); anim.Tick(); if (anim.Done) Enter(State.Normal); break;
                case State.Normal: TickNormal(); break;
                case State.Attack: TickAttack(); break;
                case State.Dash: TickDash(); break;
                case State.Cast: TickCast(); break;
                case State.Hurt: TickHurt(); break;
                case State.Down: TickDown(); break;
                case State.Whirl: TickWhirl(); break;
                case State.Ride: TickRide(); break;
            }
            if (!Riding) TryCatch();
            push = 0; t++;
        }

        bool TryWhirl()
        {
            if (whirlBuf <= 0 || dashCd > 0 || (!Grounded && airDashed)) return false;
            bool free = AirCurrent.At(pos + Vector2.up * .7f) != Vector2.zero;       // 在气流里不消耗颜料
            if (!free) { if (Paint <= 0) { whirlBuf = 0; Game.I.hud.DenyPaint(); return false; } Paint--; }
            Enter(State.Whirl); return true;
        }

        bool TryDash()
        {
            if (TryWhirl()) return true;
            if (dashBuf <= 0 || dashCd > 0 || (!Grounded && airDashed)) return false;
            Enter(State.Dash); return true;
        }

        bool TryJump()
        {
            if (jumpBuf <= 0 || coyote <= 0) return false;
            jumpBuf = 0; coyote = 0;
            if (inp.down && groundOneWay) { dropTicks = 10; Grounded = false; return true; }
            vel.y = JumpVel; Grounded = false; Sfx.Play("Jump", .7f); jumping = true; airTicks = 0; landed = 99;
            return true;
        }

        void TickNormal()
        {
            if (TryDash()) { TickDashOrWhirl(); return; }
            if (castBuf > 0) { Enter(State.Cast); TickCast(); return; }
            if (atkBuf > 0) { StartAttack(0); TickAttack(); return; }
            TryJump();
            if (jumping && vel.y > 0 && !inp.jumpHeld) { vel.y *= shortHopCut; jumping = false; }
            if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
            bool was = Grounded;
            Physics(inp.x * runSpeed);
            if (!was && Grounded) { landed = 0; Sfx.Play("Land", .5f); } else landed++;
            Animate();
        }

        void Animate()
        {
            if (!Grounded)
            {
                airTicks++; tail = null;
                int f = vel.y > 0 ? (jumping && airTicks <= 2 ? 0 : vel.y > JumpVel * .62f ? 1 : vel.y > JumpVel * .28f ? 2 : 3) : vel.y > -4f ? 3 : vel.y > -10f ? 4 : 5;
                // 画面按速度连续选图：上升对应动作的 0–23 帧，下落对应 23–42 帧
                float want = vel.y > 0 ? Mathf.Lerp(jumping ? 1 : 12, 23, 1 - vel.y / JumpVel) : 23 + 18.9f * Mathf.Clamp01(-vel.y / (2 * jumpHeight / FallTime));
                airShown = airNew ? want : Mathf.MoveTowards(airShown, want, 3); airNew = false;
                anim.HoldAt(lib.Clip(Hero("Hero_Jump")), f, airShown);
                return;
            }
            airTicks = 0; airNew = true;
            if (inp.x != 0) { tail = null; anim.Play(lib.Clip(Hero("Hero_Run")), true, 0, -1, false); if (landed > 0) anim.Tick(); }
            else if (landed < 9) { anim.HoldAt(lib.Clip(Hero("Hero_Jump")), landed < 4 ? 6 : 7, 42 + landed); tail = Hero("Hero_JumpEnd"); }
            else if (tail != null) { anim.Play(lib.Clip(tail), false, 0, -1, false); anim.Tick(); if (anim.Done) tail = null; }
            else { anim.Play(lib.Clip(Hero("Hero_Idle")), true, 0, -1, false); anim.Tick(); }
        }

        void TickAttack()
        {
            int active = StageActive[stage];
            float vx = t < StageLunge[stage] ? Facing * StageMove[stage] * 60f / StageLunge[stage] : 0;
            if (hovering && !Grounded && vel.y < 2f) { vel.y = Mathf.Max(vel.y, -.5f); Physics(inp.x * runSpeed * .7f, .02f); } else Physics(Grounded ? vx : inp.x * runSpeed * .7f, .75f);
            if (anim.Index == active)
            {
                if (anim.FrameTick == 0)
                {
                    Fx.Stroke(this, "Slash_" + active);
                    if (!stroked) { stroked = true; onFirstStroke?.Invoke(); }
                    if (stage == 2 && Grounded) Game.I.cam.Shake(.12f, 8);
                }
                if (anim.FrameTick == 2 && stage == 2 && Grounded) Fx.Play(lib, "Splash", pos, Facing, 14);
                Strike(new Rect(Facing > 0 ? pos.x + .1f : pos.x - (stage == 2 ? 2.3f : 2.05f), pos.y - .1f, (stage == 2 ? 2.2f : 1.95f), 2.3f), StageDamage[stage], StageStop[stage]);
            }
            bool recover = anim.Index > active;
            if (recover)
            {
                bool dashOk = stage < 2 || anim.FrameTick >= 6;
                if (dashOk && TryDash()) { TickDashOrWhirl(); return; }
                if (stage < 2 && atkBuf > 0) { StartAttack(stage + 1); TickAttack(); return; }
                if (stage < 2 && TryJump()) { Current = State.Normal; Animate(); return; }
            }
            anim.Tick();
            if (anim.Done) Rest(stage == 0 ? "Hero_Combo1End" : stage == 1 ? "Hero_Combo2End" : "Hero_ComboEnd");
        }

        void Strike(Rect r, int dmg, int stop)
        {
            bool hit = false;
            for (int i = Entity.All.Count - 1; i >= 0; i--)
                if (Entity.All[i] is IHittable h && !struck.Contains(h) && h.HitRect.Overlaps(r))
                {
                    struck.Add(h);
                    if (h.TakeHit(dmg, Facing)) { hit = true; GainPaint(); }
                }
            if (hit) { Sfx.Play("Hit"); Game.I.HitStop(stop); if (stage == 2) Game.I.cam.Shake(.16f, 9); }
        }

        public void GainPaint()
        {
            if (Paint >= maxPaint) return;
            if (++PaintHits >= hitsPerPaint) { PaintHits = 0; Paint++; Sfx.Play("Paint"); Game.I.hud.PulsePaint(); }
        }

        void TickDash()
        {
            if (t < dashTicks)
            {
                vel.y = 0;
                Breakable.BreakAhead(new Rect(pos.x + (Facing > 0 ? 0 : -1.0f), pos.y, 1.0f, size.y), Facing);
                var m = Mover.Move(ref pos, size, new Vector2(Facing * dashDistance / dashTicks, 0));
                Grounded = m.grounded; if (Grounded) { coyote = coyoteTicks; Landed(m); }
            }
            else
            {
                Physics(0);
                if (TryJump()) { Current = State.Normal; Animate(); return; }
                if (atkBuf > 0) { StartAttack(0); TickAttack(); return; }
                if (inp.x != 0 && t >= dashTicks + 3) { landed = 99; Current = State.Normal; return; }
            }
            anim.Tick();
            if (anim.Done) Rest("Hero_DashEnd");
        }

        void TickDashOrWhirl() { if (Current == State.Whirl) TickWhirl(); else TickDash(); }

        /// <summary>旋风冲刺：穿过敌人，每个敌人只受一次伤害；停在树干里时会继续冲到外面。</summary>
        void TickWhirl()
        {
            bool inside = t >= whirlTicks && InsideSoft();
            if (t < whirlTicks || inside)
            {
                vel.y = 0; Breakable.BreakAhead(new Rect(pos.x + (Facing > 0 ? 0 : -1.0f), pos.y, 1.0f, size.y), Facing);
                Mover.PassSoft = true; var m = Mover.Move(ref pos, size, new Vector2(Facing * whirlDistance / whirlTicks, 0)); Mover.PassSoft = false;
                Grounded = m.grounded; if (Grounded) { coyote = coyoteTicks; Landed(m); }
                WhirlHit();
                if (inside) { t = whirlTicks - 1; return; }
            }
            else
            {
                Physics(0);
                if (t >= whirlFreeAt) { if (TryJump()) { Current = State.Normal; Animate(); return; } if (atkBuf > 0) { StartAttack(0); TickAttack(); return; } if (inp.x != 0) { landed = 99; Current = State.Normal; return; } }
            }
            anim.Tick();
            if (anim.Done) Rest("Hero_WhirlEnd");
        }
        void WhirlHit()
        {
            var r = new Rect(pos.x - .9f, pos.y - .1f, 1.8f, 1.8f);
            for (int i = Entity.All.Count - 1; i >= 0; i--)
                if (i < Entity.All.Count && Entity.All[i] is IHittable h && !struck.Contains(h) && h.HitRect.Overlaps(r)) { struck.Add(h); if (h.TakeHit(whirlDamage, Facing, HitKind.Whirl)) { Sfx.Play("Hit"); GainPaint(); } }
        }
        bool InsideSoft() { var b = new Rect(pos.x - size.x / 2, pos.y + .02f, size.x, size.y); foreach (var s in Solid.All) if (s.soft && s.Rect.Overlaps(b)) return true; return false; }

        // ---------------------------------------------------------------- 乘气流
        void TryCatch()
        {
            if (Grounded || Current == State.Act || Current == State.Down || Current == State.Wake || Current == State.Hurt) return;
            var c = pos + Vector2.up * .75f;
            foreach (var st in Stream.All)
            {
                if (!st.on || st == blocked) continue;
                float s = st.Nearest(c, out float d); if (d > st.catchRadius || s > st.Length - 1.5f) continue;
                stream = st; rideS = s; var n = Normal(s); rideW = Mathf.Clamp(Vector2.Dot(c - st.At(s), n), -st.lane, st.lane); boost = 0; airDashed = hoverUsed = false; flingX = 0; Current = State.Ride; t = 0; jumpBuf = dashBuf = whirlBuf = 0; Sfx.Play("Gust", .8f); return;
            }
        }
        Vector2 Normal(float s) { var q = stream.Tangent(s); return new Vector2(-q.y, q.x); }

        void TickRide()
        {
            var tan = stream.Tangent(rideS); var n = new Vector2(-tan.y, tan.x); float v = stream.Speed(rideS);
            // 方向键指向哪边，就往通道的哪一侧靠
            float want = Vector2.Dot(new Vector2(inp.x, (inp.up ? 1 : 0) - (inp.down ? 1 : 0)), n); if (Mathf.Abs(want) > .25f) rideW = Mathf.MoveTowards(rideW, Mathf.Sign(want) * stream.lane, 5.5f / 60f);
            if ((dashBuf > 0 || whirlBuf > 0) && dashCd <= 0) { dashBuf = whirlBuf = 0; dashCd = dashCooldown; boost = whirlTicks; struck.Clear(); anim.Play(lib.Clip(HasWhirl ? "Hero_Whirl" : "Hero_Dash")); Swirl(); Sfx.Play("Whirl"); }
            if (boost > 0) { boost--; v += whirlDistance * 60f / whirlTicks * .8f; WhirlHit(); }
            rideS += v / 60f; if (Mathf.Abs(tan.x) > .15f) Facing = tan.x > 0 ? 1 : -1; vel = tan * v;
            if (jumpBuf > 0 && t > 8) { jumpBuf = 0; Leave(tan * v * .55f + Vector2.up * JumpVel * .8f, 26); jumping = true; Sfx.Play("Jump", .7f); return; }
            if (rideS >= stream.Length - .05f) { pos = stream.At(stream.Length) + n * rideW - Vector2.up * .75f; Leave(tan * v, 40); return; }
            pos = stream.At(rideS) + Normal(rideS) * rideW - Vector2.up * .75f;
            if (boost > 0) anim.Tick(); else anim.Hold(lib.Clip("Hero_Jump"), tan.y > .35f ? 2 : tan.y < -.45f ? 5 : 3);
        }
        void Leave(Vector2 v, int block)
        {
            blocked = stream; rideBlock = block; stream = null; boost = 0; Grounded = false; coyote = 0; airTicks = 9; airDashed = hoverUsed = false; vel = new Vector2(0, v.y); flingX = v.x; Current = State.Normal; t = 0;
        }

        void TickCast()
        {
            Physics(0);
            if (anim.Index == 1 && anim.FrameTick == 0)
            {
                if (Paint <= 0) { Game.I.hud.DenyPaint(); landed = 99; Current = State.Normal; return; }
                Fx.Stroke(this, "CastArc");
            }
            if (anim.Index == 1 && anim.FrameTick == 2)      // 笔甩到身前，颜料才离笔
            {
                Paint--; Sfx.Play("Cast");
                Shot.Spawn(pos + new Vector2(Facing * 1.7f, 1.0f), Facing);
            }
            if (anim.Index >= 3) { if (TryDash()) { TickDashOrWhirl(); return; } if (TryJump()) { Current = State.Normal; Animate(); return; } }
            anim.Tick();
            if (anim.Done) Rest("Hero_CastEnd");
        }

        void TickHurt()
        {
            Physics(t < 11 ? -Facing * hurtDistance * 60f / 11f : 0);
            if (t >= 16 && (inp.x != 0 || inp.Any)) { landed = 99; Current = State.Normal; return; }
            anim.Tick();
            if (anim.Done) Rest("Hero_HurtEnd");
        }

        /// <summary>倒下 84 帧，再用 26 帧淡出；中途按任意键可以直接重来。</summary>
        void TickDown()
        {
            if (Grounded || !float.IsNegativeInfinity(Mover.GroundBelow(pos.x, pos.y))) Physics(0);
            anim.Tick();
            if (anim.Done) { fading++; body.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, fading / 26f)); }
            if (fading >= 26 || (t > 20 && inp.Any)) Respawn();
        }

        void Respawn()
        {
            pos = prev = Game.I.Checkpoint; vel = Vector2.zero; Hp = maxHp; safe = 0; Grounded = true;
            jumpBuf = atkBuf = dashBuf = castBuf = whirlBuf = 0; stream = blocked = null; boost = 0; safePos = pos; safeSolid = null; airDashed = hoverUsed = false;
            if (Game.I.goal) Game.I.goal.ResetFight();
            Game.I.cam.Snap();
            Enter(State.Wake);
        }

        // ---------------------------------------------------------------- 伤害
        public bool TakeDamage(int dmg, int fromDir)
        {
            if (Invincible) return false;
            Hp = Mathf.Max(0, Hp - dmg); Sfx.Play(Hp > 0 ? "Hurt" : "Down");
            if (Riding && Hp > 0) { Game.I.HitStop(4); Game.I.cam.Shake(.15f, 10); Game.I.hud.PulseHp(); Fx.Burst(pos + new Vector2(0, .9f), 6, .5f, false); safe = hurtSafeTicks; return true; }   // 在气流里受伤不会掉下去
            Facing = -fromDir == 0 ? Facing : -fromDir;
            Game.I.HitStop(4); Game.I.cam.Shake(.15f, 10); Game.I.hud.PulseHp();
            Fx.Burst(pos + new Vector2(0, .9f), 6, .5f, false);
            safe = hurtSafeTicks; vel = Vector2.zero; jumping = false;
            Enter(Hp > 0 ? State.Hurt : State.Down);
            return true;
        }

        /// <summary>掉下平台：回到最近站过的地方。</summary>
        public void FallOut(int damage)
        {
            if (damage > 0 && safe <= 0) { Hp = Mathf.Max(0, Hp - damage); Game.I.hud.PulseHp(); Sfx.Play("Hurt"); }
            if (Hp <= 0) { Respawn(); return; }
            var to = safePos; if (safeSolid) { var mv = safeSolid.GetComponent<MovingSolid>(); if (mv) { var r = mv.Substitute().Rect; to = new Vector2(r.center.x, r.yMax); } }
            pos = prev = to; vel = Vector2.zero; flingX = 0; safe = Mathf.Max(safe, damage > 0 ? hurtSafeTicks : 0); Grounded = true; airDashed = hoverUsed = jumping = false; landed = 0; blocked = stream = null; Current = State.Normal; Fx.Burst(pos + Vector2.up * .3f, 8, .6f, false);
        }

        public void HealFull() { Hp = maxHp; Game.I.hud.PulseHp(); }

        // ---------------------------------------------------------------- 物理
        bool groundOneWay;
        void Physics(float vx, float gravityScale = 1f)
        {
            const float dt = 1f / 60f;
            var wind = AirCurrent.At(pos + Vector2.up * .7f); bool lift = wind.y > 0;
            float g = vel.y > 0 ? 2 * jumpHeight / (RiseTime * RiseTime) : 2 * jumpHeight / (FallTime * FallTime);
            if (!Grounded) g *= gravityScale; else gravityScale = 1;
            if (slowFall > 0) g *= .25f;
            float dy;
            if (lift && dropTicks <= 0) { vel.y = Mathf.MoveTowards(vel.y, wind.y, 42f * dt); dy = vel.y * dt; jumping = false; airDashed = hoverUsed = false; }
            else { dy = vel.y * dt - .5f * g * dt * dt; vel.y = Mathf.Max(vel.y - g * dt, slowFall > 0 ? -3f : -maxFall); }
            if (Mathf.Abs(flingX) > .1f) { float keep = Mathf.Abs(flingX) * .965f; if (vx != 0 && Mathf.Sign(vx) == Mathf.Sign(flingX)) vx = Mathf.Sign(vx) * Mathf.Max(Mathf.Abs(vx), keep); else vx += Mathf.Sign(flingX) * keep; flingX = Mathf.Sign(flingX) * keep; }
            vel.x = vx;
            bool walking = Grounded && !jumping && dropTicks <= 0;
            var m = Mover.Move(ref pos, size, new Vector2((vx + wind.x + push) * dt, dy), dropTicks > 0, walking ? .3f : 0);
            if (m.hitHead) vel.y = Mathf.Min(vel.y, 0);
            Grounded = m.grounded && dy <= 0;
            if (Grounded) { vel.y = 0; flingX = 0; coyote = coyoteTicks; airDashed = hoverUsed = false; jumping = false; Landed(m); }
            else { groundTicks = 0; Ground = null; if (coyote > 0) coyote--; }
        }

        /// <summary>记下脚下是什么，以及掉下去以后该回到哪里。</summary>
        void Landed(Mover.Result m)
        {
            Ground = m.ground; groundOneWay = m.ground && m.ground.oneWay;
            if (++groundTicks < 5) return;
            safeSolid = m.ground;
            if (m.ground) { var r = m.ground.Rect; safePos = new Vector2(r.width > 1.6f ? Mathf.Clamp(pos.x, r.xMin + .7f, r.xMax - .7f) : r.center.x, r.yMax); }
            else if (m.slope) { float x = Mathf.Clamp(pos.x, m.slope.x0 + 1.2f, m.slope.X1 - 1.2f); safePos = new Vector2(x, m.slope.At(x)); }
        }

        public override void Sync(float a)
        {
            base.Sync(a);
            body.flipX = Facing < 0;
            // 无敌期间只在身体外缘画一圈淡黄亮边，每秒明暗 3 次，身体不闪烁
            float rim = safe > 0 && Current != State.Down ? .5f - .5f * Mathf.Cos((hurtSafeTicks - safe) / 60f * 3 * 2 * Mathf.PI) : 0;
            if (halo) { var c = halo.color; c.a = HaloAlpha * (Current == State.Wake ? 0 : body.color.a) * (Current == State.Down ? Mathf.Clamp01(1 - t / 60f) : 1); halo.color = c; }
            body.GetPropertyBlock(mpb); mpb.SetFloat("_Rim", rim); body.SetPropertyBlock(mpb);
        }
    }
}
