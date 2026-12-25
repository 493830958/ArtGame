using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>视差层。factor 为 1 时和可行走层一起动，为 0 时贴在镜头上。</summary>
    public class Parallax : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<Parallax> All = new System.Collections.Generic.List<Parallax>();
        public float factor = .5f, factorY = .8f; public Vector2 home, refCam; public bool cover;
        [Tooltip("镜头高过这里就不画（前景草贴在画面底边，不能跟着升到天上）")] public float maxCamY = 9999;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public void Apply(Vector2 c, Camera cam)
        {
            transform.position = new Vector3(home.x + (c.x - refCam.x) * (1 - factor), home.y + (c.y - refCam.y) * (1 - factorY), transform.position.z);
            if (maxCamY < 9999) { var r = GetComponent<SpriteRenderer>(); bool on = c.y < maxCamY; if (r.enabled != on) r.enabled = on; }
            if (!cover) return;
            // 天空始终铺满画面，兼顾超宽屏
            var b = GetComponent<SpriteRenderer>().sprite.bounds.size; float need = Mathf.Max((cam.orthographicSize * cam.aspect * 2 + 4.4f) / b.x, (cam.orthographicSize * 2 + .6f) / b.y);
            float k = Mathf.Max(1, need); transform.localScale = Vector3.one * k; var half = b * k / 2; float mx = Mathf.Max(0, half.x - cam.orthographicSize * cam.aspect - .2f), my = Mathf.Max(0, half.y - cam.orthographicSize - .2f);
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, c.x - mx, c.x + mx), Mathf.Clamp(transform.position.y, c.y - my, c.y + my), transform.position.z);
        }
    }
}
