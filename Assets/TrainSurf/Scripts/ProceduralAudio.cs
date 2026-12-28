using UnityEngine;
using SysRandom = System.Random;

public static class ProceduralAudio
{
    private const int SampleRate = 44100;

    private static AudioClip wind;
    private static AudioClip zap;
    private static AudioClip horn;
    private static AudioClip beep;
    private static AudioClip clack;

    public static AudioClip Wind
    {
        get
        {
            if (wind == null)
            {
                wind = BuildWind();
            }

            return wind;
        }
    }

    public static AudioClip Zap
    {
        get
        {
            if (zap == null)
            {
                zap = BuildZap();
            }

            return zap;
        }
    }

    public static AudioClip Horn
    {
        get
        {
            if (horn == null)
            {
                horn = BuildHorn();
            }

            return horn;
        }
    }

    public static AudioClip Beep
    {
        get
        {
            if (beep == null)
            {
                beep = BuildBeep();
            }

            return beep;
        }
    }

    public static AudioClip Clack
    {
        get
        {
            if (clack == null)
            {
                clack = BuildClack();
            }

            return clack;
        }
    }

    private static AudioClip CreateClip(string clipName, float[] samples)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float SoftClip(float value)
    {
        return Mathf.Clamp(value, -1f, 1f);
    }

    private static AudioClip BuildWind()
    {
        const float duration = 2.5f;
        int count = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[count];
        SysRandom random = new SysRandom(1207);
        float lowPass = 0f;
        float lowPass2 = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            lowPass += (white - lowPass) * 0.028f;
            lowPass2 += (lowPass - lowPass2) * 0.09f;
            float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / duration);
            float edge = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.18f);
            data[i] = SoftClip(lowPass2 * 2.8f * swell * edge);
        }

        return CreateClip("TrainSurfWind", data);
    }

    private static AudioClip BuildZap()
    {
        const float duration = 0.6f;
        int count = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[count];
        SysRandom random = new SysRandom(4411);
        float lowPass = 0f;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float envelope = Mathf.Exp(-t * 6.5f);
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            lowPass += (white - lowPass) * 0.35f;
            float crackle = random.NextDouble() > 0.62 ? white * 1.3f : lowPass * 0.55f;
            float buzz = Mathf.Sin(2f * Mathf.PI * 50f * t + 3f * Mathf.Sin(2f * Mathf.PI * 17f * t));
            float whine = Mathf.Sin(2f * Mathf.PI * 1850f * t) * 0.2f * Mathf.Exp(-t * 14f);
            data[i] = SoftClip((buzz * 0.5f + crackle * 0.9f + whine) * envelope);
        }

        return CreateClip("TrainSurfZap", data);
    }

    private static AudioClip BuildHorn()
    {
        const float duration = 1.05f;
        int count = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float attack = Mathf.Clamp01(t / 0.04f);
            float release = Mathf.Clamp01((duration - t) / 0.25f);
            float envelope = attack * release;
            float a = Mathf.Sin(2f * Mathf.PI * 311f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 370f * t + 0.35f);
            float c = Mathf.Sin(2f * Mathf.PI * 622f * t) * 0.3f;
            float d = Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.22f;
            data[i] = SoftClip((a * 0.46f + b * 0.42f + c + d) * envelope * 0.75f);
        }

        return CreateClip("TrainSurfHorn", data);
    }

    private static AudioClip BuildBeep()
    {
        const float duration = 0.42f;
        int count = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float local = t % 0.21f;
            float envelope = Mathf.Clamp01(local / 0.015f) * Mathf.Clamp01((0.21f - local) / 0.06f);
            float tone = Mathf.Sin(2f * Mathf.PI * 220f * t) + Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.35f;
            data[i] = SoftClip(tone * envelope * 0.45f);
        }

        return CreateClip("TrainSurfBeep", data);
    }

    private static AudioClip BuildClack()
    {
        const float duration = 0.18f;
        int count = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[count];
        SysRandom random = new SysRandom(9001);

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float first = Mathf.Exp(-t * 34f);
            float second = t > 0.045f ? Mathf.Exp(-(t - 0.045f) * 30f) : 0f;
            float thump = Mathf.Sin(2f * Mathf.PI * 72f * t) * (first + second) * 0.8f;
            float noise = ((float)(random.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-t * 55f) * 0.55f;
            data[i] = SoftClip(thump + noise);
        }

        return CreateClip("TrainSurfClack", data);
    }
}
