using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A ladder or a rope: hold Up beside it to take hold, Jump to let go.</summary>
    public class Climbable : MonoBehaviour
    {
        public static readonly List<Climbable> All = new List<Climbable>();
        public float bottom = 0f, top = 2.65f, reach = 0.5f;     // where the climber's feet may be, measured from this object
        public bool hopAtTop = true;                             // a ladder ends at a deck to step onto; a rope just ends
        public Sway swing;                                       // ropes hang from their origin and sway
        public int exit;                                         // a ladder against a cliff: which side the top lets him off (-1 left, 1 right)
        public float ledge;                                      // ... and how high above the foot of the ladder that ground is

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public float Bottom { get { return transform.position.y + bottom; } }
        public float Top { get { return transform.position.y + top; } }

        /// <summary>Where the ladder or rope is at this height (a swaying rope is not straight down).</summary>
        public float XAt(float y)
        {
            float x = transform.position.x;
            if (swing != null) x += Mathf.Sin(swing.Angle * Mathf.Deg2Rad) * (transform.position.y - y - 0.6f);
            return x;
        }

        public static Climbable At(Vector2 feet)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var c = All[i];
                if (feet.y >= c.Bottom - 0.25f && feet.y <= c.Top && Mathf.Abs(feet.x - c.XAt(feet.y)) < c.reach) return c;
            }
            return null;
        }

        /// <summary>A cliff ladder whose top is just under his feet: standing above it, Down takes hold.</summary>
        public static Climbable Below(Vector2 feet)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var c = All[i];
                if (c.exit == 0) continue;
                float up = feet.y - c.Top, along = (feet.x - c.transform.position.x) * c.exit;
                if (up > -0.1f && up < 0.6f && along > -0.2f && along < 1.7f) return c;
            }
            return null;
        }

        /// <summary>Is there something to climb where he stands? (The on-screen stick only goes up and down when there is.)</summary>
        public static bool Near(Vector2 feet) { return At(feet) != null || Below(feet) != null; }
    }
}
