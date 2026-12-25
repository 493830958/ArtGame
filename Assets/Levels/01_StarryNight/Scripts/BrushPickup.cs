using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>开场的大画笔：插在地上，碰到就捡起来。</summary>
    public class BrushPickup : Entity
    {
        public SpriteRenderer body, glow; int t; bool got;
        public bool Taken => got;
        public override void Tick()
        {
            t++; var p = Game.I.player; if (got || Mathf.Abs(p.pos.x - pos.x) > .7f || p.pos.y > pos.y + 1.6f) return;
            got = true; p.TakeBrush(); Sfx.Play("Power", .7f); Fx.Burst(pos + Vector2.up, 12, .8f); Game.I.HitStop(6); gameObject.SetActive(false);
        }
        public override void Sync(float a) { if (glow) glow.color = new Color(1, .86f, .42f, .28f + .12f * Mathf.Sin(t * .06f)); }
    }
}
