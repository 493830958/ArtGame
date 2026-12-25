using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>逐帧模拟输入的公共部分。设置环境变量 STARRY_SHOTS 为目录时，会保存关键画面截图。</summary>
    public abstract class LevelTest
    {
        protected Game g; protected Player p; protected StarryDirector dir;
        protected Arena Plaza => dir.arenas[0]; protected Arena Hill => dir.arenas[1]; protected Arena SkyFight => dir.arenas[2]; protected Cypress Boss => dir.boss;

        [UnitySetUp]
        public IEnumerator Load()
        {
            UnityEngine.Random.InitState(7); SceneManager.LoadScene("StarryNight"); yield return null;
            g = Game.I; g.manual = true; p = g.player; dir = (StarryDirector)g.goal; yield return null;
            Run(60);                                    // 等开场“草稿 → 上色”播完
            Assert.AreEqual(Player.State.Normal, p.Current);
        }

        protected void Run(int n, float x = 0, bool held = false) { for (int i = 0; i < n; i++) g.Step(new InputFrame { x = x, jumpHeld = held }); }
        protected void Do(InputFrame f) { g.Step(f); }
        protected bool Until(Func<bool> ok, int max, Func<InputFrame> f) { for (int i = 0; i < max; i++) { if (ok()) return true; g.Step(f()); } return ok(); }
        protected void Put(float x, float y = 0) { p.pos = p.prev = new Vector2(x, y); g.Step(default); g.cam.Snap(); }
        protected void Armed(bool whirl = false) { p.TakeBrush(); if (whirl) p.LearnWhirl(); }
        protected static void ClearFoes() { foreach (var e in Entity.All.ToArray()) if (e is IFoe) e.gameObject.SetActive(false); }
        protected static IFoe[] FoesAlive => Entity.All.OfType<IFoe>().Where(f => f.Alive).ToArray();
        protected GameObject Spawn(GameObject prefab, float dx, float dy = 0) { var o = UnityEngine.Object.Instantiate(prefab, new Vector3(p.pos.x + dx, p.pos.y + dy, 0), Quaternion.identity); g.Step(default); return o; }

        /// <summary>跳起并朝目标横坐标移动，落地为止；dash 为真时在最高点附近冲刺。</summary>
        protected void Jump(int dir, float x, bool dash = false, Func<bool> stop = null, bool whirl = false)
        {
            Do(new InputFrame { x = dir, jump = true, jumpHeld = true }); int n = 0; bool dashed = false;
            while (n++ < 160 && !(p.Grounded && n > 3) && !(stop != null && stop()))
            {
                bool d = (dash || whirl) && !dashed && p.VelY < 4f; dashed |= d; Do(new InputFrame { x = p.pos.x * dir < x * dir ? dir : 0, jumpHeld = true, dash = d && !whirl, whirl = d && whirl });
            }
        }

        protected IEnumerator Shot(string name, int w = 1600, int h = 900)
        {
            var folder = Environment.GetEnvironmentVariable("STARRY_SHOTS"); if (string.IsNullOrEmpty(folder)) yield break;
            g.Sync(1); yield return null; yield return null;      // 先摆好镜头再等一帧，让跟着镜头显示的笔触就位
            var rt = new RenderTexture(w, h, 24); var c = g.cam.cam; c.targetTexture = rt; c.aspect = (float)w / h; g.Sync(1); if (g.hud.gameObject.activeInHierarchy) g.hud.Refresh(); c.Render();
            RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; c.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG()); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t);
        }
    }
}
