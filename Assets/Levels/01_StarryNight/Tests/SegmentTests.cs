using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>逐段验证：每一段都能只靠正常操作走通。</summary>
    public class SegmentTests : BotTest
    {
        [UnityTest] public IEnumerator 段1_捡起画笔挥出第一笔() { yield return Wake(); }
        [UnityTest] public IEnumerator 段2_村庄到点亮主线星1() { Armed(); yield return Village(); }
        [UnityTest] public IEnumerator 段3_山丘到乘气流上天() { Armed(); Put(81); yield return Hills(); }
        [UnityTest] public IEnumerator 段4_踩圆环到月亮并穿过缺口() { Armed(); Put(170.6f, 34.2f); yield return Moon(); yield return Gap(); }
        [UnityTest] public IEnumerator 段5_小漩涡和空中战() { Armed(true); Put(149.2f, 52.6f); yield return Sky(); }
        [UnityTest] public IEnumerator 段5_大漩涡甩到丝柏脚下() { Armed(true); Put(79, 56); yield return Vortex(); }
        [UnityTest] public IEnumerator 段6_丝柏三个阶段() { Armed(true); Put(-33); yield return BossFight(); }
        [UnityTest] public IEnumerator 段7_收笔() { Armed(true); Put(-33); Run(5); Drive(() => Boss.Current == Cypress.State.Fighting, 300, () => new InputFrame { x = -1 }); Boss.DebugHp(0); Run(420); yield return Finish(); }
        /// <summary>从头玩到尾，不跳段。</summary>
        [UnityTest] public IEnumerator 完整流程_从醒来到画框()
        {
            int t0 = g.TickCount; yield return Wake(); yield return Village(); int t1 = g.TickCount; yield return Hills(); int t2 = g.TickCount; yield return Moon(); yield return Gap(); int t3 = g.TickCount; yield return Sky(); yield return Vortex(); int t4 = g.TickCount; yield return BossFight(false); int t5 = g.TickCount; yield return Finish();
            Debug.Log($"[Bot] 全程 {(g.TickCount - t0) / 60f:0} 秒：村庄 {(t1 - t0) / 60f:0}，山丘 {(t2 - t1) / 60f:0}，月亮 {(t3 - t2) / 60f:0}，天空 {(t4 - t3) / 60f:0}，丝柏 {(t5 - t4) / 60f:0}；最低生命 {minHp}"); Assert.AreEqual(5, dir.MainStars);
        }
    }
}
