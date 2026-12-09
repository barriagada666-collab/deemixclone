namespace DeemixClone.Core;

/// <summary>Ecualizador de audio: cascada de filtros peaking por banda con ganancia en dB.</summary>
public interface IEqualizer
{
    /// <summary>Aplica la cadena de ecualización a un arreglo de muestras (mono). Devuelve un arreglo nuevo.</summary>
    float[] Apply(float[] samples);

    /// <summary>Ganancia actual de una banda (dB). Fuera de rango devuelve 0.</summary>
    float GetGain(int band);

    /// <summary>Configura la ganancia (dB) de una banda. Fuera de rango ignora la operación.</summary>
    void SetGain(int band, float gainDb);
}

/// <summary>
/// Ecualizador de bandas basado en filtros peaking (biquad) por bandas estrechas,
/// con ganancias en dB. Ganancia neutra (0 dB) equivale a una señal sin cambios.
/// </summary>
public sealed class PeakingEqualizer : IEqualizer
{
    private const float Pi = 3.14159265358979f;

    private const int BandCount = 3;
    private const float MinGainDb = -60f;
    private const float MaxGainDb = 60f;

    private readonly int _sampleRate;
    private readonly int[] _frequencyByBand = new int[BandCount];
    private readonly float[] _gainDbByBand = new float[BandCount];

    public PeakingEqualizer(int sampleRate = 44100)
    {
        // REPAIR (M8): una frecuencia inválida ya no se sustituye en silencio.
        if (sampleRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "La frecuencia de muestreo debe ser positiva.");
        _sampleRate = sampleRate;
        ResetBands();
    }

    public float[] Apply(float[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Length == 0)
        {
            return [];
        }

        var buffer = (float[])samples.Clone();

        for (var band = 0; band < BandCount; band++)
        {
            var gainDb = _gainDbByBand[band];
            if (Math.Abs(gainDb) < 1e-6f)
            {
                continue;
            }

            var frequency = _frequencyByBand[band];
            if (frequency <= 0 || frequency >= _sampleRate / 2f)
            {
                continue;
            }

            var coefficients = ComputeCoefficients(gainDb, frequency, _sampleRate);
            var x1 = 0f;
            var x2 = 0f;
            var y1 = 0f;
            var y2 = 0f;

            for (var i = 0; i < buffer.Length; i++)
            {
                var x = buffer[i];
                var y = (coefficients.b0 * x + coefficients.b1 * x1 + coefficients.b2 * x2 - coefficients.a1 * y1 - coefficients.a2 * y2) / coefficients.a0;
                buffer[i] = y;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
            }
        }

        return buffer;
    }

    public float GetGain(int band) => band >= 0 && band < BandCount ? _gainDbByBand[band] : 0f;

    public void SetGain(int band, float gainDb)
    {
        if (band < 0 || band >= BandCount)
        {
            return;
        }

        // REPAIR (M8): NaN/Inf ya no se almacenan (Math.Clamp(NaN) devolvía
        // NaN y envenenaba toda la señal posterior del buffer).
        if (!float.IsFinite(gainDb))
            throw new ArgumentOutOfRangeException(nameof(gainDb), "La ganancia debe ser un número finito.");

        _gainDbByBand[band] = Math.Clamp(gainDb, MinGainDb, MaxGainDb);
        // La frecuencia por banda es constante (ResetBands); no reescribirla aquí.
    }

    private void ResetBands()
    {
        for (var band = 0; band < BandCount; band++)
        {
            _gainDbByBand[band] = 0f;
            _frequencyByBand[band] = band switch
            {
                0 => 80,
                1 => 400,
                _ => 8000,
            };
        }
    }

    private static (float b0, float b1, float b2, float a0, float a1, float a2) ComputeCoefficients(float gainDb, int frequency, int sampleRate)
    {
        var a = (float)Math.Pow(10d, gainDb / 40d);
        var omega = 2f * (float)Pi * frequency / sampleRate;
        var alpha = (float)Math.Sin(omega) / (2f * a);
        var cos = (float)Math.Cos(omega);

        var b0 = (1f + a) * (1f + cos) / (2f * (1f + alpha * cos));
        var b1 = -(1f + a) * (1f - cos) / (2f * (1f + alpha * cos));
        var b2 = b0;
        var a0 = 1f + alpha * cos;
        var a1 = -2f * cos;
        var a2 = 1f - alpha * cos;

        return (b0, b1, b2, a0, a1, a2);
    }
}
