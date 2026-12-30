using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// Plays the game's sounds and music. The waves are reckoned from numbers (SoundBook) on another thread while the menu comes up,
    /// and become clips here a few in a frame; until one is ready it is simply not heard.
    /// </summary>
    sealed class SoundView
    {
        const string SoundKey = "battlesim-sound", MusicKey = "battlesim-music";
        sealed class Clip { public AudioClip Audio; public float Gain; public bool Steady; public double Seconds; }

        readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        readonly SoundDesk desk = new SoundDesk();
        AudioSource[] pool; AudioSource music; GameObject home;
        ConcurrentQueue<Sound> ready; Task work;
        string want, playing; float wantAt, fade = 1; bool soundOn, musicOn;

        /// <summary>The two switches of the settings; with the sound off the music is silent too.</summary>
        public bool SoundOn { get => soundOn; set { soundOn = value; Save(SoundKey, value); if (!value) foreach (var s in pool) s.Stop(); } }
        public bool MusicOn { get => musicOn; set { musicOn = value; Save(MusicKey, value); } }
        static void Save(string key, bool on) { PlayerPrefs.SetString(key, on ? "on" : "off"); PlayerPrefs.Save(); }

        public void Begin(Camera ear)
        {
            soundOn = PlayerPrefs.GetString(SoundKey, "on") != "off"; musicOn = PlayerPrefs.GetString(MusicKey, "on") != "off";
            if (UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 0) ear.gameObject.AddComponent<AudioListener>();
            home = new GameObject("Sound"); AudioSource Source() { var s = home.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; return s; }
            pool = new AudioSource[SoundDesk.Most + 2]; for (int i = 0; i < pool.Length; i++) pool[i] = Source();
            music = Source(); music.loop = true; music.priority = 0;
            AudioSettings.OnAudioConfigurationChanged += Again; Make();
        }

        /// <summary>Reckons every wave anew: at the start, and when headphones or another speaker come in (clips made by a script may not outlive that).</summary>
        void Make()
        {
            string numbers = Resources.Load<TextAsset>("BattleSim/sounds").text; var to = ready = new ConcurrentQueue<Sound>();
            work = Task.Run(() =>
            {
                var book = new SoundBook(numbers); foreach (var n in new[] { "pop", "nope", "erase", "horn" }) to.Enqueue(book.Render(n)); to.Enqueue(book.Tune("calm"));
                foreach (var n in book.Names) to.Enqueue(book.Render(n)); to.Enqueue(book.Tune("battle"));
            });
        }
        void Again(bool deviceChanged) { if (!deviceChanged) return; playing = null; Forget(); Make(); }
        void Forget() { foreach (var c in clips.Values) UnityEngine.Object.Destroy(c.Audio); clips.Clear(); }

        public void Destroy() { AudioSettings.OnAudioConfigurationChanged -= Again; ready = null; Forget(); if (home != null) UnityEngine.Object.Destroy(home); }

        public void Play(string name)
        {
            if (!soundOn || !clips.TryGetValue(name, out var c) || !desk.Take(name, c.Seconds, c.Steady, Time.realtimeSinceStartup, out double pitch)) return;
            foreach (var s in pool) if (!s.isPlaying) { s.clip = c.Audio; s.volume = c.Gain * SoundDesk.Level; s.pitch = (float)pitch; s.Play(); return; }
        }

        /// <summary>What the battle has noted since the last frame.</summary>
        public void Play(List<string> cues) { if (cues == null) return; foreach (var c in cues) Play(c); cues.Clear(); }

        /// <summary>The tune to be heard from now on, or after some seconds of quiet.</summary>
        public void Tune(string name, float after = 0) { if (want == name && after <= 0 && wantAt <= Time.realtimeSinceStartup) return; want = name; wantAt = Time.realtimeSinceStartup + after; if (after > 0 || playing != name) playing = null; }

        /// <summary>Once a frame.</summary>
        public void Step(float dt)
        {
            for (int i = 0; i < 4 && ready != null && ready.TryDequeue(out var s); i++)
            {
                if (clips.ContainsKey(s.Name)) continue; var a = AudioClip.Create(s.Name, s.Wave.Length, 1, Synth.Rate, false); a.SetData(s.Wave, 0);
                clips[s.Name] = new Clip { Audio = a, Gain = s.Gain, Steady = s.Steady, Seconds = s.Seconds }; if (s.Wave.Length > Synth.Rate * 10) break; // a tune is a frame's work by itself
            }
            if (work != null && work.IsFaulted) { Debug.LogException(work.Exception); work = null; }
            // the old tune dies away in a quarter of a second, then the new one begins
            bool on = soundOn && musicOn; if (playing == null && music.isPlaying) { fade -= dt * 4; if (fade <= 0) music.Stop(); }
            else if (!on) { fade = Mathf.Max(0, fade - dt * 4); if (fade <= 0 && music.isPlaying) music.Pause(); }
            else if (playing == null) { if (want != null && Time.realtimeSinceStartup >= wantAt && clips.TryGetValue(want, out var c)) { playing = want; fade = 1; music.clip = c.Audio; music.Play(); } }
            else { if (!music.isPlaying) music.UnPause(); fade = Mathf.Min(1, fade + dt * 4); }
            if (music.clip != null && clips.TryGetValue(music.clip.name, out var m)) music.volume = m.Gain * SoundDesk.Level * Mathf.Max(0, fade);
        }
    }
}
