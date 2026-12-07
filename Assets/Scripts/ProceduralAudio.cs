using UnityEngine;

/// <summary>Genera los sonidos del juego por código (no requiere archivos de audio).</summary>
public static class ProceduralAudio
{
    const int Rate = 44100;

    /// <summary>Silbido continuo de fuga de gas (ruido filtrado, en bucle).</summary>
    public static AudioClip Hiss(float seconds = 3f)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        var rng = new System.Random(7);
        float hp = 0f, lp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            hp = 0.97f * (hp + white - prev);   // paso alto: quita graves
            prev = white;
            lp += 0.55f * (hp - lp);            // paso bajo suave: quita lo áspero
            float wobble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.7f * i / Rate);
            data[i] = lp * 0.6f * wobble;
        }
        // Fundido en los extremos para que el bucle no truene
        int fade = Rate / 20;
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            data[i] *= k;
            data[n - 1 - i] *= k;
        }
        var clip = AudioClip.Create("GasHiss", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Pitido corto de alarma.</summary>
    public static AudioClip Beep(float freq = 1750f, float seconds = 0.14f)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Min(1f, i / 300f) * Mathf.Min(1f, (n - i) / 600f);
            data[i] = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.25f * env;
        }
        var clip = AudioClip.Create("Beep", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Explosión: golpe de ruido grave con decaimiento.</summary>
    public static AudioClip Explosion(float seconds = 3f)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        var rng = new System.Random(3);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.08f * (white - lp);
            float env = Mathf.Exp(-t * 1.8f) * Mathf.Min(1f, i / 80f);
            float rumble = Mathf.Sin(2f * Mathf.PI * (45f - 15f * t) * t) * Mathf.Exp(-t * 1.2f);
            data[i] = Mathf.Clamp(lp * 3.2f * env + rumble * 0.5f, -1f, 1f);
        }
        var clip = AudioClip.Create("Explosion", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Tono de llamada telefónica (dos tonos).</summary>
    public static AudioClip PhoneRing(float seconds = 1.2f)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            bool on = (t % 0.6f) < 0.4f;
            data[i] = on ? 0.18f * (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t)) : 0f;
        }
        var clip = AudioClip.Create("PhoneRing", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
