using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>主线星。点亮后颜色从这里向外扩散，区域内的窗户依次亮灯。</summary>
    public class MainStar : Entity
    {
        public SpriteRenderer dim, lit, glow; [Tooltip("第几颗主线星，从 1 开始")] public int index = 1;
        [Tooltip("颜色最远散到多远")] public float farRadius = 95; public Rect clip = new Rect(-9999, -9999, 19998, 19998);
        public static System.Action<int> OnLit;
        public bool IsLit { get; private set; }
        int t;
        public void Light()
        {
            if (IsLit) return;
            IsLit = true; t = 0;
            Game.I.world.RevealGrowing(transform.position, farRadius, clip);
            Game.I.player.HealFull(); Game.I.cam.Shake(.08f, 14); Fx.Burst(transform.position, 18, 1f); Sfx.Play("StarLit"); OnLit?.Invoke(index);
        }
        public override void Tick()
        {
            t++;
            if (!IsLit) return;
            foreach (var w in LitWindow.All)
            {
                if (!clip.Contains(w.transform.position)) continue;
                // 窗户比颜色的边缘晚半秒亮
                float start = 60 * (WorldColor.GrowTime(Vector2.Distance(w.transform.position, transform.position)) + .5f), k = Mathf.Clamp01((t - start) / 14f);
                w.Set(k < 1 && k > 0 ? k * (.6f + .4f * Mathf.Sign(Mathf.Sin(t * 1.3f))) : k);   // 亮起时闪两下
            }
        }
        public override void Sync(float a)
        {
            float k = IsLit ? Mathf.Clamp01(t / 18f) : 0, s = IsLit ? 1 + .35f * Mathf.Exp(-t / 12f) * Mathf.Sin(t * .5f) + .03f * Mathf.Sin(t * .05f) : 1;
            lit.color = new Color(1, 1, 1, k); dim.color = new Color(1, 1, 1, 1 - k); if (glow) glow.color = new Color(1, .86f, .42f, .62f * k);
            transform.localScale = Vector3.one * s;
            transform.rotation = Quaternion.Euler(0, 0, IsLit ? Mathf.Floor(t / 7.5f) * 1.2f : 0);
        }
    }
}
