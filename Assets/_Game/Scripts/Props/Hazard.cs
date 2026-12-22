using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A trap. One touch kills the hero. Each kind tests its own moving shape every frame.</summary>
    public abstract class Hazard : MonoBehaviour
    {
        public static readonly List<Hazard> All = new List<Hazard>();
        public float damage = 12f, knock = 7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }
        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        /// <summary>Where it is dangerous right now (the play-test bot reads this). False while harmless.</summary>
        public abstract bool Danger(out Rect area);

        protected float Flip { get { return transform.lossyScale.x < 0f ? -1f : 1f; } }
        protected float Size { get { return Mathf.Abs(transform.lossyScale.y); } }

        protected bool StrikeCircle(Vector2 c, float r) { return Hurt(Physics2D.OverlapCircle(c, r, Layers.PlayerMask), c); }
        protected bool StrikeBox(Vector2 c, Vector2 size, float angle = 0f) { return Hurt(Physics2D.OverlapBox(c, size, angle, Layers.PlayerMask), c); }

        bool Hurt(Collider2D col, Vector2 from)
        {
            if (col == null) return false;
            var pc = col.GetComponent<PlayerCombat>();
            if (pc == null || pc.dead) return false;
            pc.Slain(col.transform.position.x >= from.x ? 1 : -1);
            return pc.dead;
        }

        protected static Rect Around(Vector2 c, float w, float h) { return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h); }
    }
}
