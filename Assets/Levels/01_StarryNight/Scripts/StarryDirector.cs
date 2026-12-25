using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>第一关的总导演：串起各段的目标、音乐层次、颜色恢复和结尾。</summary>
    public class StarryDirector : LevelGoal
    {
        public Arena[] arenas; public Cypress boss; public Ending ending; public MusicLayers music; public Sprite spike;
        [Header("天空")] public MainStar vortexStar; public Solid vortexCloud; public Stream vortexIn, vortexOut; public AirCurrent moonDraft;
        [Header("颜色恢复的分段")] public Rect moonRect, bossRect; public Vector2 moonCenter;
        public int MainStars { get; private set; }
        public override bool Cleared => ending.Done;
        bool firstStroke; int tick;

        void Awake() { MainStar.OnLit = OnStar; }
        void Start()
        {
            var p = Game.I.player; p.onFirstStroke = OnFirstStroke; music.Set(0, true); vortexOut.on = false;
            boss.onStart = () => { music.Set(5, true); }; boss.onReset = () => music.Set(5, false); boss.onFreed = () => music.Set(5, false); boss.onPhase = OnPhase;
        }
        void OnDestroy() { if (MainStar.OnLit == OnStar) MainStar.OnLit = null; }

        /// <summary>第一笔：地上留下第一道蓝色，音乐从这一刻开始。</summary>
        void OnFirstStroke() { if (firstStroke) return; firstStroke = true; music.Set(1, true); var p = Game.I.player; Game.I.world.Reveal(p.pos + new Vector2(p.Facing * 1.6f, .1f), 2.8f, .8f); }

        void OnStar(int i) { MainStars++; if (i == 1) music.Set(2, true); if (i == 2) music.Set(3, true); if (i == 3) music.Set(4, true); }
        void OnMoon() { Game.I.world.Reveal(moonCenter, 46, 5, moonRect); }
        void OnPhase(int n) { var c = new Vector2(bossRect.center.x + 4, 13); Game.I.world.Reveal(c, n == 2 ? 9 : 15, 2, bossRect); }

        public override void Tick()
        {
            tick++; var p = Game.I.player;
            if (!vortexStar.IsLit && p.Grounded && p.Ground == vortexCloud) vortexStar.Light();
            vortexIn.on = !vortexStar.IsLit; vortexOut.on = vortexStar.IsLit;
            music.Pitch(p.RidingOn == vortexOut ? Mathf.Lerp(1f, 1.22f, p.RideS / vortexOut.Length) : 1);
            if (boss.Cleared) ending.Begin();
        }
        public override void Sync(float a) { }
        public override void ResetFight() { foreach (var a in arenas) a.ResetFight(); boss.ResetFight(); }
    }
}
