using System;
using UnityEngine;

namespace Gust
{
    public enum Cue { Select, Confirm, Count, Go, Jump, Land, Swing, Hit, Smash, Block, Dodge, KO, Win, Pause }

    [DisallowMultipleComponent]
    public class Score : MonoBehaviour
    {
        const int Rate = 24000;
        const int CueCount = (int)Cue.Pause + 1;
        const int Step = 2880; // Sixteenth note at 125 BPM, exactly 120 ms.
        const int Steps = 8 * 16;
        readonly AudioClip[] effects = new AudioClip[CueCount * 2];
        readonly bool[] alternate = new bool[CueCount];
        readonly AudioSource[] voices = new AudioSource[12];
        AudioSource bed;
        AudioClip loop;
        Synth song;
        int cursor, warm, step;
        bool requested, silent, running;
        float musicGain;

        AudioSource MakeSource(bool music)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = music;
            source.volume = music ? 0f : .62f;
            source.priority = music ? 64 : 128;
            source.mute = silent;
            return source;
        }

        void Awake() => EnsureSources();

        void EnsureSources()
        {
            if (bed) return;
            bed = MakeSource(true);
            for (int i = 0; i < voices.Length; i++) voices[i] = MakeSource(false);
        }

        public void Play(Cue cue, float pan = 0f)
        {
            int id = (int)cue;
            if (silent || !isActiveAndEnabled || (uint)id >= CueCount) return;
            EnsureSources(); // Another component may call Play from its own Awake.
            int slot = id * 2 + (alternate[id] ? 1 : 0);
            alternate[id] = !alternate[id];

            // Independent pans for overlapping sounds. Steal round-robin on overflow.
            for (int i = 0; i < voices.Length && voices[cursor].isPlaying; i++)
                cursor = (cursor + 1) % voices.Length;
            var voice = voices[cursor];
            cursor = (cursor + 1) % voices.Length;
            voice.panStereo = Mathf.Clamp(pan, -1f, 1f);
            voice.clip = Effect(slot);
            voice.Play();
        }

        public void Music(bool active) => requested = active;

        public void Mute(bool muted)
        {
            silent = muted;
            if (!bed) return;
            bed.mute = muted;
            foreach (var voice in voices)
            {
                voice.mute = muted;
                if (muted) voice.Stop();
            }
        }

        void Update()
        {
            // Bake once on the main thread in bounded slices. Play can fill a missing slot immediately.
            if (warm < effects.Length) Effect(warm++);
            if (requested && !loop)
            {
                song ??= new Synth(Steps * Step, 2, 1987);
                double until = Time.realtimeSinceStartupAsDouble + .0015;
                int limit = Math.Min(step + 8, Steps);
                do { Arrange(song, step++); }
                while (step < limit && Time.realtimeSinceStartupAsDouble < until);
                if (step < Steps) return;
                loop = song.Bake("GUSTLINE - Slipstream");
                song = null;
                bed.clip = loop;
            }
            if (!loop) return;
            if (requested && !running)
            {
                bed.Play();
                running = true;
            }
            float target = requested ? .44f : 0f;
            if (musicGain != target)
            {
                musicGain = Mathf.MoveTowards(musicGain, target, 3f * Time.unscaledDeltaTime);
                bed.volume = musicGain;
            }
            if (!requested && running && musicGain == 0f)
            {
                bed.Stop();
                running = false;
            }
        }

        void OnDisable()
        {
            if (!bed) return;
            bed.Stop();
            running = false;
            musicGain = 0f;
            bed.volume = 0f;
            foreach (var voice in voices) if (voice) voice.Stop();
        }

        void OnDestroy()
        {
            if (bed) Destroy(bed);
            foreach (var voice in voices) if (voice) Destroy(voice);
            if (loop) Destroy(loop);
            foreach (var clip in effects) if (clip) Destroy(clip);
        }

        static readonly int[] LengthMs = { 95, 235, 185, 485, 240, 155, 165, 180, 365, 220, 210, 655, 1110, 255 };

