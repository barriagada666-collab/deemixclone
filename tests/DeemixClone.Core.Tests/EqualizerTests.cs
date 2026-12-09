using DeemixClone.Core;
using Xunit;

namespace DeemixClone.Core.Tests;

public sealed class EqualizerTests
{
    [Fact]
    public void Ecualizador_GananciaNeutraEsPasoIdentico()
    {
        var equalizer = new PeakingEqualizer(44100);
        var samples = new float[] { 0.5f, -0.25f, 0.125f, 0.875f };

        var output = equalizer.Apply(samples);

        Assert.Equal(samples.Length, output.Length);
        Assert.Equal(samples, output);
    }

    [Fact]
    public void Ecualizador_AplicarNoModificaLaEntradaOriginal()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(0, 12f);
        var samples = new float[] { 0.5f, -0.25f, 0.125f, 0.875f };

        var output = equalizer.Apply(samples);

        Assert.Equal(0.5f, samples[0], 3);
        Assert.Equal(-0.25f, samples[1], 3);
    }

    [Fact]
    public void Ecualizador_GananciaDeCeroNoCambiaLaSeñal()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(1, 0f);
        var samples = new float[] { 0.3f, -0.9f, 0.6f };

        var output = equalizer.Apply(samples);

        Assert.Equal(samples, output);
    }

    [Fact]
    public void Ecualizador_GananciaPositivaSubeLaAmplitudDeLaFrecuenciaObjetivo()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(0, 6f);
        var samples = new float[] { 0.25f, -0.25f, 0.25f, -0.25f };

        var output = equalizer.Apply(samples);

        Assert.True(Math.Abs(output[0]) > Math.Abs(samples[0]));
    }

    [Fact]
    public void Ecualizador_GananciaNegativaReduceLaAmplitud()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(2, -6f);
        var samples = new float[] { 0.25f, -0.25f, 0.25f, -0.25f };

        var output = equalizer.Apply(samples);

        Assert.True(Math.Abs(output[0]) < Math.Abs(samples[0]));
    }

    [Fact]
    public void Ecualizador_SuperiorARangoDeBandasIgnoraLaConfiguracion()
    {
        var equalizer = new PeakingEqualizer(44100);

        equalizer.SetGain(5, 10f);

        Assert.Equal(0f, equalizer.GetGain(5));
        var samples = new float[] { 0.7f, -0.7f };
        Assert.Equal(samples, equalizer.Apply(samples));
    }

    [Fact]
    public void Ecualizador_CadenaDeBandasAcumulativa()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(0, 3f);
        equalizer.SetGain(2, 3f);
        var samples = new float[] { 0.25f, -0.25f, 0.25f, -0.25f };

        var output = equalizer.Apply(samples);

        Assert.Equal(samples.Length, output.Length);
        Assert.All(output, value => Assert.False(float.IsNaN(value)));
        Assert.All(output, value => Assert.False(float.IsInfinity(value)));
    }

    [Fact]
    public void Ecualizador_BandasPorDefectoEstanEnCero()
    {
        var equalizer = new PeakingEqualizer();
        Assert.Equal(0f, equalizer.GetGain(0));
        Assert.Equal(0f, equalizer.GetGain(1));
        Assert.Equal(0f, equalizer.GetGain(2));
    }

    [Fact]
    public void Ecualizador_GetGainDeFueraDeRangoDevuelveCero()
    {
        var equalizer = new PeakingEqualizer(44100);
        Assert.Equal(0f, equalizer.GetGain(-1));
        Assert.Equal(0f, equalizer.GetGain(3));
    }

    [Fact]
    public void Ecualizador_SetGainYLeeLaMismaBandas()
    {
        var equalizer = new PeakingEqualizer(44100);
        equalizer.SetGain(0, 6f);
        equalizer.SetGain(1, -3f);
        equalizer.SetGain(2, 2f);
        Assert.Equal(6f, equalizer.GetGain(0));
        Assert.Equal(-3f, equalizer.GetGain(1));
        Assert.Equal(2f, equalizer.GetGain(2));
    }

    [Fact]
    public void Ecualizador_ArraysVaciosDevuelvenVacio()
    {
        var equalizer = new PeakingEqualizer(44100);

        Assert.Empty(equalizer.Apply([]));
        Assert.Empty(equalizer.Apply(Array.Empty<float>()));
    }
}
