using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A boulder that comes down when the hero walks beneath. Its shadow on the ground gives a moment's warning.</summary>
    public class FallingRock : Hazard
    {
        public Transform rock;
        public float height = 10f, zone = 1.8f, warn = 0.6f, rearm = 4.5f, radius = 0.62f;
        Transform _shadow; int _state; float _t, _y, _v;

        void Start()
        {
            if (rock != null) rock.gameObject.SetActive(false);
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(transform, false);
            sh.transform.localPosition = new Vector3(0f, 0.03f, -0.2f); sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad;
            var mr = sh.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Sprite(new Color(0f, 0f, 0f, 0.42f));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _shadow = sh.transform; _shadow.localScale = Vector3.zero;
            _t = rearm;
        }

        void Update()
        {
            float dt = Time.deltaTime; _t += dt;
            var g = GameRoot.I;
            if (_state == 0)
            {
                if (_t < rearm || g == null || g.player == null || !g.player.controlEnabled) return;
                Vector2 d = g.player.transform.position - transform.position;
                if (Mathf.Abs(d.x) > zone || d.y < -1f || d.y > 4f) return;
                _state = 1; _t = 0f;
                Sfx.Play("drag_scrape", 0.5f);
            }
            else if (_state == 1)
            {
                float k = Mathf.Clamp01(_t / warn);
                _shadow.localScale = new Vector3(1.5f, 0.9f, 1f) * (0.3f + 0.7f * k);
                if (_t < warn) return;
                _state = 2; _y = height; _v = 0f;
                if (rock != null) { rock.gameObject.SetActive(true); rock.localRotation = Random.rotation; }
            }
            else if (_state == 2)
            {
                _v += 34f * dt; _y -= _v * dt;
                if (rock != null) { rock.localPosition = new Vector3(0f, _y, 0f); rock.Rotate(0f, 0f, 220f * dt, Space.World); }
                Vector2 c = (Vector2)transform.position + new Vector2(0f, _y);
                StrikeCircle(c, radius);
                if (_y > radius * 0.8f) return;
                _state = 0; _t = 0f;
                if (rock != null) rock.gameObject.SetActive(false);
                _shadow.localScale = Vector3.zero;
                Debris.Burst(transform.position + new Vector3(0f, 0.4f, -0.2f), new Vector2(0.4f, 0.3f), 12, new Color(0.36f, 0.35f, 0.41f), new Color(0.21f, 0.20f, 0.26f), 0, 0.24f, 0f);
                Sfx.Play("land_hard", 0.9f);
                if (g != null && g.cam != null) g.cam.AddTrauma(0.3f);
            }
        }

        public override bool Danger(out Rect area)
        {
            area = new Rect(transform.position.x - 0.9f, transform.position.y, 1.8f, 2.2f);
            return _state != 0;
        }
    }
}
