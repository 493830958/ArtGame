using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>掉进来就送回最近站过的平台。damage 为 0 时不扣生命。</summary>
    public class FallCatch : MonoBehaviour
    {
        static readonly List<FallCatch> all = new List<FallCatch>();
        public Rect area; public int damage = 1;
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }
        public static void Check(Player p) { if (p.Riding || p.Grounded || p.VelY > 0 || p.Current == Player.State.Down) return; foreach (var f in all) if (f.area.Contains(p.pos)) { p.FallOut(f.damage); return; } }
    }
}
