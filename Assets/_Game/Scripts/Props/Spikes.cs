using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    public class Spikes : Hazard
    {
        public Vector2 size = new Vector2(1.8f, 0.62f);
        Vector2 Centre { get { return (Vector2)transform.position + new Vector2(0f, 0.16f + size.y * 0.5f) * Size; } }
        void Update() { StrikeBox(Centre, size * Size); }
        public override bool Danger(out Rect area) { area = Around(Centre, size.x * Size + 0.3f, size.y * Size); return true; }
    }
}
