using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>检查点：主角落地站进 area 就生效。order 大的覆盖小的，路线可以往回走。</summary>
    public class Checkpoint : MonoBehaviour
    {
        public static readonly List<Checkpoint> All = new List<Checkpoint>();
        public Rect area; public int order;
        public Vector2 Spawn => transform.position;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
    }
}
