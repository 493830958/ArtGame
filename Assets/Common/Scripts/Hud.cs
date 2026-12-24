using System.Collections.Generic;
using UnityEngine;

namespace ArtGame
{
    /// <summary>左上角：5 点生命、3 格颜料。跟着镜头缩放。</summary>
    public class Hud : MonoBehaviour
    {
        public Camera cam; public SpriteRenderer[] hp, paint; public Sprite hpOn, hpOff, paintOn, paintOff; public float designSize = 5.2f;
        int hpPulse, paintPulse, deny;
        public void PulseHp() { hpPulse = 16; }
        public void PulsePaint() { paintPulse = 16; }
        public void DenyPaint() { deny = 18; }
        public void Tick() { if (hpPulse > 0) hpPulse--; if (paintPulse > 0) paintPulse--; if (deny > 0) deny--; }
        void LateUpdate() { Refresh(); }
        public void Refresh()
        {
            var p = Game.I.player; float k = cam.orthographicSize / designSize;
            transform.localScale = Vector3.one * k; transform.localPosition = new Vector3(-cam.orthographicSize * cam.aspect + .45f * k, cam.orthographicSize - .45f * k, 5);
            for (int i = 0; i < hp.Length; i++) { hp[i].sprite = i < p.Hp ? hpOn : hpOff; hp[i].transform.localScale = Vector3.one * (.85f + .22f * hpPulse / 16f); }
            for (int i = 0; i < paint.Length; i++)
            {
                paint[i].sprite = i < p.Paint ? paintOn : paintOff; paint[i].transform.localScale = Vector3.one * (.72f + .15f * paintPulse / 16f);
                paint[i].transform.localPosition = new Vector3(i * .72f + (deny > 0 ? .06f * Mathf.Sin(deny * 1.8f) : 0), -.62f, 0);
            }
        }
    }
}