        AudioClip Effect(int slot)
        {
            if (effects[slot]) return effects[slot];
            int id = slot / 2;
            var cue = (Cue)id;
            bool alt = (slot & 1) != 0;
            float p = alt ? 1.045f : .975f;
            var s = new Synth(LengthMs[id] * (Rate / 1000), 1, (uint)(937 + slot * 373));
            // Keep countdown and melodic cues in tune. Vary their overtones instead.
            float shine = alt ? .21f : .12f;
            switch (cue)
            {
                case Cue.Select:
                    s.Tone(0, 88, 810, 880, .26f, shine);
                    break;
                case Cue.Confirm:
                    s.Tone(0, 104, 587, 587, .29f, shine);
                    s.Tone(53, 174, 880, 880, .29f, shine);
                    break;
                case Cue.Count:
                    s.Tone(0, 171, 440, 440, .37f, shine);
                    s.Tone(0, 42, 1320, 1320, .07f);
                    break;
                case Cue.Go:
                    s.Tone(0, 310, 587, 587, .34f, shine);
                    s.Tone(38, 350, 880, 880, .24f, shine);
                    s.Tone(85, 390, 1175, 1175, .16f);
                    s.Air(0, 230, .18f, .4f);
                    break;
                case Cue.Jump:
                    s.Tone(0, 205, 245 * p, 725 * p, .33f, .17f);
                    s.Air(8, 220, .16f, .3f, 22);
                    break;
                case Cue.Land:
                    s.Tone(0, 145, 151 * p, 56, .35f, .25f);
                    s.Air(0, 92, .37f, .22f);
                    break;
                case Cue.Swing:
                    s.Air(0, 159, .52f, .45f * p, 37);
                    s.Tone(14, 135, 480 * p, 138, .13f, .1f, 24);
                    break;
                case Cue.Hit:
                    s.Air(0, 78, .32f, .79f);
                    s.Tone(0, 168, 273 * p, 65, .43f, .3f);
                    s.Tone(3, 58, 880 * p, 180, .17f);
                    break;
                case Cue.Smash:
                    s.Air(0, 135, .32f, .83f);
                    s.Tone(0, 139, 410 * p, 87, .39f, .28f);
                    s.Tone(23, 333, 134 * p, 42, .43f, .31f);
                    s.Air(24, 310, .29f, .23f, 14);
                    break;
                case Cue.Block:
                    s.Tone(0, 149, 730 * p, 718 * p, .29f, .33f);
                    s.Tone(0, 212, 1680 * p, 1650 * p, .17f);
                    s.Air(0, 45, .29f, .86f);
                    break;
                case Cue.Dodge:
                    s.Air(0, 202, .34f, .71f, 41);
                    s.Tone(0, 187, 390 * p, 1160 * p, .14f, .1f, 33);
                    break;
                case Cue.KO:
                    s.Tone(0, 640, 784 * p, 67, .38f, .24f);
                    s.Tone(83, 516, 392 * p, 50, .27f);
                    s.Air(0, 555, .34f, .37f, 70);
                    break;
                case Cue.Win:
                    s.Tone(0, 235, 587, 587, .28f, shine);
                    s.Tone(100, 235, 740, 740, .28f, shine);
                    s.Tone(200, 285, 880, 880, .28f, shine);
                    s.Tone(360, 735, 1175, 1175, .27f, shine);
                    s.Tone(360, 690, 740, 740, .18f);
                    s.Tone(360, 680, 294, 294, .23f);
                    break;
                case Cue.Pause:
                    s.Tone(0, 132, 659, 659, .23f, shine);
                    s.Tone(79, 166, 494, 494, .23f, shine);
                    break;
            }
            return effects[slot] = s.Bake("GUSTLINE " + cue + (alt ? " B" : " A"));
        }

        // Bass and three upper voices. The second phrase takes a different route back to G.
        static readonly int[,] Changes =
        {
            {31, 59, 62, 69}, {33, 61, 64, 66}, {30, 57, 61, 64}, {35, 57, 62, 66},
            {31, 59, 62, 69}, {30, 57, 62, 66}, {28, 55, 59, 66}, {33, 57, 61, 64}
        };

        static readonly int[,] Hook =
        {
            { 0, 0,74, 0,  0,78, 0,81,  0, 0,83, 0,  0,81, 0, 0 },
            { 0, 0,76, 0,  0, 0, 0,73,  0,74, 0, 0,  0, 0, 0, 0 },
            { 0, 0,69, 0,  0,73, 0,76,  0, 0,78, 0,  0,76, 0, 0 },
            {74, 0, 0, 0,  0, 0,71, 0,  0, 0, 0, 0,  0, 0, 0, 0 },
            { 0, 0,74, 0,  0,78, 0,81,  0, 0,83, 0,  0,86, 0, 0 },
            { 0, 0,81, 0,  0, 0, 0,78,  0,76, 0, 0, 74, 0, 0, 0 },
            { 0, 0,71, 0,  0,74, 0,78,  0, 0,76, 0,  0, 0, 0, 0 },
            {73, 0, 0, 0,  0, 0,69, 0,  0, 0, 0, 0,  0, 0, 0, 0 }
        };

