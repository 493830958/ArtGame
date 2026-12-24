using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>教堂广场：锁住镜头，先来 2 个窗影，再来 3 个；打赢后点亮主线星 1。</summary>
    public class Arena : LevelGoal
    {
        public enum State { Waiting, Fighting, Pause, Lighting, Cleared }
        public float left = 56.6f, right = 74.4f; public Solid[] walls; public GameObject shadePrefab; public MainStar star;
        public int[] waves = { 2, 3 };
        public State Current { get; private set; }
        public override bool Cleared => Current == State.Cleared;
        public int Wave { get; private set; }
        readonly List<WindowShade> alive = new List<WindowShade>();
        int t;

        void Start() { SetWalls(false); }
        void SetWalls(bool on) { foreach (var w in walls) w.gameObject.SetActive(on); }

        public override void Tick()
        {
            t++;
            switch (Current)
            {
                case State.Waiting:
                    if (Game.I.player.pos.x > left + 2.2f && Game.I.player.Grounded) { SetWalls(true); Game.I.cam.Lock(new Vector2((left + right) / 2, 4.2f), 5.6f); Wave = 0; Go(State.Pause); }
                    break;
                case State.Pause:
                    if (t < 45) break;
                    if (Wave < waves.Length) { SpawnWave(waves[Wave]); Wave++; Go(State.Fighting); }
                    else { Game.I.cam.Lock(new Vector2((left + right) / 2, 5.1f), 6.5f); Go(State.Lighting); }
                    break;
                case State.Fighting: alive.RemoveAll(w => !w || !w.gameObject.activeSelf); if (alive.Count == 0) Go(State.Pause); break;
                case State.Lighting:
                    if (t == 40) star.Light();
                    if (t > 40 + 300) { SetWalls(false); Game.I.cam.Unlock(); Go(State.Cleared); }
                    break;
            }
        }
        void Go(State s) { Current = s; t = 0; }

        void SpawnWave(int n)
        {
            // 从离主角较远的一侧开始，左右交替，不会直接出现在主角身上
            float px = Game.I.player.pos.x; int side = px < (left + right) / 2 ? 1 : -1;
            for (int i = 0; i < n; i++)
            {
                int s = i % 2 == 0 ? side : -side; float x = Mathf.Clamp(px + s * (5f + i * .9f), left + 1.2f, right - 1.2f);
                if (Mathf.Abs(x - px) < 3f) x = Mathf.Clamp(px - s * (5f + i * .9f), left + 1.2f, right - 1.2f);
                var g = Instantiate(shadePrefab, new Vector3(x, 0, 0), Quaternion.identity); var w = g.GetComponent<WindowShade>(); w.startAwake = false; w.sightRange = 30; alive.Add(w);
            }
        }

        /// <summary>主角倒下后重来。</summary>
        public override void ResetFight()
        {
            if (Current == State.Lighting || Current == State.Cleared) return;
            foreach (var w in alive) if (w) { w.gameObject.SetActive(false); Destroy(w.gameObject); }
            alive.Clear(); SetWalls(false); Game.I.cam.Unlock(); Wave = 0; Go(State.Waiting);
        }
    }
}
