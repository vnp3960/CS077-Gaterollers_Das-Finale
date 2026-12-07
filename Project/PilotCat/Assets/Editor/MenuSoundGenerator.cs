using System.IO;
using UnityEditor;
using UnityEngine;

public static class MenuSoundGenerator
{
    const int SampleRate = 44100;

    [MenuItem("Pilot Cat/Generate All Audio")]
    public static void Generate()
    {
        string folder = "Assets/Audio";
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

        // 1. Crisp 8-bit blip for moving between menu buttons
        WriteWav(folder + "/UI_Move.wav", BuildTone(0.055f, t =>
        {
            float freq = Mathf.Lerp(620f, 880f, t / 0.055f);
            return Pulse(freq, 0.25f) * Envelope(t, 0.055f, 0.003f) * 0.45f;
        }));

        // 2. Snappy two-note arcade confirm for clicking a button
        WriteWav(folder + "/UI_Click.wav", BuildNotes(
            new float[] { 880f, 1318.51f }, // A5 -> E6
            new float[] { 0.05f, 0.09f },
            0.25f, 0.55f
        ));

        // 3. Punchy retro power-up chime for touching the Extraction Beacon
        WriteWav(folder + "/Beacon_Reach.wav", BuildNotes(
            new float[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f },
            new float[] { 0.07f, 0.07f, 0.07f, 0.09f, 0.26f },
            0.25f, 0.75f
        ));

        // 4. Arcade red-alert siren for BossDogg incoming
        WriteWav(folder + "/Boss_Warning.wav", BuildTone(0.96f, t =>
        {
            float cycle = (t % 0.32f) / 0.32f;
            float freq = Mathf.Lerp(880f, 415f, cycle);
            float env = Envelope(t % 0.32f, 0.32f, 0.01f);
            return (Pulse(freq, 0.5f) * 0.7f + Triangle(freq * 0.5f) * 0.3f) * env * 0.75f;
        }));

        // 5. Classic 8-bit victory fanfare for defeating BossDogg
        WriteWav(folder + "/Boss_Victory.wav", BuildNotes(
            new float[] { 392.00f, 523.25f, 659.25f, 783.99f, 659.25f, 783.99f, 1046.50f },
            new float[] { 0.10f, 0.10f, 0.10f, 0.20f, 0.10f, 0.12f, 0.45f },
            0.25f, 0.85f
        ));

        // 6. Retro hit + downward pitch drop when Pilot Cat takes damage
        WriteWav(folder + "/Cat_Hurt.wav", BuildTone(0.26f, t =>
        {
            float progress = t / 0.26f;
            float freq = Mathf.Lerp(540f, 110f, progress * progress);
            float noise = (Mathf.PerlinNoise(t * 9000f, 0f) * 2f - 1f) * Mathf.Max(0f, 1f - progress * 3f);
            float env = Envelope(t, 0.26f, 0.004f);
            return (Pulse(freq, 0.5f) * 0.7f + noise * 0.5f) * env * 0.8f;
        }));

        // 7. Loopable 8-bit Boss Battle theme (6.4s seamless loop at 150 BPM)
        WriteWav(folder + "/Boss_Theme.wav", BuildBossTheme());

        AssetDatabase.Refresh();
        Debug.Log("Generated all upgraded 8-bit audio clips in Assets/Audio!");
    }

