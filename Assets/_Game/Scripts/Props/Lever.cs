using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Strike it to throw it over. It works whatever is listed as its targets (a gate, a platform).</summary>
    public class Lever : MonoBehaviour, IHittable
    {
        public static readonly List<Lever> All = new List<Lever>();
        public Transform handle;
        public bool on;
        public MonoBehaviour[] targets;
        public System.Action<bool> onChange;
        float _angle = 34f, _cd;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Hit(float dmg, int dir, Vector2 point, int tier)
        {
            if (_cd > 0f) return false;
            _cd = 0.5f; on = !on;
            Sfx.Play("parry_clang", 0.6f);
            if (targets != null) foreach (var t in targets) { var s = t as ISwitch; if (s != null) s.Switch(on); }
            if (onChange != null) onChange(on);
            return true;
        }

        void Update()
        {
            _cd -= Time.deltaTime;
            _angle = Mathf.MoveTowards(_angle, on ? -34f : 34f, 420f * Time.deltaTime);
            if (handle != null) handle.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }
    }
}
