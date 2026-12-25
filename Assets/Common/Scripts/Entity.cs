using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>所有会动的东西。逻辑固定每秒 60 帧，画面在两个逻辑帧之间插值。</summary>
    public abstract class Entity : MonoBehaviour
    {
        public static readonly List<Entity> All = new List<Entity>();
        [HideInInspector] public Vector2 pos, prev;

        protected virtual void OnEnable() { pos = prev = transform.position; All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        public abstract void Tick();
        public virtual void Sync(float a)
        {
            var p = Vector2.Lerp(prev, pos, a);
            transform.position = new Vector3(p.x, p.y, transform.position.z);
        }
    }

    public enum HitKind { Melee, Shot, Whirl }

    /// <summary>敌人：用来统计还剩几个、有几个正在出招。</summary>
    public interface IFoe { bool Alive { get; } bool Attacking { get; } }

    public static class Foes { public static int Attacking { get { int n = 0; foreach (var e in Entity.All) if (e is IFoe f && f.Attacking) n++; return n; } } }

    public interface IHittable
    {
        Rect HitRect { get; }
        /// <summary>返回是否真的打中。</summary>
        bool TakeHit(int damage, int dir, HitKind kind = HitKind.Melee);
    }
}
