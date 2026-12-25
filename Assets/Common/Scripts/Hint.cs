using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>操作提示：主角走近时淡入。needCleared 为真时，要等本关目标完成。</summary>
    public class Hint : Entity
    {
        public SpriteRenderer r; public float range = 4.5f; public bool needCleared, hideCleared; [Tooltip("参照哪个目标；空着就用整关的目标")] public LevelGoal goal; public float rangeY = 9; [System.NonSerialized] public bool muted; float k;
        public override void Tick() { var g = goal ? goal : Game.I.goal; bool done = g && g.Cleared; var d = Game.I.player.pos - pos; bool on = !muted && Mathf.Abs(d.x) < range && Mathf.Abs(d.y) < rangeY && (!needCleared || done) && !(hideCleared && done); k = Mathf.MoveTowards(k, on ? 1 : 0, 1 / 20f); }
        public override void Sync(float a) { r.color = new Color(1, 1, 1, k); }
    }
}
