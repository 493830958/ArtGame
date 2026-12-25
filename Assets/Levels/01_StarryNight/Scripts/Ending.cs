using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>收笔：走到丝柏脚下，眼前的世界先化成一幅画，镜头再拉远，露出整幅；点亮了几颗星，画里就亮几颗，最后出现画框。</summary>
    public class Ending : Entity
    {
        public enum State { Idle, Ready, Zoom, Stars, Flow, Frame, Done }
        public Cypress boss; public SpriteRenderer pano, frame, title, wall, hint; public SpriteRenderer[] stars; [Tooltip("主线星和隐藏星依次亮起的顺序")] public float triggerX = -47.5f; public Vector2 center; public float size = 13.2f, frameSize = 17.6f, frameDrop = 2.6f; public MusicLayers music;
        public State Current { get; private set; }
        public bool Done => Current == State.Done;
        public int Lit { get; private set; }
        public bool Flowing { get; private set; }
        int t; float kPano, kFrame, kTitle, kHint; float[] kStar; MaterialPropertyBlock mpb; static readonly int Fade = Shader.PropertyToID("_Fade"), Amount = Shader.PropertyToID("_FlowAmount");

        void Awake() { mpb = new MaterialPropertyBlock(); kStar = new float[stars.Length]; Apply(); }
        public void Begin() { if (Current == State.Idle) Go(State.Ready); }
        void Go(State s) { Current = s; t = 0; }

        public override void Tick()
        {
            t++; var p = Game.I.player;
            switch (Current)
            {
                case State.Ready: if (t > 150 && p.pos.x < triggerX && p.Grounded) { music.Only(1); Game.I.hud.gameObject.SetActive(false); p.body.sortingOrder = 64; Game.I.cam.Lock(center + new Vector2(-.9f, -5.2f), 7, .5f); Game.I.world.Reveal(center, 60, .5f); Go(State.Zoom); } break;
                case State.Zoom: kPano = Mathf.SmoothStep(0, 1, (t - 30) / 110f); boss.FadeTree(1 - kPano); if (t == 150) Game.I.cam.Lock(center, size, .42f); if (t >= 330) Go(State.Stars); break;
                case State.Stars:
                    if (t % 26 == 1 && Lit < Mathf.Min(stars.Length, Game.I.GetComponent<StarryDirector>().MainStars + HiddenStar.Collected)) { Lit++; Sfx.Play("Star", .8f, .8f + .05f * Lit); }
                    if (t > Lit * 26 + 60) { Flowing = Lit == stars.Length; if (Flowing) Sfx.Play("StarLit"); Go(State.Flow); }
                    break;
                case State.Flow: if (t > (Flowing ? 240 : 40)) { Game.I.cam.Lock(center - Vector2.up * frameDrop, frameSize, .5f); Go(State.Frame); } break;
                case State.Frame: kFrame = Mathf.SmoothStep(0, 1, (t - 20) / 70f); kTitle = Mathf.Clamp01((t - 110) / 50f); if (t > 210) { Game.I.allowRestart = true; Go(State.Done); } break;
                case State.Done: kHint = Mathf.Clamp01(t / 40f); break;
            }
            for (int i = 0; i < Lit; i++) kStar[i] = Mathf.MoveTowards(kStar[i], 1, 1 / 22f);
        }
        void Apply()
        {
            pano.enabled = kPano > 0; pano.GetPropertyBlock(mpb); mpb.SetFloat(Fade, kPano); mpb.SetVector(Amount, Flowing ? new Vector4(.012f, .015f) : Vector4.zero); pano.SetPropertyBlock(mpb);
            for (int i = 0; i < stars.Length; i++) { stars[i].enabled = kStar[i] > 0; stars[i].color = new Color(1, 1, 1, kStar[i]); }
            frame.color = new Color(1, 1, 1, kFrame); wall.color = new Color(.17f, .15f, .15f, kPano); title.color = new Color(1, 1, 1, kTitle); hint.color = new Color(1, 1, 1, kHint);
            frame.enabled = kFrame > 0; wall.enabled = kPano > 0; title.enabled = kTitle > 0; hint.enabled = kHint > 0;
        }
        public override void Sync(float a) { Apply(); }
    }
}
