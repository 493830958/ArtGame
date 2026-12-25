using UnityEngine;

namespace ArtGame
{
    /// <summary>颜料泉：站上来就把颜料补到指定格数，保证不会因为没有颜料而卡关。</summary>
    public class PaintWell : Entity
    {
        public Vector2 size = new Vector2(3, 2); public int fillTo = 3;
        public override void Tick()
        {
            var p = Game.I.player; if (p.Bare || p.Paint >= fillTo || !new Rect(pos - size / 2, size).Contains(p.pos + Vector2.up * .5f)) return;
            p.FillPaint(fillTo); Fx.Burst(p.pos + Vector2.up * .4f, 8, .7f, false); Sfx.Play("Paint");
        }
        public override void Sync(float a) { }
    }
}