    static float[] BuildBossTheme()
    {
        // 4 bars of 4/4 at 150 BPM (1.6s per bar = 6.4s seamless loop)
        float[] bassNotes = {
            73.42f, 73.42f, 146.83f, 73.42f, 87.31f, 73.42f, 110.00f, 98.00f,   // Dm
            73.42f, 73.42f, 146.83f, 73.42f, 116.54f, 110.00f, 98.00f, 87.31f, // Dm -> Bb
            98.00f, 98.00f, 196.00f, 98.00f, 116.54f, 98.00f, 146.83f, 130.81f, // Gm
            110.00f, 110.00f, 82.41f, 110.00f, 138.59f, 110.00f, 98.00f, 82.41f // A7
        };
        float[] bassDurs = new float[32];
        for (int i = 0; i < 32; i++) bassDurs[i] = 0.20f;

        float[] leadNotes = {
            440.00f, 349.23f, 293.66f, 329.63f, 349.23f, 392.00f, 440.00f,
            466.16f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f,
            587.33f, 466.16f, 392.00f, 440.00f, 466.16f, 523.25f, 587.33f,
            554.37f, 440.00f, 659.25f, 587.33f, 554.37f, 440.00f
        };
        float[] leadDurs = {
            0.30f, 0.10f, 0.40f, 0.20f, 0.20f, 0.20f, 0.20f,
            0.30f, 0.10f, 0.20f, 0.20f, 0.40f, 0.40f,
            0.30f, 0.10f, 0.40f, 0.20f, 0.20f, 0.20f, 0.20f,
            0.40f, 0.40f, 0.20f, 0.20f, 0.20f, 0.20f
        };

        int totalSamples = Mathf.CeilToInt(6.40f * SampleRate);
        float[] mix = new float[totalSamples];

        RenderTrack(mix, bassNotes, bassDurs, 0.5f, 0.22f, true);
        RenderTrack(mix, leadNotes, leadDurs, 0.25f, 0.18f, false);
        return mix;
    }

    static void RenderTrack(float[] buffer, float[] freqs, float[] durs, float duty, float vol, bool isBass)
    {
        float p = 0f;
        int cursor = 0;

        for (int n = 0; n < freqs.Length; n++)
        {
            int count = Mathf.CeilToInt(durs[n] * SampleRate);
            for (int i = 0; i < count && cursor < buffer.Length; i++, cursor++)
            {
                float t = (float)i / SampleRate;
                p += freqs[n] / SampleRate;
                if (p >= 1f) p -= 1f;

                float wave = isBass
                    ? (2f * Mathf.Abs(2f * p - 1f) - 1f)
                    : (p < duty ? 1f : -1f);

                float env = Envelope(t, durs[n], 0.008f);
                buffer[cursor] = Mathf.Clamp(buffer[cursor] + wave * env * vol, -1f, 1f);
            }
        }
    }

    static float phase;

    static float[] BuildTone(float duration, System.Func<float, float> sampleAtTime)
    {
        int count = Mathf.CeilToInt(duration * SampleRate);
        float[] samples = new float[count];
        phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / SampleRate;
            samples[i] = Mathf.Clamp(sampleAtTime(t), -1f, 1f);
        }
        return samples;
    }

    static float[] BuildNotes(float[] freqs, float[] durs, float duty, float volume)
    {
        float totalDur = 0f;
        for (int i = 0; i < durs.Length; i++) totalDur += durs[i];

        float[] samples = new float[Mathf.CeilToInt(totalDur * SampleRate)];
        phase = 0f;
        int cursor = 0;

        for (int n = 0; n < freqs.Length; n++)
        {
            int count = Mathf.CeilToInt(durs[n] * SampleRate);
            for (int i = 0; i < count && cursor < samples.Length; i++, cursor++)
            {
                float t = (float)i / SampleRate;
                samples[cursor] = Mathf.Clamp(Pulse(freqs[n], duty) * Envelope(t, durs[n], 0.004f) * volume, -1f, 1f);
            }
        }
        return samples;
    }

    static float Pulse(float freq, float duty)
    {
        phase += freq / SampleRate;
        if (phase >= 1f) phase -= 1f;
        return phase < duty ? 1f : -1f;
    }

    static float Triangle(float freq)
    {
        float p = (phase * 0.5f) % 1f;
        return 2f * Mathf.Abs(2f * p - 1f) - 1f;
    }

    static float Envelope(float t, float duration, float attack)
    {
        if (t < attack) return t / attack;
        float decay = 1f - (t - attack) / (duration - attack);
        return Mathf.Pow(Mathf.Max(0f, decay), 1.25f);
    }

    static void WriteWav(string path, float[] samples)
    {
        int dataBytes = samples.Length * 2;
        using (FileStream fs = new FileStream(path, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < samples.Length; i++)
                bw.Write((short)(samples[i] * short.MaxValue));
        }
    }
}