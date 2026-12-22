using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A saw running back and forth along its slot in the ground.</summary>
    public class SawTrap : Hazard
    {
        public Transform blade;
        public float travel = 1.25f, speed = 2.6f, radius = 0.52f, height = 0.2f;
        float _t;
        void Start() { _t = transform.position.x * 0.37f; }
        void Update()
        {
            if (blade == null) return;
            _t += Time.deltaTime;
            float w = speed / travel, x = Mathf.Sin(_t * w) * travel, vx = Mathf.Cos(_t * w);
            var lp = blade.localPosition; lp.x = x; lp.y = height; blade.localPosition = lp;
            blade.Rotate(0f, 0f, -(360f + 500f * Mathf.Abs(vx)) * Time.deltaTime * (vx >= 0f ? 1f : -1f));
            StrikeCircle(blade.position, radius * Size);
        }
        public override bool Danger(out Rect area) { area = blade != null ? Around(blade.position, 1.5f, 1.3f) : default(Rect); return blade != null; }
    }
}
