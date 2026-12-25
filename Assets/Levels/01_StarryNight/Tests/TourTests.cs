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
    }
}
