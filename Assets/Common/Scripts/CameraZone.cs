using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>镜头分区：主角进入 area 后，镜头用这里的大小和边界，并切换到对应的背景。</summary>
    public class CameraZone : MonoBehaviour
    {
        public static readonly List<CameraZone> All = new List<CameraZone>();
        public Rect area; public float size = 5.2f, minX, maxX, minY = -1.6f, maxY = 1000; public int backdrop, priority;
        [Tooltip("为真时跟着落脚的地面走，跳跃时镜头不晃；为假时跟着主角上下走")] public bool followGround = true;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public static CameraZone Find(Vector2 p, CameraZone now)
        {
            CameraZone b = null; foreach (var z in All) if (z.area.Contains(p) && (b == null || z.priority > b.priority)) b = z;
            return b ? b : now;
        }
    }
}
