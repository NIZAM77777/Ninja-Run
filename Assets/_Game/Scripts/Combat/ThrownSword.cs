using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// The hero's sword after he has thrown it. It flies point first and goes through the first enemy it meets: half
    /// the blade out of his back, the hilt at his belly, and it stays in him and moves with him, bleeding, whatever he
    /// does next. If it meets no one it stands in the ground or in a wall. It never comes back by itself: the Throw
    /// button calls it, and then it tears out of whoever it was in and comes spinning to the hand, cutting anyone in
    /// the way. Breakable things in its path are smashed and it carries on.
    /// </summary>
    [DefaultExecutionOrder(250)]
    public class ThrownSword : MonoBehaviour
    {
        const float Speed = 27f, Range = 11f, Length = 0.67f, BackSpeed = 34f;

        enum S { Fly, Drop, Stuck, Back }
        S _s = S.Fly;
        PlayerCombat _owner;
        Transform _ownerT;
        Enemy _host;
        Transform _joint;                 // the part of the host it is lodged in
        Vector3 _local; Quaternion _localRot;
        bool _hosted;
        Vector2 _dir, _vel;
        float _dmg, _gone, _t, _spurt, _spin;
        int _spurts;
        BladeSmear _smear;
        Transform _tip;
        readonly List<Enemy> _cut = new List<Enemy>();
        readonly List<Collider2D> _broken = new List<Collider2D>();

        /// <summary>Can it be called back yet? (Not in the first instant of the throw, and not while already returning.)</summary>
        public bool CanRecall { get { return _s != S.Back && _t > 0.18f; } }
        /// <summary>Is it lodged in an enemy right now?</summary>
        public bool InEnemy { get { return _hosted && _host != null; } }

        public static ThrownSword Launch(PlayerCombat owner, string model, Vector3 from, int dir, float damage, Color trail)
        {
            var go = new GameObject("ThrownSword");
            go.transform.position = new Vector3(from.x, from.y, -0.15f);
            var ts = go.AddComponent<ThrownSword>();
            ts._owner = owner; ts._ownerT = owner.transform; ts._dmg = damage; ts._dir = new Vector2(dir, 0f);
            var prefab = Resources.Load<GameObject>("Weapons/" + model);
            if (prefab != null)
            {
                var m = Instantiate(prefab, go.transform).transform;
                // the model's blade is broad along its own z: turn that into the picture plane, or it is seen edge-on as a hairline
                m.localPosition = Vector3.zero; m.localRotation = Quaternion.Euler(0f, -90f, 0f); m.localScale = Vector3.one;
                var sheath = m.Find("Model/Scabbard");
                if (sheath != null) Destroy(sheath.gameObject);
            }
            ts._tip = new GameObject("Point").transform;
            ts._tip.SetParent(go.transform, false);
            ts._tip.localPosition = new Vector3(0f, Length, 0f);
            ts._smear = BladeSmear.Create(go.transform, ts._tip, trail);
            ts._smear.emitting = true; ts._smear.life = 0.09f;
            ts.Aim(ts._dir);
            return ts;
        }

        void OnDestroy() { if (_smear != null) Destroy(_smear.gameObject); }

        /// <summary>The blade runs along the model's up axis: turn it to lie along a direction.</summary>
        void Aim(Vector2 d) { transform.rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(d.x, d.y, 0f)); }

        Vector2 Pos { get { return transform.position; } set { transform.position = new Vector3(value.x, value.y, -0.15f); } }

        /// <summary>Move the point along d by dist, stopping at the first enemy or solid thing. Returns true if it stuck.</summary>
        bool Travel(Vector2 d, float dist)
        {
            Vector2 tip = Pos + d * Length;
            var hits = Physics2D.RaycastAll(tip - d * 0.3f, d, dist + 0.3f, Layers.EnemyMask | Layers.GroundMask | (1 << Layers.Trigger));
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var e = h.collider.GetComponent<Enemy>();
                if (e != null)
                {
                    if (!e.Hittable || _cut.Contains(e)) continue;
                    _cut.Add(e);
                    int dir = d.x >= 0f ? 1 : -1;
                    Vector3 at = new Vector3(h.point.x, h.point.y, -0.3f);
                    e.Pierce(_dmg, dir);
                    Fx.Impact(at, dir, 2, true, true);
                    Sfx.Play("kunai_hit", 1f);
                    Lodge(e, d);
                    return true;
                }
                var thing = h.collider.GetComponentInParent<IHittable>();
                if (thing != null)
                {
                    if (_broken.Contains(h.collider)) continue;
                    _broken.Add(h.collider);
                    if (thing.Hit(_dmg, d.x >= 0f ? 1 : -1, h.point, 2)) Fx.Thud(new Vector3(h.point.x, h.point.y, -0.3f), d.x >= 0f ? 1 : -1);
                    continue;                                   // through the crate and on
                }
                if (h.collider.isTrigger || h.collider.gameObject.layer != Layers.Ground) continue;
                // rock or a wall: the point goes in and it stays there
                Pos = h.point - d * (Length - 0.2f);
                Fx.Thud(new Vector3(h.point.x, h.point.y, -0.3f), d.x >= 0f ? 1 : -1);
                Fx.Dust(new Vector3(h.point.x, h.point.y, -0.3f), 2);
                Sfx.Play("kunai_hit", 0.7f);
                Stick();
                return true;
            }
            Pos = Pos + d * dist;
            return false;
        }

        /// <summary>Through the middle of him: the hilt on the side it came from, half the blade out of the other.</summary>
        void Lodge(Enemy e, Vector2 d)
        {
            _host = e; _hosted = true;
            _joint = e.Belly;
            Vector3 belly = _joint.position + Vector3.up * 0.10f * e.kind.scale;
            // a little larger than it flew, and at the depth of his middle: the body hides the part inside him, so the hilt shows on one side and the blade on the other
            transform.localScale = Vector3.one * 1.3f;
            transform.position = new Vector3(belly.x - d.x * Length * 0.65f, belly.y - d.y * Length * 0.65f, belly.z);
            Aim(d);
            _local = _joint.InverseTransformPoint(transform.position);
            _localRot = Quaternion.Inverse(_joint.rotation) * transform.rotation;
            Stick();
        }

        void Stick()
        {
            _s = S.Stuck; _t = 0.19f; _spurt = 0.2f; _spurts = 0;
            _smear.emitting = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            if (_ownerT == null) { Destroy(gameObject); return; }
            Vector2 hand = (Vector2)_ownerT.position + new Vector2(0f, 0.9f);
            switch (_s)
            {
                case S.Fly:
                    if (Travel(_dir, Speed * dt)) break;
                    _gone += Speed * dt;
                    if (_gone > Range) { _s = S.Drop; _vel = _dir * Speed * 0.55f + Vector2.up * 1.5f; }
                    break;
                case S.Drop:
                    // spent, or the body it was in is gone: it tips over and comes down point first
                    _vel.y -= 30f * dt;
                    Vector2 d = _vel.normalized;
                    Aim(d);
                    if (Travel(d, _vel.magnitude * dt)) break;
                    if (Pos.y < -20f) Recall();                 // fell out of the world: only then does it come back unasked
                    break;
                case S.Stuck:
                    if (_hosted && (_host == null || _joint == null))
                    {
                        // whoever it was in is gone: it falls out and waits on the ground
                        _hosted = false; _host = null; _joint = null;
                        transform.localScale = Vector3.one;
                        Pos = transform.position;
                        _s = S.Drop; _vel = new Vector2(0f, -1f); _cut.Clear();
                        break;
                    }
                    if (_hosted)
                    {
                        // it bleeds him for as long as it is in there: fast at first, then a slow drip
                        _spurt -= dt;
                        if (_spurt <= 0f && !_host.dead)
                        {
                            _spurts++; _spurt = _spurts < 5 ? 0.30f : 0.9f;
                            Vector3 wound = transform.position + transform.up * (Length * 0.5f);
                            wound.z = -0.3f;
                            Fx.Blood(wound, new Vector2(transform.up.x * 0.5f, 1f), _spurts < 5 ? 3 : 2, 4.5f, 55f, 1);
                        }
                    }
                    break;
                case S.Back:
                    Vector2 to = hand - (Pos + (Vector2)(transform.up * Length * 0.5f));
                    float left = to.magnitude;
                    if (left < 0.7f || _t > 2.5f) { _owner.SwordBack(); Destroy(gameObject); return; }
                    Vector2 step = to / left * Mathf.Min(left, BackSpeed * dt);
                    transform.position += (Vector3)step;
                    _spin += 1500f * dt * (to.x >= 0f ? -1f : 1f);
                    transform.rotation = Quaternion.Euler(0f, 0f, _spin);
                    // it cuts whoever stands between it and his hand
                    foreach (var c in Physics2D.OverlapCircleAll(Pos, 0.55f, Layers.EnemyMask))
                    {
                        var e = c.GetComponent<Enemy>();
                        if (e == null || !e.Hittable || _cut.Contains(e)) continue;
                        _cut.Add(e);
                        int dir = to.x >= 0f ? 1 : -1;
                        e.TakeHit(_dmg * 0.3f, dir, 2.5f, 0);
                        Fx.Impact(e.Chest, dir, 0, true);
                    }
                    break;
            }
        }

        /// <summary>After he has moved for this frame: stay exactly where it went in.</summary>
        void LateUpdate()
        {
            if (_s != S.Stuck || !_hosted || _joint == null) return;
            transform.SetPositionAndRotation(_joint.TransformPoint(_local), _joint.rotation * _localRot);
        }

        /// <summary>Come back to the hand. Torn out of a man, it takes blood with it, out of both sides of him.</summary>
        public void Recall()
        {
            if (_s == S.Back) return;
            if (_hosted && _host != null)
            {
                Vector3 wound = transform.position + transform.up * (Length * 0.5f);
                wound.z = -0.3f;
                int dir = _ownerT.position.x >= transform.position.x ? 1 : -1;
                if (_host.Hittable) { _host.Freed(); _host.TakeHit(_dmg * 0.35f, dir, 2f, 1); }
                Fx.Impact(wound, dir, 1, true);
                Fx.Blood(wound, new Vector2(dir, 0.55f), 16, 9f, 30f, 4);
                Fx.Blood(wound, new Vector2(-dir, 0.35f), 8, 6f, 40f, 2);
                Sfx.Play("ink_splat_" + Random.Range(1, 3), 0.8f);
            }
            _host = null; _joint = null; _hosted = false;
            _cut.Clear();
            transform.localScale = Vector3.one;
            Pos = transform.position;
            _s = S.Back; _t = 0f;
            _spin = transform.eulerAngles.z;
            _smear.emitting = true; _smear.life = 0.12f;
            Sfx.Play("whoosh_sword_2", 0.8f);
        }
    }
}
