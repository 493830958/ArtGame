using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGame.StarryNight
{
    /// <summary>一波敌人。at 留空时按主角的位置左右交替安排，落在地面上。</summary>
    [Serializable] public class Wave { public GameObject[] foes; public Vector2[] at; }

    /// <summary>一场小战斗：锁住镜头，一波一波来；打赢后点亮主线星。</summary>
    public class Arena : LevelGoal
    {
        public enum State { Waiting, Fighting, Pause, Lighting, Cleared }
        [Tooltip("活动范围")] public float left = 56.6f, right = 74.4f; [Tooltip("主角落地后走进这里就开始")] public Rect trigger;
        [Tooltip("战斗和点亮星星时的镜头")] public Vector2 fightCam, litCam; public float fightSize = 5.6f, litSize = 6.5f;
        public Solid[] walls; public MainStar star; public Wave[] waves; [Tooltip("点亮后才出现的上升气流")] public AirCurrent opens;
        public State Current { get; private set; }
        public override bool Cleared => Current == State.Cleared;
        public int Wave { get; private set; }
        readonly List<IFoe> alive = new List<IFoe>();
        int t;

        void Start() { SetWalls(false); if (opens) opens.on = false; }
        void SetWalls(bool on) { foreach (var w in walls) w.gameObject.SetActive(on); }

        public override void Tick()
        {
            t++;
            switch (Current)
            {
                case State.Waiting:
                    if (trigger.Contains(Game.I.player.pos) && Game.I.player.Grounded) { SetWalls(true); Game.I.cam.Lock(fightCam, fightSize); Wave = 0; Go(State.Pause); }
                    break;
                case State.Pause:
                    if (t < 45) break;
                    if (Wave < waves.Length) { Spawn(waves[Wave]); Wave++; Go(State.Fighting); }
                    else { Game.I.cam.Lock(litCam, litSize); Go(State.Lighting); }
                    break;
                case State.Fighting: alive.RemoveAll(w => !(w as Entity) || !(w as Entity).gameObject.activeSelf); if (alive.Count == 0) Go(State.Pause); break;
                case State.Lighting:
                    if (t == 40) star.Light();
                    if (t > 40 + 240) { SetWalls(false); if (opens) { opens.on = true; Sfx.Play("Gust"); } Game.I.cam.Unlock(); Go(State.Cleared); }
                    break;
            }
        }
        void Go(State s) { Current = s; t = 0; }

        void Spawn(Wave v)
        {
            // 从离主角较远的一侧开始，左右交替，不会直接出现在主角身上
            float px = Game.I.player.pos.x; int side = px < (left + right) / 2 ? 1 : -1;
            for (int i = 0; i < v.foes.Length; i++)
            {
                Vector2 p;
                if (v.at != null && i < v.at.Length) p = v.at[i];
                else
                {
                    int s = i % 2 == 0 ? side : -side; float x = Mathf.Clamp(px + s * (5f + i * .9f), left + 1.4f, right - 1.4f);
                    if (Mathf.Abs(x - px) < 3f) x = Mathf.Clamp(px - s * (5f + i * .9f), left + 1.4f, right - 1.4f);
                    p = new Vector2(x, Mover.GroundBelow(x, Game.I.player.pos.y + 1.5f));
                }
                var g = Instantiate(v.foes[i], p, Quaternion.identity); var w = g.GetComponent<WindowShade>(); if (w) { w.startAwake = false; w.sightRange = 30; }
                var c = g.GetComponent<Curl>(); if (c) { c.startAwake = false; c.sightRange = 30; }
                alive.Add(g.GetComponent<IFoe>());
            }
        }

        /// <summary>主角倒下后重来。</summary>
        public override void ResetFight()
        {
            if (Current == State.Lighting || Current == State.Cleared) return;
            foreach (var w in alive) { var e = w as Entity; if (e) { e.gameObject.SetActive(false); Destroy(e.gameObject); } }
            if (Current != State.Waiting) Game.I.cam.Unlock();
            alive.Clear(); SetWalls(false); Wave = 0; Go(State.Waiting);
        }
    }
}
