using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class VictorySoundGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 132.0;

    // 32 sixteenth-note steps (~3.64 seconds total) in D Major
    // (MIDI note, duration in 16th-note steps) — sums to 32 steps
    static readonly (int midi, int steps)[] LeadMelody =
    {
        // Bar 1: Heroic rising fanfare
        (62, 2), // D4
        (66, 2), // F#4
        (69, 2), // A4
        (74, 4), // D5
        (71, 2), // B4
        (73, 2), // C#5
        (74, 2), // D5
        // Bar 2: Triumphant sustained resolution
        (78, 16) // F#5 (harmonized with D5 below)
    };

    // Harmony voice paired with LeadMelody (0 = rest)
    static readonly (int midi, int steps)[] HarmonyMelody =
    {
        (57, 2), // A3
        (62, 2), // D4
        (66, 2), // F#4
        (69, 4), // A4
        (67, 2), // G4
        (69, 2), // A4
        (69, 2), // A4
        (74, 16) // D5
    };

    // Bass notes per 2-step (8th-note) slot — 16 slots = 32 steps
    static readonly int[] EighthBass =
    {
        38, 38, 38, // D2 (steps 0-5)
        33, 33,     // A1 (steps 6-9)
        31, 31,     // G1 (steps 10-13)
        33,         // A1 (steps 14-15)
        38, 50, 38, 38, 38, 38, 38, 38 // D2 + D3 octave swell on finale (steps 16-31)
    };

    // Sparkling bell cascade notes during the final 16 steps
    static readonly int[] FinaleBellNotes = { 86, 81, 78, 74, 81, 86, 90, 86 }; // D6, A5, F#5, D5...

    [MenuItem("Pilot Cat/Generate Victory Fanfare")]
    public static void GenerateVictoryFanfare()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        double stepDuration = 60.0 / Bpm / 4.0;
        int totalSteps = 32;
        int totalFrames = (int)Math.Round(totalSteps * stepDuration * SampleRate);

        ExpandTrack(LeadMelody, totalSteps, stepDuration, out int[] leadNote, out double[] leadElapsed, out double[] leadLen);
        ExpandTrack(HarmonyMelody, totalSteps, stepDuration, out int[] harmNote, out double[] harmElapsed, out double[] harmLen);

        float[] leftSamples = new float[totalFrames];
        float[] rightSamples = new float[totalFrames];
        System.Random rng = new System.Random(108);

        double leadPhaseA = 0.0, leadPhaseB = 0.0;
        double harmPhase = 0.0;
        double bassPhase = 0.0;
        double bellPhase = 0.0;
        double timpaniPhase = 0.0;
        double lpNoise = 0.0;

        for (int i = 0; i < totalFrames; i++)
        {
            double t = (double)i / SampleRate;
            int step = Math.Min(totalSteps - 1, (int)(t / stepDuration));
            double stepTime = t - step * stepDuration;

            // 1. DUAL-OSCILLATOR CHORUS LEAD (warm 30% pulse slightly detuned L/R)
            int lMidi = leadNote[step];
            double lTime = leadElapsed[step] + stepTime;
            double lDur = leadLen[step];
            double vibrato = lTime > 0.22 ? Math.Sin(2.0 * Math.PI * 5.8 * lTime) * 0.22 : 0.0;

            double freqA = MidiToFreq(lMidi + vibrato - 0.06);
            double freqB = MidiToFreq(lMidi + vibrato + 0.06);
            leadPhaseA = (leadPhaseA + freqA / SampleRate) % 1.0;
            leadPhaseB = (leadPhaseB + freqB / SampleRate) % 1.0;

            double pulseA = leadPhaseA < 0.30 ? 1.0 : -1.0;
            double pulseB = leadPhaseB < 0.30 ? 1.0 : -1.0;

            double lAttack = Math.Min(1.0, lTime / 0.015);
            double lDecay = step >= 16
                ? Math.Exp(-lTime * 1.35) // Long singing sustain on the final note
                : (0.72 + 0.28 * Math.Exp(-lTime * 4.5));
            double lRelease = lTime > lDur - 0.03 ? Math.Max(0.0, (lDur - lTime) / 0.03) : 1.0;
            double lEnv = lAttack * lDecay * lRelease * 0.24;

            double leadL = (pulseA * 0.7 + pulseB * 0.3) * lEnv;
            double leadR = (pulseA * 0.3 + pulseB * 0.7) * lEnv;

            // 2. WARM HARMONY VOICE (triangle + soft pulse blend)
            int hMidi = harmNote[step];
            double hTime = harmElapsed[step] + stepTime;
            double hFreq = MidiToFreq(hMidi + vibrato * 0.7);
            harmPhase = (harmPhase + hFreq / SampleRate) % 1.0;

            double hTri = 4.0 * Math.Abs(harmPhase - 0.5) - 1.0;
            double hPulse = harmPhase < 0.5 ? 0.5 : -0.5;
            double hDecay = step >= 16 ? Math.Exp(-hTime * 1.45) : 0.85;
            double harm = (hTri * 0.65 + hPulse * 0.35) * lAttack * hDecay * 0.16;

            // 3. HEROIC OCTAVE BASS
            int eighthIdx = Math.Min(EighthBass.Length - 1, step / 2);
            double eighthTime = t - (eighthIdx * 2) * stepDuration;
            double bFreq = MidiToFreq(EighthBass[eighthIdx]);
            bassPhase = (bassPhase + bFreq / SampleRate) % 1.0;

            double bTri = 4.0 * Math.Abs(bassPhase - 0.5) - 1.0;
            double bSub = Math.Sin(2.0 * Math.PI * bassPhase);
            double bEnv = step >= 16
                ? Math.Exp(-(t - 16 * stepDuration) * 1.2)
                : (Math.Exp(-eighthTime * 5.0) * 0.6 + 0.4);
            double bass = (bTri * 0.6 + bSub * 0.4) * bEnv * 0.28;

            // 4. SPARKLING BELL CASCADE (steps 16 to 28)
            double bellL = 0.0, bellR = 0.0;
            if (step >= 16 && step < 28)
            {
                int bellIdx = (step - 16) % FinaleBellNotes.Length;
                double bellFreq = MidiToFreq(FinaleBellNotes[bellIdx]);
                bellPhase = (bellPhase + bellFreq / SampleRate) % 1.0;
                double bellWave = Math.Sin(2.0 * Math.PI * bellPhase) + 0.35 * Math.Sin(4.0 * Math.PI * bellPhase);
                double bellEnv = Math.Exp(-stepTime * 12.0) * Math.Exp(-(step - 16) * 0.16) * 0.14;
                double pan = (bellIdx % 2 == 0) ? 0.72 : 0.28;
                bellL = bellWave * bellEnv * pan;
                bellR = bellWave * bellEnv * (1.0 - pan);
            }

            // 5. TIMPANI & CELEBRATORY CYMBAL SWELL
            double perc = 0.0;
            double white = rng.NextDouble() * 2.0 - 1.0;
            lpNoise = 0.88 * lpNoise + 0.12 * white;
            double hiNoise = white - lpNoise;

            // Snare/timpani hits on key fanfare accents + big downbeat on step 16
            if (step == 0 || step == 2 || step == 4 || step == 6 || step == 10 || step == 12 || step == 14 || step == 16)
            {
                if (stepTime < 0.0001) timpaniPhase = 0.0;
                bool bigHit = (step == 6 || step == 16);
                double startPitch = bigHit ? 150.0 : 185.0;
                double endPitch = bigHit ? 55.0 : 95.0;
                double tFreq = (startPitch - endPitch) * Math.Exp(-stepTime * 22.0) + endPitch;
                timpaniPhase += tFreq / SampleRate;

                double tone = Math.Sin(2.0 * Math.PI * timpaniPhase) * Math.Exp(-stepTime * (bigHit ? 7.5 : 18.0));
                double snap = hiNoise * Math.Exp(-stepTime * (bigHit ? 5.0 : 20.0));
                perc += (tone * 0.55 + snap * 0.45) * (bigHit ? 0.26 : 0.14);
            }

            double mixL = leadL + harm + bass + bellL + perc;
            double mixR = leadR + harm + bass + bellR + perc;

            leftSamples[i] = (float)Math.Tanh(mixL * 1.1);
            rightSamples[i] = (float)Math.Tanh(mixR * 1.1);
        }

        // Smooth fade-in and long natural tail fade-out over the last 0.45 seconds
        int fadeIn = 64;
        int fadeOut = (int)(0.45 * SampleRate);
        for (int i = 0; i < fadeIn; i++)
        {
            float w = (float)i / fadeIn;
            leftSamples[i] *= w;
            rightSamples[i] *= w;
        }
        for (int i = 0; i < fadeOut; i++)
        {
            float w = (float)i / fadeOut;
            int idx = totalFrames - 1 - i;
            leftSamples[idx] *= w;
            rightSamples[idx] *= w;
        }

        string path = Path.Combine(folder, "Victory_Fanfare.wav");
        WriteStereoWav(path, leftSamples, rightSamples, SampleRate);
        AssetDatabase.Refresh();
        Debug.Log("Generated Victory_Fanfare.wav at " + path);
    }

    static void ExpandTrack((int midi, int steps)[] pattern, int totalSteps, double stepDuration,
                            out int[] stepNote, out double[] stepElapsed, out double[] stepLength)
    {
        stepNote = new int[totalSteps];
        stepElapsed = new double[totalSteps];
        stepLength = new double[totalSteps];

        int cursor = 0;
        foreach (var (midi, steps) in pattern)
        {
            double len = steps * stepDuration;
            for (int s = 0; s < steps && cursor < totalSteps; s++, cursor++)
            {
                stepNote[cursor] = midi;
                stepElapsed[cursor] = s * stepDuration;
                stepLength[cursor] = len;
            }
        }
    }

    static double MidiToFreq(double midi)
    {
        return 440.0 * Math.Pow(2.0, (midi - 69.0) / 12.0);
    }

    static void WriteStereoWav(string filePath, float[] left, float[] right, int sampleRate)
    {
        using (var stream = new FileStream(filePath, FileMode.Create))
        using (var writer = new BinaryWriter(stream))
        {
            short numChannels = 2;
            short bitsPerSample = 16;
            short blockAlign = (short)(numChannels * (bitsPerSample / 8));
            int byteRate = sampleRate * blockAlign;
            int dataSize = left.Length * blockAlign;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write(numChannels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            for (int i = 0; i < left.Length; i++)
            {
                short pcmL = (short)Mathf.Clamp(Mathf.RoundToInt(left[i] * 32767f), -32768, 32767);
                short pcmR = (short)Mathf.Clamp(Mathf.RoundToInt(right[i] * 32767f), -32768, 32767);
                writer.Write(pcmL);
                writer.Write(pcmR);
            }
        }
    }
}