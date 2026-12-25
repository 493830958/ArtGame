using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ArtGame
{
    /// <summary>Esc 暂停。可以继续、减弱画面流动、开关声音、从头开始。设置会记住。</summary>
    public class PauseMenu : MonoBehaviour
    {
        public Camera cam; public SpriteRenderer shade; public SpriteRenderer title, resume, motion, sound, restart; public Sprite motionOn, motionOff, soundOn, soundOff;
        public bool Paused { get; private set; }
        void Start() { Apply(); Show(false); }
        void OnDestroy() { Time.timeScale = 1; }
        static bool Reduce { get => PlayerPrefs.GetInt("ReduceMotion", 0) == 1; set => PlayerPrefs.SetInt("ReduceMotion", value ? 1 : 0); }
        static bool Mute { get => PlayerPrefs.GetInt("Mute", 0) == 1; set => PlayerPrefs.SetInt("Mute", value ? 1 : 0); }
        void Apply() { Game.I.world.reduceMotion = Reduce; AudioListener.volume = Mute ? 0 : 1; motion.sprite = Reduce ? motionOff : motionOn; sound.sprite = Mute ? soundOff : soundOn; }
        public void Show(bool on)
        {
            Paused = on; Time.timeScale = on ? 0 : 1; foreach (var r in new[] { shade, title, resume, motion, sound, restart }) r.enabled = on;
            float k = cam.orthographicSize / 5.2f; transform.localScale = Vector3.one * k; transform.localPosition = new Vector3(0, 0, 4); shade.transform.localScale = new Vector3(400, 400, 1);
        }
        public void ToggleMotion() { Reduce = !Reduce; Apply(); }
        public void ToggleSound() { Mute = !Mute; Apply(); }
        void Update()
        {
            var k = Keyboard.current; var g = Gamepad.current; if (Game.I.manual) return;
            if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame)) { Show(!Paused); Sfx.Play("Menu"); }
            if (!Paused) return;
            if ((k != null && k.mKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame)) ToggleMotion();
            if ((k != null && k.nKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)) ToggleSound();
            if ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.selectButton.wasPressedThisFrame)) { Show(false); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        }
    }
}
