using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A crescent blade swinging from a pivot overhead. Pass while it is out at the side, or slide under.</summary>
    public class SwingBlade : Hazard
    {
        public Transform arm;
        public float degrees = 58f, period = 2.5f, length = 2.05f;
        float _t;
        Vector2 Edge(out float angle)
        {
            angle = arm != null ? arm.eulerAngles.z : 0f;
            return (Vector2)(arm != null ? arm.position : transform.position) + (Vector2)(Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, -length * Size, 0f));
        }
        void Start() { _t = transform.position.x * 0.23f; }
        void Update()
        {
            if (arm == null) return;
            _t += Time.deltaTime;
            arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_t * 2f * Mathf.PI / period) * degrees);
            Vector2 c = Edge(out float a);
            StrikeBox(c, new Vector2(1.35f, 0.42f) * Size, a);
        }
        public override bool Danger(out Rect area) { Vector2 c = Edge(out float a); area = Around(c, 1.9f, 0.9f); return arm != null; }
    }
}
