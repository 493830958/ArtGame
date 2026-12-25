using UnityEngine;

namespace ArtGame
{
    /// <summary>漩涡慢慢转。没有颜色时静止，颜色恢复后约 0.8 秒转起来；打开“减弱画面流动”时停下。</summary>
    public class Spin : MonoBehaviour
    {
        [Tooltip("度/秒，正数是逆时针")] public float speed = 18;
        float k;
        void LateUpdate()
        {
            if (!Game.I) return;
            var w = Game.I.world; k = Mathf.MoveTowards(k, !w.reduceMotion && w.IsRevealed(transform.position) ? 1 : 0, Time.deltaTime / .8f);
            if (k > 0) transform.Rotate(0, 0, speed * k * Time.deltaTime);
        }
    }
}
