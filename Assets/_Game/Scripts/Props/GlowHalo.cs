using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A soft light round a lantern, a fire or anything else that glows.</summary>
    public class GlowHalo : MonoBehaviour
    {
        public Color color = new Color(1f, 0.74f, 0.32f);
        public float strength = 0.5f, flicker = 0.12f, speed = 7f;
        [System.NonSerialized] public float level = 1f;      // whatever owns the light can dim or brighten it

        static readonly int ColorId = Shader.PropertyToID("_Color");
        Renderer _r; MaterialPropertyBlock _b; float _seed;

        void Awake()
        {
            _r = GetComponent<Renderer>(); _b = new MaterialPropertyBlock(); _seed = Random.value * 50f;
            Sort(); Apply(1f);
        }

        public void Sort() { var r = GetComponent<Renderer>(); if (r != null) r.sortingOrder = Props.Order(transform.position.z, 3); }

        void Update()
        {
            float k = flicker > 0f ? 1f - flicker + flicker * 2f * Mathf.PerlinNoise(Time.time * speed, _seed) : 1f;
            Apply(k * level);
        }

        void Apply(float k)
        {
            if (_r == null) return;
            _b.SetColor(ColorId, color * (strength * k));
            _r.SetPropertyBlock(_b);
        }
    }
}
