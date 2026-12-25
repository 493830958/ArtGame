using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>各处取景：确认每一段的画面都搭好了，没有露底。</summary>
    public class TourTests : LevelTest
    {
        [UnityTest] public IEnumerator 各段画面()
        {
            yield return Shot("tour_00_start"); Armed(true);
            foreach (var (n, x, y) in new[] { ("01_brush", 8f, 0f), ("02_edge", 82f, 0f), ("03_wind", 95f, 1.6f), ("04_curl", 112f, 3f), ("05_valley", 126f, -1.2f), ("06_pit", 144f, 6.2f), ("07_top", 159f, 11f), ("08_moon0", 171f, 34.2f), ("09_moon1", 166f, 45f), ("10_moon2", 166f, 52.6f), ("11_cloud", 149f, 52.6f), ("13_skyfight", 104f, 55f), ("14_cp", 79f, 56f), ("15_vortex", 40f, 57.2f), ("16_star6", 2.8f, 71.8f), ("17_boss", -31f, 0f) })
            { Put(x, y + .05f); Run(20); yield return Shot("tour_" + n); foreach (var a in dir.arenas) a.ResetFight(); g.cam.Unlock(); }
        }

        /// <summary>和 概念图/场景背景/静帧、预览-村庄恢复颜色.gif 对照用。</summary>
        [UnityTest] public IEnumerator 村庄恢复颜色()
        {
            Armed(true); ClearFoes(); Plaza.gameObject.SetActive(false); Put(66, .05f); Run(20); Plaza.star.Light();      // 不开打，镜头才不会锁在广场上
            foreach (int n in new[] { 30, 30, 30, 30, 40 }) { Run(n); yield return Shot("color_" + (color += n).ToString("000")); }
            Run(300); foreach (var l in LitWindow.All) if (l.transform.position.x < 84 && l.transform.position.x > -10) Assert.AreEqual(l.alpha, l.r.color.a, .01f, "全村窗户都应当亮了");
            foreach (var (n, x, y) in new[] { ("a", 1f, 0f), ("b", 13f, 0f), ("c", 25f, 4f), ("d", 34f, 0f), ("e", 41f, 4.7f), ("f", 52f, 0f), ("g", 50f, 5.6f), ("h", 67f, 0f), ("i", 83f, 0f) }) { Put(x, y + .05f); Run(20); yield return Shot("village_" + n); }
            foreach (var (n, x, y) in new[] { ("left", -8f, 0f), ("mid", 40f, 4.7f), ("right", 83f, 0f) }) { Put(x, y + .05f); Run(40); yield return Shot("wide_" + n, 2560, 1080); }      // 21:9 也不能露底
            Put(13, .05f); Run(40); yield return Shot("hd", 1920, 1080);
        }
        /// <summary>和 静帧/③山丘*.jpg 对照用：先灰色走一遍，点亮后再走一遍，最后看超宽屏两端和上升途中。</summary>
        [UnityTest] public IEnumerator 山丘恢复颜色()
        {
            Armed(true); ClearFoes(); Hill.gameObject.SetActive(false); var at = new[] { ("a", 84.5f, 0f), ("b", 93f, 1.4f), ("c", 101f, 2.8f), ("d", 113f, 3f), ("e", 126f, -1.2f), ("f", 133f, 4.6f), ("g", 143f, 6.2f), ("h", 154.5f, 8f), ("i", 160f, 12f), ("j", 172f, 12f) };
            foreach (var (n, x, y) in at) { Put(x, Mathf.Max(y, HeightAt(x)) + .05f); Run(50); yield return Shot("hillgray_" + n); }
            Hill.star.Light(); Run(60); yield return Shot("hillgrow"); Run(420);
            foreach (var l in LitWindow.All) if (l.transform.position.x > 84 && l.transform.position.x < 200) Assert.AreEqual(l.alpha, l.r.color.a, .01f);
            foreach (var (n, x, y) in at) { Put(x, Mathf.Max(y, HeightAt(x)) + .05f); Run(50); yield return Shot("hill_" + n); }
            foreach (var (n, x) in new[] { ("l", 85f), ("m", 149f), ("r", 178f) }) { Put(x, Mathf.Max(HeightAt(x), 10.6f * (x == 149 ? 1 : 0)) + .05f); g.cam.Snap(); yield return Shot("hillwide_" + n, 2560, 1080); }
            Hill.opens.on = true; Put(175, 13); for (int i = 0; i < 3; i++) { Run(40); yield return Shot("hillup_" + i); }
        }
        static float HeightAt(float x) { foreach (var h in HeightGround.All) if (h.Contains(x)) return h.At(x); return -99; }
        int color;
    }
}
