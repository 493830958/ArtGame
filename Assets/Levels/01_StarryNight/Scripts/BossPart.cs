using System;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>可以被打的部位：树身、手爪、树冠上的星、树心。</summary>
    public class BossPart : Entity, IHittable
    {
        public enum Kind { Trunk, Hand, Crown, Core }
        public Kind kind; [NonSerialized] public Cypress boss;
        public Rect HitRect => boss ? boss.PartRect(kind) : new Rect(-9999, -9999, 0, 0);
        public override void Tick() { }
        public override void Sync(float a) { }
        public bool TakeHit(int dmg, int dir, HitKind k = HitKind.Melee) => boss.Damage(kind, dmg, k);
    }
}
