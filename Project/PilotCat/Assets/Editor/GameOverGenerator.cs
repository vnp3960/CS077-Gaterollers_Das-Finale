using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu: Pilot Cat > Generate Game Over Jingle  ->  writes Assets/Audio/Game_Over.wav
// Original short, sad Game Boy-style game over tune. Plays once (no loop).
//   Pulse 1 = melody, Pulse 2 = ticking harmony, Wave = bass, plus soft low thuds.
// It slows down near the end and fades out on the last chord.
// To change it: edit the lists below, save, and click the menu item again.
public static class GameOverGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 120.0;
    const string FileName = "Game_Over.wav";

    // ===================== SONG =====================
    // (MIDI note, length in 16th notes). 0 = rest. All three lines must add up to the same length.

    // 65=F4 68=G#4 69=A4 71=B4 72=C5 74=D5 76=E5 77=F5
    static readonly (int midi, int steps)[] Melody =
    {
        (76,2), (72,2), (69,4),           // Am
        (77,2), (72,2), (69,4),           // F
        (74,2), (69,2), (65,4),           // Dm
        (68,2), (71,2), (74,2), (71,2),   // E
        (69,12)                           // Am - held, fades out
    };

    // 56=G#3 57=A3 60=C4
    static readonly (int midi, int steps)[] Harmony =
    {
        (60,8), (60,8), (57,8), (56,8), (60,12)
    };

    // 33=A1 38=D2 40=E2 41=F2 45=A2
    static readonly (int midi, int steps)[] Bass =
    {
        (45,8), (41,8), (38,8), (40,8), (33,12)
    };

    const int HarmonyRepeatSteps = 2;   // harmony re-plucks every 8th note (not on the last chord)
    // Soft low hits, one character per 16th note. x = hit
    const string ThudPattern = "x.......x.......x.......x.......x...........";

    const int SlowDownFromStep = 24;    // starts slowing down here (the E chord)
    const double SlowDownAmount = 0.7;  // the last step is 70% longer than normal
    const double TailSeconds = 0.6;     // extra time at the end for the fade

    // ===================== SOUND =====================
    const double MelodyVol = 0.22, HarmonyVol = 0.09, BassVol = 0.24, ThudVol = 0.20;
    const double MelodyDuty = 0.5;      // pulse width: 0.125 thin, 0.25 bright, 0.5 round
    const double HarmonyDuty = 0.25;

    // Wave channel shape: 32 steps, 4-bit (0-15), like the Game Boy's wave RAM
    static readonly int[] WaveTable =
    {
        0, 3, 6, 9, 12, 14, 15, 15, 15, 14, 13, 12, 11, 10, 9, 8,
        7, 6, 5, 4, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

    [MenuItem("Pilot Cat/Generate Game Over Jingle")]
    public static void Generate()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        int totalSteps = CountSteps(Melody);
        if (CountSteps(Harmony) != totalSteps || CountSteps(Bass) != totalSteps)
            Debug.LogWarning("Game Over: Melody is " + totalSteps + " steps, Harmony is " + CountSteps(Harmony) +
                             ", Bass is " + CountSteps(Bass) + ". They should all match.");

        // When each 16th note starts (they get longer near the end = slowing down)
        double baseStep = 60.0 / Bpm / 4.0;
        double[] stepStart = new double[totalSteps + 1];
        for (int s = 0; s < totalSteps; s++)
        {
            double stretch = 1.0;
            if (s >= SlowDownFromStep)
                stretch += SlowDownAmount * (s - SlowDownFromStep + 1) / (double)(totalSteps - SlowDownFromStep);
            stepStart[s + 1] = stepStart[s] + baseStep * stretch;
        }
        double duration = stepStart[totalSteps] + TailSeconds;
        int frames = (int)Math.Round(duration * SampleRate);

        Line melody = new Line(Melody, stepStart, duration);
        Line harmony = new Line(Harmony, stepStart, duration);
        Line bass = new Line(Bass, stepStart, duration);

        int finalStep = totalSteps - Melody[Melody.Length - 1].steps;   // where the last chord starts
        double finalStart = stepStart[finalStep];
        double fadeStart = finalStart + (duration - finalStart) * 0.3;

        double waveMean = 0;
        foreach (int v in WaveTable) waveMean += v;
        waveMean /= WaveTable.Length;

        float[] left = new float[frames];
        float[] right = new float[frames];

        double mPhase = 0, hPhase = 0, bPhase = 0, thudPhase = 0, noisePhase = 0;
        int lfsr = 0x7FFF;
        double thudAge = 99;
        int step = 0, lastStep = -1;

        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / SampleRate;
            while (step < totalSteps - 1 && t >= stepStart[step + 1]) step++;

            if (step != lastStep)
            {
                lastStep = step;
                if (Hit(ThudPattern, step)) { thudAge = 0; thudPhase = 0; }
            }

            double age, len;

            // ---- PULSE 1: melody (extra vibrato on long notes = sadder) ----
            double mel = 0;
            int m = melody.NoteAt(t, out age, out len);
            if (m > 0)
            {
                double vibrato = age > 0.25 ? Math.Sin(2.0 * Math.PI * 5.0 * age) * 0.2 : 0.0;
                mPhase = Wrap(mPhase + GbPulseFreq(MidiToHz(m + vibrato)) / SampleRate);
                mel = Square(mPhase, MelodyDuty) * Envelope(age, len, 3.0, 0.65) * MelodyVol;
            }

            // ---- PULSE 2: harmony, re-plucked every 8th until the last chord ----
            double har = 0;
            int h = harmony.NoteAt(t, out age, out len);
            if (h > 0)
            {
                if (step < finalStep)
                {
                    int pluckStep = step - step % HarmonyRepeatSteps;
                    int pluckEnd = Math.Min(pluckStep + HarmonyRepeatSteps, totalSteps);
                    age = t - stepStart[pluckStep];
                    len = stepStart[pluckEnd] - stepStart[pluckStep];
                }
                hPhase = Wrap(hPhase + GbPulseFreq(MidiToHz(h)) / SampleRate);
                har = Square(hPhase, HarmonyDuty) * Envelope(age, len, 6.0, 0.35) * HarmonyVol;
            }

            // ---- WAVE: bass ----
            double bas = 0;
            int bn = bass.NoteAt(t, out age, out len);
            if (bn > 0)
            {
                bPhase = Wrap(bPhase + GbWaveFreq(MidiToHz(bn)) / SampleRate);
                int idx = (int)(bPhase * WaveTable.Length) % WaveTable.Length;
                bas = (WaveTable[idx] - waveMean) / 7.5 * Envelope(age, len, 1.5, 0.7) * BassVol;
            }

            // ---- THUD: low pitch-drop square with a little noise ----
            double thud = 0;
            if (thudAge < 0.35)
            {
                double f = 45.0 + 90.0 * Math.Exp(-thudAge * 25.0);
                thudPhase = Wrap(thudPhase + f / SampleRate);
                noisePhase += 4000.0 / SampleRate;
                while (noisePhase >= 1.0)
                {
                    noisePhase -= 1.0;
                    int bit = (lfsr ^ (lfsr >> 1)) & 1;
                    lfsr = (lfsr >> 1) | (bit << 14);
                }
                double noise = (lfsr & 1) == 0 ? 1.0 : -1.0;
                double env = Steps16(Math.Exp(-thudAge * 12.0));
                thud = (Square(thudPhase, 0.5) * 0.8 + noise * 0.25 * Math.Exp(-thudAge * 30.0)) * env * ThudVol;
            }

            // ---- Fade out over the last chord ----
            double fade = t > fadeStart ? 1.0 - Smooth((t - fadeStart) / (duration - fadeStart)) : 1.0;

            left[i] = (float)((mel + har * 0.6 + bas + thud) * fade);
            right[i] = (float)((mel + har * 1.0 + bas + thud) * fade);

            thudAge += 1.0 / SampleRate;
        }

        DcBlock(left);
        DcBlock(right);
        Normalize(left, right, 0.89f);
        for (int i = 0; i < 64; i++) { left[i] *= i / 64f; right[i] *= i / 64f; }   // no click at the start

        string path = folder + "/" + FileName;
        WriteStereoWav(path, left, right, SampleRate);
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
        Debug.Log("Generated " + path + " (" + duration.ToString("0.0") + "s)");
    }

    // ===================== HELPERS =====================

    // One line of notes, turned into start/end times so we can ask "what's playing at time t?"
    class Line
    {
        readonly int[] midi;
        readonly double[] start, end;
        int idx;

        public Line((int midi, int steps)[] notes, double[] stepStart, double songLength)
        {
            int n = notes.Length;
            midi = new int[n];
            start = new double[n];
            end = new double[n];
            int last = stepStart.Length - 1;
            int cursor = 0;
            for (int i = 0; i < n; i++)
            {
                midi[i] = notes[i].midi;
                start[i] = stepStart[Math.Min(cursor, last)];
                end[i] = i == n - 1 ? songLength : stepStart[Math.Min(cursor + notes[i].steps, last)];  // last note rings to the end
                cursor += notes[i].steps;
            }
        }

        public int NoteAt(double t, out double age, out double length)
        {
            while (idx < midi.Length - 1 && t >= start[idx + 1]) idx++;
            age = t - start[idx];
            length = end[idx] - start[idx];
            return midi[idx];
        }
    }

    static int CountSteps((int midi, int steps)[] notes)
    {
        int total = 0;
        foreach (var n in notes) total += n.steps;
        return total;
    }

    static bool Hit(string pattern, int i)
    {
        return i < pattern.Length && (pattern[i] == 'x' || pattern[i] == 'X');
    }

    static double Square(double phase, double duty)
    {
        return phase < duty ? 1.0 : -1.0;
    }

    static double Wrap(double phase)
    {
        return phase - Math.Floor(phase);
    }

    static double Smooth(double v)
    {
        v = v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);
        return v * v * (3.0 - 2.0 * v);
    }

    // Game Boy volume has only 16 levels
    static double Steps16(double v)
    {
        return Math.Round(Math.Max(0.0, Math.Min(1.0, v)) * 15.0) / 15.0;
    }

    // Instant attack, decay to a sustain level, short cut at the end so repeated notes re-attack
    static double Envelope(double age, double length, double decayRate, double sustain)
    {
        double env = sustain + (1.0 - sustain) * Math.Exp(-age * decayRate);
        double gateEnd = length * 0.92;
        if (age > gateEnd)
            env *= Math.Max(0.0, 1.0 - (age - gateEnd) / (length * 0.08));
        return Steps16(env);
    }

    static double MidiToHz(double midi)
    {
        return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
    }

    // Snap pitches to what the Game Boy's 11-bit frequency registers can actually play
    static double GbPulseFreq(double hz)
    {
        double x = Math.Max(0.0, Math.Min(2047.0, Math.Round(2048.0 - 131072.0 / hz)));
        return 131072.0 / (2048.0 - x);
    }

    static double GbWaveFreq(double hz)
    {
        double x = Math.Max(0.0, Math.Min(2047.0, Math.Round(2048.0 - 65536.0 / hz)));
        return 65536.0 / (2048.0 - x);
    }

    // Removes DC offset like the Game Boy's output capacitor
    static void DcBlock(float[] samples)
    {
        double prevIn = 0, prevOut = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double y = samples[i] - prevIn + 0.995 * prevOut;
            prevIn = samples[i];
            prevOut = y;
            samples[i] = (float)y;
        }
    }

    static void Normalize(float[] left, float[] right, float target)
    {
        float peak = 0.0001f;
        for (int i = 0; i < left.Length; i++)
            peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        float gain = target / peak;
        for (int i = 0; i < left.Length; i++)
        {
            left[i] *= gain;
            right[i] *= gain;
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