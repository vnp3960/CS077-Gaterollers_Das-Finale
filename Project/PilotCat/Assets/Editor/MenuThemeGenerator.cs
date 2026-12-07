using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu: Pilot Cat > Generate Menu Theme  ->  writes Assets/Audio/Menu_Theme.wav
// Original light, floaty waltz for the title screen: flute melody, music box sparkles,
// harp "oom-pah-pah" plucks, soft bass, a cloud pad, plus echo and reverb for an airy sky feel.
// To change the song: edit the lists below, save, and click the menu item again.
public static class MenuThemeGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 96.0;                    // beats per minute
    const int StepsPerBar = 12;                 // 3/4 waltz time in 16th notes (1 beat = 4 steps)
    const string FileName = "Menu_Theme.wav";

    // ===================== SONG =====================

    // One chord per bar. Bars 1-8 = part A, bars 9-16 = part B. Loops back to bar 1.
    static readonly string[] Chords =
    {
        "Fmaj7", "Am7", "Bbmaj7", "C", "Fmaj7", "Am7", "Gm7", "C",      // part A
        "Dm7", "Bbmaj7", "Fmaj7", "C", "Dm7", "Bbmaj7", "Gm7", "C"      // part B
    };
    const int PartBStartBar = 8;                // bar 9 (counting from 0)

    // Flute melody: (MIDI note, length in 16th notes). 0 = rest. Each bar must add up to 12.
    // 70=Bb4 72=C5 74=D5 76=E5 77=F5 79=G5 81=A5 82=Bb5 84=C6
    static readonly (int midi, int steps)[] Melody =
    {
        // ---- Part A ----
        (72,6), (74,2), (76,4),     // Fmaj7
        (79,8), (76,4),             // Am7
        (77,6), (76,2), (74,4),     // Bbmaj7
        (72,12),                    // C
        (72,6), (74,2), (76,4),     // Fmaj7
        (81,8), (79,4),             // Am7
        (77,4), (74,4), (70,4),     // Gm7
        (76,8), (0,4),              // C
        // ---- Part B ----
        (77,4), (81,4), (84,4),     // Dm7
        (81,8), (77,4),             // Bbmaj7
        (79,4), (77,4), (76,4),     // Fmaj7
        (74,8), (72,4),             // C
        (77,4), (81,4), (84,4),     // Dm7
        (84,6), (82,2), (81,4),     // Bbmaj7
        (79,4), (77,4), (74,4),     // Gm7
        (76,8), (74,4)              // C -> steps down into the C at the top
    };

    // Chord name -> bass note + 3 upper notes. Add new chords here.
    static bool LookupChord(string name, out int root, out int[] tones)
    {
        switch (name)
        {
            case "F": root = 41; tones = new[] { 57, 60, 65 }; return true;  // F  | A  C  F
            case "Fmaj7": root = 41; tones = new[] { 57, 60, 64 }; return true;  // F  | A  C  E
            case "Am7": root = 45; tones = new[] { 55, 60, 64 }; return true;  // A  | G  C  E
            case "Bbmaj7": root = 46; tones = new[] { 57, 62, 65 }; return true;  // Bb | A  D  F
            case "C": root = 48; tones = new[] { 55, 60, 64 }; return true;  // C  | G  C  E
            case "Dm7": root = 50; tones = new[] { 57, 60, 65 }; return true;  // D  | A  C  F
            case "Gm7": root = 43; tones = new[] { 58, 62, 65 }; return true;  // G  | Bb D  F
            default: root = 0; tones = null; return false;
        }
    }

    // One character per 16th note (12 per bar). x = play
    const string BassPattern = "x...........";   // beat 1  ("oom")
    const string PluckPattern = "....x...x...";   // beats 2 and 3 ("pah-pah")
    const string ShakerPattern = "x.x.x.x.x.x.";   // soft shaker, part B only

    // Music box sparkles in part A, one note per 8th: 0-2 = chord notes, 3 = lowest chord note an octave up
    static readonly int[] SparkleOrder = { 0, 1, 2, 3, 2, 1 };

    // ===================== SOUND =====================

    const double FluteVol = 0.22, MusicBoxVol = 0.08, PluckVol = 0.06;
    const double BassVol = 0.26, PadVol = 0.035, ShakerVol = 0.12;
    const double EchoSteps = 3;                 // echo a dotted 8th later
    const double EchoFeedback = 0.38, EchoMix = 0.30;
    const double ReverbMix = 1.1;

    const int Flute = 0, MusicBox = 1, Pluck = 2, Bass = 3, Pad = 4, Shaker = 5;
    //                                   Flute MusicBox Pluck  Bass  Pad   Shaker
    static readonly double[] EchoSend = { 0.35, 0.50, 0.0, 0.0, 0.0, 0.0 };
    static readonly double[] ReverbSend = { 0.45, 0.60, 0.35, 0.10, 0.50, 0.20 };

    struct Note
    {
        public int inst; public double start, length, hz, vol, pan;
        public Note(int inst, double start, double length, double midi, double vol, double pan)
        {
            this.inst = inst; this.start = start; this.length = length;
            this.hz = 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0); this.vol = vol; this.pan = pan;
        }
    }

    [MenuItem("Pilot Cat/Generate Menu Theme")]
    public static void Generate()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        int bars = Chords.Length;
        int totalSteps = bars * StepsPerBar;
        double stepDur = 60.0 / Bpm / 4.0;
        double loopLen = totalSteps * stepDur;

        int[] barRoot = new int[bars];
        int[][] barTones = new int[bars][];
        for (int b = 0; b < bars; b++)
        {
            if (!LookupChord(Chords[b], out barRoot[b], out barTones[b]))
            {
                Debug.LogError("Menu Theme: unknown chord \"" + Chords[b] + "\" in bar " + (b + 1) + ". Add it to LookupChord.");
                return;
            }
        }

        int melodySteps = 0;
        foreach (var m in Melody) melodySteps += m.steps;
        if (melodySteps != totalSteps)
            Debug.LogWarning("Menu Theme: the melody is " + melodySteps + " steps but the song is " + totalSteps +
                             " (" + bars + " bars x 12). A bar doesn't add up to 12.");

        // ---- Write out every note. The song is played twice so echoes and reverb wrap around the loop point. ----
        var notes = new List<Note>();
        for (int loop = 0; loop < 2; loop++)
        {
            double offset = loop * loopLen;

            int cursor = 0;
            foreach (var m in Melody)
            {
                double start = offset + cursor * stepDur;
                double len = m.steps * stepDur;
                if (m.midi > 0)
                {
                    notes.Add(new Note(Flute, start, len, m.midi, FluteVol, 0.0));
                    if (cursor / StepsPerBar >= PartBStartBar)   // part B: music box doubles the flute an octave up
                        notes.Add(new Note(MusicBox, start, len, m.midi + 12, MusicBoxVol * 0.8, 0.3));
                }
                cursor += m.steps;
            }

            for (int b = 0; b < bars; b++)
            {
                double barStart = offset + b * StepsPerBar * stepDur;
                double barLen = StepsPerBar * stepDur;
                int[] tones = barTones[b];
                bool partB = b >= PartBStartBar;

                // Cloud pad: two slightly out-of-tune copies of each chord note, spread left and right
                foreach (int t in tones)
                {
                    notes.Add(new Note(Pad, barStart, barLen, t - 0.06, PadVol, -0.7));
                    notes.Add(new Note(Pad, barStart, barLen, t + 0.06, PadVol, 0.7));
                }

                for (int s = 0; s < StepsPerBar; s++)
                {
                    double time = barStart + s * stepDur;

                    if (Hit(BassPattern, s))
                        notes.Add(new Note(Bass, time, 4 * stepDur, barRoot[b], BassVol, 0.0));

                    if (Hit(PluckPattern, s))
                        for (int k = 0; k < tones.Length; k++)
                            notes.Add(new Note(Pluck, time, 2 * stepDur, tones[k], PluckVol, -0.3 + 0.3 * k));

                    if (!partB && s % 2 == 0)
                    {
                        int idx = SparkleOrder[(s / 2) % SparkleOrder.Length];
                        int midi = idx < tones.Length ? tones[idx] + 24 : tones[0] + 36;
                        notes.Add(new Note(MusicBox, time, 2 * stepDur, midi, MusicBoxVol, (s / 2) % 2 == 0 ? -0.4 : 0.4));
                    }

                    if (partB && Hit(ShakerPattern, s))
                        notes.Add(new Note(Shaker, time, stepDur, 69, ShakerVol * (s % 4 == 0 ? 1.0 : 0.6), -0.35));
                }
            }
        }

        // ---- Render ----
        int loopFrames = (int)Math.Round(loopLen * SampleRate);
        int total = loopFrames * 2;
        double[] mixL = new double[total], mixR = new double[total];
        double[] echoIn = new double[total], verbIn = new double[total];

        try
        {
            for (int ni = 0; ni < notes.Count; ni++)
            {
                if (ni % 40 == 0)
                    EditorUtility.DisplayProgressBar("Pilot Cat", "Composing the menu theme...", (float)ni / notes.Count);

                Note n = notes[ni];
                int s0 = (int)Math.Round(n.start * SampleRate);
                int count = (int)(TailLength(n) * SampleRate);
                double gainL = Math.Cos((n.pan + 1.0) * Math.PI / 4.0);
                double gainR = Math.Sin((n.pan + 1.0) * Math.PI / 4.0);
                for (int k = 0; k < count && s0 + k < total; k++)
                {
                    double x = Voice(n.inst, n.hz, (double)k / SampleRate, n.length, k) * n.vol;
                    mixL[s0 + k] += x * gainL;
                    mixR[s0 + k] += x * gainR;
                    echoIn[s0 + k] += x * EchoSend[n.inst];
                    verbIn[s0 + k] += x * ReverbSend[n.inst];
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        // ---- Ping-pong echo (bounces left/right, each repeat a little darker) ----
        int delay = (int)Math.Round(EchoSteps * stepDur * SampleRate);
        double[] lineL = new double[total], lineR = new double[total];
        double darkL = 0, darkR = 0;
        for (int i = 0; i < total; i++)
        {
            double outL = i >= delay ? lineL[i - delay] : 0.0;
            double outR = i >= delay ? lineR[i - delay] : 0.0;
            darkL += 0.3 * (outL - darkL);
            darkR += 0.3 * (outR - darkR);
            lineL[i] = echoIn[i] + EchoFeedback * darkR;
            lineR[i] = EchoFeedback * darkL;
            mixL[i] += outL * EchoMix;
            mixR[i] += outR * EchoMix;
            verbIn[i] += (outL + outR) * 0.25;
        }

        // ---- Reverb (small Freeverb-style room) ----
        int[] combSizes = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
        int[] allPassSizes = { 556, 441, 341, 225 };
        var combsL = new Comb[combSizes.Length];
        var combsR = new Comb[combSizes.Length];
        for (int c = 0; c < combSizes.Length; c++)
        {
            combsL[c] = new Comb(combSizes[c], 0.84, 0.3);
            combsR[c] = new Comb(combSizes[c] + 23, 0.84, 0.3);
        }
        var apL = new AllPass[allPassSizes.Length];
        var apR = new AllPass[allPassSizes.Length];
        for (int a = 0; a < allPassSizes.Length; a++)
        {
            apL[a] = new AllPass(allPassSizes[a]);
            apR[a] = new AllPass(allPassSizes[a] + 23);
        }
        for (int i = 0; i < total; i++)
        {
            double x = verbIn[i] * 0.015;
            double l = 0, r = 0;
            for (int c = 0; c < combsL.Length; c++) { l += combsL[c].Process(x); r += combsR[c].Process(x); }
            for (int a = 0; a < apL.Length; a++) { l = apL[a].Process(l); r = apR[a].Process(r); }
            mixL[i] += l * ReverbMix;
            mixR[i] += r * ReverbMix;
        }

        // ---- Keep the second play-through (its start already has the echo/reverb tail from the end) ----
        float[] left = new float[loopFrames], right = new float[loopFrames];
        double peak = 0.0001;
        for (int i = 0; i < loopFrames; i++)
            peak = Math.Max(peak, Math.Max(Math.Abs(mixL[loopFrames + i]), Math.Abs(mixR[loopFrames + i])));
        double gain = 0.85 / peak;
        for (int i = 0; i < loopFrames; i++)
        {
            left[i] = (float)(mixL[loopFrames + i] * gain);
            right[i] = (float)(mixR[loopFrames + i] * gain);
        }

        string path = folder + "/" + FileName;
        WriteStereoWav(path, left, right, SampleRate);
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
        Debug.Log("Generated " + path + " (" + loopLen.ToString("0.0") + "s loop)");
    }

    // ===================== INSTRUMENTS =====================

    static double Voice(int inst, double hz, double age, double len, int sampleIndex)
    {
        double ph = 2.0 * Math.PI * hz * age;
        switch (inst)
        {
            case Flute:
                {
                    // gentle vibrato that fades in, a breathy start, soft release
                    if (age > 0.2)
                        ph += Smooth((age - 0.2) / 0.3) * 0.0035 * hz / 5.2 * Math.Sin(2.0 * Math.PI * 5.2 * age);
                    double s = Math.Sin(ph), c = Math.Cos(ph);
                    double tone = s + 0.22 * (2.0 * s * c) + 0.06 * Sin3(s);
                    double breath = age < 0.2 ? Noise(sampleIndex) * 0.05 * Math.Exp(-age * 25.0) : 0.0;
                    double env = Clamp01(age / 0.05) * (0.8 + 0.2 * Math.Exp(-age * 3.0)) * Release(age, len - 0.03, 0.1);
                    return (tone * 0.85 + breath) * env;
                }
            case MusicBox:
                {
                    double s = Math.Sin(ph), d = Math.Exp(-age * 3.0);
                    double env = Clamp01(age / 0.002) * d;
                    return (s + 0.30 * Sin3(s) * d * d + 0.12 * Math.Sin(5.4 * ph) * d * d * d * d) * env;
                }
            case Pluck:
                {
                    double s = Math.Sin(ph), c = Math.Cos(ph), d = Math.Exp(-age * 3.0);
                    return (s * d + 0.50 * (2.0 * s * c) * d * d + 0.25 * Sin3(s) * d * d * d) * Clamp01(age / 0.004);
                }
            case Bass:
                {
                    double s = Math.Sin(ph), c = Math.Cos(ph), d = Math.Exp(-age * 2.2);
                    return (s + 0.35 * (2.0 * s * c) * d) * d * Clamp01(age / 0.006);
                }
            case Pad:
                {
                    double s = Math.Sin(ph), s2 = s * s;
                    double env = Smooth(age / 0.4) * Smooth((len - age) / 0.4);
                    return (s + 0.11 * Sin3(s) + 0.04 * s * (5.0 - 20.0 * s2 + 16.0 * s2 * s2)) * env;   // odd harmonics = soft and round
                }
            case Shaker:
                {
                    double env = Clamp01(age / 0.004) * Math.Exp(-age * 45.0);
                    return (Noise(sampleIndex) - Noise(sampleIndex + 1)) * 0.5 * env;   // bright, hissy noise
                }
        }
        return 0.0;
    }

    // sin(3x) from sin(x), cheaper than another Math.Sin
    static double Sin3(double s)
    {
        return s * (3.0 - 4.0 * s * s);
    }

    // How long each instrument keeps sounding after it starts
    static double TailLength(Note n)
    {
        switch (n.inst)
        {
            case Flute: return n.length + 0.1;
            case MusicBox: return 1.6;
            case Pluck: return 1.3;
            case Bass: return 1.6;
            case Pad: return n.length;
            case Shaker: return 0.15;
        }
        return n.length;
    }

    // ===================== HELPERS =====================

    static bool Hit(string pattern, int i)
    {
        return i < pattern.Length && (pattern[i] == 'x' || pattern[i] == 'X');
    }

    static double Clamp01(double v)
    {
        return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);
    }

    // 0 -> 1 with soft edges
    static double Smooth(double v)
    {
        v = Clamp01(v);
        return v * v * (3.0 - 2.0 * v);
    }

    static double Release(double age, double gateEnd, double releaseTime)
    {
        return age < gateEnd ? 1.0 : Clamp01(1.0 - (age - gateEnd) / releaseTime);
    }

    // Repeatable white noise (-1 to 1)
    static double Noise(int n)
    {
        unchecked
        {
            n = (n << 13) ^ n;
            return 1.0 - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824.0;
        }
    }

    class Comb
    {
        readonly double[] buf; int idx; double store; readonly double feedback, damp;
        public Comb(int size, double feedback, double damp) { buf = new double[size]; this.feedback = feedback; this.damp = damp; }
        public double Process(double x)
        {
            double y = buf[idx];
            store = y * (1.0 - damp) + store * damp;
            buf[idx] = x + store * feedback;
            if (++idx >= buf.Length) idx = 0;
            return y;
        }
    }

    class AllPass
    {
        readonly double[] buf; int idx;
        public AllPass(int size) { buf = new double[size]; }
        public double Process(double x)
        {
            double b = buf[idx];
            buf[idx] = x + b * 0.5;
            if (++idx >= buf.Length) idx = 0;
            return b - x;
        }
    }

    static void WriteStereoWav(string filePath, float[] left, float[] right, int sampleRate)
    {
        using (var stream = new FileStream(filePath, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            short channels = 2, bits = 16;
            short blockAlign = (short)(channels * bits / 8);
            int dataSize = left.Length * blockAlign;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);                 // PCM
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * blockAlign);  // byte rate
            writer.Write(blockAlign);
            writer.Write(bits);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            for (int i = 0; i < left.Length; i++)
            {
                writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(left[i] * 32767f), -32768, 32767));
                writer.Write((short)Mathf.Clamp(Mathf.RoundToInt(right[i] * 32767f), -32768, 32767));
            }
        }
    }
}