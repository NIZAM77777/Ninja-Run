using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Sound effects, music and ambience from Resources/Audio. Pooled sources, slight pitch variation so repeats do not
    /// sound robotic, and music that fades instead of cutting.
    /// </summary>
    public static class Sfx
    {
        public static float SfxVolume = 1f, MusicVolume = 0.55f;

        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        static AudioSource[] _pool;
        static AudioSource _music, _amb;
        static GameObject _host;
        static int _next;
        static float _fade = 1f, _fadeTarget = 1f, _fadeRate = 2.5f, _ambLevel, _ambFade;

        class Host : MonoBehaviour { void Update() { Tick(Time.unscaledDeltaTime); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _host = null; Clips.Clear(); _next = 0; _fade = 1f; _fadeTarget = 1f; _ambLevel = 0f; _ambFade = 0f; }

        static void Ensure()
        {
            if (_host != null) return;
            _host = new GameObject("Audio");
            Object.DontDestroyOnLoad(_host);
            _pool = new AudioSource[12];
            for (int i = 0; i < _pool.Length; i++) { _pool[i] = _host.AddComponent<AudioSource>(); _pool[i].playOnAwake = false; }
            _music = _host.AddComponent<AudioSource>();
            _music.loop = true; _music.playOnAwake = false;
            _amb = _host.AddComponent<AudioSource>();
            _amb.loop = true; _amb.playOnAwake = false;
            _host.AddComponent<Host>();
        }

        static void Tick(float dt)
        {
            if (_music == null) return;
            _fade = Mathf.MoveTowards(_fade, _fadeTarget, _fadeRate * dt);
            _music.volume = MusicVolume * _fade;
            _ambFade = Mathf.MoveTowards(_ambFade, _ambLevel, 0.8f * dt);
            _amb.volume = SfxVolume * _ambFade;
            if (_ambLevel <= 0f && _ambFade <= 0f && _amb.isPlaying) _amb.Stop();
        }

        static AudioClip Get(string path)
        {
            if (!Clips.TryGetValue(path, out var c)) { c = Resources.Load<AudioClip>("Audio/" + path); Clips[path] = c; }
            return c;
        }

        public static void Play(string name, float volume = 1f, float pitchVar = 0.06f)
        {
            Ensure();
            var c = Get("SFX/" + name);
            if (c == null) return;
            var s = _pool[_next++ % _pool.Length];
            s.clip = c;
            s.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            s.volume = volume * SfxVolume;
            s.Play();
        }

        /// <summary>Start a music loop (fades in). A different pitch gives a slower, darker version of the same piece.</summary>
        public static void Music(string name, float pitch = 1f)
        {
            Ensure();
            var c = Get("Music/" + name);
            if (c == null) return;
            _fadeTarget = 1f; _fadeRate = 2.2f;
            if (_music.clip == c && _music.isPlaying && Mathf.Approximately(_music.pitch, pitch)) return;
            _music.clip = c;
            _music.pitch = pitch;
            _fade = 0f;
            _music.volume = 0f;
            _music.Play();
        }

        /// <summary>Bring the music level to a fraction of its normal volume over some seconds (0 = silence).</summary>
        public static void FadeMusic(float to, float seconds)
        {
            Ensure();
            _fadeTarget = Mathf.Clamp01(to);
            _fadeRate = Mathf.Abs(_fadeTarget - _fade) / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>A short musical phrase over the top (level clear, defeat). From the Music folder.</summary>
        public static void Stinger(string name)
        {
            Ensure();
            var c = Get("Music/" + name);
            if (c == null) return;
            var s = _pool[_next++ % _pool.Length];
            s.clip = c; s.pitch = 1f; s.volume = MusicVolume * 1.2f;
            s.Play();
        }

        /// <summary>Background ambience loop (street, forest). Follows the sound-effects volume.</summary>
        public static void Ambience(string name, float level)
        {
            Ensure();
            var c = Get("Ambience/" + name);
            if (c == null) return;
            _ambLevel = level;
            if (_amb.clip == c && _amb.isPlaying) return;
            _amb.clip = c; _amb.volume = 0f; _ambFade = 0f;
            _amb.Play();
        }

        public static void StopAmbience() { _ambLevel = 0f; }

        /// <summary>Apply changed volume settings immediately.</summary>
        public static void Refresh()
        {
            if (_music == null) return;
            _music.volume = MusicVolume * _fade;
            _amb.volume = SfxVolume * _ambFade;
        }
    }
}
