using UnityEngine;

namespace LittleNinja
{
    /// <summary>Everyone in the story.</summary>
    public enum Cast { Hero, Friend, Grunt, Swordsman, Brute, Assassin, Guardian, Masked }

    /// <summary>
    /// One of the story's characters standing in a scene: drop a prefab from Prefabs/Characters into the Hierarchy and
    /// the Blender model appears, in the chosen colours and pose, and plays its clip in Play mode. (The game itself spawns
    /// its fighters from code; this is for cut-scenes, menus and scenes built by hand.) The model is rebuilt from the
    /// settings below every time, so nothing but those settings is saved.
    /// </summary>
    [ExecuteAlways]
    public class CharacterStand : MonoBehaviour
    {
        public Cast who = Cast.Hero;
        [Range(0, 6)] public int skin;         // the hero's colours, as in the store
        public string clip = "idle";           // any clip of PoseLibrary.Hero: idle, run, slash1, kick...
        public string sword = "";              // a prefab under Resources/Weapons, or empty for bare hands
        public float yaw = 115f, scale = 1f;

        bool _dirty;
        public StickRig Rig { get; private set; }

        void OnEnable() { Rebuild(); }
        void OnDisable() { Clear(); }
        void OnValidate() { _dirty = true; }
        void Update() { if (_dirty) { _dirty = false; Rebuild(); } }

        static EnemyKind Kind(Cast c)
        {
            switch (c)
            {
                case Cast.Swordsman: return EnemyKind.Swordsman;
                case Cast.Brute: return EnemyKind.Brute;
                case Cast.Assassin: return EnemyKind.Assassin;
                case Cast.Guardian: return EnemyKind.Guardian;
                case Cast.Masked: return EnemyKind.Masked;
                default: return EnemyKind.Grunt;
            }
        }

        public static RigSpec SpecFor(Cast who, int skin)
        {
            if (who == Cast.Hero) return Skins.Spec(skin);
            if (who == Cast.Friend) return RigSpec.Friend();
            var k = Kind(who);
            var s = RigSpec.StickNinja();
            s.scale = k.scale; s.body = k.body; s.accent = k.scarf; s.eye = k.eye; s.rim = k.rim;
            return s;
        }

        public void Rebuild()
        {
            Clear();
            var holder = new GameObject("Character").transform;
            holder.SetParent(transform, false);
            var spec = SpecFor(who, skin);
            spec.scale *= scale;
            Rig = StickRig.Create(holder, spec);
            Rig.model.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (!string.IsNullOrEmpty(sword))
            {
                Transform sheath;
                Weapons.Sword(Rig.handR, sword, Color.white, out sheath);
                if (sheath != null)
                {
                    if (who == Cast.Hero) Weapons.Sheathe(sheath, Rig.joints[(int)J.Spine], spec.torso);
                    else if (Application.isPlaying) Destroy(sheath.gameObject); else DestroyImmediate(sheath.gameObject);
                }
            }
            PoseClip c;
            if (!PoseLibrary.Hero.TryGetValue(clip ?? "", out c)) c = PoseLibrary.Hero["idle"];
            if (Application.isPlaying)
            {
                var anim = Rig.gameObject.AddComponent<PoseAnimator>();
                anim.rig = Rig; anim.clips = PoseLibrary.Hero; anim.Play(c.name);
            }
            else
            {
                var p = new Pose();
                c.Sample(0f, p);
                Rig.Apply(p);
            }
            foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
        }

        public void Clear()
        {
            Rig = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i).gameObject;
                if (c.name != "Character") continue;
                if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
            }
        }
    }
}
