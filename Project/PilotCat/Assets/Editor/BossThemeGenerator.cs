using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BossThemeGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 140.0;

    // 8 bars of 4/4 in 16th-note steps (128 steps total)
    // Chord progression: Dm | Bb | C | Dm | Dm | Bb | Gm | A7
    static readonly int[] ChordRoots = { 38, 34, 36, 38, 38, 34, 31, 33 }; // D2, Bb1, C2, D2, D2, Bb1, G1, A1
    static readonly int[][] ChordTones =
    {
        new[] { 62, 65, 69 }, // Dm: D4, F4, A4
        new[] { 58, 62, 65 }, // Bb: Bb3, D4, F4
        new[] { 60, 64, 67 }, // C:  C4, E4, G4
        new[] { 62, 65, 69 }, // Dm: D4, F4, A4
        new[] { 62, 65, 69 }, // Dm: D4, F4, A4
        new[] { 58, 62, 65 }, // Bb: Bb3, D4, F4
        new[] { 55, 58, 62 }, // Gm: G3, Bb3, D4
        new[] { 57, 61, 64 }  // A7: A3, C#4, E4
    };

    // (MIDI note, duration in 16th-note steps) — sums to 128 steps
    static readonly (int midi, int steps)[] Melody =
    {
        // Bar 1 (Dm)
        (74, 3), (69, 1), (65, 2), (69, 2), (74, 2), (76, 2), (77, 4),
        // Bar 2 (Bb)
        (74, 3), (70, 1), (65, 2), (70, 2), (74, 2), (72, 2), (70, 4),
        // Bar 3 (C)
        (72, 3), (67, 1), (64, 2), (67, 2), (72, 2), (74, 2), (76, 4),
        // Bar 4 (Dm)
        (74, 6), (69, 2), (65, 4), (64, 4),
        // Bar 5 (Dm - escalating)
        (74, 3), (77, 1), (76, 2), (74, 2), (69, 2), (74, 2), (77, 4),
        // Bar 6 (Bb - climax)
        (79, 3), (77, 1), (74, 2), (70, 2), (74, 2), (77, 2), (74, 4),
        // Bar 7 (Gm)
        (76, 3), (74, 1), (70, 2), (67, 2), (70, 2), (74, 2), (76, 4),
        // Bar 8 (A7 turnaround)
        (77, 3), (76, 1), (73, 2), (69, 2), (76, 4), (69, 4)
    };

    [MenuItem("Pilot Cat/Generate Cooler Boss Theme")]
    public static void GenerateBossTheme()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        double stepDuration = 60.0 / Bpm / 4.0;
        int totalSteps = 128;
        int totalSamples = (int)Math.Round(totalSteps * stepDuration * SampleRate);

        // Pre-expand melody per 16th-note step
        int[] stepNote = new int[totalSteps];
        double[] stepNoteElapsed = new double[totalSteps];
        double[] stepNoteLength = new double[totalSteps];

        int cursor = 0;
        foreach (var (midi, steps) in Melody)
        {
            double len = steps * stepDuration;
            for (int s = 0; s < steps && cursor < totalSteps; s++, cursor++)
            {
                stepNote[cursor] = midi;
                stepNoteElapsed[cursor] = s * stepDuration;
                stepNoteLength[cursor] = len;
            }
        }

        float[] samples = new float[totalSamples];
        System.Random rng = new System.Random(42);

        double leadPhase = 0.0;
        double bassPhase = 0.0;
        double arpPhase = 0.0;
        double kickPhase = 0.0;
        double hpNoiseState = 0.0;

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / SampleRate;
            int step = Math.Min(totalSteps - 1, (int)(t / stepDuration));
            double stepTime = t - step * stepDuration;
            int bar = step / 16;
            int stepInBar = step % 16;

            // 1. LEAD MELODY (25% pulse wave with subtle vibrato & punchy envelope)
            int midi = stepNote[step];
            double noteTime = stepNoteElapsed[step] + stepTime;
            double noteLen = stepNoteLength[step];
            double vibrato = noteTime > 0.14 ? Math.Sin(2.0 * Math.PI * 6.0 * noteTime) * 0.18 : 0.0;
            double leadFreq = MidiToFreq(midi + vibrato);
            leadPhase = (leadPhase + leadFreq / SampleRate) % 1.0;

            double leadRaw = leadPhase < 0.25 ? 1.0 : -1.0;
            double attack = Math.Min(1.0, noteTime / 0.012);
            double release = noteTime > noteLen - 0.025 ? Math.Max(0.0, (noteLen - noteTime) / 0.025) : 1.0;
            double decay = 0.65 + 0.35 * Math.Exp(-noteTime * 5.5);
            double lead = leadRaw * attack * release * decay * 0.24;

            // 2. DRIVING OCTAVE BASS (warm triangle + sine blend on 8th notes)
            int eighthStep = stepInBar / 2;
            double eighthTime = t - (bar * 16 + eighthStep * 2) * stepDuration;
            int bassMidi = ChordRoots[bar] + (eighthStep % 2 == 1 ? 12 : 0);
            double bassFreq = MidiToFreq(bassMidi);
            bassPhase = (bassPhase + bassFreq / SampleRate) % 1.0;

            double tri = 4.0 * Math.Abs(bassPhase - 0.5) - 1.0;
            double sub = Math.Sin(2.0 * Math.PI * bassPhase);
            double bassEnv = Math.Exp(-eighthTime * 6.5) * 0.75 + 0.25;
            double bass = (tri * 0.65 + sub * 0.35) * bassEnv * 0.34;

            // 3. HIGH-SPEED CHORD ARPEGGIO (12.5% pulse shimmer)
            int[] chord = ChordTones[bar];
            int arpMidi = chord[stepInBar % chord.Length] + 12;
            double arpFreq = MidiToFreq(arpMidi);
            arpPhase = (arpPhase + arpFreq / SampleRate) % 1.0;
            double arpRaw = arpPhase < 0.125 ? 1.0 : -1.0;
            double arpEnv = Math.Exp(-stepTime * 18.0);
            double arp = arpRaw * arpEnv * 0.11;

            // 4. 8-BIT PERCUSSION (Kick on 1 & 3, Snare on 2 & 4, 16th-note Hi-Hats)
            double drum = 0.0;
            double white = rng.NextDouble() * 2.0 - 1.0;
            hpNoiseState = 0.85 * hpNoiseState + 0.15 * white;
            double hiNoise = white - hpNoiseState;

            // Kick (steps 0, 8, and syncopated 14)
            if (stepInBar == 0 || stepInBar == 8 || stepInBar == 14)
            {
                if (stepTime < 0.0001) kickPhase = 0.0;
                double kFreq = 135.0 * Math.Exp(-stepTime * 28.0) + 42.0;
                kickPhase += kFreq / SampleRate;
                drum += Math.Sin(2.0 * Math.PI * kickPhase) * Math.Exp(-stepTime * 18.0) * 0.38;
            }

            // Snare (steps 4 & 12)
            if (stepInBar == 4 || stepInBar == 12)
            {
                double snareTone = Math.Sin(2.0 * Math.PI * 190.0 * stepTime) * Math.Exp(-stepTime * 24.0);
                double snareNoise = hiNoise * Math.Exp(-stepTime * 16.0);
                drum += (snareTone * 0.35 + snareNoise * 0.65) * 0.26;
            }

            // Hi-hat (every 16th note, accented on off-beats)
            double hatVol = (stepInBar % 2 == 1) ? 0.09 : 0.045;
            drum += hiNoise * Math.Exp(-stepTime * 45.0) * hatVol;

            // Mix + gentle soft-clipping for warmth
            double mixed = lead + bass + arp + drum;
            samples[i] = (float)Math.Tanh(mixed * 1.15);
        }

        // Micro-fade at loop edges to prevent any click on repeat
        int fadeSamples = 64;
        for (int i = 0; i < fadeSamples; i++)
        {
            float w = (float)i / fadeSamples;
            samples[i] *= w;
            samples[totalSamples - 1 - i] *= w;
        }

        string path = Path.Combine(folder, "Boss_Theme.wav");
        WriteWav(path, samples, SampleRate);
        AssetDatabase.Refresh();
        Debug.Log("Generated updated Boss_Theme.wav at " + path);
    }

    static double MidiToFreq(double midi)
    {
        return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
    }

    static void WriteWav(string filePath, float[] samples, int sampleRate)
    {
        using (var stream = new FileStream(filePath, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            int byteRate = sampleRate * 2;
            int dataSize = samples.Length * 2;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write((short)1); // Mono
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((short)2); // Block align
            writer.Write((short)16); // Bits per sample
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            foreach (float s in samples)
            {
                short pcm = (short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32768, 32767);
                writer.Write(pcm);
            }
        }
    }
}