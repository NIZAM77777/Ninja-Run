using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A fire that dies down and flares up again. Cross while it is low.</summary>
    public class FirePit : Hazard
    {
        public FlameFlicker flame;
        public GlowHalo glow;
        public float burn = 1.7f, rest = 1.5f;
        float _t, _size = 1f;
        bool Burning { get { return _t < burn; } }
        Vector2 Centre { get { return (Vector2)transform.position + new Vector2(0f, 0.62f) * Size; } }
        void Start() { _t = (transform.position.x * 0.41f) % (burn + rest); }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t >= burn + rest) { _t = 0f; Sfx.Play("whoosh_kick", 0.25f); }
            _size = Mathf.MoveTowards(_size, Burning ? 1f : 0.16f, Time.deltaTime * 3.2f);
            if (flame != null) flame.size = _size;
            if (glow != null) glow.level = 0.35f + _size;
            if (_size > 0.6f) StrikeBox(Centre, new Vector2(0.85f, 1.0f) * Size);
        }
        public override bool Danger(out Rect area) { area = Around(Centre, 1.3f, 1.2f); return _size > 0.45f || _t > burn + rest - 0.35f; }
    }
}
