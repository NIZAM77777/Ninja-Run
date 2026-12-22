using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A deck that travels between two points and carries whoever stands on it.</summary>
    [DefaultExecutionOrder(-50)]
    public class MovingPlatform : MonoBehaviour, ISwitch
    {
        public Vector2 travel = new Vector2(0f, 3f);
        public float speed = 1.8f, wait = 0.7f;
        public bool running = true;
        public Vector2 Velocity { get; private set; }

        Rigidbody2D _rb; Vector2 _a, _pos; float _u, _wait; int _dir = 1;

        void Start() { _rb = GetComponent<Rigidbody2D>(); _a = _pos = transform.position; }

        public void Switch(bool on) { running = on; }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime, len = travel.magnitude;
            Velocity = Vector2.zero;
            if (len < 0.01f || !running) return;
            if (_wait > 0f) { _wait -= dt; return; }
            _u = Mathf.Clamp01(_u + _dir * speed * dt / len);
            Vector2 target = _a + travel * Mathf.SmoothStep(0f, 1f, _u);
            Velocity = (target - _pos) / dt;
            _pos = target;
            if (_rb != null) _rb.MovePosition(target); else transform.position = target;
            if (_u >= 1f || _u <= 0f) { _dir = -_dir; _wait = wait; }
        }
    }
}
