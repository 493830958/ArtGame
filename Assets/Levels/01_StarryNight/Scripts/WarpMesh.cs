using System;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>把一张图铺在网格上，按函数变形：树身的摇摆、手臂的弯曲都靠它，不用逐帧出图。</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WarpMesh : MonoBehaviour
    {
        public Sprite sprite; public int nx = 4, ny = 16, order; public Material material;
        Mesh mesh; Vector3[] v; Vector2[] src; Color[] col; MeshRenderer r; MaterialPropertyBlock mpb; static readonly int Tex = Shader.PropertyToID("_MainTex");
        public Bounds Source => sprite.bounds;

        void Awake()
        {
            r = GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.sortingOrder = order; mpb = new MaterialPropertyBlock(); mesh = new Mesh { name = "变形网格" }; mesh.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = mesh;
            int n = (nx + 1) * (ny + 1); v = new Vector3[n]; src = new Vector2[n]; col = new Color[n]; var uv = new Vector2[n]; var tri = new int[nx * ny * 6]; var b = sprite.bounds; int k = 0;
            for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float a = i / (float)nx, c = j / (float)ny; int q = j * (nx + 1) + i; uv[q] = new Vector2(a, c); src[q] = new Vector2(Mathf.Lerp(b.min.x, b.max.x, a), Mathf.Lerp(b.min.y, b.max.y, c)); v[q] = src[q]; col[q] = Color.white; }
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { int q = j * (nx + 1) + i; tri[k++] = q; tri[k++] = q + nx + 1; tri[k++] = q + 1; tri[k++] = q + 1; tri[k++] = q + nx + 1; tri[k++] = q + nx + 2; }
            mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri; Show(sprite);
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }
        public void Show(Sprite s) { mpb.SetTexture(Tex, s.texture); r.SetPropertyBlock(mpb); }
        public int Order { set => r.sortingOrder = value; }
        public bool Visible { get => r.enabled; set => r.enabled = value; }
        public void Fade(float a) { for (int i = 0; i < col.Length; i++) col[i] = new Color(1, 1, 1, a); mesh.colors = col; }
        public void Warp(Func<Vector2, Vector2> f) { for (int i = 0; i < v.Length; i++) v[i] = f(src[i]); mesh.vertices = v; mesh.RecalculateBounds(); }
    }

    /// <summary>由控制点连成的平滑曲线，可以按长度取点，两端顺着切线延长。</summary>
    public class Curve
    {
        const int N = 32; readonly Vector2[] p = new Vector2[N + 1]; readonly float[] cum = new float[N + 1];
        public float Length => cum[N];
        public void Set(Vector2[] c)
        {
            int m = c.Length - 1;
            for (int i = 0; i <= N; i++)
            {
                float u = i / (float)N * m; int k = Mathf.Min((int)u, m - 1); float t = u - k; Vector2 a = k > 0 ? c[k - 1] : c[0] * 2 - c[1], b = c[k], d = c[k + 1], e = k + 2 <= m ? c[k + 2] : c[m] * 2 - c[m - 1];
                p[i] = .5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t); cum[i] = i == 0 ? 0 : cum[i - 1] + Vector2.Distance(p[i - 1], p[i]);
            }
        }
        public void At(float s, out Vector2 q, out Vector2 tan)
        {
            int i = 0; while (i < N - 1 && cum[i + 1] < s) i++;
            float l = Mathf.Max(1e-4f, cum[i + 1] - cum[i]); tan = (p[Mathf.Min(i + 2, N)] - p[Mathf.Max(i - 1, 0)]).normalized; q = Vector2.LerpUnclamped(p[i], p[i + 1], (s - cum[i]) / l);
        }
    }
}
