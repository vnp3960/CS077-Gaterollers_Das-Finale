using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu: Pilot Cat > Generate Level Theme  ->  writes Assets/Audio/Level_Theme.wav
// Original Game Boy-style shoot-'em-up loop, built like the real Game Boy sound chip:
//   Pulse 1 = lead melody, Pulse 2 = arpeggios (part A) / lead echo (part B),
//   Wave channel = bass, Noise channel = snare + hi-hats.
// To change the song: edit the lists below, save, and click the menu item again.
public static class LevelThemeGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 150.0;
    const int StepsPerBar = 16;                 // 16th notes per bar
    const string FileName = "Level_Theme.wav";

    // ===================== SONG =====================

    // One chord per bar. Bars 1-8 = part A, bars 9-16 = part B. The song loops back to bar 1.
    static readonly string[] Chords =
    {
        "Am", "F", "G", "Em", "Am", "F", "G", "E",     // part A
        "F",  "G", "Em", "Am", "Dm", "G", "E", "E"     // part B
    };
    const int PartBStartBar = 8;                // bar 9 (counting from 0)

    // Lead melody: (MIDI note, length in 16th notes). 0 = rest. Each bar must add up to 16.
    // 67=G4 68=G#4 69=A4 71=B4 72=C5 74=D5 76=E5 77=F5 79=G5 80=G#5 81=A5 83=B5 84=C6
    static readonly (int midi, int steps)[] Lead =
    {
        // ---- Part A ----
        (69,2), (76,2), (81,3), (79,1), (76,2), (72,2), (74,2), (76,2),   // Am
        (77,3), (76,1), (72,2), (69,2), (72,4), (74,2), (72,2),           // F
        (74,3), (71,1), (67,2), (71,2), (74,2), (79,2), (77,2), (74,2),   // G
        (76,6), (71,2), (0,2),  (67,2), (71,2), (76,2),                   // Em
        (81,3), (79,1), (76,2), (72,2), (76,2), (81,2), (83,2), (84,2),   // Am
        (81,4), (79,2), (77,2), (76,2), (77,2), (81,4),                   // F
        (79,3), (77,1), (74,2), (71,2), (74,2), (79,2), (81,2), (83,2),   // G
        (80,4), (76,2), (71,2), (68,2), (71,2), (76,2), (80,2),           // E
        // ---- Part B ----
        (81,6), (79,2), (77,4), (72,4),                                   // F
        (74,6), (76,2), (77,4), (79,4),                                   // G
        (76,6), (74,2), (71,4), (67,4),                                   // Em
        (69,2), (72,2), (76,2), (81,2), (79,2), (76,2), (72,2), (76,2),   // Am
        (77,6), (76,2), (74,4), (69,4),                                   // Dm
        (71,2), (74,2), (79,2), (83,2), (81,2), (79,2), (77,2), (74,2),   // G
        (76,4), (80,4), (83,4), (80,2), (76,2),                           // E
        (71,2), (76,2), (80,2), (83,6), (0,4)                             // E -> loops back to the A at the top
    };

    // Chord name -> bass root note + arpeggio notes. Add new chords here.
    static bool LookupChord(string name, out int root, out int[] tones)
    {
        switch (name)
        {
            case "Am": root = 45; tones = new[] { 57, 60, 64 }; return true;  // A  C  E
            case "C": root = 36; tones = new[] { 55, 60, 64 }; return true;  // G  C  E
            case "Dm": root = 38; tones = new[] { 57, 62, 65 }; return true;  // A  D  F
            case "E": root = 40; tones = new[] { 56, 59, 64 }; return true;  // G# B  E
            case "Em": root = 40; tones = new[] { 55, 59, 64 }; return true;  // G  B  E
            case "F": root = 41; tones = new[] { 57, 60, 65 }; return true;  // A  C  F
            case "G": root = 43; tones = new[] { 55, 59, 62 }; return true;  // G  B  D
            default: root = 0; tones = null; return false;
        }
    }

    // Bass: one number per 8th note, added to the chord's root. 12 = octave up, 7 = fifth up.
    static readonly int[] BassPattern = { 0, 12, 0, 12, 0, 12, 7, 12 };

    // Drums: one character per 16th note. x = hit, . = nothing
    const string KickPattern = "x.......x.x.....";
    const string SnarePattern = "....x.......x...";
    const string HatPattern = "x.x.x.x.x.x.x.x.";
    const string FillPattern = "....x.......xxxx";   // snare roll on the last bar of each part

    // ===================== SOUND =====================

    const double LeadVol = 0.20, Pulse2Vol = 0.08, BassVol = 0.24;
    const double KickVol = 0.30, SnareVol = 0.16, HatVol = 0.06;
    const double LeadDutyA = 0.25;      // pulse width: 0.125 thin, 0.25 bright, 0.5 round
    const double LeadDutyB = 0.50;
    const double ArpDuty = 0.125;
    const int EchoDelaySteps = 3;       // part B: pulse 2 repeats the lead this many 16ths later

    // Wave channel shape: 32 steps, 4-bit (0-15), like the Game Boy's wave RAM
    static readonly int[] WaveTable =
    {
        0, 3, 6, 9, 12, 14, 15, 15, 15, 14, 13, 12, 11, 10, 9, 8,
        7, 6, 5, 4, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };

    [MenuItem("Pilot Cat/Generate Level Theme")]
    public static void Generate()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        int bars = Chords.Length;
        int totalSteps = bars * StepsPerBar;
        double stepDur = 60.0 / Bpm / 4.0;
        int frames = (int)Math.Round(totalSteps * stepDur * SampleRate);

        // Look up every bar's chord once
        int[] barRoot = new int[bars];
        int[][] barTones = new int[bars][];
        for (int b = 0; b < bars; b++)
        {
            if (!LookupChord(Chords[b], out barRoot[b], out barTones[b]))
            {
                Debug.LogError("Level Theme: unknown chord \"" + Chords[b] + "\" in bar " + (b + 1) + ". Add it to LookupChord.");
                return;
            }
        }

        int[] leadNote; double[] leadAge; double[] leadLen;
        int leadSteps = Expand(Lead, totalSteps, stepDur, out leadNote, out leadAge, out leadLen);
        if (leadSteps != totalSteps)
            Debug.LogWarning("Level Theme: the lead melody is " + leadSteps + " steps but the song is " + totalSteps +
                             " (" + bars + " bars x 16). A bar doesn't add up to 16.");

        double waveMean = 0;
        foreach (int v in WaveTable) waveMean += v;
        waveMean /= WaveTable.Length;

        float[] left = new float[frames];
        float[] right = new float[frames];

        double leadPhase = 0, p2Phase = 0, bassPhase = 0, kickPhase = 0, noisePhase = 0;
        int lfsr = 0x7FFF;                       // 15-bit noise register, like the Game Boy's
        double kickAge = 99, noiseAge = 99;
        bool noiseIsSnare = false;
        int lastStep = -1;

        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / SampleRate;
            int step = Math.Min(totalSteps - 1, (int)(t / stepDur));
            double stepTime = t - step * stepDur;
            int bar = step / StepsPerBar;
            int stepInBar = step % StepsPerBar;
            bool partB = bar >= PartBStartBar;
            bool fillBar = bar == PartBStartBar - 1 || bar == bars - 1;

            // New 16th note: trigger drums
            if (step != lastStep)
            {
                lastStep = step;
                if (Hit(KickPattern, stepInBar)) { kickAge = 0; kickPhase = 0; }
                if (Hit(fillBar ? FillPattern : SnarePattern, stepInBar)) { noiseAge = 0; noiseIsSnare = true; }
                else if (Hit(HatPattern, stepInBar)) { noiseAge = 0; noiseIsSnare = false; }
            }

            // ---- PULSE 1: lead ----
            double lead = 0;
            if (leadNote[step] > 0)
            {
                double age = leadAge[step] + stepTime;
                double vibrato = age > 0.18 ? Math.Sin(2.0 * Math.PI * 5.5 * age) * 0.15 : 0.0;
                leadPhase = Wrap(leadPhase + GbPulseFreq(MidiToHz(leadNote[step] + vibrato)) / SampleRate);
                double duty = partB ? LeadDutyB : LeadDutyA;
                lead = Square(leadPhase, duty) * Envelope(age, leadLen[step], 4.0, 0.6) * LeadVol;
            }

            // ---- PULSE 2: arpeggio (part A) or echo of the lead (part B) ----
            double pulse2 = 0;
            if (!partB)
            {
                int[] tones = barTones[bar];
                int note = tones[stepInBar % tones.Length];
                p2Phase = Wrap(p2Phase + GbPulseFreq(MidiToHz(note)) / SampleRate);
                pulse2 = Square(p2Phase, ArpDuty) * Envelope(stepTime, stepDur, 18.0, 0.25) * Pulse2Vol;
            }
            else
            {
                int echoStep = (step - EchoDelaySteps + totalSteps) % totalSteps;
                if (leadNote[echoStep] > 0)
                {
                    double age = leadAge[echoStep] + stepTime;
                    p2Phase = Wrap(p2Phase + GbPulseFreq(MidiToHz(leadNote[echoStep])) / SampleRate);
                    pulse2 = Square(p2Phase, LeadDutyB) * Envelope(age, leadLen[echoStep], 4.0, 0.6) * Pulse2Vol;
                }
            }

            // ---- WAVE: bass, short punchy 8th notes ----
            int eighth = stepInBar / 2;
            double eighthAge = stepTime + (stepInBar % 2) * stepDur;
            int bassNote = barRoot[bar] + BassPattern[eighth % BassPattern.Length];
            bassPhase = Wrap(bassPhase + GbWaveFreq(MidiToHz(bassNote)) / SampleRate);
            double bass = 0;
            if (eighthAge < stepDur * 2.0 * 0.8)
            {
                int idx = (int)(bassPhase * WaveTable.Length) % WaveTable.Length;
                bass = (WaveTable[idx] - waveMean) / 7.5 * BassVol;
            }

            // ---- KICK: fast pitch-drop square ----
            double kick = 0;
            if (kickAge < 0.12)
            {
                double f = 55.0 + 160.0 * Math.Exp(-kickAge * 35.0);
                kickPhase = Wrap(kickPhase + f / SampleRate);
                kick = Square(kickPhase, 0.5) * Steps16(Math.Exp(-kickAge * 22.0)) * KickVol;
            }

            // ---- NOISE: snare (low, crunchy) / hi-hat (high, short) ----
            double noise = 0;
            if (noiseAge < (noiseIsSnare ? 0.25 : 0.05))
            {
                noisePhase += (noiseIsSnare ? 10000.0 : 65536.0) / SampleRate;
                while (noisePhase >= 1.0)
                {
                    noisePhase -= 1.0;
                    int bit = (lfsr ^ (lfsr >> 1)) & 1;
                    lfsr = (lfsr >> 1) | (bit << 14);
                }
                double n = (lfsr & 1) == 0 ? 1.0 : -1.0;
                double env = Steps16(Math.Exp(-noiseAge * (noiseIsSnare ? 16.0 : 70.0)));
                noise = n * env * (noiseIsSnare ? SnareVol : HatVol);
            }

            // ---- MIX (Game Boy style panning: pulse 2 leans right, hats lean left) ----
            left[i] = (float)(lead + pulse2 * 0.6 + bass + kick + noise);
            right[i] = (float)(lead + pulse2 * 1.0 + bass + kick + noise * (noiseIsSnare ? 1.0 : 0.6));

            kickAge += 1.0 / SampleRate;
            noiseAge += 1.0 / SampleRate;
        }

        left = DcBlock(left);
        right = DcBlock(right);
        Normalize(left, right, 0.89f);

        // Tiny fade at the loop point so it doesn't click
        int fade = 64;
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            left[i] *= w; right[i] *= w;
            left[frames - 1 - i] *= w; right[frames - 1 - i] *= w;
        }

        string path = folder + "/" + FileName;
        WriteStereoWav(path, left, right, SampleRate);
        AssetDatabase.Refresh();
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
        Debug.Log("Generated " + path + " (" + (frames / (float)SampleRate).ToString("0.0") + "s loop)");
    }

    // ===================== HELPERS =====================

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

    static int Expand((int midi, int steps)[] notes, int totalSteps, double stepDur,
                      out int[] note, out double[] age, out double[] length)
    {
        note = new int[totalSteps];
        age = new double[totalSteps];
        length = new double[totalSteps];
        int cursor = 0, total = 0;
        foreach (var n in notes)
        {
            total += n.steps;
            for (int s = 0; s < n.steps && cursor < totalSteps; s++, cursor++)
            {
                note[cursor] = n.midi;
                age[cursor] = s * stepDur;
                length[cursor] = n.steps * stepDur;
            }
        }
        return total;
    }

    // Removes DC offset like the Game Boy's output capacitor. Runs twice so the loop point matches.
    static float[] DcBlock(float[] input)
    {
        float[] output = new float[input.Length];
        double prevIn = 0, prevOut = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < input.Length; i++)
            {
                double y = input[i] - prevIn + 0.995 * prevOut;
                prevIn = input[i];
                prevOut = y;
                if (pass == 1) output[i] = (float)y;
            }
        }
        return output;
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