using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>收笔：走到丝柏脚下，丝柏先递出小漩涡，眼前的世界再化成一幅画，镜头拉远，露出整幅；点亮了几颗星，画里就亮几颗，最后出现画框。
    /// 画每单位 40 像素，和主角同一个比例：主角站的地方就是静帧里画着主角的地方。</summary>
    public class Ending : Entity
    {
        public enum State { Idle, Ready, Walk, Gift, Zoom, Stars, Flow, Frame, Done }
        public Cypress boss; public Gift gift; public SpriteRenderer pano, frame, title, wall, hint; [Tooltip("月亮、远山到草坡：跟着画一起淡入")] public SpriteRenderer[] layers; [Tooltip("大漩涡、小漩涡")] public SpriteRenderer[] swirls; [Tooltip("主线星和隐藏星依次亮起的顺序")] public SpriteRenderer[] stars, dims; public MusicLayers music;
        public float triggerX = -47.5f; public Vector2 center; public float size = 23.5f, frameSize = 33.1f, frameDrop = 6.4f; [Header("镜头")] public Vector2 giftCam = new Vector2(-52, 3.3f); public float giftSize = 4.5f; public Vector2 nearCam = new Vector2(-50.25f, 3.1f); public float nearSize = 6.6f;
        public State Current { get; private set; }
        public bool Done => Current == State.Done;
        public int Lit { get; private set; }
        public bool Flowing { get; private set; }
        static readonly float[] Turn = { -14, 20 };      // 每秒几度：大的顺时针，小的逆时针
        int t; Vector2 from; float fromSize; float kPano, kFrame, kTitle, kHint, kFlow; float[] kStar; MaterialPropertyBlock mpb; static readonly int Fade = Shader.PropertyToID("_Fade"), Amount = Shader.PropertyToID("_FlowAmount");

        void Awake() { mpb = new MaterialPropertyBlock(); kStar = new float[stars.Length]; Apply(); }
        public void Begin() { if (Current == State.Idle) Go(State.Ready); }
        void Go(State s) { Current = s; t = 0; }

        public override void Tick()
        {
            t++; var p = Game.I.player;
            switch (Current)
            {
                case State.Ready: if (t > 150 && p.pos.x < triggerX && p.Grounded && p.Current == Player.State.Normal) { Game.I.hud.gameObject.SetActive(false); Game.I.cam.Lock(giftCam, giftSize, .6f); gift.Begin(); Go(State.Walk); } break;
                case State.Walk: if (!gift.Walking) Go(State.Gift); break;
                case State.Gift: if (gift.T >= Gift.Length) { music.Only(1); p.body.sortingOrder = 65; Game.I.cam.Lock(nearCam, nearSize, .5f); Game.I.world.Reveal(center, 60, .5f); Go(State.Zoom); } break;
                case State.Zoom: kPano = Mathf.SmoothStep(0, 1, (t - 30) / 110f); boss.FadeTree(1 - kPano); if (t == 145) { from = Game.I.cam.Position; fromSize = Game.I.cam.Size; } if (t >= 145) PullBack(Mathf.SmoothStep(0, 1, (t - 145) / 200f)); if (t >= 355) Go(State.Stars); break;
                case State.Stars:
                    if (t % 26 == 1 && Lit < Mathf.Min(stars.Length, Game.I.GetComponent<StarryDirector>().MainStars + HiddenStar.Collected)) { Lit++; Sfx.Play("Star", .8f, .8f + .05f * Lit); }
                    if (t > Lit * 26 + 60) { Flowing = Lit == stars.Length; if (Flowing) Sfx.Play("StarLit"); Go(State.Flow); }
                    break;
                case State.Flow: if (t > (Flowing ? 240 : 40)) { Game.I.cam.Lock(center - Vector2.up * frameDrop, frameSize, .5f); Go(State.Frame); } break;
                case State.Frame: kFrame = Mathf.SmoothStep(0, 1, (t - 20) / 70f); kTitle = Mathf.Clamp01((t - 110) / 50f); if (t > 210) { Game.I.allowRestart = true; Go(State.Done); } break;
                case State.Done: kHint = Mathf.Clamp01(t / 40f); break;
            }
            if (Current >= State.Walk) gift.Step();
            for (int i = 0; i < Lit; i++) kStar[i] = Mathf.MoveTowards(kStar[i], 1, 1 / 22f);
            kFlow = Mathf.MoveTowards(kFlow, Flowing && !Game.I.world.reduceMotion ? 1 : 0, 1 / 48f); for (int i = 0; i < swirls.Length; i++) swirls[i].transform.Rotate(0, 0, Turn[i] / 60 * kFlow);
        }
        /// <summary>从主角身边拉到整幅画：两头慢、中间快，每一刻放大的比例均匀，画面朝一个固定点收拢。</summary>
        void PullBack(float z) { float s = fromSize * Mathf.Pow(size / fromSize, z); Game.I.cam.Lock(Vector2.Lerp(from, center, (s - fromSize) / (size - fromSize)), s, 23); }      // 23：镜头当帧就到位，快慢全由这里决定
        static void Show(SpriteRenderer r, float k) { r.enabled = k > 0; r.color = new Color(1, 1, 1, k); }
        void Apply()
        {
            pano.enabled = kPano > 0; pano.GetPropertyBlock(mpb); mpb.SetFloat(Fade, kPano); mpb.SetVector(Amount, new Vector4(.0118f, .0148f) * kFlow); pano.SetPropertyBlock(mpb);
            foreach (var r in layers) Show(r, kPano); foreach (var r in swirls) Show(r, kPano);
            for (int i = 0; i < stars.Length; i++) { Show(stars[i], kStar[i]); Show(dims[i], kStar[i] < 1 ? kPano : 0); }
            Show(frame, kFrame); Show(title, kTitle); Show(hint, kHint); wall.enabled = kPano > 0; wall.color = new Color(.17f, .15f, .15f, kPano);
        }
        public override void Sync(float a) { Apply(); gift.Draw(a); }
    }
}
