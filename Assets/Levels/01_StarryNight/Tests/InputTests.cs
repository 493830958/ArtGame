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
    }
}
