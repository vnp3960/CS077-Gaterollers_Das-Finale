using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu: Pilot Cat > Generate Boss Battle Theme  ->  writes Assets/Audio/Boss_Battle.wav
// Original life-or-death dogfight theme in E minor. Game Boy style, but hitting harder:
//   Intro  (4 bars): stabbing chords, pumping bass, snare roll build-up
//   Part A (8 bars): fast aggressive lead, galloping bass, 16th-note arpeggios
//   Part B (8 bars): big heroic melody with harmony, pounding drums, a dramatic F chord
// Loops back to the intro. Saved as its own file so the other boss theme buttons can't overwrite it.
// To change it: edit the lists below, save, and click the menu item again.
public static class BossBattleGenerator
{
    const int SampleRate = 44100;
    const double Bpm = 168.0;
    const int StepsPerBar = 16;                 // 16th notes per bar
    const string FileName = "Boss_Battle.wav";

    // ===================== SONG =====================

    static readonly string[] Chords =
    {
        "Em", "F",  "Em", "F",                            // intro
        "Em", "Em", "C",  "D",  "Em", "Em", "C",  "B",    // part A
        "Am", "Em", "F",  "B",  "Am", "Em", "C",  "B"     // part B
    };
    const int IntroBars = 4;
    const int PartBStartBar = 12;

    // Lead melody: (MIDI note, length in 16th notes). 0 = rest. Each bar must add up to 16.
    // 64=E4 67=G4 71=B4 72=C5 74=D5 75=D#5 76=E5 77=F5 78=F#5 79=G5 81=A5 83=B5 84=C6 86=D6 87=D#6
    static readonly (int midi, int steps)[] Lead =
    {
        // ---- Intro: the lead waits while the chords stab ----
        (0,16), (0,16), (0,16), (0,16),
        // ---- Part A ----
        (64,1), (67,1), (71,1), (76,1), (79,4), (78,2), (76,2), (71,4),   // Em
        (76,3), (74,1), (76,2), (79,2), (83,6), (81,2),                   // Em
        (79,2), (76,2), (72,2), (76,2), (79,4), (84,4),                   // C
        (86,3), (84,1), (81,2), (78,2), (74,4), (78,2), (81,2),           // D
        (64,1), (67,1), (71,1), (76,1), (83,4), (81,2), (79,2), (76,4),   // Em
        (79,3), (78,1), (76,2), (74,2), (76,2), (79,2), (76,4),           // Em
        (72,2), (76,2), (79,2), (84,2), (83,2), (79,2), (76,2), (72,2),   // C
        (75,4), (78,4), (83,4), (87,2), (83,2),                           // B
        // ---- Part B ----
        (81,6), (79,2), (76,4), (72,4),                                   // Am
        (79,6), (78,2), (76,8),                                           // Em
        (77,6), (76,2), (77,4), (81,4),                                   // F
        (78,8), (75,4), (78,4),                                           // B
        (84,6), (83,2), (81,4), (76,4),                                   // Am
        (83,6), (81,2), (79,8),                                           // Em
        (79,4), (84,4), (83,4), (79,4),                                   // C
        (78,4), (83,4), (87,4), (83,2), (78,2)                            // B -> back to the intro
    };

    // Chord name -> bass root + 3 chord notes. Add new chords here.
    static bool LookupChord(string name, out int root, out int[] tones)
    {
        switch (name)
        {
            case "Em": root = 40; tones = new[] { 64, 67, 71 }; return true;  // E | E  G  B
            case "F": root = 41; tones = new[] { 65, 69, 72 }; return true;  // F | F  A  C
            case "G": root = 43; tones = new[] { 67, 71, 74 }; return true;  // G | G  B  D
            case "Am": root = 45; tones = new[] { 64, 69, 72 }; return true;  // A | E  A  C
            case "C": root = 36; tones = new[] { 64, 67, 72 }; return true;  // C | E  G  C
            case "D": root = 38; tones = new[] { 66, 69, 74 }; return true;  // D | F# A  D
            case "B": root = 35; tones = new[] { 63, 66, 71 }; return true;  // B | D# F# B
            default: root = 0; tones = null; return false;
        }
    }

    // E minor notes (used to pick the harmony note in part B)
    static readonly int[] Scale = { 4, 6, 7, 9, 11, 0, 2 };

