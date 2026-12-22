using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    public class ArrowShot : Hazard
    {
        int _dir; float _speed, _left, _stuck;
        public static void Fire(Transform parent, Vector2 from, int dir, float speed, float range, float dmg)
        {
            var go = Props.Spawn("Arrow", parent, from.x, from.y, 0f, 1f, dir < 0);
            if (go == null) return;
            var a = go.AddComponent<ArrowShot>();
            a._dir = dir; a._speed = speed; a._left = range; a.damage = dmg; a.knock = 5f;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            if (_stuck > 0f) { _stuck -= dt; if (_stuck <= 0f) Destroy(gameObject); return; }
            float step = _speed * dt;
            Vector2 tip = (Vector2)transform.position + new Vector2(_dir * 0.5f, 0f);
            var wall = Physics2D.Raycast(tip, new Vector2(_dir, 0f), step, Layers.GroundMask);
            if (wall.collider != null && wall.collider.GetComponentInParent<ArrowTrap>() == null)
            {
                transform.position += new Vector3(_dir * wall.distance, 0f, 0f);
                _stuck = 1.2f; Sfx.Play("kunai_hit", 0.5f);
                return;
            }
            transform.position += new Vector3(_dir * step, 0f, 0f);
            _left -= step;
            if (StrikeCircle(tip, 0.11f) || _left <= 0f) Destroy(gameObject);
        }
        public override bool Danger(out Rect area)
        {
            area = Around((Vector2)transform.position + new Vector2(_dir * 1.2f, 0f), 3.4f, 0.5f);
            return _stuck <= 0f;
        }
    }
}
