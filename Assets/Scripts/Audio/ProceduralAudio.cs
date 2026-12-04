using UnityEngine;

internal static class ProceduralAudio
{
    internal static AudioClip Generate(string key)
    {
        const int sampleRate = 22050;
        switch (key)
        {
            case "bgm_menu":
            case "bgm_map":
                return BuildDarkFantasyLoop("BGM_Menu", sampleRate, new float[] { 146.83f, 174.61f, 220.00f, 196.00f, 164.81f, 220.00f, 174.61f, 146.83f }, 0.55f, false);
            case "bgm_combat":
                return BuildDarkFantasyLoop("BGM_Combat", sampleRate, new float[] { 110.00f, 130.81f, 146.83f, 130.81f, 110.00f, 164.81f, 155.56f, 130.81f }, 0.34f, true);
            case "bgm_boss":
                return BuildDarkFantasyLoop("BGM_Boss", sampleRate, new float[] { 98.00f, 116.54f, 130.81f, 146.83f, 116.54f, 155.56f, 146.83f, 98.00f }, 0.28f, true);
            case "bgm_forge":
                return BuildDarkFantasyLoop("BGM_Forge", sampleRate, new float[] { 130.81f, 196.00f, 164.81f, 196.00f, 146.83f, 220.00f, 196.00f, 164.81f }, 0.50f, false);
            case "sfx_finish_him":
                return BuildArpeggio("SFX_FinishHim", sampleRate, new float[] { 220.00f, 196.00f, 146.83f }, 0.16f, 0.50f);

            case "sfx_click":
                return BuildToneBurst("SFX_Click", sampleRate, 0.055f, 720f, 480f, 0.35f, false);
            case "sfx_dice_roll":
                return BuildDiceRattle("SFX_DiceRoll", sampleRate, 0.32f);
            case "sfx_attack":
                return BuildSlash("SFX_Attack", sampleRate, 0.18f);
            case "sfx_shield":
                return BuildToneBurst("SFX_Shield", sampleRate, 0.22f, 320f, 540f, 0.40f, false);
            case "sfx_fire":
                return BuildNoiseBurst("SFX_Fire", sampleRate, 0.28f, 0.42f, 0.25f);
            case "sfx_poison":
                return BuildToneBurst("SFX_Poison", sampleRate, 0.24f, 480f, 210f, 0.35f, true);
            case "sfx_lightning":
                return BuildNoiseBurst("SFX_Lightning", sampleRate, 0.22f, 0.55f, 0.75f);
            case "sfx_thunder_slash":
                return BuildThunderSlash("SFX_ThunderSlash", sampleRate, 0.46f);
            case "sfx_heal":
                return BuildArpeggio("SFX_Heal", sampleRate, new float[] { 523.25f, 659.25f, 783.99f }, 0.09f, 0.35f);
            case "sfx_hit":
                return BuildToneBurst("SFX_Hit", sampleRate, 0.14f, 180f, 75f, 0.45f, true);
            case "sfx_forge":
                return BuildAnvilStrike("SFX_Forge", sampleRate, 0.42f);
            case "sfx_victory":
                return BuildArpeggio("SFX_Victory", sampleRate, new float[] { 392.00f, 493.88f, 587.33f, 783.99f }, 0.13f, 0.42f);
            case "sfx_defeat":
                return BuildArpeggio("SFX_Defeat", sampleRate, new float[] { 329.63f, 293.66f, 261.63f, 196.00f }, 0.18f, 0.40f);
            default:
                return null;
        }
    }

