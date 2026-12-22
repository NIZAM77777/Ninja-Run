using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Crate, barrel, jar: a few blows and it bursts, scattering chips, coins and sometimes a heart.</summary>
    public class Breakable : MonoBehaviour, IHittable
    {
        public float hp = 20f;
        public int coins = 2, chips = 9;
        public float heartChance = 0.15f;
        public Color chipA = new Color(0.58f, 0.34f, 0.17f), chipB = new Color(0.36f, 0.20f, 0.11f);
        public Vector2 size = new Vector2(1f, 1f);
        public Transform visual;
        public string sound = "block";

        float _shake; int _dir = 1; Vector3 _rest; bool _gone;

        void Start() { if (visual != null) _rest = visual.localPosition; }

        public bool Hit(float dmg, int dir, Vector2 point, int tier)
        {
            if (_gone) return false;
            hp -= dmg; _dir = dir; _shake = 0.16f;
            if (hp <= 0f) Break(); else Sfx.Play(sound, 0.5f);
            return true;
        }

        void Update()
        {
            if (visual == null || _shake <= 0f) return;
            _shake -= Time.deltaTime;
            visual.localPosition = _shake > 0f ? _rest + new Vector3(Mathf.Sin(_shake * 90f) * 0.05f * _dir, 0f, 0f) : _rest;
        }

        void Break()
        {
            _gone = true;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            Vector3 c = transform.position + new Vector3(0f, size.y * 0.5f, -0.2f);
            Debris.Burst(c, size * 0.4f, chips, chipA, chipB, _dir);
            for (int i = 0; i < coins; i++) Pickup.Drop(c, false, 5, _dir);
            if (Random.value < heartChance) Pickup.Drop(c, true, 15, _dir);
            Sfx.Play("land_hard", 0.6f); Sfx.Play(sound, 0.8f);
            if (GameRoot.I != null && GameRoot.I.cam != null) GameRoot.I.cam.AddTrauma(0.16f);
            // whatever was stacked on top comes down
            foreach (var hit in Physics2D.OverlapBoxAll((Vector2)transform.position + new Vector2(0f, size.y * 1.5f), new Vector2(size.x * 0.6f, size.y * 0.5f), 0f, Layers.GroundMask))
            {
                var b = hit.GetComponent<Breakable>();
                if (b != null && b != this && !b._gone) b.StartCoroutine(b.Drop(size.y));
            }
            Destroy(gameObject);
        }

        IEnumerator Drop(float dy)
        {
            float y1 = transform.position.y - dy, v = 0f;
            while (true)
            {
                v += 30f * Time.deltaTime;
                var p = transform.position; p.y = Mathf.Max(y1, p.y - v * Time.deltaTime); transform.position = p;
                if (p.y <= y1) break;
                yield return null;
            }
            Sfx.Play("land_soft", 0.6f);
        }
    }
}
