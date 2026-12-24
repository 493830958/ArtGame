using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>窗影：走近 → 停顿、视线变黄、张爪 → 扑击 → 破绽。数值见关卡方案第 7 节。</summary>
    public class WindowShade : Entity, IHittable
    {
        public enum State { Rise, Walk, Tell, Lunge, Miss, Hit, Dying }

        public int maxHp = 4;
        public float walkSpeed = 2f, triggerRange = 3.5f, sightRange = 9f, lungeDistance = 3.2f;
        public int lungeTicks = 10, attackGap = 72, riseTicks = 36;
        public SpriteRenderer body, eyeGlow;
        public bool startAwake = true;

        public State Current { get; private set; }
        public int Hp { get; private set; }
        public int Facing { get; private set; } = -1;
        public bool Attacking => Current == State.Tell || Current == State.Lunge;
        public bool Alive => Current != State.Dying;
        public Rect HitRect => Alive && Current != State.Rise ? new Rect(pos.x - .55f, pos.y, 1.1f, 2.3f) : new Rect(-9999, -9999, 0, 0);

        public static int AttackerCount { get { int n = 0; foreach (var e in All) if (e is WindowShade w && w.Attacking) n++; return n; } }

        ClipLibrary lib; SpriteAnim anim; MaterialPropertyBlock mpb;
        int t, gap = 20, flash, homeDir = -1; bool landedHit; float vy, homeX;
        static readonly Vector2 Size = new Vector2(1.0f, 2.2f);

        bool ready;
        void Awake() { Hp = maxHp; eyeGlow.enabled = false; }

        /// <summary>第一次推进时初始化。不能放在 Start：同一画面帧里可能连续推进多个逻辑帧。</summary>
        void Init()
        {
            ready = true; lib = Game.I.levelLib; anim = new SpriteAnim(body); mpb = new MaterialPropertyBlock(); homeX = pos.x;
            Enter(startAwake ? State.Walk : State.Rise);
        }

        void Enter(State s)
        {
            Current = s; t = 0;
            switch (s)
            {
                case State.Rise: case State.Walk: anim.Play(lib.Clip("Shade_Walk"), true); break;
                case State.Tell: anim.Play(lib.Clip("Shade_Tell")); break;
                case State.Lunge: anim.Play(lib.Clip("Shade_Lunge")); landedHit = false; break;
                case State.Miss: anim.Play(lib.Clip("Shade_Miss")); gap = attackGap; break;
                case State.Hit: anim.Play(lib.Clip("Shade_Hit"), false, 0, 1); break;
                case State.Dying: anim.Play(lib.Clip("Shade_Hit"), false, 1, 1); break;
            }
        }

        public override void Tick()
        {
            if (!ready) Init();
            if (gap > 0) gap--;
            if (flash > 0) flash--;
            var p = Game.I.player; float dx = p.pos.x - pos.x; int dir = dx >= 0 ? 1 : -1;
            float vx = 0;
            switch (Current)
            {
                case State.Rise: if (t >= riseTicks) Enter(State.Walk); break;
                case State.Walk:
                    bool sees = Mathf.Abs(dx) < sightRange && Mathf.Abs(p.pos.y - pos.y) < 1.7f && p.Current != Player.State.Down && !Mover.Blocked(pos.x, p.pos.x, pos.y + .6f);
                    if (sees)
                    {
                        Facing = dir;
                        if (Mathf.Abs(dx) <= triggerRange && gap <= 0 && AttackerCount < 2) { Enter(State.Tell); break; }
                        if (Mathf.Abs(dx) > 1.9f) vx = Facing * walkSpeed;
                    }
                    else
                    {
                        if (Mathf.Abs(pos.x - homeX) > 1.6f) homeDir = pos.x > homeX ? -1 : 1;
                        Facing = homeDir; vx = Facing * walkSpeed * .4f;
                    }
                    vx += Separation();
                    break;
                case State.Tell:
                    if (anim.Index < 2) Facing = dir;            // 张爪开始时锁定方向
                    if (anim.Done) Enter(State.Lunge);
                    break;
                case State.Lunge:
                    vx = Facing * lungeDistance * 60f / lungeTicks;
                    if (!landedHit)
                    {
                        var r = new Rect(Facing > 0 ? pos.x - .2f : pos.x - 1.75f, pos.y, 1.95f, 2.1f);
                        if (r.Overlaps(p.HurtRect) && !Mover.Blocked(pos.x, p.pos.x, pos.y + .6f)) landedHit = p.TakeDamage(1, Facing);
                    }
                    if (t >= lungeTicks) Enter(State.Miss);
                    break;
                case State.Miss: if (anim.Done) Enter(State.Walk); break;
                case State.Hit: if (t >= 8) Enter(State.Walk); break;
                case State.Dying:
                    if (t == 6) { body.sprite = lib.Clip("Shade_Break").frames[0].sprite; Game.I.world.Reveal(pos + Vector2.up, 3.4f, .7f); }
                    if (t == 10) body.sprite = lib.Clip("Shade_Break").frames[1].sprite;
                    if (t == 13) Fx.Burst(pos + new Vector2(0, 1.2f), 16, 1.1f);
                    if (t >= 15) { Destroy(gameObject); gameObject.SetActive(false); return; }
                    break;
            }
            if (vx != 0 && !Supported(pos.x + Mathf.Sign(vx) * .45f + vx / 60f)) vx = 0;   // 不会走下屋顶
            vy -= 60f / 60f; vy = Mathf.Max(vy, -20);
            var m = Mover.Move(ref pos, Size, new Vector2(vx / 60f, vy / 60f)); if (m.grounded) vy = 0;
            if (Current != State.Dying && Current != State.Rise) anim.Tick();
            t++;
        }

        bool Supported(float x) => Mover.GroundBelow(x, pos.y) > pos.y - .3f;

        float Separation()
        {
            float push = 0;
            foreach (var e in All)
                if (e is WindowShade w && w != this && w.Alive && Mathf.Abs(w.pos.y - pos.y) < 1f)
                {
                    float d = pos.x - w.pos.x; if (Mathf.Abs(d) < 1.7f) push += (d == 0 ? (GetInstanceID() > w.GetInstanceID() ? 1 : -1) : Mathf.Sign(d)) * 1.4f;
                }
            return push;
        }

        public bool TakeHit(int dmg, int dir)
        {
            if (!ready || !Alive || Current == State.Rise) return false;
            Hp -= dmg; flash = 4;
            var d = new Vector2(dir * .25f, 0);
            if (Supported(pos.x + d.x + dir * .3f)) Mover.Move(ref pos, Size, d);
            Fx.Burst(pos + new Vector2(-dir * .3f, 1.2f), 4, .55f);
            if (Hp <= 0) { Game.I.HitStop(5); Enter(State.Dying); }
            else if (Current != State.Lunge && !(Current == State.Tell && anim.Index == 2)) { gap = Mathf.Max(gap, 24); Enter(State.Hit); }   // 张爪和扑击时不会被打断
            return true;
        }

        public override void Sync(float a)
        {
            base.Sync(a);
            if (!ready) { body.color = Color.clear; return; }
            body.flipX = Facing < 0;
            float rise = Current == State.Rise ? Mathf.SmoothStep(0, 1, t / (float)riseTicks) : 1;
            body.transform.localScale = new Vector3(1, Mathf.Max(.02f, rise), 1);
            body.color = new Color(1, 1, 1, rise);
            body.GetPropertyBlock(mpb); mpb.SetFloat("_Flash", flash > 0 ? .16f : 0); body.SetPropertyBlock(mpb);
            bool yellow = (Current == State.Tell && anim.Index >= 1) || Current == State.Lunge;
            eyeGlow.enabled = yellow;
            if (yellow)
            {
                bool l = Current == State.Lunge;
                eyeGlow.transform.localPosition = new Vector3(Facing * (l ? 1.0f : -.22f), l ? 1.55f : 1.75f, 0);
                eyeGlow.color = new Color(1, .82f, .23f, .55f);
            }
        }
    }
}