    // Bass: one number per 16th note, added to the chord's root. -1 = silent. 12 = octave up, 7 = fifth up.
    static readonly int[] BassIntro = { 0, -1, 0, -1, 0, -1, 0, -1, 0, -1, 0, -1, 0, -1, 0, -1 };  // pumping 8ths
    static readonly int[] BassA = { 0, 0, 12, 0, 0, 12, 0, 0, 0, 0, 12, 0, 0, 12, 7, 12 };      // galloping
    static readonly int[] BassB = { 0, 0, 0, 12, 0, 0, 0, 12, 0, 0, 0, 12, 0, 0, 7, 12 };       // driving

    // Chord stabs in the intro, and drums. One character per 16th note. x = hit
    const string StabPattern = "x..x..x...x.x...";
    const string IntroKick = "x...x...x...x...";
    const string IntroHat = "..x...x...x...x.";
    const string IntroRoll = "x.x.x.x.xxxxxxxx";   // last intro bar: snare roll that gets louder
    const string KickA = "x.....x.x.....x.";
    const string SnareA = "....x.......x...";
    const string HatA = "xxxxxxxxxxxxxxxx";
    const string KickB = "x...x...x...x...";
    const string SnareB = "....x.......x..x";
    const string HatB = "x.x.x.x.x.x.x.x.";
    const string Fill = "....x...x.x.xxxx";   // last bar of part A and part B

    // Part A arpeggio, one note per 16th: 0-2 = chord notes, 3 = bottom chord note an octave up
    static readonly int[] ArpOrder = { 0, 1, 2, 3 };

    // ===================== SOUND =====================

    const double LeadVol = 0.20, HarmonyVol = 0.11, ArpVol = 0.07, StabVol = 0.14, BassVol = 0.20;
    const double KickVol = 0.34, SnareVol = 0.26, HatVol = 0.06, CrashVol = 0.08;
    const double LeadDutyA = 0.25;      // pulse width: 0.125 thin, 0.25 bright, 0.5 round
    const double LeadDutyB = 0.5;
    const double Drive = 1.6;           // soft distortion on the whole mix: higher = punchier/crunchier

    // Wave channel shape: 32 steps, 4-bit (0-15). A sawtooth = buzzy, aggressive bass
    static readonly int[] WaveTable =
    {
        15, 15, 14, 14, 13, 13, 12, 12, 11, 11, 10, 10, 9, 9, 8, 8,
        7, 7, 6, 6, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1, 0, 0
    };

    [MenuItem("Pilot Cat/Generate Boss Battle Theme")]
    public static void Generate()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        int bars = Chords.Length;
        int totalSteps = bars * StepsPerBar;
        double stepDur = 60.0 / Bpm / 4.0;
        int frames = (int)Math.Round(totalSteps * stepDur * SampleRate);

        int[] barRoot = new int[bars];
        int[][] barTones = new int[bars][];
        for (int b = 0; b < bars; b++)
        {
            if (!LookupChord(Chords[b], out barRoot[b], out barTones[b]))
            {
                Debug.LogError("Boss Battle: unknown chord \"" + Chords[b] + "\" in bar " + (b + 1) + ". Add it to LookupChord.");
                return;
            }
        }

        int[] leadNote; double[] leadAge; double[] leadLen;
        int leadSteps = Expand(Lead, totalSteps, stepDur, out leadNote, out leadAge, out leadLen);
        if (leadSteps != totalSteps)
            Debug.LogWarning("Boss Battle: the lead is " + leadSteps + " steps but the song is " + totalSteps +
                             " (" + bars + " bars x 16). A bar doesn't add up to 16.");

        double waveMean = 0;
        foreach (int v in WaveTable) waveMean += v;
        waveMean /= WaveTable.Length;

        float[] left = new float[frames];
        float[] right = new float[frames];

        double p1Phase = 0, p2Phase = 0, bassPhase = 0, kickPhase = 0, snareTonePhase = 0;
        double snareNoisePhase = 0, hatNoisePhase = 0, crashNoisePhase = 0;
        int snareLfsr = 0x7FFF, hatLfsr = 0x7F, crashLfsr = 0x5A5A;
        double kickAge = 99, snareAge = 99, hatAge = 99, crashAge = 99, stabAge = 99;
        double snareVel = 1.0;
        int lastStep = -1;

        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / SampleRate;
            int step = Math.Min(totalSteps - 1, (int)(t / stepDur));
            double stepTime = t - step * stepDur;
            int bar = step / StepsPerBar;
            int sib = step % StepsPerBar;                // step in bar
            bool intro = bar < IntroBars;
            bool partB = bar >= PartBStartBar;
            bool fillBar = bar == PartBStartBar - 1 || bar == bars - 1;
            int[] tones = barTones[bar];

