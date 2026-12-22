using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>The fort gate: barred until something opens it, then the doors are hauled up.</summary>
    public class Gate : MonoBehaviour, ISwitch
    {
        public Transform doors;
        public float lift = 3.1f;
        public bool open;
        Collider2D _col; float _k; Vector3 _rest; bool _was;

        void Start() { _col = GetComponent<Collider2D>(); if (doors != null) _rest = doors.localPosition; _k = open ? 1f : 0f; _was = open; Apply(); }

        public void Switch(bool on) { open = on; }

        void Update()
        {
            if (open != _was) { _was = open; Sfx.Play("drag_scrape", 0.8f); }
            float k = Mathf.MoveTowards(_k, open ? 1f : 0f, Time.deltaTime / 1.1f);
            if (k == _k) return;
            _k = k; Apply();
        }

        void Apply()
        {
            if (doors != null) doors.localPosition = _rest + new Vector3(0f, lift * Mathf.SmoothStep(0f, 1f, _k), 0f);
            if (_col != null) _col.enabled = _k < 0.55f;
        }
    }
}
