using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>一套背景（天空、远山……）。编号小的画在上面；切换时上面那套淡入淡出，下面那套始终完整，不会露底。</summary>
    public class Backdrop : MonoBehaviour
    {
        public static readonly List<Backdrop> All = new List<Backdrop>(); static readonly int Id = Shader.PropertyToID("_Fade");
        public int index; float k = -1; SpriteRenderer[] rs; MaterialPropertyBlock mpb;
        void OnEnable() { All.Add(this); rs = GetComponentsInChildren<SpriteRenderer>(true); mpb = new MaterialPropertyBlock(); }
        void OnDisable() { All.Remove(this); }
        void Set(float v)
        {
            if (v == k) return; k = v;
            foreach (var r in rs) { r.enabled = v > .001f; r.GetPropertyBlock(mpb); mpb.SetFloat(Id, v); r.SetPropertyBlock(mpb); }
        }
        public static void Select(int target, bool snap)
        {
            float cover = 0;     // 更上层的背景里最不透明的一套
            for (int i = 0; i < 16; i++)
                foreach (var b in All)
                {
                    if (b.index != i) continue;
                    float goal = i == target ? 1 : 0, v = snap || b.k < 0 ? goal : Mathf.MoveTowards(b.k, goal, 1 / 50f);
                    if (i > target) v = 0;                                      // 在目标下面的，直接不画
                    else if (i == target && cover > 0 && b.k <= 0) v = 1;       // 上面还盖着别的背景，这套可以立刻完整
                    b.Set(v); cover = Mathf.Max(cover, v);
                }
            // 目标正在淡入时，保留它下面原来的那一套
            foreach (var b in All) if (b.index == target && b.k < 1) { foreach (var o in All) if (o.index == last && o.index > target) o.Set(1); return; }
            last = target;
        }
        static int last = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { last = -1; }
    }
}
