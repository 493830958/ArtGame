using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>主角。数值来自《第一关-星月夜-关卡方案.md》第 6 节；时长以 1/60 秒为单位。</summary>
    public class Player : Entity
    {
        public enum State { Wake, Normal, Attack, Dash, Cast, Hurt, Down }

        [Header("移动")]
        public float runSpeed = 7f;
        public float jumpHeight = 3.2f;
        public int riseTicks = 23, fallTicks = 19;
        public int coyoteTicks = 6, jumpBufferTicks = 7;
        public float shortHopCut = .45f, maxFall = 22f;
        [Header("冲刺")]
        public float dashDistance = 4.5f;
        public int dashTicks = 11, dashSafeTicks = 9, dashCooldown = 36;
        [Header("战斗")]
        public int maxHp = 5, maxPaint = 3, hitsPerPaint = 6;
        public int hurtSafeTicks = 60;
        public float hurtDistance = 1.2f;

        public SpriteRenderer body;
        public Vector2 size = new Vector2(.62f, 1.45f);

        public State Current { get; private set; }
        public int Hp { get; private set; }
        public int Paint { get; private set; }
        public int PaintHits { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public float VelY => vel.y;
        public int ComboStage => stage;
        public Rect HurtRect => new Rect(pos.x - .28f, pos.y + .05f, .56f, 1.4f);
        public bool Invincible => safe > 0 || Current == State.Down || Current == State.Wake || (Current == State.Dash && t < dashSafeTicks);

        ClipLibrary lib;
        SpriteAnim anim;
        MaterialPropertyBlock mpb;
        InputFrame inp;
        Vector2 vel;
        int t, stage, coyote, jumpBuf, atkBuf, dashBuf, castBuf, dashCd, safe, dropTicks, slowFall, landed = 99, airTicks;
        bool airDashed, jumping;
        readonly HashSet<IHittable> struck = new HashSet<IHittable>();

        static readonly int[] StageFrom = { 0, 3, 6 }, StageCount = { 3, 3, 4 }, StageActive = { 1, 4, 8 }, StageDamage = { 1, 1, 2 }, StageStop = { 2, 2, 5 }, StageLunge = { 6, 6, 15 };
        static readonly float[] StageMove = { .4f, .4f, .9f };

        float RiseTime => riseTicks / 60f;
        float FallTime => fallTicks / 60f;
        float JumpVel => 2 * jumpHeight / RiseTime;

        void Start()
        {
            lib = Game.I.lib; anim = new SpriteAnim(body); mpb = new MaterialPropertyBlock();
            Hp = maxHp; Grounded = true; Enter(State.Wake);
        }

        // ---------------------------------------------------------------- 输入缓冲
        public void ReadInput(InputFrame f)
        {
            inp = f;
            if (f.jump) jumpBuf = jumpBufferTicks + 1;
            if (f.attack) atkBuf = 10;
            if (f.dash) dashBuf = 8;
            if (f.cast) castBuf = 8;
        }

        // ---------------------------------------------------------------- 状态
        void Enter(State s)
        {
            Current = s; t = 0;
            switch (s)
            {
                case State.Wake: vel = Vector2.zero; anim.Play(lib.Clip("Hero_Wake")); break;
                case State.Dash:
                    dashBuf = 0; dashCd = dashCooldown; vel = Vector2.zero; jumping = false;
                    if (!Grounded) airDashed = true;
                    if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
                    anim.Play(lib.Clip("Hero_Dash"));
                    break;
                case State.Cast:
                    castBuf = 0; vel.x = 0; if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
                    if (!Grounded) slowFall = 12;
                    anim.Play(lib.Clip("Hero_Cast"));
                    break;
                case State.Hurt: anim.Play(lib.Clip("Hero_Hurt")); break;
                case State.Down: anim.Play(lib.Clip("Hero_Down")); break;
            }
        }

        void StartAttack(int s)
        {
            atkBuf = 0; stage = s; Current = State.Attack; t = 0; struck.Clear();
            if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
            anim.Play(lib.Clip("Hero_Combo"), false, StageFrom[s], StageCount[s]);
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

            switch (Current)
            {
                case State.Wake: Physics(0); anim.Tick(); if (anim.Done) Enter(State.Normal); break;
                case State.Normal: TickNormal(); break;
                case State.Attack: TickAttack(); break;
                case State.Dash: TickDash(); break;
                case State.Cast: TickCast(); break;
                case State.Hurt: TickHurt(); break;
                case State.Down: TickDown(); break;
            }
            t++;
        }

        bool TryDash()
        {
            if (dashBuf <= 0 || dashCd > 0 || (!Grounded && airDashed)) return false;
            Enter(State.Dash); return true;
        }

        bool TryJump()
        {
            if (jumpBuf <= 0 || coyote <= 0) return false;
            jumpBuf = 0; coyote = 0;
            if (inp.down && groundOneWay) { dropTicks = 10; Grounded = false; return true; }
            vel.y = JumpVel; Grounded = false; jumping = true; airTicks = 0; landed = 99;
            return true;
        }

        void TickNormal()
        {
            if (TryDash()) { TickDash(); return; }
            if (castBuf > 0) { Enter(State.Cast); TickCast(); return; }
            if (atkBuf > 0) { StartAttack(0); TickAttack(); return; }
            TryJump();
            if (jumping && vel.y > 0 && !inp.jumpHeld) { vel.y *= shortHopCut; jumping = false; }
            if (inp.x != 0) Facing = (int)Mathf.Sign(inp.x);
            bool was = Grounded;
            Physics(inp.x * runSpeed);
            if (!was && Grounded) landed = 0; else landed++;
            Animate();
        }

        void Animate()
        {
            if (!Grounded)
            {
                airTicks++;
                int f = vel.y > 0 ? (jumping && airTicks <= 2 ? 0 : vel.y > JumpVel * .62f ? 1 : vel.y > JumpVel * .28f ? 2 : 3) : vel.y > -4f ? 3 : vel.y > -10f ? 4 : 5;
                anim.Hold(lib.Clip("Hero_Jump"), f);
                return;
            }
            airTicks = 0;
            if (inp.x != 0) { anim.Play(lib.Clip("Hero_Run"), true, 0, -1, false); if (landed > 0) anim.Tick(); }
            else if (landed < 9) anim.Hold(lib.Clip("Hero_Jump"), landed < 4 ? 6 : 7);
            else { anim.Play(lib.Clip("Hero_Idle"), true, 0, -1, false); anim.Tick(); }
        }

        void TickAttack()
        {
            int active = StageActive[stage];
            float vx = t < StageLunge[stage] ? Facing * StageMove[stage] * 60f / StageLunge[stage] : 0;
            Physics(Grounded ? vx : inp.x * runSpeed * .7f, .75f);
            if (anim.Index == active)
            {
                if (anim.FrameTick == 0)
                {
                    Fx.Slash(this, "Slash_" + active);
                    if (stage == 2 && Grounded) { Game.I.cam.Shake(.12f, 8); Fx.Burst(pos + new Vector2(Facing * 1.8f, .1f), 7, .55f); }
                }
                Strike(new Rect(Facing > 0 ? pos.x + .1f : pos.x - (stage == 2 ? 2.3f : 2.05f), pos.y - .1f, (stage == 2 ? 2.2f : 1.95f), 2.3f), StageDamage[stage], StageStop[stage]);
            }
            bool recover = anim.Index > active;
            if (recover)
            {
                bool dashOk = stage < 2 || anim.FrameTick >= 6;
                if (dashOk && TryDash()) { TickDash(); return; }
                if (stage < 2 && atkBuf > 0) { StartAttack(stage + 1); TickAttack(); return; }
                if (stage < 2 && TryJump()) { Current = State.Normal; Animate(); return; }
            }
            anim.Tick();
            if (anim.Done) { landed = 99; Current = State.Normal; }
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
            if (hit) { Game.I.HitStop(stop); if (stage == 2) Game.I.cam.Shake(.16f, 9); }
        }

        public void GainPaint()
        {
            if (Paint >= maxPaint) return;
            if (++PaintHits >= hitsPerPaint) { PaintHits = 0; Paint++; Game.I.hud.PulsePaint(); }
        }

        void TickDash()
        {
            if (t < dashTicks)
            {
                vel.y = 0;
                Breakable.BreakAhead(new Rect(pos.x + (Facing > 0 ? 0 : -1.0f), pos.y, 1.0f, size.y), Facing);
                var m = Mover.Move(ref pos, size, new Vector2(Facing * dashDistance / dashTicks, 0));
                Grounded = m.grounded; if (Grounded) { coyote = coyoteTicks; groundOneWay = m.ground.oneWay; }
                if (t % 3 == 1) Fx.Afterimage(body);
            }
            else
            {
                Physics(0);
                if (TryJump()) { Current = State.Normal; Animate(); return; }
                if (atkBuf > 0) { StartAttack(0); TickAttack(); return; }
                if (inp.x != 0 && t >= dashTicks + 3) { landed = 99; Current = State.Normal; return; }
            }
            anim.Tick();
            if (anim.Done) { landed = 99; Current = State.Normal; }
        }

        void TickCast()
        {
            Physics(0);
            if (anim.Index == 1 && anim.FrameTick == 0)
            {
                if (Paint <= 0) { Game.I.hud.DenyPaint(); landed = 99; Current = State.Normal; return; }
                Paint--; Fx.Slash(this, "CastArc");
                Shot.Spawn(pos + new Vector2(Facing * 1.7f, 1.0f), Facing);
            }
            if (anim.Index >= 3) { if (TryDash()) { TickDash(); return; } if (TryJump()) { Current = State.Normal; Animate(); return; } }
            anim.Tick();
            if (anim.Done) { landed = 99; Current = State.Normal; }
        }

        void TickHurt()
        {
            Physics(t < 11 ? -Facing * hurtDistance * 60f / 11f : 0);
            if (t >= 16 && (inp.x != 0 || inp.Any)) { landed = 99; Current = State.Normal; return; }
            anim.Tick();
            if (anim.Done) { landed = 99; Current = State.Normal; }
        }

        void TickDown()
        {
            Physics(0);
            anim.Tick();
            if (anim.Done || (t > 20 && inp.Any)) Respawn();
        }

        void Respawn()
        {
            pos = prev = Game.I.Checkpoint; vel = Vector2.zero; Hp = maxHp; safe = 0; Grounded = true;
            jumpBuf = atkBuf = dashBuf = castBuf = 0;
            if (Game.I.goal) Game.I.goal.ResetFight();
            Game.I.cam.Snap();
            Enter(State.Wake);
        }

        // ---------------------------------------------------------------- 伤害
        public bool TakeDamage(int dmg, int fromDir)
        {
            if (Invincible) return false;
            Hp = Mathf.Max(0, Hp - dmg); Facing = -fromDir == 0 ? Facing : -fromDir;
            Game.I.HitStop(4); Game.I.cam.Shake(.15f, 10); Game.I.hud.PulseHp();
            Fx.Burst(pos + new Vector2(0, .9f), 6, .5f, false);
            safe = hurtSafeTicks; vel = Vector2.zero; jumping = false;
            Enter(Hp > 0 ? State.Hurt : State.Down);
            return true;
        }

        public void HealFull() { Hp = maxHp; Game.I.hud.PulseHp(); }

        // ---------------------------------------------------------------- 物理
        bool groundOneWay;
        void Physics(float vx, float gravityScale = 1f)
        {
            const float dt = 1f / 60f;
            float g = vel.y > 0 ? 2 * jumpHeight / (RiseTime * RiseTime) : 2 * jumpHeight / (FallTime * FallTime);
            if (!Grounded) g *= gravityScale; else gravityScale = 1;
            if (slowFall > 0) g *= .25f;
            float dy = vel.y * dt - .5f * g * dt * dt;
            vel.y = Mathf.Max(vel.y - g * dt, slowFall > 0 ? -3f : -maxFall);
            vel.x = vx;
            var m = Mover.Move(ref pos, size, new Vector2(vx * dt, dy), dropTicks > 0);
            if (m.hitHead) vel.y = Mathf.Min(vel.y, 0);
            Grounded = m.grounded;
            if (Grounded) { vel.y = 0; coyote = coyoteTicks; airDashed = false; jumping = false; groundOneWay = m.ground.oneWay; }
            else if (coyote > 0) coyote--;
        }

        public override void Sync(float a)
        {
            base.Sync(a);
            body.flipX = Facing < 0;
            // 无敌期间只让亮边每秒明暗 3 次，身体不闪烁
            float dim = safe > 0 && Current != State.Hurt && Current != State.Down ? .5f - .5f * Mathf.Cos(safe / 60f * 3 * 2 * Mathf.PI) : 0;
            body.GetPropertyBlock(mpb); mpb.SetFloat("_RimDim", dim); body.SetPropertyBlock(mpb);
        }
    }
}
