using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ArtGame.StarryNight.Tests
{
    /// <summary>走真实的键盘输入通道（不是模拟的 InputFrame）。</summary>
    public class InputTests
    {
        Keyboard kb;

        [SetUp] public void Setup()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            kb = InputSystem.AddDevice<Keyboard>(); kb.MakeCurrent();
        }
        [TearDown] public void Down() { InputSystem.RemoveDevice(kb); }

        IEnumerator Hold(float seconds, params Key[] keys)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(keys)); yield return null; yield return null;
            yield return new WaitForSeconds(seconds);
        }

        [UnityTest] public IEnumerator 开局前卡住的方向键不会让主角自己跑()
        {
            yield return Hold(.1f, Key.A);                       // 进入场景前 A 就“按着”，一直没收到松开
            GameInput.ResetFresh();                              // 相当于刚启动游戏
            SceneManager.LoadScene("StarryNight"); yield return null; var p = Game.I.player; float x0 = p.pos.x;
            yield return new WaitForSeconds(1.4f);
            Assert.IsTrue(kb.aKey.isPressed, "前提：键盘状态里 A 仍是按下"); Assert.AreEqual(x0, p.pos.x, .01f, "没有新的按键，主角应当站着不动");
            yield return Hold(.1f); yield return Hold(.35f, Key.D); Assert.Greater(p.pos.x, x0 + 1f, "按 D 应当向右");
            yield return Hold(.1f); float x1 = p.pos.x; yield return Hold(.35f, Key.A); Assert.Less(p.pos.x, x1 - 1f, "松开后重新按 A 应当正常向左");
            yield return Hold(.15f); float x2 = p.pos.x; yield return new WaitForSeconds(.3f); Assert.AreEqual(x2, p.pos.x, .01f, "松开就停");
        }

        [UnityTest] public IEnumerator 左方向键一直卡住时_A和D照常能用()
        {
            yield return Hold(.1f, Key.LeftArrow); GameInput.ResetFresh();
            SceneManager.LoadScene("StarryNight"); yield return null; var p = Game.I.player; float x0 = p.pos.x;
            yield return new WaitForSeconds(1.4f); Assert.AreEqual(x0, p.pos.x, .01f, "卡住的键不应让主角自己跑");
            yield return Hold(.35f, Key.LeftArrow, Key.A); Assert.Less(p.pos.x, x0 - 1f, "按 A 应当向左");
            yield return Hold(.15f, Key.LeftArrow); float x1 = p.pos.x; yield return new WaitForSeconds(.3f); Assert.AreEqual(x1, p.pos.x, .01f, "松开 A 就停");
            yield return Hold(.35f, Key.LeftArrow, Key.D); Assert.Greater(p.pos.x, x1 + 1f, "按 D 应当向右");
        }

        [UnityTest] public IEnumerator 下方向键一直卡住时_跳跃不会变成落下()
        {
            yield return Hold(.1f, Key.DownArrow); GameInput.ResetFresh();
            SceneManager.LoadScene("StarryNight"); yield return null; yield return new WaitForSeconds(.2f); var input = Game.I.input; Game.I.manual = true;
            yield return Hold(.1f, Key.DownArrow); Assert.IsFalse(input.Consume().down, "卡住的下键不算数");
            yield return Hold(.1f, Key.DownArrow, Key.S); Assert.IsTrue(input.Consume().down, "S 照常能用");
            yield return Hold(.1f, Key.DownArrow, Key.W); Assert.IsTrue(input.Consume().up, "W 照常能用");
        }

        /// <summary>按着 A 时，系统报告键盘布局变了、鼠标断开又连上，都不该让主角停下。</summary>
        [UnityTest] public IEnumerator 按住A时_无关的设备变化不会打断走路()
        {
            GameInput.ResetFresh(); SceneManager.LoadScene("StarryNight"); yield return null; var p = Game.I.player; yield return Hold(1.2f);
            float x0 = p.pos.x; yield return Hold(.07f, Key.A); InputSystem.QueueConfigChangeEvent(kb); yield return new WaitForSeconds(.3f); float a = x0 - p.pos.x;
            yield return Hold(.2f); x0 = p.pos.x; yield return Hold(.07f, Key.D); var m = InputSystem.AddDevice<Mouse>(); yield return null; InputSystem.RemoveDevice(m); yield return new WaitForSeconds(.3f); float d = p.pos.x - x0;
            Assert.Greater(a, 1.5f, "键盘布局变化后应当继续向左"); Assert.Greater(d, 1.5f, "鼠标插拔后应当继续向右");
        }
    }
}
