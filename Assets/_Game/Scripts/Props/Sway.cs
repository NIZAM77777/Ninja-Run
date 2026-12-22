using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Rocks gently about its own origin: a hanging lantern, a banner, a rope.</summary>
    public class Sway : MonoBehaviour
    {
        public float degrees = 4f, speed = 1.2f;
        public float Angle { get; private set; }
        Quaternion _rest; float _phase;
        void Start() { _rest = transform.localRotation; _phase = transform.position.x * 0.9f; }
        void Update()
        {
            float t = Time.time * speed + _phase;
            Angle = (Mathf.Sin(t) + 0.3f * Mathf.Sin(t * 2.3f + 1f)) * degrees;
            transform.localRotation = _rest * Quaternion.Euler(0f, 0f, Angle);
        }
    }
}
