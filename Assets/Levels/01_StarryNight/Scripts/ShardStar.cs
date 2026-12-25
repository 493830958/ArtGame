using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>碎星：悬浮；收拢 → 收紧（锁定主角位置）→ 亮起 → 射出三道光刺。随时可以打。</summary>
    public class ShardStar : Entity, IHittable, IFoe
    {
        public enum State { Float, Tell, Fire, Hit, Dying }
        public int maxHp = 3, cycle = 150; public float range = 9.5f, spread = 22f; public SpriteRenderer body; public SpriteRenderer[] aims;
        public State Current { get; private set; }
        public int Hp { get; private set; }
        public bool Alive => Current != State.Dying; public bool Attacking => Current == State.Tell;
        public Rect HitRect => Alive ? new Rect(pos.x - .7f, pos.y - .7f, 1.4f, 1.4f) : new Rect(-9999, -9999, 0, 0);
        ClipLibrary lib; SpriteAnim anim; MaterialPropertyBlock mpb; Vector2 home, off, vel; float aim; int t, wait = 60, bob, flash; bool ready, locked;

        void Awake() { Hp = maxHp; foreach (var a in aims) a.enabled = false; }
        void Init() { ready = true; lib = Game.I.levelLib; anim = new SpriteAnim(body); mpb = new MaterialPropertyBlock(); home = pos; bob = (int)(Mathf.Abs(pos.x) * 37) % 96; wait = 50 + bob / 2; Enter(State.Float); }
        void Enter(State s)
        {
            Current = s; t = 0; if (s != State.Tell) locked = false;
            switch (s)
            {
                case State.Float: anim.Play(lib.Clip("Shard_Float"), true); break;
                case State.Tell: anim.Play(lib.Clip("Shard_Tell")); Sfx.PlayAt("Tell", pos, .7f); break;
                case State.Fire: anim.Play(lib.Clip("Shard_Fire")); break;
                case State.Hit: case State.Dying: anim.Play(lib.Clip("Shard_Hit")); break;
            }
        }

        public override void Tick()
        {
            if (!ready) Init();
            if (wait > 0) wait--; if (flash > 0) flash--; bob++; var p = Game.I.player; var c = p.pos + Vector2.up * .8f;
            switch (Current)
            {
                case State.Float: if (wait <= 0 && Vector2.Distance(c, pos) < range && p.Current != Player.State.Down && Foes.Attacking < 2) Enter(State.Tell); break;
                case State.Tell:
                    if (t == 14) { locked = true; aim = Mathf.Atan2(c.y - pos.y, c.x - pos.x) * Mathf.Rad2Deg; }
                    if (anim.Done)
                    {
                        var volley = new Spike.Volley(); for (int i = -1; i <= 1; i++) Spike.Spawn(pos, aim + i * spread, volley); Sfx.PlayAt("Spike", pos); wait = cycle - 36; Enter(State.Fire);
                    }
                    break;
                case State.Fire: if (anim.Done) Enter(State.Float); break;
                case State.Hit: if (t >= 10) Enter(State.Float); break;
                case State.Dying:
                    if (t == 5) { Sfx.PlayAt("Break", pos); body.sprite = lib.Clip("Shard_Break").frames[0].sprite; Game.I.world.Reveal(pos, 3.4f, .7f); }
                    if (t == 9) body.sprite = lib.Clip("Shard_Break").frames[1].sprite;
                    if (t == 11) Fx.Burst(pos, 14, 1f);
                    if (t >= 13) { Destroy(gameObject); gameObject.SetActive(false); return; }
                    break;
            }
            off += vel / 60f; vel = vel * .9f - off * .35f; pos = home + off + new Vector2(0, .22f * Mathf.Sin(bob / 96f * 2 * Mathf.PI));
            if (Current != State.Dying) anim.Tick(); t++;
        }

        public bool TakeHit(int dmg, int dir, HitKind kind = HitKind.Melee)
        {
            if (!ready || !Alive) return false;
            Hp -= dmg; flash = 4; vel += new Vector2(dir * 5f, 1f); Fx.Burst(pos, 4, .55f); wait = Mathf.Max(wait, 40);
            if (Hp <= 0) { Game.I.HitStop(4); Enter(State.Dying); } else Enter(State.Hit);
            return true;
        }

        public override void Sync(float a)
        {
            base.Sync(a); if (!ready) return;
            body.GetPropertyBlock(mpb); mpb.SetFloat("_Flash", flash > 0 ? .16f : 0); body.SetPropertyBlock(mpb);
            for (int i = 0; i < aims.Length; i++) { bool on = Current == State.Tell && locked; aims[i].enabled = on; if (on) { aims[i].transform.localRotation = Quaternion.Euler(0, 0, aim + (i - 1) * spread); aims[i].transform.localScale = new Vector3(Mathf.Lerp(.6f, 2.2f, (t - 14) / 22f), .7f, 1); aims[i].color = new Color(1, 1, 1, .35f + .4f * (t - 14) / 22f); } }
        }
    }

    /// <summary>光刺：10 单位/秒，飞 8 单位。同一次射击最多命中一次。</summary>
    public class Spike : Entity
    {
        public class Volley { public bool hit; }
        Vector2 dir; float flown; Volley volley; SpriteRenderer r;
        public static void Spawn(Vector2 p, float deg, Volley v)
        {
            var d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); var r = Fx.Make("光刺", Game.I.GetComponent<StarryDirector>().spike, p + d * .5f, 13, Game.I.lib.actor); r.transform.rotation = Quaternion.Euler(0, 0, deg);
            var s = r.gameObject.AddComponent<Spike>(); s.dir = d; s.volley = v; s.r = r;
        }
        public override void Tick()
        {
            pos += dir * 10f / 60f; flown += 10f / 60f; var p = Game.I.player;
            if (!volley.hit && !p.Invincible && new Rect(pos.x - .16f, pos.y - .16f, .32f, .32f).Overlaps(p.HurtRect)) { volley.hit = p.TakeDamage(1, dir.x >= 0 ? 1 : -1); if (volley.hit) flown = 99; }
            if (flown >= 8f) { Destroy(gameObject); gameObject.SetActive(false); }
        }
        public override void Sync(float a) { base.Sync(a); r.color = new Color(1, 1, 1, Mathf.Clamp01((8f - flown) / 1.2f)); }
    }
}
