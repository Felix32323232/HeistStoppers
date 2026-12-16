using System;
using System.Collections.Generic;
using UnityEngine;

// Los sonidos del juego, hechos con código (igual que los sprites de HeistUITheme): no hace falta ningún archivo.
// Para cambiar uno por un audio de verdad, basta con poner un clip con el mismo nombre en Assets/Resources/HeistAudio/
// (por ejemplo Assets/Resources/HeistAudio/coin.wav).
public static class HeistSounds
{
    public const int Rate = 44100;
    private static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    // ----- Interfaz -----
    public static AudioClip Click => Get("click", 0.08f, d => { Sweep(d, 0f, 0.06f, 1500f, 650f, 0.45f, 70f); Noise(d, 0f, 0.004f, 0.15f, 6000f, 0f); });
    public static AudioClip Hover => Get("hover", 0.04f, d => Note(d, 0f, 0.035f, 2400f, 0.1f, 140f, Pure));
    public static AudioClip Open => Get("open", 0.3f, d => Whoosh(d, 0f, 0.28f, 500f, 3000f, 0.3f));
    public static AudioClip Close => Get("close", 0.3f, d => Whoosh(d, 0f, 0.28f, 3000f, 500f, 0.25f));
    public static AudioClip Notify => Get("notify", 0.9f, d => { Bell(d, 0f, 0.35f, 1319f, 0.25f, 9f); Bell(d, 0.18f, 0.7f, 1047f, 0.25f, 5f); });

