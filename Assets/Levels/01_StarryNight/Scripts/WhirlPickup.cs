using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>月亮上的旋风：站上云台碰到就学会旋风冲刺，并补满颜料。</summary>
    public class WhirlPickup : Entity
    {
        public SpriteRenderer body; [Tooltip("转一圈的各张图，每张 3 帧")] public Sprite[] frames; public GameObject showAfter; int t; bool got;
        void Start() { if (showAfter) showAfter.SetActive(false); }
        public override void Tick()
        {
            t++; var p = Game.I.player; if (got || !p.Grounded || Vector2.Distance(p.pos + Vector2.up * .8f, pos) > 1.3f) return;
            got = true; p.LearnWhirl(); Sfx.Play("Power"); Fx.Burst(pos, 20, 1f); Game.I.HitStop(8); Game.I.cam.Shake(.08f, 12); Game.I.goal.SendMessage("OnMoon", SendMessageOptions.DontRequireReceiver); if (showAfter) showAfter.SetActive(true); gameObject.SetActive(false);
        }
        public override void Sync(float a) { body.sprite = frames[t / 3 % frames.Length]; transform.position = pos + new Vector2(0, .12f * Mathf.Sin(t * .05f)); }
    }
}
