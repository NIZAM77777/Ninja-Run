using System.Collections;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>A stick character moved by script instead of physics: story scenes, and later simple NPCs.</summary>
    public class StickActor : MonoBehaviour
    {
        public StickRig rig;
        public PoseAnimator anim;
        public int facing = 1;

        public static StickActor Create(string name, RigSpec spec, Vector3 pos, int facing)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var a = go.AddComponent<StickActor>();
            a.rig = StickRig.Create(go.transform, spec);
            a.anim = a.rig.gameObject.AddComponent<PoseAnimator>();
            a.anim.rig = a.rig;
            a.anim.clips = PoseLibrary.Hero;
            a.anim.Play("idle");
            a.facing = facing;
            a.rig.model.localRotation = Quaternion.Euler(0f, facing > 0 ? 115f : -115f, 0f);
            return a;
        }

        void Update()
        {
            if (transform.parent != null) return;      // being carried: the carrier decides the orientation
            var target = Quaternion.Euler(0f, facing > 0 ? 115f : -115f, 0f);
            rig.model.localRotation = Quaternion.Slerp(rig.model.localRotation, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        public IEnumerator RunTo(float x, float speed, string clip = "run")
        {
            facing = x >= transform.position.x ? 1 : -1;
            anim.Play(clip);
            while (Mathf.Abs(x - transform.position.x) > 0.02f)
            {
                var p = transform.position;
                p.x = Mathf.MoveTowards(p.x, x, speed * Time.deltaTime);
                transform.position = p;
                yield return null;
            }
            anim.Play("idle", 0.1f);
        }
    }

    /// <summary>The prologue: two friends playing in the street, the masked one takes the friend, the search begins.</summary>
    public static class OpeningScene
    {
        static bool Skip() { return GameInput.I != null && (GameInput.I.Frame.jumpDown || GameInput.I.Frame.pauseDown); }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !Skip(); t += Time.deltaTime) yield return null;
        }

        public static IEnumerator Run(GameRoot game)
        {
            var player = game.player;
            var hud = Hud.I;
            player.controlEnabled = false;
            player.facing = 1;
            hud.Letterbox(true);
            game.cam.SetZoom(-5f);
            Sfx.Music("music_hometown");

            var friend = StickActor.Create("Friend", RigSpec.Friend(), new Vector3(2.6f, 0f, 0f), -1);
            StickActor masked = null;
            bool skipped = false;

            hud.Caption("Home Town. An ordinary evening.");
            // the two of them play: the friend hops about
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                if (Skip()) { skipped = true; break; }
                float hop = Mathf.Abs(Mathf.Sin(t * 4.2f));
                friend.transform.position = new Vector3(2.6f + Mathf.Sin(t * 1.4f) * 0.5f, hop * 0.55f, 0f);
                friend.anim.Play(hop > 0.25f ? "jump" : "land", 0.05f);
                yield return null;
            }

            if (!skipped)
            {
                friend.transform.position = new Vector3(friend.transform.position.x, 0f, 0f);
                friend.anim.Play("idle");
                hud.Caption("Then the masked one came.");
                masked = StickActor.Create("Masked", RigSpec.Kidnapper(), new Vector3(24f, 0f, 0f), -1);
                Sfx.Play("dash", 1f);
                yield return masked.RunTo(friend.transform.position.x + 1.1f, 17f);
                game.cam.AddTrauma(0.55f);
                Sfx.Play("hit_heavy_1", 0.9f);
                Sfx.Play("friend_cry", 1f, 0f);

                // slung over the shoulder
                friend.transform.SetParent(masked.rig.back, false);
                friend.transform.localPosition = new Vector3(0f, 0.20f, -0.10f);
                friend.transform.localRotation = Quaternion.Euler(-80f, 0f, 0f);
                friend.transform.localScale = Vector3.one / masked.rig.spec.scale;
                friend.rig.model.localRotation = Quaternion.identity;
                friend.anim.Play("carried");
                player.anim.Play("reach", 0.08f);
                player.animLocked = true;
                yield return Wait(0.55f);

                hud.Caption("He took the only friend the little ninja had.");
                Sfx.Play("cloth_struggle", 0.8f);
                yield return masked.RunTo(46f, 15f);
                yield return Wait(0.5f);
            }

            if (masked != null) Object.Destroy(masked.gameObject);
            if (friend != null) Object.Destroy(friend.gameObject);
            player.animLocked = false;
            hud.Caption("Find your friend.");
            hud.Letterbox(false);
            game.cam.SetZoom(0f);
            player.controlEnabled = true;
            game.SpawnEnemies();
            yield return new WaitForSeconds(2.5f);
            hud.Caption(null);
        }
    }
}
