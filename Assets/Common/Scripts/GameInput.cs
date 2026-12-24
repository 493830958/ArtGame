using UnityEngine;
using UnityEngine.InputSystem;

namespace ArtGame
{
    /// <summary>一个逻辑帧的输入。按下类的字段只在按下的那一帧为真。</summary>
    public struct InputFrame
    {
        public float x;
        public bool down, jumpHeld, jump, attack, dash, cast, restart;
        public bool Any => jump || attack || dash || cast;
    }

    /// <summary>键盘：A/D 移动，空格跳，J 攻击，K 泼彩，L 冲刺，S+空格 从屋顶落下。同时支持手柄。</summary>
    public class GameInput : MonoBehaviour
    {
        InputFrame latched;

        void Update()
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            float x = 0;
            bool down = false, held = false;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
                down = k.sKey.isPressed || k.downArrowKey.isPressed;
                held = k.spaceKey.isPressed;
                latched.jump |= k.spaceKey.wasPressedThisFrame;
                latched.attack |= k.jKey.wasPressedThisFrame;
                latched.cast |= k.kKey.wasPressedThisFrame;
                latched.dash |= k.lKey.wasPressedThisFrame;
                latched.restart |= k.rKey.wasPressedThisFrame;
            }
            if (g != null)
            {
                float s = g.leftStick.x.ReadValue() + g.dpad.x.ReadValue();
                if (Mathf.Abs(s) > .35f) x = Mathf.Sign(s);
                down |= g.leftStick.y.ReadValue() < -.6f || g.dpad.down.isPressed;
                held |= g.buttonSouth.isPressed;
                latched.jump |= g.buttonSouth.wasPressedThisFrame;
                latched.attack |= g.buttonWest.wasPressedThisFrame;
                latched.cast |= g.buttonNorth.wasPressedThisFrame;
                latched.dash |= g.buttonEast.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame;
                latched.restart |= g.selectButton.wasPressedThisFrame;
            }
            latched.x = Mathf.Clamp(x, -1, 1);
            latched.down = down;
            latched.jumpHeld = held;
        }

        public InputFrame Consume()
        {
            var f = latched;
            latched.jump = latched.attack = latched.dash = latched.cast = latched.restart = false;
            return f;
        }
    }
}
