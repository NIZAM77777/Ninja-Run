using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Anything in the world that reacts to a fist, a boot or a blade.</summary>
    public interface IHittable { bool Hit(float dmg, int dir, Vector2 point, int tier); }

    /// <summary>Anything a lever can work.</summary>
    public interface ISwitch { void Switch(bool on); }

    /// <summary>Splinters and shards thrown out when something breaks.</summary>
    public class Debris : MonoBehaviour
    {
        Vector3 _v, _axis; float _spin, _life, _t;

        public static void Burst(Vector3 centre, Vector2 spread, int n, Color a, Color b, int dir, float size = 0.17f, float force = 5f)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Chip");
                go.transform.position = centre + new Vector3(Random.Range(-spread.x, spread.x), Random.Range(-spread.y, spread.y), Random.Range(-0.3f, 0.3f));
                float s = size * Random.Range(0.5f, 1.3f);
                go.transform.localScale = new Vector3(s, s * Random.Range(0.4f, 1f), s * Random.Range(0.5f, 1f));
                go.transform.rotation = Random.rotation;
                go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cube;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = Mats.Unlit(Random.value < 0.5f ? a : b);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                var d = go.AddComponent<Debris>();
                d._v = new Vector3(dir * Random.Range(0.4f, 1f) * force + Random.Range(-1.6f, 1.6f), Random.Range(2f, 7f), Random.Range(-1.2f, 0.5f));
                d._axis = Random.onUnitSphere; d._spin = Random.Range(200f, 700f); d._life = Random.Range(0.55f, 0.95f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime; _t += dt;
            _v.y -= 26f * dt;
            transform.position += _v * dt;
            transform.Rotate(_axis, _spin * dt, Space.World);
            if (_t > _life * 0.6f) transform.localScale *= Mathf.Max(0f, 1f - 5f * dt);
            if (_t >= _life) Destroy(gameObject);
        }
    }
}
