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

        class Spot { public Vector2 p; public float r, target, speed; }
        readonly List<Spot> spots = new List<Spot>();
        readonly Vector4[] data = new Vector4[Max];

        static readonly int Id = Shader.PropertyToID("_Reveal"), IdN = Shader.PropertyToID("_RevealCount"), IdT = Shader.PropertyToID("_RevealNoise"), IdF = Shader.PropertyToID("_FlowEnabled");

        void OnEnable() { spots.Clear(); Push(); }

        public void Reveal(Vector2 p, float radius, float seconds)
        {
            if (spots.Count >= Max)
            {
                int k = 0; for (int i = 1; i < spots.Count; i++) if (spots[i].target < spots[k].target) k = i;
                spots.RemoveAt(k);
            }
            spots.Add(new Spot { p = p, target = radius, speed = radius / Mathf.Max(.01f, seconds) });
        }

        public void Tick()
        {
            foreach (var s in spots) s.r = Mathf.MoveTowards(s.r, s.target, s.speed / 60f);
            Push();
        }

        /// <summary>某一点是否已经恢复颜色（忽略边缘噪声）。</summary>
        public bool IsRevealed(Vector2 p)
        {
            foreach (var s in spots) if (Vector2.Distance(s.p, p) < s.r) return true;
            return false;
        }

        void Push()
        {
            for (int i = 0; i < spots.Count; i++) data[i] = new Vector4(spots[i].p.x, spots[i].p.y, spots[i].r, 0);
            Shader.SetGlobalVectorArray(Id, data);
            Shader.SetGlobalInt(IdN, spots.Count);
            Shader.SetGlobalFloat(IdF, reduceMotion ? 0 : 1);
            if (noise) Shader.SetGlobalTexture(IdT, noise);
        }
    }
}
