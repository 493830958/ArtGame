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

    public interface IHittable
    {
        Rect HitRect { get; }
        /// <summary>返回是否真的打中。</summary>
        bool TakeHit(int damage, int dir);
    }
}
