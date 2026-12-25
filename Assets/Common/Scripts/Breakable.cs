using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>栅栏：平时挡路，冲刺可以撞开。</summary>
    public class Breakable : MonoBehaviour
    {
        static readonly string[] planks = { "Prop_Plank", "Prop_Plank_1", "Prop_Plank_2" };
        static readonly List<Breakable> all = new List<Breakable>();
        public Solid solid;
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        public static void BreakAhead(Rect r, int dir)
        {
            for (int i = all.Count - 1; i >= 0; i--) if (all[i].solid.Rect.Overlaps(r)) all[i].Break(dir);
        }

        void Break(int dir)
        {
            var lib = Game.I.lib; Vector2 p = transform.position;
            for (int i = 0; i < 6; i++)
            {
                var r = Fx.Make("Plank", lib.Sprite(planks[i % 3]), p + new Vector2(Random.Range(-.5f, .5f), Random.Range(.4f, 1.8f)), 12, lib.painted);
                var k = r.gameObject.AddComponent<Tumble>(); k.r = r; k.vel = new Vector2(dir * Random.Range(4f, 9f), Random.Range(3f, 8f)); k.spin = Random.Range(-14f, 14f);
            }
            Sfx.Play("Fence"); Fx.Burst(p + Vector2.up, 6, .7f); Game.I.HitStop(2); Game.I.cam.Shake(.1f, 7); Game.I.world.Reveal(p + Vector2.up, 2.2f, .5f);
            gameObject.SetActive(false);
        }
    }
}
