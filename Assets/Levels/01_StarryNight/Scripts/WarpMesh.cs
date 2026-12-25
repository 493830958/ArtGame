using System;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>把一张图铺在网格上，每帧给出每个网格点的位置：树身的摇摆、手臂和笔触的弯曲都靠它，不用逐帧出图。</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WarpMesh : MonoBehaviour
    {
        int nx, ny; Mesh mesh; Vector3[] v; Color[] col; Color tint = Color.white; MeshRenderer r; MaterialPropertyBlock mpb; Sprite shown; static readonly int Tex = Shader.PropertyToID("_MainTex");

        /// <summary>nx、ny 是横竖各分几格；flip 左右翻转贴图。</summary>
        public static WarpMesh Make(Transform parent, string name, Sprite s, int nx, int ny, int order, Material m, bool flip = false)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var w = g.AddComponent<WarpMesh>(); w.Build(s, nx, ny, order, m, flip); return w;
        }
        void Build(Sprite s, int nx, int ny, int order, Material m, bool flip)
        {
            this.nx = nx; this.ny = ny; r = GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order; mpb = new MaterialPropertyBlock(); mesh = new Mesh { name = "变形网格" }; mesh.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = mesh;
            int n = (nx + 1) * (ny + 1); v = new Vector3[n]; col = new Color[n]; var uv = new Vector2[n]; var tri = new int[nx * ny * 6]; int k = 0;
            for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float a = i / (float)nx; int q = j * (nx + 1) + i; uv[q] = new Vector2(flip ? 1 - a : a, j / (float)ny); col[q] = Color.white; }
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) { int q = j * (nx + 1) + i; tri[k++] = q; tri[k++] = q + nx + 1; tri[k++] = q + 1; tri[k++] = q + 1; tri[k++] = q + nx + 1; tri[k++] = q + nx + 2; }
            mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri; Show(s);
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }
        public void Show(Sprite s) { if (s == shown) return; shown = s; mpb.SetTexture(Tex, s.texture); r.SetPropertyBlock(mpb); }
        public int Order { set => r.sortingOrder = value; }
        /// <summary>整片染色和透明度；完全透明时不画。返回是否需要画。</summary>
        public bool Tint(float shade, float a)
        {
            bool on = a > .004f; if (r.enabled != on) r.enabled = on; if (!on) return false;
            var c = new Color(shade, shade, shade, Mathf.Min(1, a)); if (c == tint) return true; tint = c; for (int i = 0; i < col.Length; i++) col[i] = c; mesh.colors = col; return true;
        }
        /// <summary>f(横, 竖)：0–1，从图的左下角量起，返回那一点该在哪里。</summary>
        public void Map(Func<float, float, Vector2> f) { for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) v[j * (nx + 1) + i] = f(i / (float)nx, j / (float)ny); mesh.vertices = v; mesh.RecalculateBounds(); }

        Vector2[] line;
        /// <summary>整条笔触沿一串点弯过去，图的左端对应第一个点。at(0–1) 给出位置，half(0–1) 给出半宽。</summary>
        public void Ribbon(Func<float, Vector2> at, Func<float, float> half)
        {
            line ??= new Vector2[nx + 1]; for (int i = 0; i <= nx; i++) line[i] = at(i / (float)nx);
            for (int i = 0; i <= nx; i++)
            {
                var t = (line[Mathf.Min(i + 1, nx)] - line[Mathf.Max(i - 1, 0)]).normalized; var n = new Vector2(-t.y, t.x) * half(i / (float)nx);
                for (int j = 0; j <= ny; j++) v[j * (nx + 1) + i] = line[i] + n * (j * 2f / ny - 1);
            }
            mesh.vertices = v; mesh.RecalculateBounds();
        }
    }

    /// <summary>过所有控制点的自然样条，按长度取点。</summary>
    public class Curve
    {
        const int N = 44; readonly Vector2[] p = new Vector2[N + 1], tan = new Vector2[N + 1], tmp = new Vector2[N + 1]; readonly float[] cum = new float[N + 1];
        public float Length => cum[N];
        public void Set(Vector2[] c)
        {
            int m = c.Length; var s = new float[m]; for (int i = 1; i < m; i++) s[i] = s[i - 1] + Mathf.Max(1e-3f, Vector2.Distance(c[i], c[i - 1]));
            // 三对角方程：每个控制点的二阶导数，两端为 0
            var d2 = new Vector2[m]; var u = new Vector2[m]; var z = new float[m];
            for (int i = 1; i < m - 1; i++) { float a = s[i] - s[i - 1], b = s[i + 1] - s[i], l = 2 * (a + b) - a * z[i - 1]; z[i] = b / l; u[i] = (6 * ((c[i + 1] - c[i]) / b - (c[i] - c[i - 1]) / a) - a * u[i - 1]) / l; }
            for (int i = m - 2; i > 0; i--) d2[i] = u[i] - z[i] * d2[i + 1];
            for (int i = 0, k = 0; i <= N; i++)
            {
                float x = i / (float)N * s[m - 1]; while (k < m - 2 && x > s[k + 1]) k++; float h = s[k + 1] - s[k], a = (s[k + 1] - x) / h, b = 1 - a;
                p[i] = a * c[k] + b * c[k + 1] + ((a * a * a - a) * d2[k] + (b * b * b - b) * d2[k + 1]) * h * h / 6; cum[i] = i == 0 ? 0 : cum[i - 1] + Vector2.Distance(p[i - 1], p[i]);
            }
            for (int i = 0; i <= N; i++) tan[i] = (p[Mathf.Min(i + 1, N)] - p[Mathf.Max(i - 1, 0)]).normalized;
            for (int r = 0; r < 2; r++) { for (int i = 0; i <= N; i++) tmp[i] = (tan[Mathf.Max(i - 1, 0)] + 2 * tan[i] + tan[Mathf.Min(i + 1, N)]) / 4; Array.Copy(tmp, tan, N + 1); }      // 法线抹平一点，急弯处不打褶
        }
        public void At(float s, out Vector2 q, out Vector2 t)
        {
            int i = 0; while (i < N - 1 && cum[i + 1] < s) i++;
            float l = (s - cum[i]) / Mathf.Max(1e-4f, cum[i + 1] - cum[i]); q = Vector2.LerpUnclamped(p[i], p[i + 1], l); t = Vector2.Lerp(tan[i], tan[i + 1], l);
        }
    }
}