            // ---- New 16th note: trigger drums and stabs ----
            if (step != lastStep)
            {
                lastStep = step;
                string kickP, snareP, hatP;
                if (intro)
                {
                    kickP = IntroKick; hatP = IntroHat;
                    snareP = bar == IntroBars - 1 ? IntroRoll : "";
                }
                else if (!partB) { kickP = KickA; snareP = fillBar ? Fill : SnareA; hatP = HatA; }
                else { kickP = KickB; snareP = fillBar ? Fill : SnareB; hatP = HatB; }

                if (Hit(kickP, sib)) { kickAge = 0; kickPhase = 0; }
                if (Hit(snareP, sib))
                {
                    snareAge = 0; snareTonePhase = 0;
                    snareVel = (intro && bar == IntroBars - 1) ? 0.35 + 0.65 * sib / 15.0 : 1.0;
                }
                if (Hit(hatP, sib)) hatAge = 0;
                if (sib == 0 && (bar == 0 || bar == IntroBars || bar == PartBStartBar)) crashAge = 0;
                if (intro && Hit(StabPattern, sib)) stabAge = 0;
            }

            // ---- PULSE 1 + PULSE 2 ----
            double p1 = 0, p2 = 0;
            if (intro)
            {
                // Chord stabs: two notes from the chord, an octave up
                if (stabAge < stepDur * 2.0)
                {
                    double env = Envelope(stabAge, stepDur * 2.0, 10.0, 0.3);
                    p1Phase = Wrap(p1Phase + GbPulseFreq(MidiToHz(tones[2] + 12)) / SampleRate);
                    p2Phase = Wrap(p2Phase + GbPulseFreq(MidiToHz(tones[1] + 12)) / SampleRate);
                    p1 = Square(p1Phase, 0.25) * env * StabVol;
                    p2 = Square(p2Phase, 0.5) * env * StabVol;
                }
            }
            else
            {
                int note = leadNote[step];
                if (note > 0)
                {
                    double age = leadAge[step] + stepTime;
                    double len = leadLen[step];
                    double bend = (len >= 3 * stepDur && age < 0.03) ? -0.6 * (1.0 - age / 0.03) : 0.0;  // scoop up into long notes
                    double vibrato = age > 0.18 ? Math.Sin(2.0 * Math.PI * 6.0 * age) * 0.18 : 0.0;
                    double env = Envelope(age, len, 5.0, 0.6);

                    p1Phase = Wrap(p1Phase + GbPulseFreq(MidiToHz(note + bend + vibrato)) / SampleRate);
                    p1 = Square(p1Phase, partB ? LeadDutyB : LeadDutyA) * env * LeadVol;

                    if (partB)
                    {
                        // Harmony a third or fourth under the melody
                        int harmony = HarmonyBelow(note, tones);
                        p2Phase = Wrap(p2Phase + GbPulseFreq(MidiToHz(harmony + bend + vibrato)) / SampleRate);
                        p2 = Square(p2Phase, 0.25) * env * HarmonyVol;
                    }
                }
                if (!partB)
                {
                    // Fast 16th-note arpeggio
                    int idx = ArpOrder[sib % ArpOrder.Length];
                    int arpNote = idx < tones.Length ? tones[idx] : tones[0] + 12;
                    p2Phase = Wrap(p2Phase + GbPulseFreq(MidiToHz(arpNote)) / SampleRate);
                    p2 = Square(p2Phase, 0.125) * Envelope(stepTime, stepDur, 20.0, 0.3) * ArpVol;
                }
            }

            // ---- WAVE: bass ----
            int[] riff = intro ? BassIntro : (partB ? BassB : BassA);
            int offset = riff[sib % riff.Length];
            double bass = 0;
            if (offset >= 0)
            {
                bassPhase = Wrap(bassPhase + GbWaveFreq(MidiToHz(barRoot[bar] + offset)) / SampleRate);
                if (stepTime < stepDur * 0.75)   // short notes = chuggy
                {
                    int w = (int)(bassPhase * WaveTable.Length) % WaveTable.Length;
                    bass = (WaveTable[w] - waveMean) / 7.5 * BassVol;
                }
            }

