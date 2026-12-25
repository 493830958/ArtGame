using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>涡卷：巡游 → 停住、打转、压低 → 滚动冲撞；撞墙后弹回并晕眩。正面攻击会被弹开。数值见关卡方案第 7 节。</summary>
    public class Curl : Entity, IHittable, IFoe
    {
        public enum State { Rise, Walk, Tell, Roll, Bump, Rebound, Dizzy, Recover, Deflect, Hit, Stop, Dying }
        public int maxHp = 6; public float walkSpeed = 1.5f, rollSpeed = 9f, rollMax = 12f, sightRange = 8f, triggerRange = 7f; public int dizzyTicks = 72, attackGap = 72, riseTicks = 36;
        public SpriteRenderer body; public bool startAwake = true;
        public State Current { get; private set; }
        public int Hp { get; private set; }
        public int Facing { get; private set; } = -1;
        public bool Alive => Current != State.Dying;
        public bool Attacking => Current == State.Tell || Current == State.Roll;
        /// <summary>破绽：哪个方向都能打。</summary>
        public bool Open => Current == State.Bump || Current == State.Rebound || Current == State.Dizzy || Current == State.Hit;
        public Rect HitRect => Alive && Current != State.Rise ? new Rect(pos.x - .85f, pos.y, 1.7f, 1.6f) : new Rect(-9999, -9999, 0, 0);
        static readonly Vector2 Size = new Vector2(1.3f, 1.45f);
        ClipLibrary lib; SpriteAnim anim; MaterialPropertyBlock mpb; int t, gap = 30, flash, homeDir = -1, dizzyLeft; float vy, homeX, rolled; bool ready, landedHit;

        void Awake() { Hp = maxHp; }
        void Init() { ready = true; lib = Game.I.levelLib; anim = new SpriteAnim(body); mpb = new MaterialPropertyBlock(); homeX = pos.x; Enter(startAwake ? State.Walk : State.Rise); }

        void Enter(State s)
        {
            Current = s; t = 0;
            switch (s)
            {
                case State.Rise: case State.Walk: anim.Play(lib.Clip("Curl_Walk"), true); break;
                case State.Tell: anim.Play(lib.Clip("Curl_Tell")); Sfx.PlayAt("Tell", pos, .8f); break;
                case State.Roll: anim.Play(lib.Clip("Curl_Roll"), true); landedHit = false; rolled = 0; break;
                case State.Bump: anim.Play(lib.Clip("Curl_Bump")); Sfx.PlayAt("Crash", pos); Game.I.cam.Shake(.14f, 9); Fx.Burst(pos + new Vector2(Facing * .8f, .7f), 6, .6f, false); break;
                case State.Rebound: anim.Play(lib.Clip("Curl_Rebound")); dizzyLeft = dizzyTicks; break;
                case State.Dizzy: anim.Play(lib.Clip("Curl_Dizzy"), true); break;
                case State.Recover: case State.Stop: anim.Play(lib.Clip("Curl_Recover")); gap = attackGap; break;
                case State.Deflect: anim.Play(lib.Clip("Curl_Deflect")); break;
                case State.Hit: anim.Play(lib.Clip("Curl_Hit")); break;
                case State.Dying: anim.Play(lib.Clip("Curl_Hit")); break;
            }
        }

        public override void Tick()
        {
            if (!ready) Init();
            if (gap > 0) gap--; if (flash > 0) flash--; if (dizzyLeft > 0 && Open) dizzyLeft--;
            var p = Game.I.player; float dx = p.pos.x - pos.x, vx = 0; int dir = dx >= 0 ? 1 : -1; bool roll = false;
            switch (Current)
            {
                case State.Rise: if (t >= riseTicks) Enter(State.Walk); break;
                case State.Walk:
                    if (Mathf.Abs(dx) < sightRange && Mathf.Abs(p.pos.y - pos.y) < 3.4f && p.Current != Player.State.Down)
                    {
                        Facing = dir; if (Mathf.Abs(dx) <= triggerRange && gap <= 0 && Foes.Attacking < 2) { Enter(State.Tell); break; }
                        if (Mathf.Abs(dx) > 3f) vx = Facing * walkSpeed;
                    }
                    else { if (Mathf.Abs(pos.x - homeX) > 1.8f) homeDir = pos.x > homeX ? -1 : 1; Facing = homeDir; vx = Facing * walkSpeed * .6f; }
                    break;
                case State.Tell: if (anim.Index < 2) Facing = dir; if (anim.Done) { Enter(State.Roll); } break;
                case State.Roll:
                    vx = Facing * rollSpeed; roll = true; rolled += rollSpeed / 60f; if (t % 26 == 0) Sfx.PlayAt("Roll", pos);
                    if (!landedHit && new Rect(pos.x - .7f, pos.y, 1.4f, 1.3f).Overlaps(p.HurtRect)) landedHit = p.TakeDamage(1, Facing);
                    if (rolled >= rollMax) Enter(State.Stop);
                    break;
                case State.Bump: if (anim.Done) Enter(State.Rebound); break;
                case State.Rebound: vx = -Facing * 6f; if (anim.Done) Enter(State.Dizzy); break;
                case State.Dizzy: if (dizzyLeft <= 0) Enter(State.Recover); break;
                case State.Recover: case State.Stop: if (anim.Done) Enter(State.Walk); break;
                case State.Deflect: if (anim.Done) Enter(State.Walk); break;
                case State.Hit: if (anim.Done) Enter(dizzyLeft > 0 ? State.Dizzy : State.Walk); break;
                case State.Dying:
                    if (t == 6) { Sfx.PlayAt("Break", pos); body.sprite = lib.Clip("Curl_Break").frames[0].sprite; Game.I.world.Reveal(pos + Vector2.up, 3.4f, .7f); }
                    if (t == 10) body.sprite = lib.Clip("Curl_Break").frames[1].sprite;
                    if (t == 13) Fx.Burst(pos + new Vector2(0, .8f), 16, 1.1f);
                    if (t >= 15) { Destroy(gameObject); gameObject.SetActive(false); return; }
                    break;
            }
            if (vx != 0 && Mover.GroundBelow(pos.x + Mathf.Sign(vx) * .5f + vx / 60f, pos.y) < pos.y - .5f) { vx = 0; if (roll) Enter(State.Stop); }     // 不会滚下悬崖
            vy = Mathf.Max(vy - 1f, -20); var m = Mover.Move(ref pos, Size, new Vector2(vx / 60f, vy / 60f), false, .4f); if (m.grounded) vy = 0;
            if (roll && Current == State.Roll && m.hitX) Enter(State.Bump);
            if (Current != State.Dying && Current != State.Rise) anim.Tick(); t++;
        }

        public bool TakeHit(int dmg, int dir, HitKind kind = HitKind.Melee)
        {
            if (!ready || !Alive || Current == State.Rise) return false;
            if (!Open && kind != HitKind.Whirl && dir != Facing)      // 正面：弹开
            {
                Sfx.PlayAt("Deflect", pos); Fx.Burst(pos + new Vector2(-dir * .8f, .8f), 3, .5f, false); if (kind == HitKind.Melee) { Game.I.player.Knock(-dir * .5f); Game.I.HitStop(2); }
                if (Current == State.Walk || Current == State.Recover || Current == State.Stop) Enter(State.Deflect);
                return false;
            }
            Hp -= dmg; flash = 4; Fx.Burst(pos + new Vector2(-dir * .3f, .8f), 4, .55f);
            if (Hp <= 0) { Game.I.HitStop(5); Enter(State.Dying); } else if (Current != State.Roll && Current != State.Tell) Enter(State.Hit);
            return true;
        }

        public override void Sync(float a)
        {
            base.Sync(a); if (!ready) { body.color = Color.clear; return; }
            body.flipX = Facing < 0; float rise = Current == State.Rise ? Mathf.SmoothStep(0, 1, t / (float)riseTicks) : 1; body.transform.localScale = new Vector3(1, Mathf.Max(.02f, rise), 1); body.color = new Color(1, 1, 1, rise);
            body.GetPropertyBlock(mpb); mpb.SetFloat("_Flash", flash > 0 ? .16f : 0); body.SetPropertyBlock(mpb);
        }
    }
}
