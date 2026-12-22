using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A stone face that spits an arrow at regular beats. Its eyes flare just before.</summary>
    public class ArrowTrap : Hazard
    {
        public float period = 2.6f, speed = 11f, range = 14f, mouth = 0.66f;
        public GlowHalo eyes;
        float _t; bool _warned;
        void Start() { _t = (transform.position.x * 0.31f) % period; }
        void Update()
        {
            var g = GameRoot.I;
            float near = g != null && g.player != null ? Mathf.Abs(g.player.transform.position.x - transform.position.x) : 99f;
            if (near > range + 6f) { if (eyes != null) eyes.level = 0.5f; return; }       // asleep until the hero is in earshot
            _t += Time.deltaTime;
            float left = period - _t;
            if (eyes != null) eyes.level = left < 0.55f ? 1f + 3f * (1f - left / 0.55f) : 0.5f;
            if (left < 0.55f && !_warned) { _warned = true; Sfx.Play("gun_reload", 0.35f); }
            if (_t < period) return;
            _t = 0f; _warned = false;
            float dir = Flip;
            ArrowShot.Fire(transform.parent, (Vector2)transform.position + new Vector2(dir * 0.55f, mouth) * Size, (int)dir, speed, range, damage);
            Sfx.Play("kunai_throw", 0.7f);
        }
        public override bool Danger(out Rect area) { area = default(Rect); return false; }
    }
}