    // ----- Partida -----
    public static AudioClip Coin => Get("coin", 0.8f, d => { Bell(d, 0f, 0.12f, 988f, 0.3f, 25f); Bell(d, 0.075f, 0.7f, 1319f, 0.35f, 6f); });
    public static AudioClip Fail => Get("fail", 0.6f, d =>
    {
        Note(d, 0f, 0.16f, 392f, 0.2f, 6f, Soft);
        Sweep(d, 0.15f, 0.4f, 311f, 247f, 0.2f, 4f, Soft);
        LowPass(d, 2500f);
    });
    public static AudioClip Start => Get("start", 1.4f, d =>
    {
        float[] arp = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < arp.Length; i++)
            Note(d, i * 0.1f, 0.35f, arp[i], 0.22f, 8f, Pluck);
        foreach (float f in arp)
            Note(d, 0.42f, 0.9f, f, 0.12f, 3f, Pluck);
        Bell(d, 0.42f, 0.9f, 2093f, 0.08f, 4f);
    });
    public static AudioClip Ready => Get("ready", 0.6f, d => { Note(d, 0f, 0.15f, 783.99f, 0.26f, 10f, Pluck); Note(d, 0.1f, 0.45f, 1046.5f, 0.28f, 6f, Pluck); });
    public static AudioClip DoorBell => Get("doorbell", 1.1f, d => { Bell(d, 0f, 1f, 1568f, 0.15f, 4f); Bell(d, 0.09f, 0.9f, 1568f, 0.09f, 4.5f); });
    public static AudioClip Request => Get("request", 0.25f, d => { Note(d, 0f, 0.07f, 587f, 0.2f, 18f, Pluck); Note(d, 0.06f, 0.16f, 880f, 0.22f, 14f, Pluck); });
    public static AudioClip Tick => Get("tick", 0.03f, d => Note(d, 0f, 0.025f, 1800f, 0.09f, 160f, Pure));
    public static AudioClip Alert => Get("alert", 0.2f, d => { Note(d, 0f, 0.05f, 1320f, 0.15f, 30f, Soft); Note(d, 0.09f, 0.05f, 1320f, 0.15f, 30f, Soft); });

    // ----- Golpes -----
    public static AudioClip Swing => Get("swing", 0.22f, d => Whoosh(d, 0f, 0.2f, 2500f, 400f, 0.35f));
    public static AudioClip Bonk => Get("bonk", 0.6f, d =>
    {
        Sweep(d, 0f, 0.3f, 220f, 55f, 0.55f, 10f);
        Noise(d, 0f, 0.006f, 0.3f, 3000f, 0f);
        Boing(d, 0.03f, 0.5f, 260f, 0.2f);
    });

    // ----- Habilidades -----
    public static AudioClip Calm => Get("calm", 1.4f, d =>
    {
        float[] arp = { 1046.5f, 1318.5f, 1568f, 2093f };
        for (int i = 0; i < arp.Length; i++)
            Bell(d, i * 0.07f, 1f, arp[i], 0.15f, 4f);
        Note(d, 0f, 1.2f, 523.25f, 0.05f, 1.5f, Pure, 0.2f);
    });
    public static AudioClip Sprint => Get("sprint", 0.5f, d => { Sweep(d, 0f, 0.35f, 250f, 1400f, 0.18f, 3f); Whoosh(d, 0f, 0.4f, 400f, 3500f, 0.25f); });
    public static AudioClip Whistle => Get("whistle", 0.55f, d => { Trill(d, 0f, 0.16f, 2700f, 0.13f); Trill(d, 0.22f, 0.28f, 2700f, 0.13f); });
    public static AudioClip Shutter => Get("shutter", 0.25f, d =>
    {
        Noise(d, 0f, 0.008f, 0.7f, 9000f, 0f);
        Noise(d, 0.07f, 0.008f, 0.55f, 9000f, 0f);
        Note(d, 0.06f, 0.06f, 1200f, 0.2f, 20f, Pure);
        Noise(d, 0f, 0.18f, 0.08f, 4000f, 8f);
    });
    public static AudioClip Alarm => Get("alarm", 0.5f, d => { Note(d, 0f, 0.25f, 880f, 0.18f, 0f, Square); Note(d, 0.25f, 0.25f, 660f, 0.18f, 0f, Square); });

    // ----- Música (en bucle, se genera en otro hilo porque son 20 segundos) -----

    // Lobby: solo acordes suaves y el bajo en la primera parte de cada compás.
    public static float[] RenderLobbyMusic() => RenderLounge(false);

    // Banco: el mismo ritmo de ascensor, con bajo caminando y escobillas.
    public static float[] RenderBankMusic() => RenderLounge(true);

    public static AudioClip MakeClip(string name, float[] data)
    {
        AudioClip own = Resources.Load<AudioClip>("HeistAudio/" + name);
        if (own != null)
            return own;

        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ----- Generación -----

    private static AudioClip Get(string name, float seconds, Action<float[]> render)
    {
        if (cache.TryGetValue(name, out AudioClip clip))
            return clip;

        clip = Resources.Load<AudioClip>("HeistAudio/" + name);
        if (clip == null)
        {
            var data = new float[Mathf.CeilToInt(seconds * Rate)];
            render(data);
            clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
        }

        cache[name] = clip;
        return clip;
    }

    // Timbres: pares (múltiplo de la frecuencia, volumen).
    private static readonly float[] Pure = { 1f, 1f };
    private static readonly float[] Soft = { 1f, 1f, 3f, 0.3f, 5f, 0.15f };
    private static readonly float[] Square = { 1f, 1f, 3f, 0.33f, 5f, 0.2f, 7f, 0.14f };
    private static readonly float[] Pluck = { 1f, 1f, 2f, 0.4f, 3f, 0.2f };
    private static readonly float[] Piano = { 1f, 1f, 2f, 0.18f, 3f, 0.06f };
    private static readonly float[] Bass = { 1f, 1f, 2f, 0.35f, 3f, 0.08f };

    // Nota con ataque corto y caída exponencial. decay = 0 deja la nota a volumen fijo.
    private static void Note(float[] d, float start, float length, float freq, float amp, float decay, float[] timbre, float attack = 0.004f)
    {
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float v = 0f;
            for (int h = 0; h < timbre.Length; h += 2)
                v += timbre[h + 1] * Mathf.Sin(2f * Mathf.PI * freq * timbre[h] * t);
            d[s0 + i] += v * amp * Envelope(t, length, attack, decay);
        }
    }

    // Campana: parciales no armónicos, los agudos se apagan antes.
    private static void Bell(float[] d, float start, float length, float freq, float amp, float decay)
    {
        Note(d, start, length, freq, amp, decay, Pure, 0.002f);
        Note(d, start, length, freq * 2.01f, amp * 0.45f, decay * 1.6f, Pure, 0.002f);
        Note(d, start, length, freq * 3.02f, amp * 0.2f, decay * 2.2f, Pure, 0.002f);
        Note(d, start, length, freq * 4.2f, amp * 0.1f, decay * 3f, Pure, 0.002f);
    }

    // Tono que va de f0 a f1 (curva exponencial).
    private static void Sweep(float[] d, float start, float length, float f0, float f1, float amp, float decay, float[] timbre = null)
    {
        timbre = timbre ?? Pure;
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        var phase = new double[timbre.Length / 2];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = f0 * Mathf.Pow(f1 / f0, t / length);
            float v = 0f;
            for (int h = 0; h < phase.Length; h++)
            {
                phase[h] += 2.0 * Math.PI * f * timbre[h * 2] / Rate;
                v += timbre[h * 2 + 1] * (float)Math.Sin(phase[h]);
            }
            d[s0 + i] += v * amp * Envelope(t, length, 0.003f, decay);
        }
    }

    // Ruido filtrado: golpecitos, estática, escobillas.
    private static void Noise(float[] d, float start, float length, float amp, float cutoff, float decay, int seed = 7)
    {
        var random = new System.Random(seed);
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        float a = OnePole(cutoff), y = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            y += a * ((float)random.NextDouble() * 2f - 1f - y);
            d[s0 + i] += y * amp * Envelope(t, length, 0.001f, decay);
        }
    }

    // Ruido en una banda que se mueve de f0 a f1: el "fiuuu" del aire.
    private static void Whoosh(float[] d, float start, float length, float f0, float f1, float amp)
    {
        var random = new System.Random(11);
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        float hi = 0f, lo = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = f0 * Mathf.Pow(f1 / f0, t / length);
            float x = (float)random.NextDouble() * 2f - 1f;
            hi += OnePole(f) * (x - hi);
            lo += OnePole(f * 0.4f) * (hi - lo);
            float shape = Mathf.Sin(Mathf.PI * t / length);
            d[s0 + i] += (hi - lo) * amp * 2.5f * shape * shape;
        }
    }

    // Muelle de dibujos animados.
    private static void Boing(float[] d, float start, float length, float freq, float amp)
    {
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        double phase = 0.0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = freq * (1f + 0.3f * t / length) * (1f + 0.25f * Mathf.Sin(2f * Mathf.PI * 14f * t) * Mathf.Exp(-6f * t));
            phase += 2.0 * Math.PI * f / Rate;
            d[s0 + i] += (float)Math.Sin(phase) * amp * Envelope(t, length, 0.005f, 5f);
        }
    }

    // Silbato: tono agudo con el trino de la bolita.
    private static void Trill(float[] d, float start, float length, float freq, float amp)
    {
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        double phase = 0.0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float f = freq + 120f * Mathf.Sin(2f * Mathf.PI * 32f * t);
            phase += 2.0 * Math.PI * f / Rate;
            float v = (float)Math.Sin(phase) + 0.15f * (float)Math.Sin(phase * 2.0);
            d[s0 + i] += v * amp * Envelope(t, length, 0.01f, 0f);
        }
        Noise(d, start, length, amp * 0.25f, 5000f, 0f, 3);
    }

    private static void LowPass(float[] d, float cutoff)
    {
        float a = OnePole(cutoff), y = 0f;
        for (int i = 0; i < d.Length; i++)
            d[i] = y += a * (d[i] - y);
    }

    private static float OnePole(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);

    // Ataque, caída y un fundido final de 10 ms para que no haga "clic" al cortar.
    private static float Envelope(float t, float length, float attack, float decay)
    {
        float env = t < attack ? t / attack : Mathf.Exp(-decay * (t - attack));
        float tail = length - t;
        if (tail < 0.01f)
            env *= Mathf.Max(0f, tail / 0.01f);
        return env;
    }

    // ----- Música de ascensor: Cmaj9 | Am9 | Dm9 | G13 | Cmaj9 | A13 | Dm9 | G13, a 96 pulsos por minuto -----

    private struct Chord
    {
        public int root;      // bajo (MIDI)
        public int third;     // 3 menor o 4 mayor, para el bajo caminando
        public int[] voicing; // acorde del piano (MIDI)
    }

    private static readonly Chord[] Progression =
    {
        new Chord { root = 36, third = 4, voicing = new[] { 64, 67, 71, 74 } },
        new Chord { root = 33, third = 3, voicing = new[] { 60, 64, 67, 71 } },
        new Chord { root = 38, third = 3, voicing = new[] { 65, 69, 72, 76 } },
        new Chord { root = 31, third = 4, voicing = new[] { 65, 69, 71, 76 } },
        new Chord { root = 36, third = 4, voicing = new[] { 64, 67, 71, 74 } },
        new Chord { root = 33, third = 4, voicing = new[] { 61, 66, 67, 71 } },
        new Chord { root = 38, third = 3, voicing = new[] { 65, 69, 72, 76 } },
        new Chord { root = 31, third = 4, voicing = new[] { 65, 69, 71, 76 } },
    };

    private static float[] RenderLounge(bool busy)
    {
        const float beat = 60f / 96f;
        int loop = (int)(Progression.Length * 4 * beat * Rate);
        var d = new float[loop + Rate * 3]; // sitio para las colas, que se doblan al principio

        for (int bar = 0; bar < Progression.Length; bar++)
        {
            Chord chord = Progression[bar];
            Chord next = Progression[(bar + 1) % Progression.Length];
            float t0 = bar * 4 * beat;

            if (busy)
            {
                // Piano: golpe en el 1 y a contratiempo en el "y" del 3.
                foreach (int m in chord.voicing)
                {
                    EPiano(d, t0, beat * 1.4f, Midi(m), 0.055f);
                    EPiano(d, t0 + beat * 2.5f, beat * 1.3f, Midi(m), 0.045f);
                }

                // Bajo caminando: fundamental, tercera, quinta y una nota de paso hacia el siguiente acorde.
                int[] walk = { chord.root, chord.root + chord.third, chord.root + 7, next.root + (next.root > chord.root ? -1 : 1) };
                for (int b = 0; b < 4; b++)
                    Note(d, t0 + b * beat, beat * 0.95f, Midi(walk[b]), 0.26f, 2.5f, Bass, 0.01f);

                // Escobillas con swing y un bombo muy suave.
                for (int b = 0; b < 4; b++)
                {
                    Noise(d, t0 + b * beat, 0.05f, b % 2 == 1 ? 0.035f : 0.025f, 7000f, 60f, bar * 8 + b);
                    Noise(d, t0 + (b + 0.66f) * beat, 0.04f, 0.018f, 7000f, 70f, bar * 8 + b + 4);
                    if (b % 2 == 1)
                        Noise(d, t0 + b * beat, 0.14f, 0.025f, 3500f, 18f, bar * 16 + b);
                    if (b % 2 == 0)
                        Sweep(d, t0 + b * beat, 0.15f, 90f, 50f, 0.12f, 18f);
                }
            }
            else
            {
                // Lobby: el acorde entero, largo y flojito, y el bajo una vez por compás.
                foreach (int m in chord.voicing)
                    EPiano(d, t0, beat * 4.2f, Midi(m), 0.05f, 0.7f);
                Note(d, t0, beat * 3.5f, Midi(chord.root + 12), 0.22f, 1f, Bass, 0.02f);
            }
        }

        // Bucle sin cortes: lo que suena después del final se suma al principio.
        for (int i = loop; i < d.Length; i++)
            d[i - loop] += d[i];

        var result = new float[loop];
        float peak = 0.0001f;
        for (int i = 0; i < loop; i++)
            peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        for (int i = 0; i < loop; i++)
            result[i] = d[i] / peak * 0.7f;
        return result;
    }

    // Piano eléctrico: armónicos suaves y un poco de trémolo.
    private static void EPiano(float[] d, float start, float length, float freq, float amp, float decay = 1.8f)
    {
        int s0 = (int)(start * Rate);
        int n = Mathf.Min((int)(length * Rate), d.Length - s0);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float v = 0f;
            for (int h = 0; h < Piano.Length; h += 2)
                v += Piano[h + 1] * Mathf.Sin(2f * Mathf.PI * freq * Piano[h] * t);
            float tremolo = 1f - 0.12f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 4.5f * t));
            d[s0 + i] += v * amp * tremolo * Envelope(t, length, 0.006f, decay);
        }
    }

    private static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);
}
