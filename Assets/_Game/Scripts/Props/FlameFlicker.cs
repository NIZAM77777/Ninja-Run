using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Fire never holds still.</summary>
    public class FlameFlicker : MonoBehaviour
    {
        public float amount = 0.14f;
        [System.NonSerialized] public float size = 1f;       // 0 = out, 1 = full
        Vector3 _rest; float _seed;
        void Start() { _rest = transform.localScale; _seed = Random.value * 30f; }
        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 7f, _seed) - 0.5f, m = Mathf.PerlinNoise(_seed, Time.time * 5f) - 0.5f;
            transform.localScale = new Vector3(_rest.x * (1f - n * amount) * Mathf.Lerp(0.5f, 1f, size), _rest.y * (1f + n * 2f * amount) * size, _rest.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, m * 9f);
        }
    }
}