    private static AudioClip BuildDarkFantasyLoop(string name, int sr, float[] notes, float noteDur, bool withPulse)
    {
        int noteSamples = Mathf.RoundToInt(sr * noteDur);
        int totalSamples = noteSamples * notes.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < notes.Length; n++)
        {
            float freq = notes[n];
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.PI * i / noteSamples);
                float pad = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f
                          + Mathf.Sin(2f * Mathf.PI * (freq * 1.5f) * t) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.25f;
                float pulse = withPulse ? (Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * Mathf.Exp(-6f * t) * 0.35f) : 0f;
                data[n * noteSamples + i] = Mathf.Clamp((pad * env + pulse) * 0.28f, -0.9f, 0.9f);
            }
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildToneBurst(string name, int sr, float duration, float startFreq, float endFreq, float amp, bool gritty)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float p = (float)i / samples;
            float freq = Mathf.Lerp(startFreq, endFreq, p);
            phase += 2f * Mathf.PI * freq / sr;
            float wave = gritty ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f : Mathf.Sin(phase);
            float env = (1f - p) * Mathf.Min(1f, p * 12f);
            data[i] = wave * env * amp;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildDiceRattle(string name, int sr, float duration)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(42);
        int clicks = 5;
        int spacing = samples / clicks;

        for (int c = 0; c < clicks; c++)
        {
            int start = c * spacing + rng.Next(0, Mathf.Max(1, spacing / 4));
            int len = Mathf.Min(samples - start, sr / 35);
            float f = 450f + c * 75f;
            for (int i = 0; i < len; i++)
            {
                float p = (float)i / len;
                float env = 1f - p;
                float val = (Mathf.Sin(2f * Mathf.PI * f * i / sr) * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.4f) * env * 0.4f;
                data[start + i] += val;
            }
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildSlash(string name, int sr, float duration)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(101);
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float p = (float)i / samples;
            float freq = Mathf.Lerp(900f, 160f, p);
            phase += 2f * Mathf.PI * freq / sr;
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float env = Mathf.Pow(1f - p, 1.5f);
            data[i] = (noise * 0.55f + Mathf.Sin(phase) * 0.45f) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildNoiseBurst(string name, int sr, float duration, float amp, float crackle)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(77);
        float prev = 0f;

        for (int i = 0; i < samples; i++)
        {
            float p = (float)i / samples;
            float white = (float)rng.NextDouble() * 2f - 1f;
            prev = Mathf.Lerp(prev, white, 0.25f + crackle * 0.65f);
            float env = (1f - p) * Mathf.Min(1f, p * 16f);
            data[i] = prev * env * amp;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildArpeggio(string name, int sr, float[] notes, float noteDur, float amp)
    {
        int noteSamples = Mathf.RoundToInt(sr * noteDur);
        int totalSamples = noteSamples * notes.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < notes.Length; n++)
        {
            float f = notes[n];
            for (int i = 0; i < noteSamples; i++)
            {
                float p = (float)i / noteSamples;
                float env = (1f - p) * Mathf.Min(1f, p * 15f);
                float t = (float)i / sr;
                data[n * noteSamples + i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.75f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f) * env * amp;
            }
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildAnvilStrike(string name, int sr, float duration)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sr;
            float p = (float)i / samples;
            float env = Mathf.Exp(-7f * t);
            float ring = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.35f
                       + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.20f;
            data[i] = ring * env * 0.45f * Mathf.Min(1f, p * 40f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildThunderSlash(string name, int sr, float duration)
    {
        int samples = Mathf.RoundToInt(sr * duration);
        float[] data = new float[samples];
        System.Random rng = new System.Random(2026);
        float slashPhase = 0f;
        float rumblePhase = 0f;
        float prevNoise = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sr;
            float p = (float)i / samples;

            // Vệt kiếm xé gió tần số cao quét xuống cực gắt (0.00 -> 0.14s)
            float slashFreq = Mathf.Lerp(1650f, 190f, Mathf.Clamp01(p * 3.2f));
            slashPhase += 2f * Mathf.PI * slashFreq / sr;
            float slashEnv = Mathf.Exp(-14f * t);
            float slashSig = Mathf.Sin(slashPhase) * slashEnv * 0.52f;

            // Tiếng tia điện rẹt lách tách cao áp + sấm rền trầm phía sau
            float white = (float)rng.NextDouble() * 2f - 1f;
            prevNoise = Mathf.Lerp(prevNoise, white, 0.78f);
            float crackleGate = (Mathf.Sin(t * 95f) > 0.2f || p < 0.22f) ? 1f : 0.35f;
            float electricEnv = Mathf.Pow(1f - p, 1.35f);
            float electricSig = prevNoise * crackleGate * electricEnv * 0.58f;

            float rumbleFreq = Mathf.Lerp(125f, 52f, p);
            rumblePhase += 2f * Mathf.PI * rumbleFreq / sr;
            float rumbleEnv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(p * 1.15f)) * (1f - p * 0.5f);
            float rumbleSig = Mathf.Sin(rumblePhase) * rumbleEnv * 0.42f;

            data[i] = Mathf.Clamp(slashSig + electricSig + rumbleSig, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
