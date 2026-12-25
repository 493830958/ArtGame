using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>隐藏星：碰到就收集。</summary>
    public class HiddenStar : Entity
    {
        public SpriteRenderer lit, glow; [Tooltip("为真时恢复颜色不超出本段区域")] public bool clipped; public Rect clip; public static int Collected; bool got; int t;
        void Start() { Collected = 0; }
        public override void Tick()
        {
            t++;
            if (!got && Vector2.Distance(Game.I.player.pos + Vector2.up * .8f, pos) < 1.0f) { got = true; t = 0; Collected++; Sfx.Play("Star"); Game.I.world.Reveal(pos, 5f, .9f, clipped ? clip : (Rect?)null); Fx.Burst(pos, 14, .9f); Game.I.HitStop(4); }
            if (got && t > 26) gameObject.SetActive(false);
        }
        public override void Sync(float a)
        {
            float k = got ? 1 - t / 26f : 1;
            transform.position = new Vector3(pos.x, pos.y + .12f * Mathf.Sin(t * .05f) + (got ? t * .04f : 0), 0);
            lit.color = new Color(1, 1, 1, k); if (glow) glow.color = new Color(1, .86f, .42f, .4f * k);
        }
    }
}
