using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>镜头：跟随、前视、锁定场地、震动。</summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera cam; public float size = 5.2f, baseY = 3.6f, minX = -9f, maxX = 81f;
        Vector2 p, prev; float s, sPrev, look, groundY; bool locked; Vector2 lockP; float lockS; float shake; int shakeT, shakeN;

        void Start() { Snap(); }
        public void Lock(Vector2 c, float sz) { locked = true; lockP = c; lockS = sz; }
        public void Unlock() { locked = false; }
        public void Shake(float a, int ticks) { shake = a; shakeT = shakeN = ticks; }
        public void Snap() { groundY = Game.I.player.pos.y; look = 0; s = sPrev = size; p = prev = Target(); }

        Vector2 Target()
        {
            var pl = Game.I.player; float hw = s * cam.aspect;
            float y = Mathf.Max(baseY, groundY + 2.7f); y = Mathf.Max(y, pl.pos.y + 1.6f - s * .55f); y = Mathf.Min(y, pl.pos.y + s * .72f);
            return new Vector2(Mathf.Clamp(pl.pos.x + look, minX + hw, maxX - hw), y);
        }

        public void Tick()
        {
            prev = p; sPrev = s; var pl = Game.I.player;
            if (pl.Grounded) groundY = pl.pos.y;
            look = Mathf.MoveTowards(look, pl.Facing * 1.3f, 3f / 60f);
            if (locked)
            {
                s = Mathf.Lerp(s, lockS, .045f); p = Vector2.Lerp(p, lockP, .055f);
            }
            else
            {
                s = Mathf.Lerp(s, size, .06f); var g = Target(); p.x = Mathf.Lerp(p.x, g.x, .16f); p.y = Mathf.Lerp(p.y, g.y, .09f);
            }
            if (shakeT > 0) shakeT--;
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
