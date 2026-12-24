using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>操作提示：主角走近时淡入。needCleared 为真时，要等本关目标完成。</summary>
    public class Hint : Entity
    {
        public SpriteRenderer r; public float range = 4.5f; public bool needCleared, hideCleared; float k;
        public override void Tick() { bool on = Mathf.Abs(Game.I.player.pos.x - pos.x) < range && (!needCleared || (Game.I.goal && Game.I.goal.Cleared)); if (hideCleared && Game.I.goal && Game.I.goal.Cleared) on = false; k = Mathf.MoveTowards(k, on ? 1 : 0, 1 / 20f); }
        public override void Sync(float a) { r.color = new Color(1, 1, 1, k); }
    }
}
