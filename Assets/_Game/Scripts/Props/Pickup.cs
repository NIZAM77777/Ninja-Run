using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A coin or a heart that pops out, settles, and flies to the hero when he comes near.</summary>
    public class Pickup : MonoBehaviour
    {
        public bool heart; public int amount = 5;
        Vector2 _v; float _floor, _t; bool _landed; Transform _vis;

        public static void Drop(Vector3 pos, bool heart, int amount, int dir)
        {
            var go = new GameObject(heart ? "Heart" : "Coin");
            go.transform.position = new Vector3(pos.x, pos.y, -0.15f);
            var p = go.AddComponent<Pickup>();
            p.heart = heart; p.amount = amount;
            var h = Physics2D.Raycast(new Vector2(pos.x, pos.y + 0.1f), Vector2.down, 12f, Layers.SolidMask);
            p._floor = (h.collider != null ? h.point.y : pos.y - 0.5f) + 0.32f;
            p._v = new Vector2(dir * Random.Range(0.5f, 3f) + Random.Range(-1.3f, 1.3f), Random.Range(5f, 8f));
            var vis = new GameObject("Vis");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = heart ? new Vector3(0.30f, 0.30f, 0.16f) : new Vector3(0.27f, 0.27f, 0.07f);
            vis.AddComponent<MeshFilter>().sharedMesh = MeshGen.Sphere;
            var mr = vis.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Unlit(heart ? new Color(0.96f, 0.22f, 0.32f) : new Color(1f, 0.80f, 0.24f));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            p._vis = vis.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime; _t += dt;
            var g = GameRoot.I;
            if (g == null || g.player == null) return;
            Vector3 p = transform.position;
            Vector3 target = g.player.transform.position + new Vector3(0f, 0.7f, 0f);
            float dist = Vector2.Distance(p, target);
            if (_t > 0.35f && dist < (heart ? 1.7f : 2.8f) && !g.combat.dead)
            {
                if (dist < 0.5f) { Collect(g); return; }
                p = Vector3.MoveTowards(p, new Vector3(target.x, target.y, p.z), (7f + _t * 10f) * dt);
            }
            else if (!_landed)
            {
                _v.y -= 24f * dt; p.x += _v.x * dt; p.y += _v.y * dt;
                if (p.y <= _floor && _v.y < 0f)
                {
                    p.y = _floor;
                    if (_v.y > -3f) _landed = true; else { _v.y = -_v.y * 0.4f; _v.x *= 0.5f; }
                }
            }
            else p.y = _floor + Mathf.Sin(_t * 4f) * 0.05f;
            transform.position = p;
            _vis.Rotate(0f, 260f * dt, 0f);
            if (_t > 18f) Destroy(gameObject);
        }

        void Collect(GameRoot g)
        {
            if (heart) { g.combat.Heal(amount); Sfx.Play("heal", 0.7f); }
            else
            {
                Progress.AddCoins(amount);
                if (Hud.I != null) Hud.I.SetCoins(Progress.Coins);
                Sfx.Play("pickup", 0.5f);
            }
            Destroy(gameObject);
        }
    }
}
