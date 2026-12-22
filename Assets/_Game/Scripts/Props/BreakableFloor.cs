using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A cracked slab over a drop. It holds for a moment under the hero's weight, then both halves fall away.</summary>
    public class BreakableFloor : MonoBehaviour
    {
        public Transform halfL, halfR;
        public GlowHalo glow;
        public float delay = 0.5f, respawn = 5f;
        public Vector2 size = new Vector2(2f, 0.5f);

        Collider2D _col; float _t; int _state; Vector3 _restL, _restR;

        void Start()
        {
            _col = GetComponent<Collider2D>();
            if (halfL != null) _restL = halfL.localPosition;
            if (halfR != null) _restR = halfR.localPosition;
            if (glow != null) glow.level = 0.45f;
        }

        bool HeroOn()
        {
            float w = size.x * Mathf.Abs(transform.lossyScale.x);
            var hit = Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0f, 0.2f), new Vector2(w * 0.92f, 0.36f), 0f, Layers.PlayerMask);
            if (hit == null) return false;
            var pc = hit.GetComponent<PlayerController>();
            return pc != null && pc.grounded;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_state == 0)
            {
                if (HeroOn()) { _state = 1; _t = 0f; Sfx.Play("block", 0.6f); }
                return;
            }
            _t += dt;
            if (_state == 1)
            {
                float j = 0.03f * (_t / delay);
                if (halfL != null) halfL.localPosition = _restL + new Vector3(Random.Range(-j, j), Random.Range(-j, j), 0f);
                if (halfR != null) halfR.localPosition = _restR + new Vector3(Random.Range(-j, j), Random.Range(-j, j), 0f);
                if (glow != null) glow.level = 0.6f + 1.4f * (_t / delay);
                if (_t < delay) return;
                _state = 2; _t = 0f;
                if (_col != null) _col.enabled = false;
                Sfx.Play("land_hard", 0.7f);
                Debris.Burst(transform.position + new Vector3(0f, -0.2f, -0.3f), new Vector2(0.8f, 0.2f), 8, new Color(0.31f, 0.31f, 0.38f), new Color(0.17f, 0.17f, 0.22f), 0, 0.16f, 0f);
                if (GameRoot.I != null && GameRoot.I.cam != null) GameRoot.I.cam.AddTrauma(0.2f);
            }
            else if (_state == 2)
            {
                float ang = Mathf.Min(86f, 300f * _t * _t + 40f * _t), drop = Mathf.Max(0f, _t - 0.25f); drop = 16f * drop * drop;
                if (halfL != null) { halfL.localRotation = Quaternion.Euler(0f, 0f, -ang); halfL.localPosition = _restL + new Vector3(0f, -drop, 0f); }
                if (halfR != null) { halfR.localRotation = Quaternion.Euler(0f, 0f, ang); halfR.localPosition = _restR + new Vector3(0f, -drop, 0f); }
                if (glow != null) glow.level = Mathf.Max(0f, 1.5f - _t * 4f);
                if (_t < respawn) return;
                // put it back once nobody is standing in the gap
                float w = size.x * Mathf.Abs(transform.lossyScale.x);
                if (Physics2D.OverlapBox((Vector2)transform.position + new Vector2(0f, 0.3f), new Vector2(w, 2.6f), 0f, Layers.PlayerMask | Layers.EnemyMask) != null) return;
                _state = 0;
                if (halfL != null) { halfL.localRotation = Quaternion.identity; halfL.localPosition = _restL; }
                if (halfR != null) { halfR.localRotation = Quaternion.identity; halfR.localPosition = _restR; }
                if (_col != null) _col.enabled = true;
                if (glow != null) glow.level = 0.45f;
            }
        }
    }
}
