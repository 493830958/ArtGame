using UnityEngine;
using UnityEngine.InputSystem;

namespace ArtGame
{
    /// <summary>一个逻辑帧的输入。按下类的字段只在按下的那一帧为真。</summary>
    public struct InputFrame
    {
        public float x;
        public bool up, down, jumpHeld, jump, attack, dash, whirl, cast, restart;
        public bool Any => jump || attack || dash || whirl || cast;
    }

    /// <summary>键盘：A/D 移动，空格跳，J 攻击，K 泼彩，L 冲刺，Shift+L 旋风冲刺，S+空格 从屋顶落下。气流里用 W/S 换位置。同时支持手柄。</summary>
    public class GameInput : MonoBehaviour
    {
        InputFrame latched;

        /// <summary>方向输入要先松开过一次才算数。切换窗口、断开键盘或输入法抢键时，
        /// 系统可能收不到“松开”，按键会一直显示为按下，主角就会自己跑。</summary>
        struct Fresh
        {
            bool armed;
            public bool Read(bool held) { if (!held) armed = true; return held && armed; }
        }
        // 每个键单独判断：A 和 ← 不能合在一起，否则 ← 卡住时 A 也会跟着失效。
        // 静态：重新开始时，仍按着的方向键继续有效
        static Fresh keyA, keyLeft, keyD, keyRight, keyW, keyUp, keyS, keyDown, padLeft, padRight, padUp, padDown;
        /// <summary>所有方向键都要重新松开一次才算数。</summary>
        public static void ResetFresh() { keyA = keyLeft = keyD = keyRight = keyW = keyUp = keyS = keyDown = padLeft = padRight = padUp = padDown = default; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnGameStart() { ResetFresh(); }

        void OnEnable() { InputSystem.onDeviceChange += OnDevice; DisableIme(); }
        void OnDisable() { InputSystem.onDeviceChange -= OnDevice; }
        /// <summary>只有键盘、手柄真的断开或接上才重置。切换输入法时系统会报告 ConfigurationChanged，
        /// 那时重置会让正按着的 A、D 突然失效。</summary>
        void OnDevice(InputDevice d, InputDeviceChange c)
        {
            if (!(d is Keyboard || d is Gamepad)) return;
            if (c == InputDeviceChange.Added || c == InputDeviceChange.Removed || c == InputDeviceChange.Disconnected || c == InputDeviceChange.Reconnected) ResetFresh();
            if (c == InputDeviceChange.Added || c == InputDeviceChange.Reconnected || c == InputDeviceChange.ConfigurationChanged) DisableIme();
        }
        void OnApplicationFocus(bool focus) { ResetFresh(); latched = default; if (focus) DisableIme(); }

        /// <summary>游戏里不需要打字，关掉输入法，免得中文输入法抢走 A、D、J、K、L。</summary>
        static void DisableIme() { Keyboard.current?.SetIMEEnabled(false); }

        void Update()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            float x = 0;
            bool up = false, down = false, held = false;
            if (k != null)
            {
                // 用 | 而不是 ||：每个键每帧都要读到，才能记住它松开过
                if (keyA.Read(k.aKey.isPressed) | keyLeft.Read(k.leftArrowKey.isPressed)) x -= 1;
                if (keyD.Read(k.dKey.isPressed) | keyRight.Read(k.rightArrowKey.isPressed)) x += 1;
                down = keyS.Read(k.sKey.isPressed) | keyDown.Read(k.downArrowKey.isPressed);
                up = keyW.Read(k.wKey.isPressed) | keyUp.Read(k.upArrowKey.isPressed);
                held = k.spaceKey.isPressed;
                latched.jump |= k.spaceKey.wasPressedThisFrame;
                latched.attack |= k.jKey.wasPressedThisFrame;
                latched.cast |= k.kKey.wasPressedThisFrame;
                bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                if (k.lKey.wasPressedThisFrame) { if (shift) latched.whirl = true; else latched.dash = true; }
                latched.restart |= k.rKey.wasPressedThisFrame;
            }
            if (g != null)
            {
                float s = g.leftStick.x.ReadValue() + g.dpad.x.ReadValue();
                bool l = padLeft.Read(s < -.35f), r = padRight.Read(s > .35f);
                if (l || r) x = r ? 1 : -1;
                down |= padDown.Read(g.leftStick.y.ReadValue() < -.6f || g.dpad.down.isPressed);
                up |= padUp.Read(g.leftStick.y.ReadValue() > .5f || g.dpad.up.isPressed);
                held |= g.buttonSouth.isPressed;
                latched.jump |= g.buttonSouth.wasPressedThisFrame;
                latched.attack |= g.buttonWest.wasPressedThisFrame;
                latched.cast |= g.buttonNorth.wasPressedThisFrame;
                latched.dash |= g.buttonEast.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame;
                latched.whirl |= g.rightShoulder.wasPressedThisFrame;
                latched.restart |= g.selectButton.wasPressedThisFrame;
            }
            latched.x = Mathf.Clamp(x, -1, 1);
            latched.up = up; latched.down = down;
            latched.jumpHeld = held;
        }

        public InputFrame Consume()
        {
            var f = latched;
            latched.jump = latched.attack = latched.dash = latched.whirl = latched.cast = latched.restart = false;
            return f;
        }
    }
}