            // ---- KICK: hard pitch-drop square ----
            double kick = 0;
            if (kickAge < 0.15)
            {
                double f = 50.0 + 170.0 * Math.Exp(-kickAge * 40.0);
                kickPhase = Wrap(kickPhase + f / SampleRate);
                kick = Square(kickPhase, 0.5) * Steps16(Math.Exp(-kickAge * 20.0)) * KickVol;
            }

            // ---- SNARE: noise crack + a short tone for body ----
            double snare = 0;
            if (snareAge < 0.22)
            {
                snareNoisePhase += 9000.0 / SampleRate;
                while (snareNoisePhase >= 1.0) { snareNoisePhase -= 1.0; snareLfsr = Lfsr15(snareLfsr); }
                double noise = (snareLfsr & 1) == 0 ? 1.0 : -1.0;
                snareTonePhase = Wrap(snareTonePhase + (180.0 + 60.0 * Math.Exp(-snareAge * 40.0)) / SampleRate);
                double tone = Square(snareTonePhase, 0.5) * Math.Exp(-snareAge * 30.0);
                snare = (noise * Steps16(Math.Exp(-snareAge * 14.0)) * 0.8 + tone * 0.4) * SnareVol * snareVel;
            }

            // ---- HI-HAT: short metallic noise (Game Boy 7-bit noise mode) ----
            double hat = 0;
            if (hatAge < 0.04)
            {
                hatNoisePhase += 48000.0 / SampleRate;
                while (hatNoisePhase >= 1.0) { hatNoisePhase -= 1.0; hatLfsr = Lfsr7(hatLfsr); }
                double noise = (hatLfsr & 1) == 0 ? 1.0 : -1.0;
                hat = noise * Steps16(Math.Exp(-hatAge * 90.0)) * HatVol;
            }

            // ---- CRASH: long bright noise at the start of each section ----
            double crash = 0;
            if (crashAge < 1.4)
            {
                crashNoisePhase += 60000.0 / SampleRate;
                while (crashNoisePhase >= 1.0) { crashNoisePhase -= 1.0; crashLfsr = Lfsr15(crashLfsr); }
                double noise = (crashLfsr & 1) == 0 ? 1.0 : -1.0;
                crash = noise * Steps16(Math.Exp(-crashAge * 3.0)) * CrashVol;
            }

            // ---- MIX: pulse 2 leans right, hats lean left ----
            left[i] = (float)(p1 + p2 * 0.6 + bass + kick + snare + hat + crash);
            right[i] = (float)(p1 + p2 * 1.0 + bass + kick + snare + hat * 0.6 + crash);

            kickAge += 1.0 / SampleRate;
            snareAge += 1.0 / SampleRate;
            hatAge += 1.0 / SampleRate;
            crashAge += 1.0 / SampleRate;
            stabAge += 1.0 / SampleRate;
        }

        left = DcBlock(left);
        right = DcBlock(right);

        // Soft distortion for punch, then bring it up to full volume
        float tanhDrive = (float)Math.Tanh(Drive);
        for (int i = 0; i < frames; i++)
        {
            left[i] = (float)Math.Tanh(left[i] * Drive) / tanhDrive;
            right[i] = (float)Math.Tanh(right[i] * Drive) / tanhDrive;
        }
        Normalize(left, right, 0.9f);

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

    // Picks a harmony note under the melody: a chord note 3-5 semitones below, or else a third in E minor
    static int HarmonyBelow(int melody, int[] chordTones)
    {
        for (int d = 3; d <= 5; d++)
            foreach (int tone in chordTones)
                if (Mod12(tone) == Mod12(melody - d)) return melody - d;
        for (int d = 3; d <= 4; d++)
            if (Array.IndexOf(Scale, Mod12(melody - d)) >= 0) return melody - d;
        return melody - 3;
    }

    static int Mod12(int n)
    {
        return ((n % 12) + 12) % 12;
    }

    // Game Boy noise: a 15-bit shift register (hiss) and a 7-bit one (metallic)
    static int Lfsr15(int r)
    {
        int bit = (r ^ (r >> 1)) & 1;
        return (r >> 1) | (bit << 14);
    }

    static int Lfsr7(int r)
    {
        int bit = (r ^ (r >> 1)) & 1;
        return (r >> 1) | (bit << 6);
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