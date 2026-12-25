using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>颜色修复：每个恢复点是一个扩散的圆，着色器负责笔触形状的边缘。</summary>
    public class WorldColor : MonoBehaviour
    {
        const int Max = 24;
        public Texture2D noise;
        [Tooltip("减弱画面流动：关闭天空笔触的流动")] public bool reduceMotion;

        class Spot { public Vector2 p; public float r, target, speed; public Vector4 clip; public bool grow; public int t; }
        static readonly Vector4 Everywhere = new Vector4(-9999, -9999, 9999, 9999);
        readonly List<Spot> spots = new List<Spot>();
        readonly Vector4[] data = new Vector4[Max], clips = new Vector4[Max];

        static readonly int Id = Shader.PropertyToID("_Reveal"), IdC = Shader.PropertyToID("_RevealClip"), IdN = Shader.PropertyToID("_RevealCount"), IdT = Shader.PropertyToID("_RevealNoise"), IdF = Shader.PropertyToID("_FlowEnabled");

        void OnEnable() { spots.Clear(); Push(); }

        /// <summary>clip 不为空时，颜色只在这个矩形里恢复，不会提前染到别的区域。</summary>
        public void Reveal(Vector2 p, float radius, float seconds, Rect? clip = null)
        {
            var q = clip.HasValue ? new Vector4(clip.Value.xMin, clip.Value.yMin, clip.Value.xMax, clip.Value.yMax) : Everywhere;
            // 已经被更大的恢复圈完全盖住的小圈没有用了，先清掉
            for (int i = spots.Count - 1; i >= 0; i--) foreach (var o in spots) if (o != spots[i] && o.r >= Vector2.Distance(o.p, spots[i].p) + spots[i].target && Inside(spots[i], o.clip)) { spots.RemoveAt(i); break; }
            if (spots.Count >= Max)
            {
                int k = 0; for (int i = 1; i < spots.Count; i++) if (spots[i].target < spots[k].target) k = i;
                spots.RemoveAt(k);
            }
            spots.Add(new Spot { p = p, target = radius, speed = radius / Mathf.Max(.01f, seconds), clip = q });
        }
        // 主线星点亮：起步慢、越来越快，2 秒到 23 单位
        const float GrowRadius = 23, GrowSeconds = 2, GrowPower = 1.55f;
        /// <summary>主线星的恢复圈走到 d 单位远需要几秒。</summary>
        public static float GrowTime(float d) => GrowSeconds * Mathf.Pow(Mathf.Max(0, d) / GrowRadius, 1 / GrowPower);
        public void RevealGrowing(Vector2 p, float radius, Rect? clip = null) { Reveal(p, radius, 1, clip); spots[spots.Count - 1].grow = true; }
        static bool Inside(Spot s, Vector4 c) => s.p.x - s.target >= c.x && s.p.y - s.target >= c.y && s.p.x + s.target <= c.z && s.p.y + s.target <= c.w;

        public void Tick()
        {
            foreach (var s in spots) s.r = s.grow ? Mathf.Min(s.target, GrowRadius * Mathf.Pow(++s.t / 60f / GrowSeconds, GrowPower)) : Mathf.MoveTowards(s.r, s.target, s.speed / 60f);
            Push();
        }

        /// <summary>某一点是否已经恢复颜色（忽略边缘噪声）。</summary>
        public bool IsRevealed(Vector2 p)
        {
            foreach (var s in spots) if (Vector2.Distance(s.p, p) < s.r && p.x > s.clip.x && p.y > s.clip.y && p.x < s.clip.z && p.y < s.clip.w) return true;
            return false;
        }

        void Push()
        {
            for (int i = 0; i < spots.Count; i++) data[i] = new Vector4(spots[i].p.x, spots[i].p.y, spots[i].r, spots[i].grow ? Mathf.Min(spots[i].target, GrowRadius * Mathf.Pow(Mathf.Max(0, spots[i].t - 30) / 60f / GrowSeconds, GrowPower)) : 0);      // w：半秒前的半径，远处的窗户跟着它亮
            for (int i = 0; i < spots.Count; i++) clips[i] = spots[i].clip;
            Shader.SetGlobalVectorArray(Id, data);
            Shader.SetGlobalVectorArray(IdC, clips);
            Shader.SetGlobalInt(IdN, spots.Count);
            Shader.SetGlobalFloat(IdF, reduceMotion ? 0 : 1);
            if (noise) Shader.SetGlobalTexture(IdT, noise);
        }
    }
}
