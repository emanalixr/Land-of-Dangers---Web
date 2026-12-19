using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Creates the game's sounds, music and small icons (heart, star) with code,
// so the project needs no downloaded audio files.
// Files go to Assets/Resources/Audio and Assets/Resources/UI.
// A file that already exists is NOT replaced: you can swap in your own sound with the same name.
public static class LuckyAssetGenerator
{
    const int Rate = 22050;
    const string AudioFolder = "Assets/Resources/Audio/";
    const string UIFolder = "Assets/Resources/UI/";
    const string VersionFile = "Assets/Editor/LuckySoundVersion.txt";
    const string SoundVersion = "2";
    static bool overwriteAudio;

    [MenuItem("Tools/Land of Dangers/Generate Sounds and Icons")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(AudioFolder);
        Directory.CreateDirectory(UIFolder);

        // Version 2 = all sounds made louder and clearer. When the version changes,
        // the generated sounds are made again (once). After that, your own sound files are kept.
        overwriteAudio = !File.Exists(VersionFile) || File.ReadAllText(VersionFile).Trim() != SoundVersion;

        // Sound effects
        Save("click", Click());
        Save("step", Step());
        Save("wrong", Wrong());
        Save("heart_lost", HeartLost());
        Save("chest", Chest());
        Save("key", Key());
        Save("door", Door());
        Save("fire_loop", FireLoop());
        Save("fire_burst", FireBurst());
        Save("spray", Spray());
        Save("roar", Roar());
        Save("shuffle", Shuffle());
        Save("tick", Tick());
        Save("win", Win());
        Save("lose", Lose());

        // Time rooms
        Save("tock", Tock());
        Save("bump", Bump());
        Save("freeze", Freeze());
        Save("rewind", Rewind());
        Save("shard", ShardSound());
        Save("switch", SwitchSound());

        // Time rooms - realistic clock and time sounds
        Save("clock_tick", ClockTick(1f));
        Save("clock_tock", ClockTick(0.72f));
        Save("time_stop", TimeStop());
        Save("time_rewind", TimeRewind());
        Save("growl", Growl());
        Save("ignite", Ignite());

        // Ambience of each place (loops; they also stop when time stops)
        Save("amb_garden", AmbGarden());
        Save("amb_sea", AmbSea());
        Save("amb_night", AmbNight());

        // Music of the time rooms
        Save("music_clock", Song(88, new[] { 57, 53, 48, 52 }, new[] { false, true, true, true }, Style.ClockBox));
        Save("music_hunt", Song(100, new[] { 50, 46, 48, 45 }, new[] { false, true, true, false }, Style.Hunt));
        Save("music_secret", Song(66, new[] { 62, 58, 55, 57 }, new[] { false, true, false, true }, Style.Dream));

        // Music (loops)
        Save("music_menu", Song(96, new[] { 60, 57, 53, 55 }, new[] { true, false, true, true }, Style.Gentle));
        Save("music_room", Song(84, new[] { 65, 62, 58, 60 }, new[] { true, false, true, true }, Style.MusicBox));
        Save("music_tension", Song(120, new[] { 62, 58, 60, 57 }, new[] { false, true, true, true }, Style.Tension));
        Save("music_chase", Song(150, new[] { 64, 60, 62, 59 }, new[] { false, true, true, true }, Style.Chase));
        Save("music_sea", Song(80, new[] { 62, 59, 55, 57 }, new[] { true, false, true, true }, Style.Calm));
        Save("music_sad", Song(70, new[] { 57, 53, 60, 55 }, new[] { false, true, true, true }, Style.Sad));

        // Icons
        SaveIcon("heart", (x, y) =>
        {
            float hx = x * 1.25f, hy = y * 1.25f + 0.25f;
            float a = hx * hx + hy * hy - 1f;
            return a * a * a - hx * hx * hy * hy * hy <= 0f;
        });
        SaveIcon("star", InStar);

        // Time room pictures (mostly white = coloured by the game)
        SaveColorIcon("tile", 128, (x, y) =>
        {
            float d = RoundBox(x, y, 0.86f, 0.18f);
            if (d > 0f) return Clear;
            float edge = Mathf.Clamp01(-d / 0.12f);
            float shade = 0.82f + 0.18f * (1f - (y + 1f) * 0.5f);
            return new Color(shade, shade, shade, 0.55f + 0.45f * (1f - edge * 0.6f));
        });
        SaveColorIcon("glow", 128, (x, y) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
            return new Color(1, 1, 1, a * a);
        });
        SaveColorIcon("ring", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.12f));
        });
        SaveColorIcon("flame", 128, Flame);
        SaveColorIcon("plate", 128, (x, y) =>
        {
            if (RoundBox(x, y, 0.8f, 0.25f) > 0f) return Clear;
            float v = RoundBox(x, y, 0.55f, 0.2f) < 0f ? 1f : 0.7f;
            return new Color(v, v, v, 1f);
        });
        SaveColorIcon("switch", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.95f) return Clear;
            if (r > 0.8f) return new Color(0.55f, 0.55f, 0.6f, 1f);
            float light = Mathf.Clamp01(0.75f + 0.35f * (y - x) * 0.5f);
            return new Color(light, light, light, 1f);
        });
        SaveColorIcon("gate", 128, (x, y) =>
        {
            if (Mathf.Abs(x) >= 0.95f) return Clear;
            if (Mathf.Abs(y) > 0.82f) return new Color(0.85f, 0.85f, 0.85f, 1f);
            if (Mathf.Abs(Mathf.Repeat(x + 0.9f, 0.45f) - 0.225f) < 0.07f) return Color.white;
            return Clear;
        });
        SaveColorIcon("portal", 128, (x, y) =>
        {
            // an arched glowing door
            float yy = y + 0.1f;
            bool inside = (Mathf.Abs(x) < 0.6f && yy < 0.35f && yy > -0.95f) ||
                          (yy >= 0.35f && x * x + (yy - 0.35f) * (yy - 0.35f) < 0.36f);
            if (!inside) return Clear;
            float glow = 1f - Mathf.Clamp01(Mathf.Sqrt(x * x + (yy + 0.1f) * (yy + 0.1f)) / 0.9f);
            return new Color(1f, 0.92f + glow * 0.08f, 0.6f + glow * 0.4f, 0.75f + glow * 0.25f);
        });
        SaveColorIcon("shard", 128, (x, y) =>
        {
            if (Mathf.Abs(x) / 0.6f + Mathf.Abs(y) / 0.95f > 1f) return Clear;
            float facet = x > 0 ? (y > 0 ? 1f : 0.75f) : (y > 0 ? 0.85f : 0.6f);
            return new Color(facet, facet, facet, 1f);
        });
        SaveColorIcon("clockface", 256, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.98f) return Clear;
            Color gold = new Color(0.95f, 0.8f, 0.4f, 1f);
            if (r > 0.88f) return gold;
            float ang = Mathf.Atan2(x, y) / (2f * Mathf.PI) * 10f;   // this clock has 10 numbers
            if (r > 0.68f && r < 0.84f && Mathf.Abs(ang - Mathf.Round(ang)) < 0.05f) return gold;
            return new Color(0.08f, 0.06f, 0.15f, 0.88f);
        });
        SaveColorIcon("arrow", 128, (x, y) =>
            y > -0.6f && y < 0.7f && Mathf.Abs(x) < (0.7f - y) * 0.6f ? Color.white : Clear);
        SaveColorIcon("hand", 64, (x, y) =>
            Mathf.Abs(x) < Mathf.Lerp(0.35f, 0.08f, (y + 1f) * 0.5f) ? Color.white : Clear);

        File.WriteAllText(VersionFile, SoundVersion);
        AssetDatabase.Refresh();
    }

    // ------------------------------------------------------------------ sound effects

    static float[] Click() { var b = New(0.06f); Tone(b, 0, 0.06f, 1400, 0.5f, Wave.Sine, decay: 60); return b; }

    static float[] Step()
    {
        var b = New(0.09f);
        Noise(b, 0, 0.07f, 0.5f, 0.25f, release: 0.06f);
        Tone(b, 0, 0.08f, 170, 0.4f, Wave.Sine, endFreq: 90, decay: 30);
        return b;
    }

    static float[] Wrong()
    {
        var b = New(0.35f);
        Tone(b, 0, 0.13f, 330, 0.35f, Wave.Square, release: 0.03f);
        Tone(b, 0.14f, 0.2f, 220, 0.35f, Wave.Square, release: 0.08f);
        return b;
    }

    static float[] HeartLost() { var b = New(0.45f); Tone(b, 0, 0.45f, 750, 0.5f, Wave.Triangle, endFreq: 180, release: 0.15f); return b; }

    static float[] Chest()
    {
        var b = New(0.8f);
        Noise(b, 0, 0.12f, 0.4f, 0.12f, release: 0.1f);
        int[] notes = { 72, 76, 79, 84 };
        for (int i = 0; i < notes.Length; i++)
            Tone(b, 0.05f + i * 0.08f, 0.6f, Midi(notes[i]), 0.35f, Wave.Triangle, decay: 6);
        return b;
    }

    static float[] Key()
    {
        var b = New(0.7f);
        int[] notes = { 91, 96, 100, 103 };
        for (int i = 0; i < notes.Length; i++)
            Tone(b, i * 0.05f, 0.45f, Midi(notes[i]), 0.22f, Wave.Sine, decay: 9);
        return b;
    }

    static float[] Door()
    {
        var b = New(0.6f);
        Noise(b, 0, 0.25f, 0.6f, 0.06f, release: 0.2f);
        Tone(b, 0.05f, 0.5f, 150, 0.25f, Wave.Saw, endFreq: 95, release: 0.2f);
        return b;
    }

    static float[] FireLoop()
    {
        var b = New(3f);
        Noise(b, 0, 3f, 0.45f, 0.04f, attack: 0.001f, release: 0.001f);
        var rnd = new System.Random(7);
        for (int i = 0; i < 55; i++)
            Noise(b, (float)rnd.NextDouble() * 2.95f, 0.012f, 0.6f + (float)rnd.NextDouble() * 0.4f, 0.7f,
                attack: 0.001f, release: 0.01f, seed: i);
        return b;
    }

    static float[] FireBurst()
    {
        var b = New(1f);
        Noise(b, 0, 1f, 0.9f, 0.15f, attack: 0.04f, release: 0.8f);
        Tone(b, 0, 0.8f, 90, 0.4f, Wave.Sine, endFreq: 45, release: 0.6f);
        return b;
    }

    static float[] Spray()
    {
        var b = New(0.75f);
        Noise(b, 0, 0.75f, 0.55f, 0.9f, attack: 0.02f, release: 0.4f);
        return b;
    }

    static float[] Roar()
    {
        var b = New(1.2f);
        var rnd = new System.Random(3);
        double phase = 0; float lp = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(120, 65, t / 1.2f);
            phase += f / Rate;
            float saw = (float)(phase % 1.0) * 2f - 1f;
            lp += 0.15f * ((float)rnd.NextDouble() * 2f - 1f - lp);
            float trem = 0.65f + 0.35f * Mathf.Sin(2 * Mathf.PI * 28 * t);
            float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1.2f - t) / 0.6f);
            b[i] += (saw * 0.5f + lp * 1.6f) * trem * env * 0.8f;
        }
        return b;
    }

    static float[] Shuffle()
    {
        var b = New(0.25f);
        var rnd = new System.Random(11);
        float lp = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float k = Mathf.Lerp(0.03f, 0.5f, t / 0.25f);
            lp += k * ((float)rnd.NextDouble() * 2f - 1f - lp);
            b[i] += lp * Mathf.Sin(Mathf.PI * t / 0.25f) * 0.7f;
        }
        return b;
    }

    static float[] Tick() { var b = New(0.08f); Tone(b, 0, 0.06f, 1000, 0.45f, Wave.Square, decay: 50); return b; }

    static float[] Win()
    {
        var b = New(1.6f);
        int[] notes = { 72, 76, 79, 84 };
        for (int i = 0; i < notes.Length; i++)
            Tone(b, i * 0.12f, 0.3f, Midi(notes[i]), 0.35f, Wave.Triangle, decay: 5);
        foreach (int n in new[] { 72, 76, 79, 84 })
            Tone(b, 0.5f, 1.05f, Midi(n), 0.18f, Wave.Triangle, release: 0.6f);
        return b;
    }

    static float[] Lose()
    {
        var b = New(1.8f);
        int[] notes = { 67, 66, 65, 64 };
        for (int i = 0; i < 3; i++)
            Tone(b, i * 0.32f, 0.3f, Midi(notes[i]), 0.35f, Wave.Triangle, release: 0.1f);
        Tone(b, 0.96f, 0.84f, Midi(notes[3]), 0.35f, Wave.Triangle, endFreq: Midi(notes[3]) * 0.97f, release: 0.5f);
        return b;
    }

    static float[] Tock()
    {
        var b = New(0.09f);
        Tone(b, 0, 0.07f, 640, 0.45f, Wave.Square, decay: 45);
        Noise(b, 0, 0.02f, 0.2f, 0.8f, release: 0.015f, seed: 5);
        return b;
    }

    // A real clock: a sharp click, two metal ring tones and a small wooden body.
    // pitch 1 = "tick", lower = "tock".
    static float[] ClockTick(float pitch)
    {
        var b = New(0.14f);
        Noise(b, 0, 0.006f, 0.7f, 0.95f, attack: 0.0003f, release: 0.005f, seed: (int)(pitch * 100));
        Tone(b, 0, 0.12f, 3300 * pitch, 0.16f, Wave.Sine, decay: 75);
        Tone(b, 0, 0.12f, 1700 * pitch, 0.22f, Wave.Sine, decay: 55);
        Tone(b, 0, 0.1f, 430 * pitch, 0.3f, Wave.Sine, decay: 45);
        return b;
    }

    // Time stops: a short breath of air and a deep clock bell.
    static float[] TimeStop()
    {
        var b = New(1.5f);
        Noise(b, 0, 0.3f, 0.22f, 0.2f, attack: 0.005f, release: 0.28f, seed: 31);
        float f = 196f;
        Tone(b, 0.01f, 1.45f, f, 0.32f, Wave.Sine, decay: 2.4f);
        Tone(b, 0.01f, 1.2f, f * 2.01f, 0.16f, Wave.Sine, decay: 3.4f);
        Tone(b, 0.01f, 1.0f, f * 2.76f, 0.1f, Wave.Sine, decay: 5f);
        Tone(b, 0.01f, 0.7f, f * 5.4f, 0.05f, Wave.Sine, decay: 9f);
        return b;
    }

    // Time runs backwards: clock ticks getting faster, over a rising tape sweep.
    static float[] TimeRewind()
    {
        var b = New(1.1f);
        double phase = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(150f, 900f, t / 1.1f) * (1f + 0.1f * Mathf.Sin(2 * Mathf.PI * 14f * t));
            phase += f / Rate;
            b[i] += Mathf.Sin((float)(phase % 1.0) * 2f * Mathf.PI) * 0.12f * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1.1f - t) / 0.25f);
        }
        float at = 0f, gap = 0.12f;
        int n = 0;
        while (at < 1.0f)
        {
            Tone(b, at, 0.05f, (n % 2 == 0 ? 2600f : 1900f) + at * 600f, 0.2f, Wave.Sine, decay: 90);
            at += gap;
            gap = Mathf.Max(0.035f, gap * 0.85f);
            n++;
        }
        return b;
    }

    // A low warning growl when a lion is next to you.
    static float[] Growl()
    {
        var b = New(0.7f);
        var rnd = new System.Random(17);
        double phase = 0; float lp = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.Lerp(75f, 58f, t / 0.7f) / Rate;
            float saw = (float)(phase % 1.0) * 2f - 1f;
            lp += 0.08f * ((float)rnd.NextDouble() * 2f - 1f - lp);
            float trem = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 22 * t);
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((0.7f - t) / 0.35f);
            b[i] += (saw * 0.35f + lp * 2.2f) * trem * env * 0.7f;
        }
        return b;
    }

    // Fire floors lighting up: a short "fwoosh".
    static float[] Ignite()
    {
        var b = New(0.45f);
        Noise(b, 0, 0.45f, 0.6f, 0.3f, attack: 0.03f, release: 0.35f, seed: 41);
        Tone(b, 0, 0.4f, 180, 0.25f, Wave.Sine, endFreq: 90, release: 0.3f);
        return b;
    }

    // ------------------------------------------------------------------ ambience (seamless loops)

    // Multiplies a sound by a slow wave that repeats exactly over the loop.
    static void LoopEnvelope(float[] b, float cycles, float depth, float phase = 0f)
    {
        for (int i = 0; i < b.Length; i++)
        {
            float k = i / (float)b.Length;
            b[i] *= 1f - depth + depth * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * (cycles * k + phase)));
        }
    }

    static float[] Wind(float seconds, float vol, int seed)
    {
        var b = New(seconds);
        Noise(b, 0, seconds, vol, 0.03f, attack: 0.0001f, release: 0.0001f, seed: seed);
        LoopEnvelope(b, 2f, 0.6f);
        return b;
    }

    static float[] AmbGarden()
    {
        var b = Wind(8f, 0.18f, 51);
        var rnd = new System.Random(52);
        for (int i = 0; i < 9; i++)
        {
            float at = 0.3f + (float)rnd.NextDouble() * 7.2f;
            float f = 2600f + (float)rnd.NextDouble() * 1500f;
            for (int c = 0; c < 2 + rnd.Next(3); c++)
                Tone(b, at + c * 0.11f, 0.08f, f, 0.07f, Wave.Sine, endFreq: f * 1.25f, attack: 0.01f, release: 0.03f);
        }
        return b;
    }

    static float[] AmbSea()
    {
        var b = New(8f);
        Noise(b, 0, 8f, 0.45f, 0.06f, attack: 0.0001f, release: 0.0001f, seed: 61);
        LoopEnvelope(b, 2f, 0.85f);                 // two waves per loop
        var foam = New(8f);
        Noise(foam, 0, 8f, 0.1f, 0.7f, attack: 0.0001f, release: 0.0001f, seed: 62);
        LoopEnvelope(foam, 2f, 0.9f, 0.15f);
        for (int i = 0; i < b.Length; i++) b[i] += foam[i];
        return b;
    }

    static float[] AmbNight()
    {
        var b = Wind(8f, 0.22f, 71);
        int[] chimes = { 88, 83, 91, 86 };
        for (int i = 0; i < chimes.Length; i++)
            Tone(b, 0.6f + i * 1.9f, 1.6f, Midi(chimes[i]), 0.05f, Wave.Sine, decay: 2.5f);
        return b;
    }

    static float[] Bump() { var b = New(0.15f); Tone(b, 0, 0.14f, 110, 0.6f, Wave.Sine, endFreq: 60, decay: 22); return b; }

    // Time stops: a falling "whoom" and a soft bell.
    static float[] Freeze()
    {
        var b = New(0.7f);
        Tone(b, 0, 0.45f, 520, 0.25f, Wave.Sine, endFreq: 130, release: 0.3f);
        Noise(b, 0, 0.35f, 0.25f, 0.08f, attack: 0.01f, release: 0.3f, seed: 9);
        Tone(b, 0.05f, 0.65f, Midi(93), 0.12f, Wave.Sine, decay: 6);
        return b;
    }

    // Time runs backwards: a rising, wobbling sweep.
    static float[] Rewind()
    {
        var b = New(1.0f);
        double phase = 0;
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = Mathf.Lerp(180f, 1300f, t) * (1f + 0.15f * Mathf.Sin(2 * Mathf.PI * 18f * t));
            phase += f / Rate;
            b[i] += Mathf.Sin((float)(phase % 1.0) * 2f * Mathf.PI) * 0.25f * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1f - t) / 0.2f);
        }
        Noise(b, 0, 1f, 0.15f, 0.6f, attack: 0.1f, release: 0.3f, seed: 12);
        return b;
    }

    static float[] ShardSound()
    {
        var b = New(1.0f);
        int[] notes = { 84, 88, 91, 96, 100 };
        for (int i = 0; i < notes.Length; i++)
            Tone(b, i * 0.06f, 0.7f, Midi(notes[i]), 0.2f, Wave.Sine, decay: 5);
        return b;
    }

    static float[] SwitchSound()
    {
        var b = New(0.5f);
        Tone(b, 0, 0.04f, 1800, 0.4f, Wave.Square, decay: 80);
        Tone(b, 0.06f, 0.4f, Midi(79), 0.3f, Wave.Triangle, decay: 7);
        Tone(b, 0.12f, 0.35f, Midi(86), 0.25f, Wave.Triangle, decay: 7);
        return b;
    }

    // ------------------------------------------------------------------ music

    enum Style { Gentle, MusicBox, Tension, Chase, Calm, Sad, ClockBox, Hunt, Dream }

    static float[] Song(int bpm, int[] roots, bool[] major, Style style)
    {
        float beat = 60f / bpm;
        int bars = 8;
        float length = bars * 4 * beat;
        var b = New(length);

        for (int bar = 0; bar < bars; bar++)
        {
            int c = bar % roots.Length;
            int root = roots[c];
            int third = root + (major[c] ? 4 : 3);
            int fifth = root + 7;
            int[] chord = { root, third, fifth, root + 12 };
            float barStart = bar * 4 * beat;

            switch (style)
            {
                case Style.Gentle:
                    Pad(b, barStart, 4 * beat, chord, 0.05f);
                    for (int i = 0; i < 8; i++)
                        Tone(b, barStart + i * beat / 2, beat, Midi(chord[(i * 2 + bar) % 4] + 12), 0.12f, Wave.Triangle, decay: 5);
                    Tone(b, barStart, 4 * beat, Midi(root - 12), 0.12f, Wave.Sine, release: 0.3f);
                    break;

                case Style.MusicBox:
                    for (int i = 0; i < 8; i++)
                    {
                        int[] pattern = { 0, 2, 1, 3, 2, 1, 3, 2 };
                        Tone(b, barStart + i * beat / 2, beat * 1.5f, Midi(chord[pattern[i]] + 24), 0.11f, Wave.Sine, decay: 4);
                    }
                    Tone(b, barStart, 4 * beat, Midi(root - 12), 0.1f, Wave.Sine, release: 0.3f);
                    break;

                case Style.Tension:
                    Pad(b, barStart, 4 * beat, chord, 0.045f);
                    for (int i = 0; i < 8; i++)
                    {
                        Tone(b, barStart + i * beat / 2, beat / 2, Midi(root - 12), 0.16f, Wave.Square, decay: 9);
                        Noise(b, barStart + i * beat / 2, 0.03f, 0.08f, 0.9f, release: 0.02f, seed: bar * 8 + i);
                    }
                    if (bar % 2 == 1) Tone(b, barStart + 2 * beat, 2 * beat, Midi(fifth + 12), 0.07f, Wave.Triangle, release: 0.4f);
                    break;

                case Style.Chase:
                    for (int i = 0; i < 8; i++)
                    {
                        float t = barStart + i * beat / 2;
                        Tone(b, t, beat / 2, Midi((i % 2 == 0 ? root : fifth) - 12), 0.15f, Wave.Saw, decay: 10);
                        Noise(b, t, 0.025f, 0.07f, 0.95f, release: 0.02f, seed: bar * 16 + i);
                        Tone(b, t, beat / 2, Midi(chord[i % 3] + 12), 0.06f, Wave.Square, decay: 14);
                    }
                    for (int k = 0; k < 4; k++)
                        Tone(b, barStart + k * beat, 0.18f, 110, 0.45f, Wave.Sine, endFreq: 40, decay: 18);
                    break;

                case Style.Calm:
                    Pad(b, barStart, 4 * beat, chord, 0.06f);
                    for (int i = 0; i < 4; i++)
                        Tone(b, barStart + i * beat, beat * 2, Midi(chord[(i + bar) % 4] + 12), 0.09f, Wave.Sine, decay: 2.5f);
                    Noise(b, barStart, 4 * beat, 0.03f, 0.02f, attack: 1.5f, release: 1.5f, seed: bar);
                    break;

                case Style.Sad:
                    Pad(b, barStart, 4 * beat, chord, 0.055f);
                    for (int i = 0; i < 4; i++)
                        Tone(b, barStart + i * beat, beat * 1.2f, Midi(chord[3 - i] + 12), 0.1f, Wave.Triangle, decay: 2.5f);
                    break;

                case Style.ClockBox:
                    // A mysterious music box over a soft clock pendulum.
                    for (int i = 0; i < 8; i++)
                    {
                        int[] pattern = { 0, 2, 3, 2, 1, 2, 3, 1 };
                        Tone(b, barStart + i * beat / 2, beat * 1.6f, Midi(chord[pattern[i]] + 24), 0.1f, Wave.Sine, decay: 4.5f);
                        Tone(b, barStart + i * beat / 2, beat * 1.2f, Midi(chord[pattern[i]] + 36), 0.025f, Wave.Sine, decay: 7f);
                    }
                    for (int k = 0; k < 4; k++)
                        Noise(b, barStart + k * beat, 0.012f, 0.06f, 0.9f, attack: 0.0005f, release: 0.01f, seed: bar * 4 + k);
                    Tone(b, barStart, 4 * beat, Midi(root - 12), 0.09f, Wave.Sine, attack: 0.2f, release: 0.4f);
                    break;

                case Style.Hunt:
                    // Slow danger pulse: low drum, a dark drone and a sneaky melody.
                    Pad(b, barStart, 4 * beat, new[] { root - 12, third - 12, fifth - 12 }, 0.04f);
                    for (int k = 0; k < 4; k++)
                    {
                        Tone(b, barStart + k * beat, 0.25f, 95, 0.4f, Wave.Sine, endFreq: 45, decay: 14);
                        if (k % 2 == 1)
                            Noise(b, barStart + k * beat, 0.05f, 0.05f, 0.6f, release: 0.04f, seed: bar * 4 + k);
                    }
                    for (int i = 0; i < 4; i++)
                        Tone(b, barStart + (i * 2 + 1) * beat / 2, beat * 0.45f, Midi(chord[(i + bar) % 3] + 12), 0.06f,
                            Wave.Triangle, decay: 6);
                    break;

                case Style.Dream:
                    // Soft pads and far-away bells: the secret of time.
                    Pad(b, barStart, 4 * beat, chord, 0.06f);
                    for (int i = 0; i < 3; i++)
                        Tone(b, barStart + i * beat * 1.33f, beat * 3f, Midi(chord[(i + bar) % 4] + 24), 0.06f, Wave.Sine, decay: 1.8f);
                    Noise(b, barStart, 4 * beat, 0.02f, 0.02f, attack: 1.5f, release: 1.5f, seed: bar + 90);
                    break;
            }
        }
        return b;
    }

    static void Pad(float[] b, float start, float dur, int[] chord, float vol)
    {
        for (int i = 0; i < 3; i++)
            Tone(b, start, dur, Midi(chord[i]), vol, Wave.Triangle, attack: 0.25f, release: 0.35f);
    }

    // ------------------------------------------------------------------ synth basics

    enum Wave { Sine, Square, Triangle, Saw }

    static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

    static float[] New(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

    static void Tone(float[] b, float start, float dur, float freq, float vol, Wave wave,
        float endFreq = -1f, float attack = 0.005f, float release = 0.05f, float decay = 0f)
    {
        int s = (int)(start * Rate);
        int n = (int)(dur * Rate);
        double phase = 0;
        for (int i = 0; i < n && s + i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float f = endFreq > 0 ? Mathf.Lerp(freq, endFreq, t / dur) : freq;
            phase += f / Rate;
            float p = (float)(phase % 1.0);
            float v;
            switch (wave)
            {
                case Wave.Square: v = (p < 0.5f ? 1f : -1f) * 0.5f; break;
                case Wave.Triangle: v = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                case Wave.Saw: v = (p * 2f - 1f) * 0.5f; break;
                default: v = Mathf.Sin(p * 2f * Mathf.PI); break;
            }
            float env = Mathf.Clamp01(t / Mathf.Max(attack, 0.0001f)) * Mathf.Clamp01((dur - t) / Mathf.Max(release, 0.0001f));
            if (decay > 0) env *= Mathf.Exp(-decay * t);
            b[s + i] += v * vol * env;
        }
    }

    // smooth: 0.01 = deep rumble, 1 = bright hiss
    static void Noise(float[] b, float start, float dur, float vol, float smooth,
        float attack = 0.005f, float release = 0.05f, int seed = 1)
    {
        var rnd = new System.Random(seed * 7919 + (int)(start * 1000));
        int s = (int)(start * Rate);
        int n = (int)(dur * Rate);
        float lp = 0;
        for (int i = 0; i < n && s + i < b.Length; i++)
        {
            float t = i / (float)Rate;
            lp += smooth * ((float)rnd.NextDouble() * 2f - 1f - lp);
            float v = smooth < 0.2f ? lp * (1f / Mathf.Sqrt(smooth)) * 0.35f : lp;
            float env = Mathf.Clamp01(t / Mathf.Max(attack, 0.0001f)) * Mathf.Clamp01((dur - t) / Mathf.Max(release, 0.0001f));
            b[s + i] += v * vol * env;
        }
    }

    static void Save(string name, float[] samples)
    {
        string path = AudioFolder + name + ".wav";
        if (File.Exists(path) && !overwriteAudio) return;

        // Every sound is made loud and clear: its loudest point is set to a fixed level.
        float target = name.StartsWith("music_") ? 0.8f : name.StartsWith("amb_") ? 0.75f : 0.92f;
        float peak = 0f;
        foreach (float v in samples) peak = Mathf.Max(peak, Mathf.Abs(v));
        float gain = peak > 0.0001f ? target / peak : 1f;

        using (var w = new BinaryWriter(File.Create(path)))
        {
            int dataBytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            w.Write(16);
            w.Write((short)1);      // PCM
            w.Write((short)1);      // mono
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' });
            w.Write(dataBytes);
            foreach (float v in samples)
                w.Write((short)Mathf.Clamp(v * gain * 32767f, -32768f, 32767f));
        }
    }

    // ------------------------------------------------------------------ icons

    static bool InStar(float x, float y)
    {
        // 5-point star, points up
        Vector2[] pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = i % 2 == 0 ? 0.95f : 0.42f;
            float a = Mathf.PI / 2 + i * Mathf.PI / 5;
            pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f);
        }
        bool inside = false;
        for (int i = 0, j = 9; i < 10; j = i++)
        {
            if ((pts[i].y > y) != (pts[j].y > y) &&
                x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                inside = !inside;
        }
        return inside;
    }

    static readonly Color Clear = new Color(1, 1, 1, 0);

    // Signed distance to a rounded box (negative = inside).
    static float RoundBox(float x, float y, float half, float radius)
    {
        float qx = Mathf.Abs(x) - half + radius, qy = Mathf.Abs(y) - half + radius;
        float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
    }

    // A tear-drop flame: wide at the bottom, pointed at the top, hot yellow core.
    static Color Flame(float x, float y)
    {
        float yy = (y + 0.9f) / 1.8f;                    // 0 bottom .. 1 top
        if (yy < 0f || yy > 1f) return Clear;
        float width = yy < 0.35f
            ? Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((0.35f - yy) / 0.35f, 2))) * 0.62f
            : 0.62f * Mathf.Pow(1f - (yy - 0.35f) / 0.65f, 1.3f);
        float wobble = 0.06f * Mathf.Sin(yy * 9f);
        float d = Mathf.Abs(x - wobble * yy) / Mathf.Max(width, 0.0001f);
        if (d > 1f) return Clear;
        float core = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - yy * 1.1f);
        Color outer = new Color(0.95f, 0.25f, 0.08f, 1f);
        Color mid = new Color(1f, 0.6f, 0.1f, 1f);
        Color hot = new Color(1f, 0.95f, 0.55f, 1f);
        Color c = Color.Lerp(outer, mid, Mathf.Clamp01(1f - d) * 1.4f);
        return Color.Lerp(c, hot, core * 1.6f);
    }

    static void SaveColorIcon(string name, int size, Func<float, float, Color> color)
    {
        string path = UIFolder + name + ".png";
        if (File.Exists(path)) return;

        const int ss = 3;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
        {
            Color sum = new Color(0, 0, 0, 0);
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
            {
                float x = ((px + (sx + 0.5f) / ss) / size) * 2f - 1f;
                float y = ((py + (sy + 0.5f) / ss) / size) * 2f - 1f;
                Color c = color(x, y);
                sum.r += c.r * c.a; sum.g += c.g * c.a; sum.b += c.b * c.a; sum.a += c.a;
            }
            float n = ss * ss;
            tex.SetPixel(px, py, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / n) : Clear);
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }

    static void SaveIcon(string name, Func<float, float, bool> inside)
    {
        string path = UIFolder + name + ".png";
        if (File.Exists(path)) return;

        const int size = 128, ss = 4;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
        {
            int hits = 0;
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
            {
                float x = ((px + (sx + 0.5f) / ss) / size) * 2f - 1f;
                float y = ((py + (sy + 0.5f) / ss) / size) * 2f - 1f;
                if (inside(x, y)) hits++;
            }
            tex.SetPixel(px, py, new Color(1, 1, 1, hits / (float)(ss * ss)));
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
    }
}
