using UnityEngine;

namespace ArtGame
{
    /// <summary>镜头：跟随、前视、分区、锁定场地、乘气流时拉远、震动。</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam; [Tooltip("没有镜头分区时用的大小")] public float size = 5.2f;
        Vector2 p, prev; float s, sPrev, look, groundY; bool locked; Vector2 lockP; float lockS, lockK = 1; float shake; int shakeT, shakeN; CameraZone zone; bool snapBack = true;
        public Vector2 Position => p; public float Size => s; public bool Locked => locked; public CameraZone Zone => zone;

        void Start() { Snap(); }
        /// <summary>speed 小于 1 时镜头移动得更慢（用于结尾拉远）。</summary>
        public void Lock(Vector2 c, float sz, float speed = 1) { locked = true; lockP = c; lockS = sz; lockK = speed; }
        public void Unlock() { locked = false; }
        public void Shake(float a, int ticks) { if (Game.I.world.reduceMotion) a *= .4f; shake = a; shakeT = shakeN = ticks; }
        public void Snap() { groundY = Game.I.player.pos.y; look = 0; zone = CameraZone.Find(Game.I.player.pos, zone); s = sPrev = zone ? zone.size : size; p = prev = Target(); snapBack = true; }

        Vector2 Target()
        {
            var pl = Game.I.player; float hw = s * cam.aspect, x0 = zone ? zone.minX : -9999, x1 = zone ? zone.maxX : 9999, y0 = zone ? zone.minY : -9999, y1 = zone ? zone.maxY : 9999, y;
            if (pl.Riding) y = pl.pos.y + .8f;
            else if (zone && !zone.followGround) y = pl.pos.y + 1.2f;
            else { y = groundY + 2.7f; y = Mathf.Max(y, pl.pos.y + 1.6f - s * .55f); y = Mathf.Min(y, pl.pos.y + s * .72f); }
            float x = pl.pos.x + look; x = x1 - x0 > hw * 2 ? Mathf.Clamp(x, x0 + hw, x1 - hw) : (x0 + x1) / 2;
            return new Vector2(x, y1 - y0 > s * 2 ? Mathf.Clamp(y, y0 + s, y1 - s) : (y0 + y1) / 2);
        }

        public void Tick()
        {
            prev = p; sPrev = s; var pl = Game.I.player;
            if (pl.Grounded || pl.Riding) groundY = pl.pos.y; else groundY = Mathf.Min(groundY, pl.pos.y + 1.2f);
            look = Mathf.MoveTowards(look, pl.Facing * 1.3f, 3f / 60f); zone = CameraZone.Find(pl.pos, zone);
            if (locked)
            {
                s = Mathf.Lerp(s, lockS, .045f * lockK); p = Vector2.Lerp(p, lockP, .055f * lockK);
            }
            else
            {
                float want = pl.Riding && pl.RideZoom > 0 ? pl.RideZoom : zone ? zone.size : size; s = Mathf.Lerp(s, want, pl.Riding ? .03f : .045f);
                var g = Target(); float k = pl.Riding ? .22f : 1; p.x = Mathf.Lerp(p.x, g.x, pl.Riding ? k : .16f); p.y = Mathf.Lerp(p.y, g.y, pl.Riding ? k : zone && !zone.followGround ? .12f : .09f);
            }
            if (shakeT > 0) shakeT--;
            if (zone) { Backdrop.Select(zone.backdrop, snapBack); snapBack = false; }
        }

        public void Sync(float a)
        {
            var q = Vector2.Lerp(prev, p, a); cam.orthographicSize = Mathf.Lerp(sPrev, s, a);
            if (shakeT > 0) { float k = shake * shakeT / shakeN; q += new Vector2(Mathf.Sin(shakeT * 2.9f), Mathf.Cos(shakeT * 3.7f)) * k; }
            transform.position = new Vector3(q.x, q.y, -10);
            foreach (var l in Parallax.All) l.Apply(q, cam);
        }
    }
}