        static float Hz(int midi) => 440f * (float)Math.Pow(2, (midi - 69) / 12.0);

        static void Arrange(Synth s, int tick)
        {
            int bar = tick / 16, beat = tick % 16, t = tick * (Step * 1000 / Rate);
            bool fill = bar % 4 == 3;
            if (beat % 4 == 0 && !(fill && beat == 12))
                s.Tone(t, 215, 154, 49, .37f, .19f);
            if (beat == 4 || beat == 12)
            {
                s.Tone(t, 116, 237, 166, .12f);
                s.Air(t, 122, .24f, .8f);
                s.Air(t + 13, 90, .14f, .74f);
            }
            if (beat % 4 == 2 || beat == 7 || (fill && beat >= 13))
                s.Air(t, beat == 10 ? 116 : 49, beat % 2 == 0 ? .105f : .06f,
                    .98f, 1, beat % 2 == 0 ? -.31f : .38f);
            if (beat == 0 || beat == 3 || beat == 6 || beat == 10 || beat == 14)
            {
                float bass = Hz(Changes[bar, 0] + (beat == 3 ? 12 : beat == 14 ? 7 : 0));
                s.Tone(t, beat == 3 ? 148 : 312, bass, bass, .21f, .39f, 6);
            }
            if (beat == 2 || beat == 7 || beat == 11)
            {
                for (int i = 1; i <= 3; i++)
                {
                    float key = Hz(Changes[bar, i]);
                    s.Tone(t + i * 5, 345, key, key, .065f, .26f, 12, (i - 2) * .52f);
                }
            }
            int note = Hook[bar, beat];
            if (note == 0) return;
            float lead = Hz(note);
            s.Tone(t, 370, lead, lead, .14f, .18f, 7, -.12f);
            s.Tone(t + 360, 282, lead, lead, .042f, .1f, 12, .53f);
        }

        // Sample offsets wrap so release tails continue across the loop boundary.
        sealed class Synth
        {
            const int SamplesPerMs = Rate / 1000;
            readonly int channels;
            readonly float[] data;
            uint seed;

            public Synth(int frames, int channels, uint seed)
            {
                this.channels = channels;
                this.seed = seed;
                data = new float[frames * channels];
            }

            public AudioClip Bake(string name)
            {
                var clip = AudioClip.Create(name, data.Length / channels, channels, Rate, false);
                clip.SetData(data, 0);
                return clip;
            }

            void Add(int index, float value, float pan)
            {
                if (index >= data.Length) index -= data.Length;
                if (channels == 1) data[index] += value;
                else
                {
                    data[index] += value * (1f - Math.Max(pan, 0f));
                    data[index + 1] += value * (1f + Math.Min(pan, 0f));
                }
            }

            static float Envelope(int i, int attack, int length)
            {
                if (i < attack) return (float)i / attack;
                float tail = (length - 1 - i) / (float)(length - 1 - attack);
                return tail * tail;
            }

            public void Tone(int ms, int duration, float from, float to, float gain,
                float harmonic = 0f, int attack = 3, float pan = 0f)
            {
                int n = duration * SamplesPerMs, start = ms * SamplesPerMs * channels;
                double phase = 0;
                for (int i = 0; i < n; i++)
                {
                    float sweep = 1f - (float)i / n;
                    phase += (2 * Math.PI / Rate) * (to + (from - to) * sweep * sweep * sweep);
                    float wave = (float)Math.Sin(phase);
                    if (harmonic > 0) wave += harmonic * (float)Math.Sin(2 * phase);
                    Add(start + i * channels, wave * gain * Envelope(i, attack * SamplesPerMs, n), pan);
                }
            }

            public void Air(int ms, int duration, float gain, float cutoff, int attack = 2, float pan = 0f)
            {
                int n = duration * SamplesPerMs, start = ms * SamplesPerMs * channels;
                float low = 0, slow = 0;
                for (int i = 0; i < n; i++)
                {
                    seed = unchecked(seed * 1664525u + 1013904223u);
                    float noise = (seed >> 8) / 8388608f - 1f;
                    low += cutoff * (noise - low);
                    slow += cutoff * cutoff * .48f * (low - slow);
                    Add(start + i * channels, (low - slow) * gain * Envelope(i, attack * SamplesPerMs, n), pan);
                }
            }
        }
    }
}
