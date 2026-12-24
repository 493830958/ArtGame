using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    public class Tumble : Entity
    {
        public SpriteRenderer r; public Vector2 vel; public float spin; int t; float a;
        public override void Tick() { vel.y -= 24f / 60f; pos += vel / 60f; a += spin; transform.rotation = Quaternion.Euler(0, 0, a); if (++t > 55) { Destroy(gameObject); gameObject.SetActive(false); } }
    }
}
